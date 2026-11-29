using AstroCore.CameraInput;
using AstroCore.UI;
using UnityEngine;

namespace AstroCore.Characters
{
    /// <summary>
    /// Aktif 3D koloni karakterini gezegen yüzeyinde hareket kontrol butonu / joystick ile yürüten,
    /// bina engellerinin etrafından kaydıran, zemin yüksekliğine oturtan ve izometrik kamerayla takip eden kontrolcü.
    /// </summary>
    public sealed class ColonyHeroLocomotion : MonoBehaviour
    {
        [Header("Hareket ve Dönüş Hızları")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6.4f;
        [SerializeField] private float rotationSharpness = 14f;
        [SerializeField] private float planetWalkableRadius = 12.6f;
        [SerializeField] private bool followWithCamera = true;

        [Header("Referanslar")]
        [SerializeField] private IsometricCameraRig cameraRig;

        // Koloni binalarının dairesel çarpışma izleri (x, z, yarıçap) — karakter içlerinden geçmez, doğal kayar
        private static readonly Vector3[] BuildingObstacles =
        {
            new Vector3(-4.20f,  3.60f, 1.95f), // RefineryStation_Main
            new Vector3( 4.50f,  3.60f, 1.95f), // LaunchpadStation_Main
            new Vector3(-6.20f, -4.50f, 1.55f), // MiningStation_01_Copper
            new Vector3( 6.20f, -4.50f, 1.55f), // MiningStation_02_Iron
        };

        private CharacterRigController cachedRig;
        private Transform lastChild;

        public Vector3 CurrentVelocity { get; private set; }
        public bool IsMoving => CurrentVelocity.sqrMagnitude > 0.02f;

        private void Awake()
        {
            if (cameraRig == null)
            {
                cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            }
            SnapToSurface();
        }

        public void Configure(IsometricCameraRig camRig)
        {
            cameraRig = camRig;
        }

        private void Update()
        {
            RefreshActiveRigReference();

            // Yalnızca oyun içi HUD aktifken (modal pencere açık değilken) hareket etsin
            bool hudInteractable = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;
            Vector2 rawInput = Vector2.zero;
            bool sprint = false;

            if (hudInteractable && MovementJoystickControl.Instance != null)
            {
                rawInput = MovementJoystickControl.Instance.InputVector;
                sprint = MovementJoystickControl.Instance.IsSprinting;
            }

            float inputMag = Mathf.Clamp01(rawInput.magnitude);
            float dt = Time.deltaTime;

            if (inputMag > 0.04f && dt > 0f)
            {
                // İzometrik kameranın yatay bakış yönüne göre ekran Yukarı/Sağ vektörleri
                Vector3 camFwd = Vector3.forward;
                Vector3 camRight = Vector3.right;
                if (cameraRig != null && cameraRig.TargetCamera != null)
                {
                    Transform ct = cameraRig.TargetCamera.transform;
                    camFwd = Vector3.ProjectOnPlane(ct.forward, Vector3.up).normalized;
                    camRight = Vector3.ProjectOnPlane(ct.right, Vector3.up).normalized;
                }
                else
                {
                    // Varsayılan 45 derece izometrik kamera açısı
                    camFwd = new Vector3(0.7071068f, 0f, 0.7071068f);
                    camRight = new Vector3(0.7071068f, 0f, -0.7071068f);
                }

                Vector3 moveDir = (camRight * rawInput.x + camFwd * rawInput.y);
                if (moveDir.sqrMagnitude > 1e-4f) moveDir.Normalize();

                bool useRun = sprint || inputMag > 0.68f;
                float moveSpeed = useRun
                    ? Mathf.Lerp(walkSpeed, runSpeed, (inputMag - 0.04f) / 0.96f)
                    : Mathf.Lerp(walkSpeed * 0.55f, walkSpeed, inputMag / 0.68f);

                Vector3 nextPos = transform.position + moveDir * (moveSpeed * dt);
                nextPos = ResolvePlanetBoundsAndObstacles(nextPos);
                nextPos.y = SampleColonyGroundHeight(nextPos.x, nextPos.z);

                CurrentVelocity = (nextPos - transform.position) / Mathf.Max(dt, 0.0001f);
                transform.position = nextPos;

                // Karakter mesh'inin ön yüzü -Z olduğu için +Z ekseni -moveDir yönüne bakmalıdır!
                if (moveDir.sqrMagnitude > 1e-4f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(-moveDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        1f - Mathf.Exp(-rotationSharpness * dt));
                }

                if (cachedRig != null)
                {
                    cachedRig.SetMovementInputMagnitude(inputMag, useRun);
                }

                if (followWithCamera && cameraRig != null)
                {
                    cameraRig.FocusOn(transform.position);
                }
            }
            else
            {
                CurrentVelocity = Vector3.zero;
                if (cachedRig != null)
                {
                    cachedRig.SetMovementInputMagnitude(0f, false);
                }
            }
        }

        private void RefreshActiveRigReference()
        {
            if (transform.childCount == 0)
            {
                cachedRig = null;
                lastChild = null;
                return;
            }

            Transform firstChild = transform.GetChild(0);
            if (firstChild != lastChild || cachedRig == null)
            {
                lastChild = firstChild;
                cachedRig = firstChild.GetComponentInChildren<CharacterRigController>(true);
            }
        }

        private Vector3 ResolvePlanetBoundsAndObstacles(Vector3 candidate)
        {
            Vector2 xz = new Vector2(candidate.x, candidate.z);

            // 1. Gezegen platosu dış sınır çemberi
            float distFromCenter = xz.magnitude;
            if (distFromCenter > planetWalkableRadius)
            {
                xz = xz / distFromCenter * planetWalkableRadius;
            }

            // 2. Koloni binaları çevresinden yumuşak teğetsel kayma
            const float heroRadius = 0.42f;
            for (int i = 0; i < BuildingObstacles.Length; i++)
            {
                Vector3 obs = BuildingObstacles[i];
                Vector2 obsCenter = new Vector2(obs.x, obs.y);
                float minDist = obs.z + heroRadius;
                Vector2 delta = xz - obsCenter;
                float d = delta.magnitude;
                if (d < minDist)
                {
                    Vector2 pushDir = d > 1e-4f ? (delta / d) : Vector2.down;
                    xz = obsCenter + pushDir * minDist;
                }
            }

            return new Vector3(xz.x, candidate.y, xz.y);
        }

        private static float SampleColonyGroundHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            // Merkez halka (r <= 1.70 -> y=0.26) ve Merkez platform (r <= 2.75 -> y=0.14), ana gezegen zemini y=0.02
            float ringBlend = 1f - Mathf.SmoothStep(1.55f, 1.85f, r);
            float padBlend = 1f - Mathf.SmoothStep(2.55f, 2.90f, r);
            return 0.02f + padBlend * 0.11f + ringBlend * 0.11f;
        }

        private void SnapToSurface()
        {
            Vector3 p = ResolvePlanetBoundsAndObstacles(transform.position);
            p.y = SampleColonyGroundHeight(p.x, p.z);
            transform.position = p;
        }
    }
}

using AstroCore.CameraInput;
using AstroCore.UI;
using UnityEngine;

namespace AstroCore.Characters
{
    /// <summary>
    /// Aktif 3D koloni karakterini gezegen yüzeyinde hareket kontrol butonu / joystick ile yürüten,
    /// hem izometrik bakışı hem de 1. şahıs (FPS) bakışı destekleyen hareket kontrolcüsü.
    /// </summary>
    public sealed class ColonyHeroLocomotion : MonoBehaviour
    {
        [Header("Hareket ve Dönüş Hızları")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6.4f;
        [SerializeField] private float rotationSharpness = 14f;
        [SerializeField] private float firstPersonTurnSpeed = 112f;
        [SerializeField] private float planetWalkableRadius = 15.2f;
        [SerializeField] private bool followWithCamera = true;

        [Header("Referanslar")]
        [SerializeField] private IsometricCameraRig cameraRig;

        // Dairesel engeller (x, z, yarıçap): Merkez 4'lü Cam Silo, Kavisli Konsol ve Dış İstasyonlar
        private static readonly Vector3[] BuildingObstacles =
        {
            new Vector3(-0.32f,  2.28f, 1.40f), // İç Mekan Merkez 4'lü Cam Silo Kümesi
            new Vector3( 1.85f,  0.00f, 0.62f), // İç Mekan Kavisli Hologram Konsol Masası
            new Vector3(-8.40f,  3.60f, 1.95f), // LaunchpadStation_Main
            new Vector3(-7.60f, -5.40f, 1.55f), // MiningStation_01_Copper
            new Vector3( 7.40f, -5.60f, 1.55f), // MiningStation_02_Iron
        };

        // Ana Üs Duvar Segmentleri (ax, az, bx, bz) — Ön X-Şimşek Kapısı (x: -1.60 .. +1.20) 2.8m genişliğinde TAM AÇIKTIR!
        private static readonly Vector4[] BaseWallSegments =
        {
            new Vector4(-3.85f,  5.02f,  3.85f,  5.02f), // Kuzey Arka Duvar
            new Vector4( 3.82f, -1.12f,  3.82f,  5.02f), // Doğu Yan Duvar
            new Vector4(-3.82f, -1.12f, -3.82f,  5.02f), // Batı Yan Duvar
            new Vector4(-3.85f, -1.12f, -1.60f, -1.12f), // Güney Duvar Sol Kanat (Kapı Solu)
            new Vector4( 1.20f, -1.12f,  3.85f, -1.12f), // Güney Duvar Sağ Kanat (Kapı Sağı)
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
            if (cameraRig != null)
            {
                cameraRig.SetFirstPersonHeroRoot(transform);
            }
            SnapToSurface();
        }

        public void Configure(IsometricCameraRig camRig)
        {
            cameraRig = camRig;
            if (cameraRig != null)
            {
                cameraRig.SetFirstPersonHeroRoot(transform);
            }
        }

        private void Update()
        {
            RefreshActiveRigReference();

            bool hudInteractable = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;
            Vector2 rawInput = Vector2.zero;
            bool sprint = false;

            if (hudInteractable && MovementJoystickControl.Instance != null)
            {
                rawInput = MovementJoystickControl.Instance.InputVector;
                sprint = MovementJoystickControl.Instance.IsSprinting;
            }

            float dt = Time.deltaTime;
            bool isFirstPerson = cameraRig != null && cameraRig.IsFirstPerson;

            if (isFirstPerson)
            {
                UpdateFirstPersonMovement(rawInput, sprint, dt);
                return;
            }

            float inputMag = Mathf.Clamp01(rawInput.magnitude);
            if (inputMag > 0.04f && dt > 0f)
            {
                Vector3 camFwd;
                Vector3 camRight;
                if (cameraRig != null && cameraRig.TargetCamera != null)
                {
                    Transform ct = cameraRig.TargetCamera.transform;
                    camFwd = Vector3.ProjectOnPlane(ct.forward, Vector3.up).normalized;
                    camRight = Vector3.ProjectOnPlane(ct.right, Vector3.up).normalized;
                }
                else
                {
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

        private void UpdateFirstPersonMovement(Vector2 rawInput, bool sprint, float dt)
        {
            if (dt <= 0f) return;

            bool hasTurn = Mathf.Abs(rawInput.x) > 0.06f;
            bool hasForward = Mathf.Abs(rawInput.y) > 0.06f;

            if (hasTurn)
            {
                cameraRig.AddFirstPersonYaw(rawInput.x * firstPersonTurnSpeed * dt);
            }

            // Karakter mesh'inin ön yüzü -Z olduğu için +180 derece ile kameranın bakış yönüne hizalanır
            transform.rotation = Quaternion.Euler(0f, cameraRig.FirstPersonYaw + 180f, 0f);

            if (hasForward)
            {
                float absY = Mathf.Clamp01(Mathf.Abs(rawInput.y));
                bool movingForward = rawInput.y > 0f;
                bool useRun = movingForward && (sprint || absY > 0.68f);
                float moveSpeed = movingForward
                    ? (useRun ? Mathf.Lerp(walkSpeed, runSpeed, (absY - 0.06f) / 0.94f) : Mathf.Lerp(walkSpeed * 0.55f, walkSpeed, absY / 0.68f))
                    : (walkSpeed * 0.72f * absY);

                Vector3 moveDir = cameraRig.FirstPersonPlanarForward * Mathf.Sign(rawInput.y);
                Vector3 nextPos = transform.position + moveDir * (moveSpeed * dt);
                nextPos = ResolvePlanetBoundsAndObstacles(nextPos);
                nextPos.y = SampleColonyGroundHeight(nextPos.x, nextPos.z);

                CurrentVelocity = (nextPos - transform.position) / Mathf.Max(dt, 0.0001f);
                transform.position = nextPos;

                if (cachedRig != null)
                {
                    cachedRig.SetMovementInputMagnitude(absY, useRun);
                }
                cameraRig.NotifyFirstPersonMotion(absY * (useRun ? 1.0f : 0.65f));
                cameraRig.FocusOn(transform.position);
            }
            else
            {
                CurrentVelocity = Vector3.zero;
                float turnStep = hasTurn ? Mathf.Abs(rawInput.x) * 0.32f : 0f;
                if (cachedRig != null)
                {
                    cachedRig.SetMovementInputMagnitude(turnStep, false);
                }
                cameraRig.NotifyFirstPersonMotion(0f);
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

            float distFromCenter = xz.magnitude;
            if (distFromCenter > planetWalkableRadius)
            {
                xz = xz / distFromCenter * planetWalkableRadius;
            }

            const float heroRadius = 0.38f;

            // Üs duvar segmentleri (Ön kapı boşluğundan içeri rahatça girilir, duvarların içinden geçilmez)
            const float wallHalfThickness = 0.22f;
            for (int w = 0; w < BaseWallSegments.Length; w++)
            {
                Vector4 seg = BaseWallSegments[w];
                Vector2 a = new Vector2(seg.x, seg.y);
                Vector2 b = new Vector2(seg.z, seg.w);
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 1e-5f ? Mathf.Clamp01(Vector2.Dot(xz - a, ab) / lenSq) : 0f;
                Vector2 closest = a + ab * t;
                Vector2 diff = xz - closest;
                float d = diff.magnitude;
                float minD = heroRadius + wallHalfThickness;
                if (d < minD)
                {
                    Vector2 push = d > 1e-4f ? (diff / d) : Vector2.down;
                    xz = closest + push * minD;
                }
            }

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
            // Üs iç zemini (x: -3.8..+3.8, z: -1.1..+5.0 -> y = 0.18f), kapı önünde yumuşak rampa
            if (x >= -3.82f && x <= 3.82f && z >= -1.65f && z <= 5.05f)
            {
                float ramp = Mathf.SmoothStep(-1.65f, -1.05f, z);
                return Mathf.Lerp(0.02f, 0.18f, ramp);
            }
            return 0.02f;
        }

        private void SnapToSurface()
        {
            Vector3 p = ResolvePlanetBoundsAndObstacles(transform.position);
            p.y = SampleColonyGroundHeight(p.x, p.z);
            transform.position = p;
        }
    }
}

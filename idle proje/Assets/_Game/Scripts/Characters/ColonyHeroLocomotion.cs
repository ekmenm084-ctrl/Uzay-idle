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
        private const float StructureScale = 5f;
        private const float MapScale = 20f;

        [Header("Hareket ve Dönüş Hızları")]
        [SerializeField] private float walkSpeed = 6.5f;
        [SerializeField] private float runSpeed = 12.5f;
        [SerializeField] private float rotationSharpness = 14f;
        [SerializeField] private float firstPersonTurnSpeed = 112f;
        [SerializeField] private float planetWalkableRadius = 15.2f * MapScale;
        [SerializeField] private bool followWithCamera = true;

        [Header("Referanslar")]
        [SerializeField] private IsometricCameraRig cameraRig;

        // Sabit dairesel engeller (x, z, yarıçap): İç Mekan Siloları, Konsol ve Roket Rampası
        private static readonly Vector3[] BuildingObstacles =
        {
            new Vector3(-0.32f * StructureScale,  2.28f * StructureScale, 1.40f * StructureScale), // İç Mekan Merkez 4'lü Cam Silo Kümesi
            new Vector3( 1.85f * StructureScale,  0.00f * StructureScale, 0.62f * StructureScale), // İç Mekan Kavisli Hologram Konsol Masası
            new Vector3(-8.40f * StructureScale,  3.60f * StructureScale, 1.95f * StructureScale), // LaunchpadStation_Main
        };

        // 5x Ana Üs Duvar Segmentleri (ax, az, bx, bz) — Ön X-Şimşek Kapısı (x: -8.00 .. +6.00) TAM AÇIKTIR!
        private static readonly Vector4[] BaseWallSegments =
        {
            new Vector4(-3.85f * StructureScale,  5.02f * StructureScale,  3.85f * StructureScale,  5.02f * StructureScale), // Kuzey Arka Duvar
            new Vector4( 3.82f * StructureScale, -1.12f * StructureScale,  3.82f * StructureScale,  5.02f * StructureScale), // Doğu Yan Duvar
            new Vector4(-3.82f * StructureScale, -1.12f * StructureScale, -3.82f * StructureScale,  5.02f * StructureScale), // Batı Yan Duvar
            new Vector4(-3.85f * StructureScale, -1.12f * StructureScale, -1.60f * StructureScale, -1.12f * StructureScale), // Güney Duvar Sol Kanat (Kapı Solu)
            new Vector4( 1.20f * StructureScale, -1.12f * StructureScale,  3.85f * StructureScale, -1.12f * StructureScale), // Güney Duvar Sağ Kanat (Kapı Sağı)
        };

        private CharacterRigController cachedRig;
        private Transform lastChild;
        private Buildings.MiningStation[] sceneMines;
        private float previousYawDeg;
        private float previousSpeed;
        private bool hasFacingOverride;
        private Vector3 facingOverrideWorldTarget;

        public Vector3 CurrentVelocity { get; private set; }
        public bool IsMoving => CurrentVelocity.sqrMagnitude > 0.02f;
        public CharacterRigController ActiveRig => cachedRig;

        public void SetIdleFacingTarget(bool active, Vector3 worldTarget)
        {
            hasFacingOverride = active;
            facingOverrideWorldTarget = worldTarget;
        }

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
            if (GetComponent<ColonyHeroActionController>() == null)
            {
                gameObject.AddComponent<ColonyHeroActionController>();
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
                    float curYaw = transform.eulerAngles.y;
                    float yawDelta = Mathf.DeltaAngle(previousYawDeg, curYaw) / Mathf.Max(dt, 0.001f);
                    previousYawDeg = curYaw;

                    float curSpeed = CurrentVelocity.magnitude;
                    float accel = (curSpeed - previousSpeed) / Mathf.Max(dt, 0.001f);
                    previousSpeed = curSpeed;

                    cachedRig.SetMovementInputMagnitude(inputMag, useRun);
                    cachedRig.SetDynamicMotion(
                        Mathf.Clamp(-yawDelta / 220f, -1f, 1f),
                        Mathf.Clamp(accel / 28f, -1f, 1f));
                }

                if (followWithCamera && cameraRig != null)
                {
                    cameraRig.FocusOn(transform.position);
                }
            }
            else
            {
                float decel = -previousSpeed / Mathf.Max(dt, 0.016f);
                previousSpeed = 0f;
                previousYawDeg = transform.eulerAngles.y;
                CurrentVelocity = Vector3.zero;

                if (hasFacingOverride && dt > 0f)
                {
                    Vector3 toTarget = facingOverrideWorldTarget - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.04f)
                    {
                        Quaternion faceRot = Quaternion.LookRotation(-toTarget.normalized, Vector3.up);
                        transform.rotation = Quaternion.Slerp(
                            transform.rotation,
                            faceRot,
                            1f - Mathf.Exp(-10f * dt));
                    }
                }

                if (cachedRig != null)
                {
                    cachedRig.SetMovementInputMagnitude(0f, false);
                    cachedRig.SetDynamicMotion(0f, Mathf.Clamp(decel / 35f, -0.6f, 0f));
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

            const float heroRadius = 0.38f * 2.0f;

            // 5x Üs duvar segmentleri (Ön kapı boşluğundan içeri rahatça girilir, duvarların içinden geçilmez)
            const float wallHalfThickness = 0.22f * StructureScale;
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

            // Haritadaki tüm (rastgele dağılmış) maden istasyonları için dinamik çarpışma
            if (sceneMines == null || sceneMines.Length == 0)
            {
                sceneMines = FindObjectsByType<Buildings.MiningStation>();
            }
            if (sceneMines != null)
            {
                const float mineRadius = 1.65f * StructureScale;
                float minDist = mineRadius + heroRadius;
                for (int i = 0; i < sceneMines.Length; i++)
                {
                    if (sceneMines[i] == null) continue;
                    Vector3 mp = sceneMines[i].transform.position;
                    Vector2 obsCenter = new Vector2(mp.x, mp.z);
                    Vector2 delta = xz - obsCenter;
                    float d = delta.magnitude;
                    if (d < minDist)
                    {
                        Vector2 pushDir = d > 1e-4f ? (delta / d) : Vector2.down;
                        xz = obsCenter + pushDir * minDist;
                    }
                }
            }

            return new Vector3(xz.x, candidate.y, xz.y);
        }

        private static float SampleColonyGroundHeight(float x, float z)
        {
            const float interiorFloorY = 0.18f * StructureScale; // 0.90f
            const float entryPadTopY = 0.42f;

            // 5x Üs iç zemini (x: -19.1..+19.1, z: -5.25..+25.25 -> y = 0.90f)
            if (x >= -3.82f * StructureScale && x <= 3.82f * StructureScale
                && z >= -1.05f * StructureScale && z <= 5.05f * StructureScale)
            {
                return interiorFloorY;
            }

            // Ön kapı eşik rampası ve dıştaki 5x Camgöbeği Giriş Platformu (x: -8.0..+6.0, z: -12.6..-5.25)
            if (x >= -1.60f * StructureScale && x <= 1.20f * StructureScale
                && z >= -12.6f && z < -1.05f * StructureScale)
            {
                if (z >= -8.25f)
                {
                    float rampToInterior = Mathf.SmoothStep(-8.25f, -1.05f * StructureScale, z);
                    return Mathf.Lerp(entryPadTopY, interiorFloorY, rampToInterior);
                }

                float stepOntoPad = Mathf.SmoothStep(-12.6f, -11.4f, z);
                return Mathf.Lerp(0.02f, entryPadTopY, stepOntoPad);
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

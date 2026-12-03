using AstroCore.CameraInput;
using AstroCore.Planets;
using AstroCore.UI;
using UnityEngine;

namespace AstroCore.Characters
{
    /// <summary>
    /// Aktif 3D koloni karakterini tam küresel gezegen yüzeyinde 360° kesintisiz yürüten/koşturan,
    /// dümdüz koşulduğunda büyük çember (great circle) boyunca tüm gezegeni dolaşıp başlangıç noktasına
    /// geri getiren izometrik + 1. şahıs (FPS) küresel yerçekimi hareket kontrolcüsü.
    /// </summary>
    public sealed class ColonyHeroLocomotion : MonoBehaviour
    {
        private const float StructureScale = 5f;

        [Header("Küresel Hareket ve Dönüş Hızları")]
        [SerializeField] private float walkSpeed = 11f;
        [SerializeField] private float runSpeed = 24f;
        [SerializeField] private float rotationSharpness = 14f;
        [SerializeField] private float firstPersonTurnSpeed = 112f;
        [SerializeField] private bool followWithCamera = true;

        [Header("Referanslar")]
        [SerializeField] private IsometricCameraRig cameraRig;

        // Kuzey Kutbu Ana Üs İç Mekan Sabit Engelleri (x, z, yarıçap): 4'lü Cam Silolar ve Hologram Konsol
        private static readonly Vector3[] NorthPoleBaseObstacles =
        {
            new Vector3(-0.32f * StructureScale,  2.28f * StructureScale, 1.40f * StructureScale), // İç Mekan Merkez 4'lü Cam Silo Kümesi
            new Vector3( 1.85f * StructureScale,  0.00f * StructureScale, 0.62f * StructureScale), // İç Mekan Kavisli Hologram Konsol Masası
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
        private Buildings.LaunchpadStation sceneLaunchpad;
        private SphericalSurfaceObstacle[] sceneSurfaceObstacles;
        private Vector3 previousTangentForward = Vector3.back;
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
            CacheWorldObstacles();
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
                Vector3 prevPos = transform.position;
                Vector3 heroUp = SphericalPlanetMath.GetSurfaceNormal(prevPos);

                Vector3 camFwd;
                Vector3 camRight;
                if (cameraRig != null)
                {
                    camFwd = Vector3.ProjectOnPlane(cameraRig.IsometricTangentForward, heroUp);
                    camRight = Vector3.ProjectOnPlane(cameraRig.IsometricTangentRight, heroUp);
                    if (camFwd.sqrMagnitude > 1e-5f) camFwd.Normalize();
                    if (camRight.sqrMagnitude > 1e-5f) camRight.Normalize();
                }
                else
                {
                    camFwd = Vector3.ProjectOnPlane(new Vector3(0.7071068f, 0f, 0.7071068f), heroUp).normalized;
                    camRight = Vector3.ProjectOnPlane(new Vector3(0.7071068f, 0f, -0.7071068f), heroUp).normalized;
                }

                Vector3 moveDir = Vector3.ProjectOnPlane(camRight * rawInput.x + camFwd * rawInput.y, heroUp);
                if (moveDir.sqrMagnitude > 1e-5f) moveDir.Normalize();

                bool useRun = sprint || inputMag > 0.68f;
                float moveSpeed = useRun
                    ? Mathf.Lerp(walkSpeed, runSpeed, (inputMag - 0.04f) / 0.96f)
                    : Mathf.Lerp(walkSpeed * 0.55f, walkSpeed, inputMag / 0.68f);

                Vector3 nextPos = ResolveSphericalSurfaceAndObstacles(prevPos + moveDir * (moveSpeed * dt));
                Vector3 newUp = SphericalPlanetMath.GetSurfaceNormal(nextPos);

                CurrentVelocity = (nextPos - prevPos) / Mathf.Max(dt, 0.0001f);
                transform.position = nextPos;

                Vector3 stepTangent = Vector3.ProjectOnPlane(nextPos - prevPos, newUp);
                Vector3 desiredForward = stepTangent.sqrMagnitude > 1e-5f
                    ? stepTangent.normalized
                    : Vector3.ProjectOnPlane(moveDir, newUp).normalized;

                if (desiredForward.sqrMagnitude > 1e-5f)
                {
                    // Karakter mesh'inin ön yüzü -Z olduğu için -desiredForward kullanılır
                    Quaternion targetRot = Quaternion.LookRotation(-desiredForward, newUp);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        1f - Mathf.Exp(-rotationSharpness * dt));
                }

                if (cachedRig != null)
                {
                    Vector3 curFwd = Vector3.ProjectOnPlane(-transform.forward, newUp);
                    float signedTurnDeg = 0f;
                    if (curFwd.sqrMagnitude > 1e-4f)
                    {
                        curFwd.Normalize();
                        Vector3 prevProj = Vector3.ProjectOnPlane(previousTangentForward, newUp);
                        if (prevProj.sqrMagnitude > 1e-4f)
                        {
                            signedTurnDeg = Vector3.SignedAngle(prevProj.normalized, curFwd, newUp);
                        }
                        previousTangentForward = curFwd;
                    }

                    float yawRate = signedTurnDeg / Mathf.Max(dt, 0.001f);
                    float curSpeed = CurrentVelocity.magnitude;
                    float accel = (curSpeed - previousSpeed) / Mathf.Max(dt, 0.001f);
                    previousSpeed = curSpeed;

                    cachedRig.SetMovementInputMagnitude(inputMag, useRun);
                    cachedRig.SetDynamicMotion(
                        Mathf.Clamp(-yawRate / 220f, -1f, 1f),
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
                CurrentVelocity = Vector3.zero;

                Vector3 heroUp = SphericalPlanetMath.GetSurfaceNormal(transform.position);
                Vector3 curFwd = Vector3.ProjectOnPlane(-transform.forward, heroUp);
                if (curFwd.sqrMagnitude > 1e-4f) previousTangentForward = curFwd.normalized;

                if (hasFacingOverride && dt > 0f)
                {
                    Vector3 toTarget = Vector3.ProjectOnPlane(facingOverrideWorldTarget - transform.position, heroUp);
                    if (toTarget.sqrMagnitude > 0.04f)
                    {
                        Quaternion faceRot = Quaternion.LookRotation(-toTarget.normalized, heroUp);
                        transform.rotation = Quaternion.Slerp(
                            transform.rotation,
                            faceRot,
                            1f - Mathf.Exp(-10f * dt));
                    }
                }
                else if (dt > 0f && curFwd.sqrMagnitude > 1e-4f)
                {
                    // Gezegenin herhangi bir noktasında karakterin yerel yerçekimi dikliğini koru
                    Quaternion uprightRot = Quaternion.LookRotation(-curFwd.normalized, heroUp);
                    transform.rotation = Quaternion.Slerp(transform.rotation, uprightRot, 1f - Mathf.Exp(-12f * dt));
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
            if (dt <= 0f || cameraRig == null) return;

            bool hasTurn = Mathf.Abs(rawInput.x) > 0.06f;
            bool hasForward = Mathf.Abs(rawInput.y) > 0.06f;

            if (hasTurn)
            {
                cameraRig.AddFirstPersonYaw(rawInput.x * firstPersonTurnSpeed * dt);
            }

            if (hasForward)
            {
                float absY = Mathf.Clamp01(Mathf.Abs(rawInput.y));
                bool movingForward = rawInput.y > 0f;
                bool useRun = movingForward && (sprint || absY > 0.68f);
                float moveSpeed = movingForward
                    ? (useRun ? Mathf.Lerp(walkSpeed, runSpeed, (absY - 0.06f) / 0.94f) : Mathf.Lerp(walkSpeed * 0.55f, walkSpeed, absY / 0.68f))
                    : (walkSpeed * 0.72f * absY);

                Vector3 prevPos = transform.position;
                Vector3 heroUp = SphericalPlanetMath.GetSurfaceNormal(prevPos);
                Vector3 moveDir = Vector3.ProjectOnPlane(cameraRig.FirstPersonPlanarForward, heroUp).normalized * Mathf.Sign(rawInput.y);
                Vector3 nextPos = ResolveSphericalSurfaceAndObstacles(prevPos + moveDir * (moveSpeed * dt));

                CurrentVelocity = (nextPos - prevPos) / Mathf.Max(dt, 0.0001f);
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

            // FPS çerçevesini karakterin yeni küresel konumuna taşı ve mesh'i (+180° -Z ön yüz) hizala
            cameraRig.SyncFirstPersonFrameToHero();
            transform.rotation = cameraRig.FirstPersonWorldYawRotation * Quaternion.Euler(0f, 180f, 0f);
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

        private void CacheWorldObstacles()
        {
            if (sceneMines == null || sceneMines.Length == 0)
            {
                sceneMines = FindObjectsByType<Buildings.MiningStation>();
            }
            if (sceneLaunchpad == null)
            {
                sceneLaunchpad = FindAnyObjectByType<Buildings.LaunchpadStation>();
            }
            if (sceneSurfaceObstacles == null || sceneSurfaceObstacles.Length == 0)
            {
                sceneSurfaceObstacles = FindObjectsByType<SphericalSurfaceObstacle>();
            }
        }

        private Vector3 ResolveSphericalSurfaceAndObstacles(Vector3 candidate)
        {
            CacheWorldObstacles();

            float northPoleOffset = SampleNorthPoleBaseHeight(candidate);
            candidate = SphericalPlanetMath.ProjectToSurface(candidate, northPoleOffset);

            const float heroRadius = 0.38f * 2.0f;

            // 1. Kuzey Kutbu 5x Ana Koloni Üssü Duvarları ve İç Mekan Engelleri (Yalnızca Kuzey Kutbu üs bölgesindeyken aktif!)
            if (candidate.y > -12f && (candidate.x * candidate.x + candidate.z * candidate.z) < 55f * 55f)
            {
                Vector2 xz = new Vector2(candidate.x, candidate.z);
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

                for (int i = 0; i < NorthPoleBaseObstacles.Length; i++)
                {
                    Vector3 obs = NorthPoleBaseObstacles[i];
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

                candidate.x = xz.x;
                candidate.z = xz.y;
            }

            // 2. Kargo Roketi Rampası (3D küresel teğet itme)
            if (sceneLaunchpad != null)
            {
                candidate = PushOutSphericalObstacle(candidate, sceneLaunchpad.transform.position, 1.95f * StructureScale + heroRadius);
            }

            // 3. Küre üzerindeki tüm maden istasyonları
            if (sceneMines != null)
            {
                float minMineDist = 1.65f * StructureScale + heroRadius;
                for (int i = 0; i < sceneMines.Length; i++)
                {
                    if (sceneMines[i] == null) continue;
                    candidate = PushOutSphericalObstacle(candidate, sceneMines[i].transform.position, minMineDist);
                }
            }

            // 4. Küre üzerindeki tüm kademeli kanyon kayaları ve sivri dağlar
            if (sceneSurfaceObstacles != null)
            {
                for (int i = 0; i < sceneSurfaceObstacles.Length; i++)
                {
                    SphericalSurfaceObstacle obs = sceneSurfaceObstacles[i];
                    if (obs == null || obs.Radius <= 0.05f) continue;
                    candidate = PushOutSphericalObstacle(candidate, obs.transform.position, obs.Radius + heroRadius);
                }
            }

            northPoleOffset = SampleNorthPoleBaseHeight(candidate);
            return SphericalPlanetMath.ProjectToSurface(candidate, northPoleOffset);
        }

        private static Vector3 PushOutSphericalObstacle(Vector3 candidate, Vector3 obstacleWorldPos, float minDist)
        {
            Vector3 diff = candidate - obstacleWorldPos;
            if (diff.sqrMagnitude >= minDist * minDist)
            {
                return candidate;
            }

            Vector3 obsUp = SphericalPlanetMath.GetSurfaceNormal(obstacleWorldPos);
            Vector3 tangentDiff = Vector3.ProjectOnPlane(diff, obsUp);
            Vector3 pushDir = tangentDiff.sqrMagnitude > 1e-4f
                ? tangentDiff.normalized
                : (SphericalPlanetMath.CreateSurfaceRotation(obsUp, 0f) * Vector3.back);

            return obstacleWorldPos + pushDir * minDist;
        }

        private static float SampleNorthPoleBaseHeight(Vector3 worldPos)
        {
            if (worldPos.y < -10f)
            {
                return 0.02f;
            }

            float x = worldPos.x;
            float z = worldPos.z;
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
            transform.position = ResolveSphericalSurfaceAndObstacles(transform.position);
            Vector3 up = SphericalPlanetMath.GetSurfaceNormal(transform.position);
            Vector3 fwd = Vector3.ProjectOnPlane(-transform.forward, up);
            if (fwd.sqrMagnitude > 1e-4f)
            {
                transform.rotation = Quaternion.LookRotation(-fwd.normalized, up);
            }
        }
    }
}

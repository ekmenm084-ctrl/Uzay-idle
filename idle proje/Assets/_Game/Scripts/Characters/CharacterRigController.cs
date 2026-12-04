using UnityEngine;

namespace AstroCore.Characters
{
    public enum CharacterAnimMode
    {
        Idle = 0,
        Walk = 1,
        Run = 2
    }

    public enum CharacterActionMode
    {
        None = 0,
        Mining = 1,
        Depositing = 2,
        ConsoleOperate = 3
    }

    /// <summary>
    /// 16 eklemli tam insan iskeleti (Humanoid Rig) prosedürel biyomekanik animasyon kontrolcüsü:
    /// Hips -> Spine -> Chest -> Head
    /// Chest -> RightUpperArm -> RightForearm -> RightHand
    /// Chest -> LeftUpperArm  -> LeftForearm  -> LeftHand
    /// Hips  -> RightThigh    -> RightShin    -> RightFoot
    /// Hips  -> LeftThigh     -> LeftShin     -> LeftFoot
    /// </summary>
    public sealed class CharacterRigController : MonoBehaviour
    {
        [Header("Omurga ve Baş Eklemleri")]
        [SerializeField] private Transform hipsPivot;
        [SerializeField] private Transform spinePivot;
        [SerializeField] private Transform torsoPivot; // Chest
        [SerializeField] private Transform headPivot;

        [Header("Sağ Kol Eklemleri (Omuz -> Dirsek -> El)")]
        [SerializeField] private Transform rightUpperArmPivot;
        [SerializeField] private Transform rightForearmPivot;
        [SerializeField] private Transform rightHandPivot;

        [Header("Sol Kol Eklemleri (Omuz -> Dirsek -> El)")]
        [SerializeField] private Transform leftUpperArmPivot;
        [SerializeField] private Transform leftForearmPivot;
        [SerializeField] private Transform leftHandPivot;

        [Header("Sağ Bacak Eklemleri (Kalça -> Diz -> Ayak Bileği)")]
        [SerializeField] private Transform rightThighPivot;
        [SerializeField] private Transform rightShinPivot;
        [SerializeField] private Transform rightFootPivot;

        [Header("Sol Bacak Eklemleri (Kalça -> Diz -> Ayak Bileği)")]
        [SerializeField] private Transform leftThighPivot;
        [SerializeField] private Transform leftShinPivot;
        [SerializeField] private Transform leftFootPivot;

        [Header("Karakter Ekipman ve Animasyon Ayarları")]
        [SerializeField] private bool twoHandedHeavyCarry;
        [SerializeField] private bool hasHeldLeftProp;
        [SerializeField] private bool hasHeldRightProp;
        [SerializeField] private CharacterAnimMode currentMode = CharacterAnimMode.Idle;

        private Vector3 baseHipsLocalPos;
        private float idleTimer;
        private float gaitPhase;
        private float targetSpeed01; // 0 = Idle, 0.5 = Walk, 1.0 = Run
        private float currentSpeed01;

        private CharacterActionMode targetActionMode = CharacterActionMode.None;
        private float actionBlendWeight;
        private float actionTimer;
        private float actionRecoilTimer;

        private float targetTurnBank;
        private float smoothedTurnBank;
        private float targetAccelPitch;
        private float smoothedAccelPitch;

        private bool hasLookTarget;
        private Vector3 lookTargetWorld;
        private Vector2 smoothedHeadLookAngles; // x = pitch, y = yaw
        private int lastHalfStepIndex = -1;

        public CharacterAnimMode CurrentMode => currentMode;
        public CharacterActionMode ActiveActionMode => targetActionMode;
        public float CurrentSpeed01 => currentSpeed01;
        public Transform TorsoPivot => torsoPivot;
        public Transform RightHandPivot => rightHandPivot;
        public Transform LeftHandPivot => leftHandPivot;
        public Transform RightFootPivot => rightFootPivot;
        public Transform LeftFootPivot => leftFootPivot;

        public event System.Action<bool, Vector3> OnFootstepGrounded;

        private void Awake()
        {
            if (hipsPivot != null)
            {
                baseHipsLocalPos = hipsPivot.localPosition;
            }
        }

        public void BindHumanoidJoints(
            Transform hips,
            Transform spine,
            Transform chest,
            Transform head,
            Transform rUpperArm,
            Transform rForearm,
            Transform rHand,
            Transform lUpperArm,
            Transform lForearm,
            Transform lHand,
            Transform rThigh,
            Transform rShin,
            Transform rFoot,
            Transform lThigh,
            Transform lShin,
            Transform lFoot,
            bool twoHandedCarry = false,
            bool heldLeft = false,
            bool heldRight = false)
        {
            hipsPivot = hips;
            spinePivot = spine;
            torsoPivot = chest;
            headPivot = head;
            rightUpperArmPivot = rUpperArm;
            rightForearmPivot = rForearm;
            rightHandPivot = rHand;
            leftUpperArmPivot = lUpperArm;
            leftForearmPivot = lForearm;
            leftHandPivot = lHand;
            rightThighPivot = rThigh;
            rightShinPivot = rShin;
            rightFootPivot = rFoot;
            leftThighPivot = lThigh;
            leftShinPivot = lShin;
            leftFootPivot = lFoot;
            twoHandedHeavyCarry = twoHandedCarry;
            hasHeldLeftProp = heldLeft;
            hasHeldRightProp = heldRight;

            if (hipsPivot != null)
            {
                baseHipsLocalPos = hipsPivot.localPosition;
            }
        }

        // Geriye dönük uyumluluk
        public void BindJoints(
            Transform hips,
            Transform torso,
            Transform head,
            Transform leftArm,
            Transform rightArm,
            Transform leftLeg,
            Transform rightLeg)
        {
            hipsPivot = hips;
            torsoPivot = torso;
            headPivot = head;
            rightUpperArmPivot = leftArm;
            leftUpperArmPivot = rightArm;
            rightThighPivot = leftLeg;
            leftThighPivot = rightLeg;
            if (hipsPivot != null)
            {
                baseHipsLocalPos = hipsPivot.localPosition;
            }
        }

        public void SetAnimMode(CharacterAnimMode mode)
        {
            currentMode = mode;
            switch (mode)
            {
                case CharacterAnimMode.Walk:
                    targetSpeed01 = 0.52f;
                    break;
                case CharacterAnimMode.Run:
                    targetSpeed01 = 1.0f;
                    break;
                default:
                    targetSpeed01 = 0f;
                    break;
            }
        }

        /// <summary>
        /// Analog joystick / kontrolcü büyüklüğüne göre (0..1) kesintisiz Idle -> Yürüme -> Koşma geçişi sağlar.
        /// </summary>
        public void SetMovementInputMagnitude(float magnitude01, bool sprinting)
        {
            float clamped = Mathf.Clamp01(magnitude01);
            if (clamped < 0.04f)
            {
                currentMode = CharacterAnimMode.Idle;
                targetSpeed01 = 0f;
            }
            else if (sprinting || clamped > 0.68f)
            {
                currentMode = CharacterAnimMode.Run;
                targetSpeed01 = Mathf.Lerp(0.68f, 1.0f, (clamped - 0.04f) / 0.96f);
            }
            else
            {
                currentMode = CharacterAnimMode.Walk;
                targetSpeed01 = Mathf.Lerp(0.32f, 0.62f, clamped / 0.68f);
            }
        }

        public void SetDynamicMotion(float turnBankNormalized, float accelPitchNormalized)
        {
            targetTurnBank = Mathf.Clamp(turnBankNormalized, -1f, 1f);
            targetAccelPitch = Mathf.Clamp(accelPitchNormalized, -1f, 1f);
        }

        public void SetLookAtTarget(bool active, Vector3 worldPoint)
        {
            hasLookTarget = active;
            if (active)
            {
                lookTargetWorld = worldPoint;
            }
        }

        public void SetActionMode(CharacterActionMode mode)
        {
            targetActionMode = mode;
        }

        public void TriggerActionPulse()
        {
            actionRecoilTimer = 1f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            idleTimer += dt;
            actionTimer += dt;
            currentSpeed01 = Mathf.MoveTowards(currentSpeed01, targetSpeed01, dt * 5.2f);

            float dampRate = 1f - Mathf.Exp(-10f * Mathf.Max(dt, 0.001f));
            smoothedTurnBank = Mathf.Lerp(smoothedTurnBank, targetTurnBank, dampRate);
            smoothedAccelPitch = Mathf.Lerp(smoothedAccelPitch, targetAccelPitch, dampRate);

            bool wantAction = targetActionMode != CharacterActionMode.None && currentSpeed01 < 0.18f;
            actionBlendWeight = Mathf.MoveTowards(actionBlendWeight, wantAction ? 1f : 0f, dt * 6.5f);
            if (actionRecoilTimer > 0f)
            {
                actionRecoilTimer = Mathf.Max(0f, actionRecoilTimer - dt * 4.5f);
            }

            // Adım frekansı: Yürümede ~5.8 rad/s, Koşmada ~10.6 rad/s
            float cadence = Mathf.Lerp(5.6f, 10.6f, Mathf.InverseLerp(0.35f, 1.0f, currentSpeed01));
            if (currentSpeed01 > 0.01f)
            {
                gaitPhase += dt * cadence;

                if (currentSpeed01 > 0.22f)
                {
                    int halfIdx = Mathf.FloorToInt(gaitPhase / Mathf.PI);
                    if (halfIdx != lastHalfStepIndex)
                    {
                        lastHalfStepIndex = halfIdx;
                        bool rightStrike = (halfIdx % 2) == 0;
                        Transform footTf = rightStrike ? rightFootPivot : leftFootPivot;
                        Vector3 strikePos = footTf != null ? footTf.position : transform.position;
                        OnFootstepGrounded?.Invoke(rightStrike, strikePos);
                    }
                }

                if (gaitPhase > Mathf.PI * 200f)
                {
                    gaitPhase -= Mathf.PI * 200f;
                    lastHalfStepIndex = Mathf.FloorToInt(gaitPhase / Mathf.PI);
                }
            }
            else
            {
                lastHalfStepIndex = -1;
            }

            EvaluateHumanoidPose(currentSpeed01, dt);
        }

        private void EvaluateHumanoidPose(float move01, float dt)
        {
            // --- 1. DOĞAL NEFES ALMA VE CANLI DURUŞ (IDLE) ---
            float breathe = Mathf.Sin(idleTimer * 2.15f);
            float slowLook = Mathf.Sin(idleTimer * 0.95f);
            float weightShift = Mathf.Sin(idleTimer * 0.65f);

            Vector3 idleHipsOffset = new Vector3(weightShift * 0.008f, breathe * 0.010f, 0f);
            Quaternion idleHipsRot = Quaternion.Euler(0f, weightShift * 1.5f, -weightShift * 1.2f);
            Quaternion idleSpineRot = Quaternion.Euler(-breathe * 1.1f, slowLook * 1.4f, weightShift * 0.8f);
            Quaternion idleChestRot = Quaternion.Euler(-breathe * 1.4f, slowLook * 1.8f, 0f);
            Quaternion idleHeadRot = Quaternion.Euler(breathe * 1.2f, -slowLook * 3.8f, 0f);

            Quaternion idleRUpArm = Quaternion.Euler(breathe * 1.8f, 0f, 2.5f + Mathf.Abs(breathe) * 1.2f);
            Quaternion idleRForearm = Quaternion.Euler(Mathf.Max(0f, breathe) * 3.0f + 4.0f, 0f, 0f);
            Quaternion idleRHand = Quaternion.Euler(Mathf.Sin(idleTimer * 2.15f - 0.6f) * 3.5f, 0f, 0f);

            Quaternion idleLUpArm = Quaternion.Euler(-breathe * 1.8f, 0f, -2.5f - Mathf.Abs(breathe) * 1.2f);
            Quaternion idleLForearm = Quaternion.Euler(Mathf.Max(0f, -breathe) * 3.0f + 4.0f, 0f, 0f);
            Quaternion idleLHand = Quaternion.Euler(Mathf.Sin(idleTimer * 2.15f + 0.6f) * 3.5f, 0f, 0f);

            // --- 2. GERÇEK İNSAN BİYOMEKANİK YÜRÜME / KOŞMA DÖNGÜSÜ ---
            // Not: Karakter yüzü -Z yönüne baktığı için:
            //   +EulerX -> bacağı/kolu İLERİ (-Z) savurur
            //   -EulerX -> bacağı/kolu GERİ (+Z) savurur; DİZ bükülmesi her zaman -EulerX'tir!
            //   Dirsek bükülmesi her zaman +EulerX'tir!
            //   Gövde öne eğilmesi (-Z yönüne) -EulerX'tir!
            float runFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.0f, move01));
            float pR = gaitPhase;                 // Sağ bacak fazı
            float pL = gaitPhase + Mathf.PI;      // Sol bacak ters fazı (180 derece)

            EvaluateHumanLeg(pR, runFactor, out float rHipX, out float rKneeX, out float rFootX);
            EvaluateHumanLeg(pL, runFactor, out float lHipX, out float lKneeX, out float lFootX);

            // Çift frekanslı kalça yaylanması ve ağırlık aktarımı
            float vertBounce = -Mathf.Cos(pR * 2f); // Adım ortasında yukarı, çift basışta aşağı
            float bobAmp = Mathf.Lerp(0.024f, 0.058f, runFactor);
            float latSway = Mathf.Sin(pR) * Mathf.Lerp(0.018f, 0.012f, runFactor);
            Vector3 locoHipsOffset = new Vector3(latSway, vertBounce * bobAmp + runFactor * 0.015f, 0f);

            float pelvicYaw = Mathf.Sin(pR) * Mathf.Lerp(5.5f, 8.5f, runFactor);
            float pelvicRoll = -Mathf.Sin(pR) * Mathf.Lerp(3.2f, 4.8f, runFactor);
            Quaternion locoHipsRot = Quaternion.Euler(0f, pelvicYaw, pelvicRoll);

            // Omurga & Göğüs ters rotasyonu + hızlanma öne eğilimi + dönüş yönüne fiziksel yatış (banking)
            float forwardLean = -Mathf.Lerp(4.5f, 13.5f, runFactor) - (smoothedAccelPitch * 7.5f);
            float bankRoll = smoothedTurnBank * 10.5f;
            float chestCounterYaw = -Mathf.Sin(pR) * Mathf.Lerp(6.5f, 11.0f, runFactor);
            float chestRoll = Mathf.Sin(pR) * Mathf.Lerp(2.2f, 4.0f, runFactor) + bankRoll;
            locoHipsRot = locoHipsRot * Quaternion.Euler(0f, 0f, bankRoll * 0.45f);
            Quaternion locoSpineRot = Quaternion.Euler(forwardLean * 0.45f, chestCounterYaw * 0.45f, chestRoll * 0.45f);
            Quaternion locoChestRot = Quaternion.Euler(forwardLean * 0.55f, chestCounterYaw * 0.65f, chestRoll * 0.65f);

            // Baş ufuk sabitlemesi (gövde dönerken baş ileriye odaklanır)
            Quaternion locoHeadRot = Quaternion.Euler(-forwardLean * 0.65f + vertBounce * 1.8f, -chestCounterYaw * 0.72f, -chestRoll * 0.5f);

            // Kollar, Dirsekler ve Eller (Bacaklarla çapraz fazda: Sol bacak ilerideyken Sağ kol ileri!)
            Quaternion locoRUpArm, locoRForearm, locoRHand;
            Quaternion locoLUpArm, locoLForearm, locoLHand;

            if (twoHandedHeavyCarry)
            {
                // Miner gibi iki elle ağır matkap taşıyan karakterlerde her iki omuz, dirsek ve bilek uyumlu ağır adım ritmiyle yaylanır
                float pump = Mathf.Sin(pR * 2f);
                float sway = Mathf.Sin(pR);
                float shPitch = pump * Mathf.Lerp(4.5f, 9.0f, runFactor);
                float elFlex = Mathf.Max(0f, -pump) * Mathf.Lerp(6.0f, 12.0f, runFactor) + 3.0f;
                float wrTilt = Mathf.Sin(pR * 2f - 0.5f) * Mathf.Lerp(4.0f, 7.5f, runFactor);

                locoRUpArm = Quaternion.Euler(shPitch + sway * 3.5f, sway * 4.0f, 2.0f);
                locoRForearm = Quaternion.Euler(elFlex, 0f, 0f);
                locoRHand = Quaternion.Euler(wrTilt, 0f, 0f);

                locoLUpArm = Quaternion.Euler(shPitch - sway * 3.5f, sway * 4.0f, -2.0f);
                locoLForearm = Quaternion.Euler(elFlex, 0f, 0f);
                locoLHand = Quaternion.Euler(wrTilt, 0f, 0f);
            }
            else
            {
                // Sağ kol fazı = Sol bacak fazı (pL); Sol kol fazı = Sağ bacak fazı (pR)
                EvaluateHumanArm(pL, runFactor, isRightSide: true, holdsProp: hasHeldRightProp,
                    out locoRUpArm, out locoRForearm, out locoRHand);
                EvaluateHumanArm(pR, runFactor, isRightSide: false, holdsProp: hasHeldLeftProp,
                    out locoLUpArm, out locoLForearm, out locoLHand);
            }

            // --- 3. IDLE <-> LOCOMOTION <-> EYLEM (KAZI / DEPO / KONSOL) KARIŞTIRMA ---
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(move01 / 0.35f));
            float slerpRate = 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.001f));

            Vector3 finalHipsOffset = Vector3.Lerp(idleHipsOffset, locoHipsOffset, w);
            Quaternion finalHipsRot = Quaternion.Slerp(idleHipsRot, locoHipsRot, w);
            Quaternion finalSpineRot = Quaternion.Slerp(idleSpineRot, locoSpineRot, w);
            Quaternion finalChestRot = Quaternion.Slerp(idleChestRot, locoChestRot, w);
            Quaternion finalHeadRot = Quaternion.Slerp(idleHeadRot, locoHeadRot, w);

            Quaternion finalRUpArm = Quaternion.Slerp(idleRUpArm, locoRUpArm, w);
            Quaternion finalRForearm = Quaternion.Slerp(idleRForearm, locoRForearm, w);
            Quaternion finalRHand = Quaternion.Slerp(idleRHand, locoRHand, w);

            Quaternion finalLUpArm = Quaternion.Slerp(idleLUpArm, locoLUpArm, w);
            Quaternion finalLForearm = Quaternion.Slerp(idleLForearm, locoLForearm, w);
            Quaternion finalLHand = Quaternion.Slerp(idleLHand, locoLHand, w);

            Quaternion finalRThigh = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rHipX, 0f, -1.2f), w);
            Quaternion finalRShin = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rKneeX, 0f, 0f), w);
            Quaternion finalRFoot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rFootX, 0f, 0f), w);

            Quaternion finalLThigh = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lHipX, 0f, 1.2f), w);
            Quaternion finalLShin = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lKneeX, 0f, 0f), w);
            Quaternion finalLFoot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lFootX, 0f, 0f), w);

            if (actionBlendWeight > 0.001f)
            {
                EvaluateActionOverlay(
                    actionBlendWeight,
                    ref finalHipsOffset, ref finalHipsRot, ref finalSpineRot, ref finalChestRot, ref finalHeadRot,
                    ref finalRUpArm, ref finalRForearm, ref finalRHand,
                    ref finalLUpArm, ref finalLForearm, ref finalLHand,
                    ref finalRThigh, ref finalRShin, ref finalLThigh, ref finalLShin);
            }

            // Kafa hedef takibi (yakındaki maden damarı, üs kapısı veya hologram konsola doğal bakış)
            Vector2 desiredHeadAngles = Vector2.zero;
            if (hasLookTarget && torsoPivot != null)
            {
                Vector3 localTarget = transform.InverseTransformPoint(lookTargetWorld) - new Vector3(0f, 1.35f, 0f);
                // Karakterin ön yüzü -Z olduğu için ileri bileşen -localTarget.z'dir
                float fwdZ = -localTarget.z;
                if (fwdZ > 0.15f)
                {
                    float yaw = Mathf.Atan2(-localTarget.x, fwdZ) * Mathf.Rad2Deg;
                    float horizDist = Mathf.Sqrt(localTarget.x * localTarget.x + fwdZ * fwdZ);
                    float pitch = -Mathf.Atan2(localTarget.y, Mathf.Max(0.2f, horizDist)) * Mathf.Rad2Deg;
                    desiredHeadAngles = new Vector2(
                        Mathf.Clamp(pitch, -22f, 24f),
                        Mathf.Clamp(yaw, -48f, 48f));
                }
            }
            smoothedHeadLookAngles = Vector2.Lerp(smoothedHeadLookAngles, desiredHeadAngles, 1f - Mathf.Exp(-8f * Mathf.Max(dt, 0.001f)));
            finalHeadRot = finalHeadRot * Quaternion.Euler(smoothedHeadLookAngles.x, smoothedHeadLookAngles.y, 0f);

            if (hipsPivot != null)
            {
                Vector3 targetPos = baseHipsLocalPos + finalHipsOffset;
                hipsPivot.localPosition = Vector3.Lerp(hipsPivot.localPosition, targetPos, slerpRate);
                hipsPivot.localRotation = Quaternion.Slerp(hipsPivot.localRotation, finalHipsRot, slerpRate);
            }

            ApplyJoint(spinePivot, finalSpineRot, slerpRate);
            ApplyJoint(torsoPivot, finalChestRot, slerpRate);
            ApplyJoint(headPivot, finalHeadRot, slerpRate);

            ApplyJoint(rightUpperArmPivot, finalRUpArm, slerpRate);
            ApplyJoint(rightForearmPivot, finalRForearm, slerpRate);
            ApplyJoint(rightHandPivot, finalRHand, slerpRate);

            ApplyJoint(leftUpperArmPivot, finalLUpArm, slerpRate);
            ApplyJoint(leftForearmPivot, finalLForearm, slerpRate);
            ApplyJoint(leftHandPivot, finalLHand, slerpRate);

            ApplyJoint(rightThighPivot, finalRThigh, slerpRate);
            ApplyJoint(rightShinPivot, finalRShin, slerpRate);
            ApplyJoint(rightFootPivot, finalRFoot, slerpRate);

            ApplyJoint(leftThighPivot, finalLThigh, slerpRate);
            ApplyJoint(leftShinPivot, finalLShin, slerpRate);
            ApplyJoint(leftFootPivot, finalLFoot, slerpRate);
        }

        private void EvaluateActionOverlay(
            float weight,
            ref Vector3 hipsOff, ref Quaternion hipsRot, ref Quaternion spineRot, ref Quaternion chestRot, ref Quaternion headRot,
            ref Quaternion rUp, ref Quaternion rFore, ref Quaternion rHand,
            ref Quaternion lUp, ref Quaternion lFore, ref Quaternion lHand,
            ref Quaternion rThigh, ref Quaternion rShin, ref Quaternion lThigh, ref Quaternion lShin)
        {
            float recoilKick = Mathf.Sin(actionRecoilTimer * Mathf.PI);

            if (targetActionMode == CharacterActionMode.Mining)
            {
                // Aktif 3D Kazma Sallama Duruşu: Sağlam çömelme + sağ kolla güçlü yukarı-aşağı kazma darbesi
                float swingCycle = actionTimer * 6.2f;
                float swing = Mathf.Sin(swingCycle); // +1: kazmayı yukarı kaldır, -1: maden damarına indir
                float lift = Mathf.Max(0f, swing);
                float strike = Mathf.Max(0f, -swing);
                float bodyLean = -12f - strike * 11f + lift * 4f;

                Vector3 mineHipsOff = new Vector3(0f, -0.052f - strike * 0.022f, recoilKick * 0.018f);
                Quaternion mineHipsRot = Quaternion.Euler(0f, -14f + swing * 6f, 0f);
                Quaternion mineSpineRot = Quaternion.Euler(bodyLean * 0.45f, 8f - swing * 6f, 0f);
                Quaternion mineChestRot = Quaternion.Euler(bodyLean * 0.65f, 12f - swing * 10f, swing * 3.5f);
                Quaternion mineHeadRot = Quaternion.Euler(12f + strike * 5f, -6f, 0f);

                // Sağ kol kazmayı yukarı kaldırıp (-Z önüne) aşağı indirir
                Quaternion mineRUp = Quaternion.Euler(58f + lift * 52f - strike * 34f, -12f + swing * 6f, 10f);
                Quaternion mineRFore = Quaternion.Euler(34f + lift * 22f - strike * 16f, 0f, 0f);
                Quaternion mineRHand = Quaternion.Euler(-12f - strike * 18f + lift * 10f, 0f, 0f);

                // Sol kol denge sağlar
                Quaternion mineLUp = Quaternion.Euler(26f - swing * 8f, 14f, -12f);
                Quaternion mineLFore = Quaternion.Euler(48f, 0f, 0f);
                Quaternion mineLHand = Quaternion.Euler(-6f, 0f, 0f);

                Quaternion mineRThigh = Quaternion.Euler(14f, 0f, -4f);
                Quaternion mineRShin = Quaternion.Euler(-22f, 0f, 0f);
                Quaternion mineLThigh = Quaternion.Euler(10f, 0f, 4f);
                Quaternion mineLShin = Quaternion.Euler(-18f, 0f, 0f);

                hipsOff = Vector3.Lerp(hipsOff, mineHipsOff, weight);
                hipsRot = Quaternion.Slerp(hipsRot, mineHipsRot, weight);
                spineRot = Quaternion.Slerp(spineRot, mineSpineRot, weight);
                chestRot = Quaternion.Slerp(chestRot, mineChestRot, weight);
                headRot = Quaternion.Slerp(headRot, mineHeadRot, weight);
                rUp = Quaternion.Slerp(rUp, mineRUp, weight);
                rFore = Quaternion.Slerp(rFore, mineRFore, weight);
                rHand = Quaternion.Slerp(rHand, mineRHand, weight);
                lUp = Quaternion.Slerp(lUp, mineLUp, weight);
                lFore = Quaternion.Slerp(lFore, mineLFore, weight);
                lHand = Quaternion.Slerp(lHand, mineLHand, weight);
                rThigh = Quaternion.Slerp(rThigh, mineRThigh, weight);
                rShin = Quaternion.Slerp(rShin, mineRShin, weight);
                lThigh = Quaternion.Slerp(lThigh, mineLThigh, weight);
                lShin = Quaternion.Slerp(lShin, mineLShin, weight);
            }
            else if (targetActionMode == CharacterActionMode.Depositing)
            {
                // Sırt çantasından cam silolara kristal fırlatılırken canlı omuz/gövde aktarımı
                float heave = Mathf.Sin(actionTimer * 8.5f);
                Vector3 depHipsOff = new Vector3(0f, heave * 0.022f + recoilKick * 0.025f, 0f);
                Quaternion depChestRot = Quaternion.Euler(-8f - recoilKick * 6f, heave * 6f, 0f);
                Quaternion depRUp = Quaternion.Euler(34f + recoilKick * 18f, -10f, 12f);
                Quaternion depRFore = Quaternion.Euler(42f, 0f, 0f);
                Quaternion depLUp = Quaternion.Euler(34f + recoilKick * 18f, 10f, -12f);
                Quaternion depLFore = Quaternion.Euler(42f, 0f, 0f);

                hipsOff = Vector3.Lerp(hipsOff, depHipsOff, weight);
                chestRot = Quaternion.Slerp(chestRot, depChestRot, weight);
                rUp = Quaternion.Slerp(rUp, depRUp, weight);
                rFore = Quaternion.Slerp(rFore, depRFore, weight);
                lUp = Quaternion.Slerp(lUp, depLUp, weight);
                lFore = Quaternion.Slerp(lFore, depLFore, weight);
            }
            else if (targetActionMode == CharacterActionMode.ConsoleOperate)
            {
                // Kavisli Hologram Konsol başında veri inceleme & dokunmatik komut hareketi
                float scan = Mathf.Sin(actionTimer * 3.2f);
                float tap = Mathf.Abs(Mathf.Sin(actionTimer * 7.4f));
                Quaternion conSpine = Quaternion.Euler(-5f, scan * 4f, 0f);
                Quaternion conChest = Quaternion.Euler(-7f, scan * 7f, 0f);
                Quaternion conRUp = Quaternion.Euler(46f + tap * 6f, scan * 16f - 6f, 6f);
                Quaternion conRFore = Quaternion.Euler(48f - tap * 8f, 0f, 0f);
                Quaternion conRHand = Quaternion.Euler(-12f + tap * 14f, 0f, 0f);
                Quaternion conLUp = Quaternion.Euler(28f, 12f, -6f);
                Quaternion conLFore = Quaternion.Euler(52f, 0f, 0f);

                spineRot = Quaternion.Slerp(spineRot, conSpine, weight);
                chestRot = Quaternion.Slerp(chestRot, conChest, weight);
                rUp = Quaternion.Slerp(rUp, conRUp, weight);
                rFore = Quaternion.Slerp(rFore, conRFore, weight);
                rHand = Quaternion.Slerp(rHand, conRHand, weight);
                lUp = Quaternion.Slerp(lUp, conLUp, weight);
                lFore = Quaternion.Slerp(lFore, conLFore, weight);
            }
        }

        private static void EvaluateHumanLeg(float phase, float runFactor, out float hipX, out float kneeX, out float footX)
        {
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);

            // Kalça salınımı: İleri (+X) açı, geri (-X) açıdan biraz daha geniştir
            float fwdAmp = Mathf.Lerp(27f, 46f, runFactor);
            float backAmp = Mathf.Lerp(21f, 36f, runFactor);
            hipX = s >= 0f ? s * fwdAmp : s * backAmp;

            // Diz bükülmesi (her zaman negatif -EulerX -> geriye +Z bükülür!):
            // 1) Bacak arkadan öne savrulurken (c > 0) ayağı yerden kesmek için belirgin diz kırılması
            float swingLift = Mathf.Pow(Mathf.Max(0f, c), 1.35f) * Mathf.Lerp(40f, 74f, runFactor);
            // 2) Topuk yere değdiği anda (s > 0 ve c < 0) hafif darbe emici diz esnemesi
            float stanceCushion = Mathf.Max(0f, s) * Mathf.Max(0f, -c) * Mathf.Lerp(10f, 18f, runFactor);
            kneeX = -(swingLift + stanceCushion + 2.5f);

            // Ayak bileği (Foot): Topuk vuruşunda burun yukarı (+X), parmak itişinde aşağı (-X)
            float heelStrikeUp = Mathf.Max(0f, s) * Mathf.Lerp(12f, 16f, runFactor);
            float toePushOff = Mathf.Max(0f, -s) * Mathf.Lerp(18f, 28f, runFactor);
            footX = heelStrikeUp - toePushOff + swingLift * 0.22f;
        }

        private static void EvaluateHumanArm(
            float phase,
            float runFactor,
            bool isRightSide,
            bool holdsProp,
            out Quaternion upperArmRot,
            out Quaternion forearmRot,
            out Quaternion handRot)
        {
            float s = Mathf.Sin(phase);
            float lagS = Mathf.Sin(phase - 0.42f); // Önkol & bilek doğal gecikmeli (follow-through) salınır!
            float sideSign = isRightSide ? 1f : -1f;

            // Elde tablet/fener/tarayıcı varsa salınım biraz daha kontrollüdür, boş el tam salınır
            float propDamp = holdsProp ? 0.58f : 1.0f;

            float fwdSwing = Mathf.Lerp(22f, 40f, runFactor) * propDamp;
            float backSwing = Mathf.Lerp(18f, 30f, runFactor) * propDamp;
            float shoulderX = (s >= 0f ? s * fwdSwing : s * backSwing) + runFactor * 5f * propDamp;
            float shoulderZ = sideSign * Mathf.Lerp(3.0f, 6.5f, runFactor);
            float shoulderY = -sideSign * s * Mathf.Lerp(3.5f, 7.0f, runFactor) * propDamp;
            upperArmRot = Quaternion.Euler(shoulderX, shoulderY, shoulderZ);

            // Dirsek her zaman ileri (+EulerX) kırılır; kol öne gelirken ve koşarken dirsek açısı kapanır
            float baseElbow = holdsProp ? Mathf.Lerp(8f, 18f, runFactor) : Mathf.Lerp(10f, 34f, runFactor);
            float dynamicElbow = Mathf.Max(0f, lagS) * Mathf.Lerp(18f, 32f, runFactor) * propDamp;
            forearmRot = Quaternion.Euler(baseElbow + dynamicElbow, 0f, 0f);

            // El & Bilek ikincil esneme hareketi
            float wristFlex = Mathf.Sin(phase - 0.75f) * Mathf.Lerp(10f, 18f, runFactor) * propDamp;
            float wristTwist = sideSign * lagS * 6.0f * propDamp;
            handRot = Quaternion.Euler(wristFlex, wristTwist, 0f);
        }

        private static void ApplyJoint(Transform joint, Quaternion targetLocalRot, float t)
        {
            if (joint != null)
            {
                joint.localRotation = Quaternion.Slerp(joint.localRotation, targetLocalRot, t);
            }
        }
    }
}

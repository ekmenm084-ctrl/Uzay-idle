using UnityEngine;

namespace AstroCore.Characters
{
    public enum CharacterAnimMode
    {
        Idle = 0,
        Walk = 1,
        Run = 2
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

        public CharacterAnimMode CurrentMode => currentMode;
        public float CurrentSpeed01 => currentSpeed01;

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

        private void Update()
        {
            float dt = Time.deltaTime;
            idleTimer += dt;
            currentSpeed01 = Mathf.MoveTowards(currentSpeed01, targetSpeed01, dt * 5.2f);

            // Adım frekansı: Yürümede ~5.8 rad/s, Koşmada ~10.4 rad/s
            float cadence = Mathf.Lerp(5.6f, 10.6f, Mathf.InverseLerp(0.35f, 1.0f, currentSpeed01));
            if (currentSpeed01 > 0.01f)
            {
                gaitPhase += dt * cadence;
                if (gaitPhase > Mathf.PI * 200f) gaitPhase -= Mathf.PI * 200f;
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

            // Omurga & Göğüs ters rotasyonu (insan yürüyüşünde omuzlar kalçanın tersine döner!) ve öne eğilim
            float forwardLean = -Mathf.Lerp(4.5f, 12.5f, runFactor);
            float chestCounterYaw = -Mathf.Sin(pR) * Mathf.Lerp(6.5f, 11.0f, runFactor);
            float chestRoll = Mathf.Sin(pR) * Mathf.Lerp(2.2f, 4.0f, runFactor);
            Quaternion locoSpineRot = Quaternion.Euler(forwardLean * 0.45f, chestCounterYaw * 0.45f, chestRoll * 0.4f);
            Quaternion locoChestRot = Quaternion.Euler(forwardLean * 0.55f, chestCounterYaw * 0.65f, chestRoll * 0.6f);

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

            // --- 3. IDLE <-> LOCOMOTION KESİNTİSİZ KARIŞTIRMA (BLEND) ---
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(move01 / 0.35f));
            float slerpRate = 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.001f));

            if (hipsPivot != null)
            {
                Vector3 targetPos = baseHipsLocalPos + Vector3.Lerp(idleHipsOffset, locoHipsOffset, w);
                hipsPivot.localPosition = Vector3.Lerp(hipsPivot.localPosition, targetPos, slerpRate);
                hipsPivot.localRotation = Quaternion.Slerp(hipsPivot.localRotation, Quaternion.Slerp(idleHipsRot, locoHipsRot, w), slerpRate);
            }

            ApplyJoint(spinePivot, Quaternion.Slerp(idleSpineRot, locoSpineRot, w), slerpRate);
            ApplyJoint(torsoPivot, Quaternion.Slerp(idleChestRot, locoChestRot, w), slerpRate);
            ApplyJoint(headPivot, Quaternion.Slerp(idleHeadRot, locoHeadRot, w), slerpRate);

            ApplyJoint(rightUpperArmPivot, Quaternion.Slerp(idleRUpArm, locoRUpArm, w), slerpRate);
            ApplyJoint(rightForearmPivot, Quaternion.Slerp(idleRForearm, locoRForearm, w), slerpRate);
            ApplyJoint(rightHandPivot, Quaternion.Slerp(idleRHand, locoRHand, w), slerpRate);

            ApplyJoint(leftUpperArmPivot, Quaternion.Slerp(idleLUpArm, locoLUpArm, w), slerpRate);
            ApplyJoint(leftForearmPivot, Quaternion.Slerp(idleLForearm, locoLForearm, w), slerpRate);
            ApplyJoint(leftHandPivot, Quaternion.Slerp(idleLHand, locoLHand, w), slerpRate);

            Quaternion rThighRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rHipX, 0f, -1.2f), w);
            Quaternion rShinRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rKneeX, 0f, 0f), w);
            Quaternion rFootRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(rFootX, 0f, 0f), w);

            Quaternion lThighRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lHipX, 0f, 1.2f), w);
            Quaternion lShinRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lKneeX, 0f, 0f), w);
            Quaternion lFootRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(lFootX, 0f, 0f), w);

            ApplyJoint(rightThighPivot, rThighRot, slerpRate);
            ApplyJoint(rightShinPivot, rShinRot, slerpRate);
            ApplyJoint(rightFootPivot, rFootRot, slerpRate);

            ApplyJoint(leftThighPivot, lThighRot, slerpRate);
            ApplyJoint(leftShinPivot, lShinRot, slerpRate);
            ApplyJoint(leftFootPivot, lFootRot, slerpRate);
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

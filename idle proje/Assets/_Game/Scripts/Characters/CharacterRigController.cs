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
    /// Eklemli 3D karakter iskelet kontrolcüsü (Hips, Torso, Head, LeftArm, RightArm, LeftLeg, RightLeg).
    /// Şu an doğal 3D nefes alma duruşunda çalışır; yürüme ve koşma animasyonları için tüm eklem referansları hazırdır.
    /// </summary>
    public sealed class CharacterRigController : MonoBehaviour
    {
        [Header("Eklemli 3D Uzuv Pivotları")]
        [SerializeField] private Transform hipsPivot;
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform leftLegPivot;
        [SerializeField] private Transform rightLegPivot;

        [Header("Animasyon Modu")]
        [SerializeField] private CharacterAnimMode currentMode = CharacterAnimMode.Idle;

        private Vector3 baseHipsLocalPos;
        private float animTimer;

        public CharacterAnimMode CurrentMode => currentMode;

        private void Awake()
        {
            if (hipsPivot != null)
            {
                baseHipsLocalPos = hipsPivot.localPosition;
            }
        }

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
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            leftLegPivot = leftLeg;
            rightLegPivot = rightLeg;
            if (hipsPivot != null)
            {
                baseHipsLocalPos = hipsPivot.localPosition;
            }
        }

        public void SetAnimMode(CharacterAnimMode mode)
        {
            currentMode = mode;
        }

        private void Update()
        {
            animTimer += Time.deltaTime;

            switch (currentMode)
            {
                case CharacterAnimMode.Walk:
                    EvaluateLocomotion(freq: 5.5f, legAmp: 24f, armAmp: 18f, bobAmp: 0.025f);
                    break;
                case CharacterAnimMode.Run:
                    EvaluateLocomotion(freq: 9.0f, legAmp: 38f, armAmp: 30f, bobAmp: 0.045f);
                    break;
                default:
                    EvaluateIdle();
                    break;
            }
        }

        private void EvaluateIdle()
        {
            float breathe = Mathf.Sin(animTimer * 2.1f);
            float slowSway = Mathf.Sin(animTimer * 1.1f);

            if (hipsPivot != null)
            {
                hipsPivot.localPosition = baseHipsLocalPos + new Vector3(0f, breathe * 0.012f, 0f);
            }

            if (torsoPivot != null)
            {
                torsoPivot.localRotation = Quaternion.Euler(breathe * 1.2f, slowSway * 2.0f, 0f);
            }

            if (headPivot != null)
            {
                headPivot.localRotation = Quaternion.Euler(-breathe * 1.0f, slowSway * 3.5f, 0f);
            }

            if (leftArmPivot != null)
            {
                leftArmPivot.localRotation = Quaternion.Euler(breathe * 1.8f, 0f, -Mathf.Abs(breathe) * 1.2f);
            }

            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Euler(-breathe * 1.8f, 0f, Mathf.Abs(breathe) * 1.2f);
            }

            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.identity;
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.identity;
        }

        private void EvaluateLocomotion(float freq, float legAmp, float armAmp, float bobAmp)
        {
            float s = Mathf.Sin(animTimer * freq);
            float bounce = Mathf.Abs(Mathf.Cos(animTimer * freq));

            if (hipsPivot != null)
            {
                hipsPivot.localPosition = baseHipsLocalPos + new Vector3(0f, bounce * bobAmp, 0f);
            }

            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Euler(s * legAmp, 0f, 0f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(-s * legAmp, 0f, 0f);
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-s * armAmp, 0f, 0f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(s * armAmp, 0f, 0f);
            if (torsoPivot != null) torsoPivot.localRotation = Quaternion.Euler(4f, -s * 4f, 0f);
        }
    }
}

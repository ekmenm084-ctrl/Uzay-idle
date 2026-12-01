using UnityEngine;

namespace AstroCore.Mining
{
    public enum VeinDepletionStage
    {
        Full = 0,          // %100 - %51
        HalfDepleted = 1,  // %50  - %1
        Depleted = 2       // %0
    }

    /// <summary>
    /// Maden damarlarının tükenme aşamalarını (%100 Tam -> %50 Kazılmış -> %0 Tükenmiş),
    /// görsel model değişimini, kazı vuruş titreşimini ve damar yenilenmesini yönetir.
    /// </summary>
    public sealed class OreVeinDepletion : MonoBehaviour
    {
        [Header("Damar Dayanıklılığı ve Yenilenme")]
        [SerializeField, Min(10f)] private float maxIntegrity = 100f;
        [SerializeField, Min(1f)] private float regenerationDelaySeconds = 4f;

        [Header("Aşama Modelleri (Opsiyonel / Placeholder Uyumlu)")]
        [SerializeField] private GameObject fullVisual;
        [SerializeField] private GameObject halfDepletedVisual;
        [SerializeField] private GameObject depletedVisual;

        [Header("Kazı Vuruş Geri Bildirimi")]
        [SerializeField] private Transform feedbackTransform;
        [SerializeField] private float hitPunchScale = 0.08f;

        private float currentIntegrity;
        private float regenTimer;
        private Vector3 initialLocalScale = Vector3.one;
        private Vector3 baseLocalScale = Vector3.one;
        private float punchTimer;

        public float IntegrityRatio => maxIntegrity > 0f ? Mathf.Clamp01(currentIntegrity / maxIntegrity) : 0f;
        public bool IsDepleted => currentIntegrity <= 0.001f;

        public VeinDepletionStage CurrentStage
        {
            get
            {
                float ratio = IntegrityRatio;
                if (ratio <= 0.001f) return VeinDepletionStage.Depleted;
                if (ratio <= 0.50f) return VeinDepletionStage.HalfDepleted;
                return VeinDepletionStage.Full;
            }
        }

        private void Awake()
        {
            currentIntegrity = maxIntegrity;
            if (feedbackTransform == null) feedbackTransform = transform;
            if (feedbackTransform.localScale.sqrMagnitude > 0.001f)
            {
                initialLocalScale = feedbackTransform.localScale;
            }
            baseLocalScale = initialLocalScale;
            RefreshVisualStage();
        }

        public void ConfigureVisuals(GameObject fullObj, GameObject halfObj, GameObject emptyObj, Transform punchTarget)
        {
            fullVisual = fullObj;
            halfDepletedVisual = halfObj;
            depletedVisual = emptyObj;
            feedbackTransform = punchTarget != null ? punchTarget : transform;
            if (feedbackTransform.localScale.sqrMagnitude > 0.001f)
            {
                initialLocalScale = feedbackTransform.localScale;
            }
            baseLocalScale = initialLocalScale;
            RefreshVisualStage();
        }

        private void Update()
        {
            if (IsDepleted)
            {
                regenTimer += Time.deltaTime;
                if (regenTimer >= regenerationDelaySeconds)
                {
                    currentIntegrity = maxIntegrity;
                    regenTimer = 0f;
                    RefreshVisualStage();
                }
            }

            if (punchTimer > 0f && feedbackTransform != null)
            {
                punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime * 6f);
                float scaleFactor = 1f + (Mathf.Sin(punchTimer * Mathf.PI) * hitPunchScale);
                feedbackTransform.localScale = baseLocalScale * scaleFactor;
            }
        }

        /// <summary>
        /// Maden kazıldığında veya drone cevher çektiğinde çağrılır.
        /// Tükenme aşamasına göre verimlilik katsayısı döner (Tam: 1.0, Yarı: 0.85, Tükenmiş: 0).
        /// </summary>
        public float ConsumeAndGetYieldMultiplier(float amount)
        {
            if (IsDepleted) return 0f;

            VeinDepletionStage previousStage = CurrentStage;
            float yieldMult = previousStage == VeinDepletionStage.Full ? 1f : 0.85f;

            currentIntegrity = Mathf.Max(0f, currentIntegrity - Mathf.Max(0f, amount));
            punchTimer = 1f;

            if (CurrentStage != previousStage)
            {
                RefreshVisualStage();
            }

            return yieldMult;
        }

        private void RefreshVisualStage()
        {
            VeinDepletionStage stage = CurrentStage;

            if (fullVisual != null) fullVisual.SetActive(stage == VeinDepletionStage.Full);
            if (halfDepletedVisual != null) halfDepletedVisual.SetActive(stage == VeinDepletionStage.HalfDepleted);
            if (depletedVisual != null) depletedVisual.SetActive(stage == VeinDepletionStage.Depleted);

            // Eğer ayrı aşama modelleri henüz atanmadıysa 5x başlangıç ölçeğini koruyarak geri bildirim ver
            if (fullVisual == null && halfDepletedVisual == null && depletedVisual == null && feedbackTransform != null)
            {
                float s = stage == VeinDepletionStage.Full ? 1f : (stage == VeinDepletionStage.HalfDepleted ? 0.72f : 0.35f);
                baseLocalScale = initialLocalScale * s;
                feedbackTransform.localScale = baseLocalScale;
            }
        }
    }
}

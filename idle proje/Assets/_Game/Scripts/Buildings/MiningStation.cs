using System;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using AstroCore.Mining;
using UnityEngine;

namespace AstroCore.Buildings
{
    /// <summary>
    /// Gezegen yüzeyindeki maden kuyusu istasyonu (Issue #6).
    /// Belirlenen hızda ham kristal üretir; iç deposu dolduğunda veya damar tükendiğinde bekler.
    /// </summary>
    public sealed class MiningStation : MonoBehaviour
    {
        [Header("Yapılandırma")]
        [SerializeField] private BuildingConfigSO config;
        [SerializeField] private ResourceDefinitionSO resourceDefinition;
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField] private bool isUnlocked = true;
        [SerializeField] private OreVeinDepletion veinDepletion;

        [Header("Otomasyon Yapısı (Oyuncu Tarafından İnşa Edilir)")]
        [SerializeField] private bool hasAutomatedRig;
        [SerializeField] private double rigBuildCostCredits = 100d;
        [SerializeField] private GameObject automatedRigVisualRoot;

        [Header("Drone Bağlantı Noktası ve Mekanik Animasyon")]
        [SerializeField] private Transform droneHoverPoint;
        [SerializeField] private Transform drillHeadTransform;
        [SerializeField] private Transform drillArmTransform;
        [SerializeField] private Transform beaconGlowTransform;

        private BigNumber storedOre = BigNumber.Zero;
        private double fractionalAccumulator;
        private float overchargeRemaining;
        private float pulseTimer;
        private Vector3 restLocalScale = Vector3.one;
        private Vector3 drillArmBaseLocalPos;
        private bool drillArmBaseCaptured;
        private float mechAnimPhase;

        public BuildingConfigSO Config => config;
        public ResourceDefinitionSO Resource => resourceDefinition;
        public int Level => level;
        public bool IsUnlocked => isUnlocked;
        public bool HasAutomatedRig => hasAutomatedRig;
        public BigNumber RigBuildCost
        {
            get
            {
                double cost = rigBuildCostCredits;
                if (cost <= 100d)
                {
                    string n = resourceDefinition != null ? resourceDefinition.name : gameObject.name;
                    if (n.Contains("Sulfur") || gameObject.name.Contains("Sulfur")) cost = 280d;
                    else if (n.Contains("Iron") || gameObject.name.Contains("Iron") || gameObject.name.Contains("02")) cost = 180d;
                    else cost = 100d;
                }
                return new BigNumber(System.Math.Max(25d, cost));
            }
        }
        public BigNumber StoredOre => storedOre;
        public bool IsOvercharged => overchargeRemaining > 0.01f;
        public float OverchargeRemainingSeconds => overchargeRemaining;
        public bool IsStorageFull => isUnlocked && hasAutomatedRig && storedOre >= MaxCapacity;

        public BigNumber MaxCapacity => config != null ? config.GetCapacityAtLevel(level) : new BigNumber(25);

        public double ProductionPerSecond
        {
            get
            {
                if (!hasAutomatedRig) return 0d;
                double baseRate = config != null ? config.GetRateAtLevel(level) : 2d;
                double speedMult = UpgradeManager.Instance != null ? UpgradeManager.Instance.MiningSpeedMultiplier : 1d;
                double boostMult = IsOvercharged ? 2.0d : 1.0d;
                return baseRate * speedMult * boostMult;
            }
        }

        public float FillRatio
        {
            get
            {
                double max = MaxCapacity.ToDouble();
                if (max <= 0d) return 0f;
                return Mathf.Clamp01((float)(storedOre.ToDouble() / max));
            }
        }

        public Vector3 HoverPosition => droneHoverPoint != null
            ? droneHoverPoint.position
            : transform.position + transform.up * 11.0f;

        public event Action<MiningStation> OnInventoryChanged;

        public void Initialize(BuildingConfigSO buildingConfig, ResourceDefinitionSO resource, int startLevel = 1, bool unlocked = true)
        {
            config = buildingConfig;
            resourceDefinition = resource;
            level = Mathf.Max(1, startLevel);
            isUnlocked = unlocked;
            storedOre = BigNumber.Zero;
            fractionalAccumulator = 0d;
            OnInventoryChanged?.Invoke(this);
        }

        private void Awake()
        {
            if (transform.localScale.sqrMagnitude > 0.001f)
            {
                restLocalScale = transform.localScale;
            }
            if (veinDepletion == null)
            {
                veinDepletion = GetComponent<OreVeinDepletion>();
            }
            if (drillArmTransform != null)
            {
                drillArmBaseLocalPos = drillArmTransform.localPosition;
                drillArmBaseCaptured = true;
            }
            SyncAutomatedRigVisual();
        }

        public void ConfigureVisualAnimators(
            Transform drillHead,
            Transform drillArm,
            Transform beaconGlow,
            GameObject rigRoot = null,
            bool startAutomated = false,
            double buildCost = 100d)
        {
            drillHeadTransform = drillHead;
            drillArmTransform = drillArm;
            beaconGlowTransform = beaconGlow;
            automatedRigVisualRoot = rigRoot;
            hasAutomatedRig = startAutomated;
            rigBuildCostCredits = System.Math.Max(25d, buildCost);
            if (drillArmTransform != null)
            {
                drillArmBaseLocalPos = drillArmTransform.localPosition;
                drillArmBaseCaptured = true;
            }
            SyncAutomatedRigVisual();
        }

        public bool CanAffordAutomatedRig()
        {
            return !hasAutomatedRig
                && EconomyManager.Instance != null
                && EconomyManager.Instance.CanAfford(CurrencyType.GalacticCredits, RigBuildCost);
        }

        public bool TryBuildAutomatedRig()
        {
            if (hasAutomatedRig || EconomyManager.Instance == null) return false;
            if (!EconomyManager.Instance.TrySpend(CurrencyType.GalacticCredits, RigBuildCost)) return false;

            hasAutomatedRig = true;
            SyncAutomatedRigVisual();
            TriggerPulse();
            OnInventoryChanged?.Invoke(this);
            return true;
        }

        public void SetAutomatedRigForRestore(bool built)
        {
            hasAutomatedRig = built;
            if (!hasAutomatedRig)
            {
                storedOre = BigNumber.Zero;
                fractionalAccumulator = 0d;
            }
            SyncAutomatedRigVisual();
            OnInventoryChanged?.Invoke(this);
        }

        /// <summary>
        /// Oyuncunun elindeki kazmayla madene fiziksel vuruşu: maden sarsılır ve ham cevher koparılır.
        /// </summary>
        public double ManualPickaxeHit(float powerMultiplier = 1f)
        {
            TriggerPulse();
            double speedMult = UpgradeManager.Instance != null ? UpgradeManager.Instance.MiningSpeedMultiplier : 1d;
            double yield = System.Math.Max(2.0d, 3.0d * powerMultiplier * speedMult);
            if (veinDepletion != null)
            {
                float veinMult = veinDepletion.ConsumeAndGetYieldMultiplier((float)yield);
                if (veinMult > 0f && veinMult < 1f)
                {
                    yield = System.Math.Max(1.0d, yield * veinMult);
                }
            }
            OnInventoryChanged?.Invoke(this);
            return yield;
        }

        private void SyncAutomatedRigVisual()
        {
            if (automatedRigVisualRoot == null)
            {
                Transform found = transform.Find("ExcavatorRig");
                if (found != null) automatedRigVisualRoot = found.gameObject;
            }
            if (automatedRigVisualRoot != null && automatedRigVisualRoot.activeSelf != hasAutomatedRig)
            {
                automatedRigVisualRoot.SetActive(hasAutomatedRig);
            }
        }

        private void Update()
        {
            UpdateScalePulse();
            if (hasAutomatedRig)
            {
                UpdateMechanicalRigAnimation();
            }
            if (overchargeRemaining > 0f)
            {
                overchargeRemaining = Mathf.Max(0f, overchargeRemaining - Time.deltaTime);
            }

            if (!isUnlocked || !hasAutomatedRig || config == null) return;
            if (veinDepletion != null && veinDepletion.IsDepleted) return;

            BigNumber cap = MaxCapacity;
            if (storedOre >= cap) return;

            fractionalAccumulator += ProductionPerSecond * Time.deltaTime;
            if (fractionalAccumulator >= 1d)
            {
                double whole = Math.Floor(fractionalAccumulator);
                fractionalAccumulator -= whole;

                BigNumber added = new BigNumber(whole);
                storedOre = BigNumber.Min(cap, storedOre + added);
                OnInventoryChanged?.Invoke(this);
            }
        }

        /// <summary>
        /// Drone tarafından çağrılır; istasyondan en fazla maxAmount kadar ham cevher çeker.
        /// </summary>
        public BigNumber ExtractOre(BigNumber maxAmount)
        {
            if (!isUnlocked || storedOre <= BigNumber.Zero || maxAmount <= BigNumber.Zero)
            {
                return BigNumber.Zero;
            }

            BigNumber taken = BigNumber.Min(storedOre, maxAmount);
            storedOre -= taken;

            if (veinDepletion != null)
            {
                float yieldMult = veinDepletion.ConsumeAndGetYieldMultiplier((float)taken.ToDouble());
                if (yieldMult > 0f && yieldMult < 1f)
                {
                    taken = (taken * yieldMult).Floor();
                    if (taken <= BigNumber.Zero) taken = BigNumber.One;
                }
            }

            OnInventoryChanged?.Invoke(this);
            return taken;
        }

        public void SetLevel(int newLevel)
        {
            level = Mathf.Max(1, newLevel);
            OnInventoryChanged?.Invoke(this);
        }

        public void Unlock()
        {
            if (isUnlocked) return;
            isUnlocked = true;
            TriggerPulse();
            OnInventoryChanged?.Invoke(this);
        }

        public void ActivateOvercharge(float durationSeconds = 10f)
        {
            overchargeRemaining = Mathf.Max(overchargeRemaining, durationSeconds);
            TriggerPulse();
            OnInventoryChanged?.Invoke(this);
        }

        public (int count, BigNumber cost, bool canAfford) GetUpgradeQuote(int requestedCount)
        {
            double baseCost = config != null ? config.baseUpgradeCost : 25d;
            float growth = config != null ? config.costGrowthRate : 1.15f;
            BigNumber balance = EconomyManager.Instance != null
                ? EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits)
                : BigNumber.Zero;

            int count = requestedCount <= 0
                ? Mathf.Max(1, CostCalculator.GetMaxAffordableCount(baseCost, growth, level, balance))
                : requestedCount;

            BigNumber cost = CostCalculator.GetBulkCost(baseCost, growth, level, count);
            bool afford = balance >= cost;
            return (count, cost, afford);
        }

        public bool TryUpgrade(int requestedCount)
        {
            if (EconomyManager.Instance == null) return false;
            var quote = GetUpgradeQuote(requestedCount);
            if (!quote.canAfford || quote.count <= 0) return false;
            if (!EconomyManager.Instance.TrySpend(CurrencyType.GalacticCredits, quote.cost)) return false;

            level += quote.count;
            TriggerPulse();
            OnInventoryChanged?.Invoke(this);
            return true;
        }

        private void TriggerPulse()
        {
            pulseTimer = 0.22f;
        }

        private void UpdateScalePulse()
        {
            if (pulseTimer <= 0f) return;
            pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
            float t = 1f - (pulseTimer / 0.22f);
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.09f;
            float sy = 1f + Mathf.Sin(t * Mathf.PI) * 0.13f;
            transform.localScale = new Vector3(restLocalScale.x * s, restLocalScale.y * sy, restLocalScale.z * s);
            if (pulseTimer <= 0f) transform.localScale = restLocalScale;
        }

        private void UpdateMechanicalRigAnimation()
        {
            if (!isUnlocked) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool depleted = veinDepletion != null && veinDepletion.IsDepleted;
            float speedMult = IsOvercharged ? 2.2f : (depleted || IsStorageFull ? 0.25f : 1.0f);
            mechAnimPhase += dt * speedMult;

            if (drillHeadTransform != null)
            {
                drillHeadTransform.Rotate(Vector3.up, 420f * speedMult * dt, Space.Self);
            }

            if (drillArmTransform != null)
            {
                if (!drillArmBaseCaptured)
                {
                    drillArmBaseLocalPos = drillArmTransform.localPosition;
                    drillArmBaseCaptured = true;
                }
                float plunge = Mathf.Sin(mechAnimPhase * 6.5f) * 0.06f;
                drillArmTransform.localPosition = drillArmBaseLocalPos + new Vector3(0f, plunge, 0f);
            }

            if (beaconGlowTransform != null)
            {
                float s = 1f + Mathf.Sin(mechAnimPhase * 4.2f) * 0.16f;
                beaconGlowTransform.localScale = new Vector3(0.22f * s, 0.22f * s, 0.22f * s);
            }
        }
    }
}

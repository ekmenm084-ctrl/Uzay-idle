using System;
using AstroCore.Core;
using AstroCore.Data;
using UnityEngine;

namespace AstroCore.Buildings
{
    /// <summary>
    /// Gezegen yüzeyindeki maden kuyusu istasyonu (Issue #6).
    /// Belirlenen hızda ham kristal üretir; iç deposu dolduğunda drone gelip boşaltana kadar bekler.
    /// </summary>
    public sealed class MiningStation : MonoBehaviour
    {
        [Header("Yapılandırma")]
        [SerializeField] private BuildingConfigSO config;
        [SerializeField] private ResourceDefinitionSO resourceDefinition;
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField] private bool isUnlocked = true;

        [Header("Drone Bağlantı Noktası")]
        [SerializeField] private Transform droneHoverPoint;

        private BigNumber storedOre = BigNumber.Zero;
        private double fractionalAccumulator;

        public BuildingConfigSO Config => config;
        public ResourceDefinitionSO Resource => resourceDefinition;
        public int Level => level;
        public bool IsUnlocked => isUnlocked;
        public BigNumber StoredOre => storedOre;

        public BigNumber MaxCapacity => config != null ? config.GetCapacityAtLevel(level) : new BigNumber(25);
        public double ProductionPerSecond => config != null ? config.GetRateAtLevel(level) : 2d;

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
            : transform.position + Vector3.up * 2.2f;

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

        private void Update()
        {
            if (!isUnlocked || config == null) return;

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
            OnInventoryChanged?.Invoke(this);
        }
    }
}

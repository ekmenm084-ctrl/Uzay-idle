using System;
using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Drones;
using UnityEngine;

namespace AstroCore.Economy
{
    /// <summary>
    /// Kazı Hızı, Kargo Kapasitesi ve Yeni Drone / Hangar yükseltmelerini yöneten merkezi servis.
    /// </summary>
    public sealed class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("Veri Kartları ve Referanslar")]
        [SerializeField] private List<UpgradeDefinitionSO> upgradeDefinitions = new List<UpgradeDefinitionSO>();
        [SerializeField] private DroneHub droneHub;

        private readonly Dictionary<UpgradeCategory, int> levels = new Dictionary<UpgradeCategory, int>(4);
        private float speedBoostRemainingSeconds;

        public bool IsSpeedBoostActive => speedBoostRemainingSeconds > 0f;
        public float MiningSpeedMultiplier => (1f + ((GetLevel(UpgradeCategory.MiningSpeed) - 1) * GetBonusPerLevel(UpgradeCategory.MiningSpeed, 0.25f))) * (IsSpeedBoostActive ? 2f : 1f);
        public float CargoCapacityMultiplier => 1f + ((GetLevel(UpgradeCategory.CargoCapacity) - 1) * GetBonusPerLevel(UpgradeCategory.CargoCapacity, 0.30f));
        public float FlightThrustersMultiplier => 1f + ((GetLevel(UpgradeCategory.FlightThrusters) - 1) * GetBonusPerLevel(UpgradeCategory.FlightThrusters, 0.20f));
        public int ActiveDroneTargetCount => GetLevel(UpgradeCategory.DroneHangar);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            levels[UpgradeCategory.MiningSpeed] = 1;
            levels[UpgradeCategory.CargoCapacity] = 1;
            levels[UpgradeCategory.DroneHangar] = 0; // Başlangıçta otonom drone yok; ilerledikçe açılır
            levels[UpgradeCategory.FlightThrusters] = 1;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (speedBoostRemainingSeconds > 0f)
            {
                speedBoostRemainingSeconds = Mathf.Max(0f, speedBoostRemainingSeconds - Time.deltaTime);
            }
        }

        public void ActivateSpeedBoost(float durationSeconds = 180f)
        {
            speedBoostRemainingSeconds = Mathf.Max(speedBoostRemainingSeconds, durationSeconds);
        }

        public void Configure(IEnumerable<UpgradeDefinitionSO> definitions, DroneHub hub)
        {
            upgradeDefinitions.Clear();
            if (definitions != null) upgradeDefinitions.AddRange(definitions);
            droneHub = hub;
        }

        public int GetLevel(UpgradeCategory category)
        {
            if (levels.TryGetValue(category, out int lvl)) return lvl;
            return category == UpgradeCategory.DroneHangar ? 0 : 1;
        }

        public UpgradeDefinitionSO GetDefinition(UpgradeCategory category)
        {
            for (int i = 0; i < upgradeDefinitions.Count; i++)
            {
                if (upgradeDefinitions[i] != null && upgradeDefinitions[i].category == category)
                {
                    return upgradeDefinitions[i];
                }
            }
            return null;
        }

        public BigNumber GetNextCost(UpgradeCategory category, int count = 1)
        {
            UpgradeDefinitionSO def = GetDefinition(category);
            double baseCost = def != null ? def.baseCost : 30d;
            float growth = def != null ? def.costGrowthRate : 1.18f;
            return CostCalculator.GetBulkCost(baseCost, growth, GetLevel(category), Mathf.Max(1, count));
        }

        public bool CanPurchase(UpgradeCategory category, int count = 1)
        {
            UpgradeDefinitionSO def = GetDefinition(category);
            int current = GetLevel(category);
            if (def != null && def.maxLevel > 0 && current >= def.maxLevel) return false;

            CurrencyType currency = def != null ? def.costCurrency : CurrencyType.GalacticCredits;
            BigNumber cost = GetNextCost(category, count);
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(currency, cost);
        }

        public bool TryPurchaseUpgrade(UpgradeCategory category, int count = 1)
        {
            if (EconomyManager.Instance == null) return false;
            UpgradeDefinitionSO def = GetDefinition(category);
            int current = GetLevel(category);

            if (def != null && def.maxLevel > 0 && current + count > def.maxLevel)
            {
                return false;
            }

            CurrencyType currency = def != null ? def.costCurrency : CurrencyType.GalacticCredits;
            BigNumber cost = GetNextCost(category, count);

            if (!EconomyManager.Instance.TrySpend(currency, cost))
            {
                return false;
            }

            int nextLevel = current + count;
            levels[category] = nextLevel;

            if (category == UpgradeCategory.DroneHangar && droneHub != null)
            {
                for (int i = 0; i < count; i++)
                {
                    droneHub.SpawnAdditionalDrone();
                }
            }

            EventBus.Publish(new UpgradePurchasedEvent(category, nextLevel));
            return true;
        }

        public void SetLevelForRestore(UpgradeCategory category, int level)
        {
            int minLvl = category == UpgradeCategory.DroneHangar ? 0 : 1;
            levels[category] = Mathf.Max(minLvl, level);
            EventBus.Publish(new UpgradePurchasedEvent(category, levels[category]));
        }

        private float GetBonusPerLevel(UpgradeCategory category, float fallback)
        {
            UpgradeDefinitionSO def = GetDefinition(category);
            return def != null ? def.bonusPerLevel : fallback;
        }
    }
}

using System;
using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using UnityEngine;

namespace AstroCore.Rewards
{
    /// <summary>
    /// Ödül sandıkları (ağırlıklı loot roll), Mağaza satın alımları ve 7 günlük giriş ödüllerini yönetir.
    /// </summary>
    public sealed class RewardService : MonoBehaviour
    {
        public static RewardService Instance { get; private set; }

        [Header("Yapılandırma")]
        [SerializeField] private List<CrateDefinitionSO> shopCrates = new List<CrateDefinitionSO>();
        [SerializeField] private DailyRewardScheduleSO dailySchedule;

        private int claimedDaysCount;
        private string lastClaimDateUtc = string.Empty;

        public IReadOnlyList<CrateDefinitionSO> ShopCrates => shopCrates;
        public DailyRewardScheduleSO DailySchedule => dailySchedule;
        public int ClaimedDaysCount => claimedDaysCount;
        public string LastClaimDateUtc => lastClaimDateUtc;

        public bool CanClaimToday
        {
            get
            {
                string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
                return lastClaimDateUtc != today;
            }
        }

        public int CurrentDayIndex => claimedDaysCount % 7;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(IEnumerable<CrateDefinitionSO> crates, DailyRewardScheduleSO schedule)
        {
            shopCrates.Clear();
            if (crates != null) shopCrates.AddRange(crates);
            dailySchedule = schedule;
        }

        public bool TryBuyAndOpenCrate(CrateDefinitionSO crate, out string rewardSummary)
        {
            rewardSummary = string.Empty;
            if (crate == null || EconomyManager.Instance == null) return false;

            BigNumber cost = new BigNumber(crate.costAmount);
            if (!EconomyManager.Instance.TrySpend(crate.costCurrency, cost))
            {
                return false;
            }

            rewardSummary = RollAndGrantCrate(crate);
            return true;
        }

        public string RollAndGrantCrate(CrateDefinitionSO crate)
        {
            if (crate == null || crate.lootTable == null || crate.lootTable.Count == 0)
            {
                return string.Empty;
            }

            WeightedLootEntry rolled = RollWeightedEntry(crate.lootTable);
            double minVal = Math.Min(rolled.minAmount, rolled.maxAmount);
            double maxVal = Math.Max(rolled.minAmount, rolled.maxAmount);
            double amountDouble = Math.Round(UnityEngine.Random.Range((float)minVal, (float)maxVal));
            BigNumber granted = new BigNumber(Math.Max(1d, amountDouble));

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCurrency(rolled.currency, granted);
            }

            string summary = $"+{granted.ToShortString()} {GetCurrencyLabel(rolled.currency)}";
            EventBus.Publish(new CrateOpenedEvent(crate.displayName, summary));
            return summary;
        }

        public bool TryClaimDailyReward(out string rewardSummary)
        {
            rewardSummary = string.Empty;
            if (!CanClaimToday || dailySchedule == null || dailySchedule.days.Count == 0) return false;

            int idx = CurrentDayIndex;
            if (idx >= dailySchedule.days.Count) idx = 0;

            DailyRewardEntry entry = dailySchedule.days[idx];
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCurrency(entry.currency, new BigNumber(entry.amount));
            }

            claimedDaysCount++;
            lastClaimDateUtc = DateTime.UtcNow.ToString("yyyy-MM-dd");

            rewardSummary = $"Gün {entry.dayNumber}: +{new BigNumber(entry.amount).ToShortString()} {GetCurrencyLabel(entry.currency)}";
            EventBus.Publish(new CrateOpenedEvent("Günlük Ödül", rewardSummary));
            return true;
        }

        public void RestoreDailyState(int claimedCount, string lastDate)
        {
            claimedDaysCount = Mathf.Max(0, claimedCount);
            lastClaimDateUtc = lastDate ?? string.Empty;
        }

        private static WeightedLootEntry RollWeightedEntry(List<WeightedLootEntry> table)
        {
            float totalWeight = 0f;
            for (int i = 0; i < table.Count; i++)
            {
                totalWeight += Mathf.Max(0.01f, table[i].weight);
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < table.Count; i++)
            {
                cumulative += Mathf.Max(0.01f, table[i].weight);
                if (roll <= cumulative)
                {
                    return table[i];
                }
            }

            return table[table.Count - 1];
        }

        public static string GetCurrencyLabel(CurrencyType type)
        {
            return type switch
            {
                CurrencyType.GalacticCredits => "Uzay Kredisi",
                CurrencyType.CrystalShards => "Kristal Parçası",
                CurrencyType.PlasmaFuel => "Plazma Yakıtı",
                CurrencyType.GoldIngots => "Altın Külçesi",
                CurrencyType.QuantumCores => "Warp Çekirdeği",
                _ => "Puan"
            };
        }
    }
}

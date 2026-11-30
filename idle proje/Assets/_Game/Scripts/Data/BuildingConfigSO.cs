using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    public enum BuildingType
    {
        MiningStation = 0,
        Refinery = 1,
        Launchpad = 2,
        DroneHub = 3
    }

    /// <summary>
    /// Maden Kuyusu, Rafineri ve Kargo Rampası gibi tüm üs binalarının
    /// temel üretim, kapasite ve seviye büyüme parametrelerini tutan veri kartı.
    /// </summary>
    [CreateAssetMenu(fileName = "Building_New", menuName = "AstroCore/Data/Building Config")]
    public sealed class BuildingConfigSO : ScriptableObject
    {
        [Header("Kimlik ve Tür")]
        public string buildingId = "mining_station";
        public string displayName = "Maden Kuyusu";
        public BuildingType buildingType = BuildingType.MiningStation;

        [Header("Temel Üretim / İşleme (Seviye 1)")]
        [Tooltip("Saniyede üretilen / işlenen birim miktarı")]
        [Min(0.01f)] public float baseRatePerSecond = 2f;

        [Tooltip("Seviye başına hız çarpanı (Örn: 1.12 = her seviye %12 artış)")]
        [Min(1f)] public float rateGrowthPerLevel = 1.12f;

        [Tooltip("İç depo kapasitesi (Seviye 1)")]
        [Min(1f)] public float baseCapacity = 25f;

        [Tooltip("Seviye başına kapasite artış katsayısı")]
        [Min(1f)] public float capacityGrowthPerLevel = 1.10f;

        [Header("Yükseltme Maliyeti")]
        public double baseUpgradeCost = 25d;
        [Min(1.01f)] public float costGrowthRate = 1.15f;

        public double GetRateAtLevel(int level)
        {
            int safeLevel = Mathf.Max(1, level);
            double milestoneBonus = GetMilestoneMultiplier(safeLevel);
            return baseRatePerSecond * System.Math.Pow(rateGrowthPerLevel, safeLevel - 1) * milestoneBonus;
        }

        public BigNumber GetCapacityAtLevel(int level)
        {
            int safeLevel = Mathf.Max(1, level);
            double cap = baseCapacity * System.Math.Pow(capacityGrowthPerLevel, safeLevel - 1);
            return new BigNumber(cap).Floor();
        }

        public static double GetMilestoneMultiplier(int level)
        {
            double mult = 1d;
            if (level >= 10) mult *= 2d;
            if (level >= 25) mult *= 2d;
            if (level >= 50) mult *= 2d;
            if (level >= 100) mult *= 2d;
            if (level >= 150) mult *= 2d;
            if (level >= 200) mult *= 2d;
            return mult;
        }

        public static void GetNextMilestoneInfo(int level, out int prevMilestone, out int nextMilestone, out float ratio)
        {
            int[] thresholds = { 1, 10, 25, 50, 100, 150, 200 };
            int safe = Mathf.Max(1, level);
            prevMilestone = 1;
            nextMilestone = 200;

            for (int i = 1; i < thresholds.Length; i++)
            {
                if (safe < thresholds[i])
                {
                    prevMilestone = thresholds[i - 1];
                    nextMilestone = thresholds[i];
                    ratio = Mathf.Clamp01((float)(safe - prevMilestone) / Mathf.Max(1, nextMilestone - prevMilestone));
                    return;
                }
            }

            prevMilestone = 200;
            nextMilestone = 200;
            ratio = 1f;
        }
    }
}

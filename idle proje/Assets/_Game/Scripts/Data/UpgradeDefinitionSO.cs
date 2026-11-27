using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    /// <summary>
    /// Kazı Hızı, Kargo Kapasitesi ve Drone Hangarı yükseltmelerinin veri şeması.
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade_New", menuName = "AstroCore/Data/Upgrade Definition")]
    public sealed class UpgradeDefinitionSO : ScriptableObject
    {
        public UpgradeCategory category = UpgradeCategory.MiningSpeed;
        public string displayName = "Kazı Hızı";
        [TextArea(1, 3)] public string description = "Maden kuyularının ve drone kazım lazerinin hızını artırır.";

        [Header("Maliyet ve Etki")]
        public CurrencyType costCurrency = CurrencyType.GalacticCredits;
        public double baseCost = 30d;
        [Min(1.02f)] public float costGrowthRate = 1.16f;
        [Min(0.05f)] public float bonusPerLevel = 0.20f; // Her seviye +%20
        public int maxLevel = 0; // 0 = sınırsız
    }
}

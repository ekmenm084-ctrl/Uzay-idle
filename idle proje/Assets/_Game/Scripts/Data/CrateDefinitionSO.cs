using System;
using System.Collections.Generic;
using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    public enum CrateType
    {
        SupplyCrate = 0,
        RareChest = 1,
        LegendaryVault = 2,
        DroneCapsule = 3,
        PlanetReward = 4,
        MysteryPod = 5
    }

    [Serializable]
    public struct WeightedLootEntry
    {
        public string label;
        public CurrencyType currency;
        public double minAmount;
        public double maxAmount;
        [Min(1f)] public float weight;
    }

    /// <summary>
    /// 6 ödül sandığı türünü ve ağırlıklı ödül düşürme (loot roll) tablosunu tanımlar.
    /// </summary>
    [CreateAssetMenu(fileName = "Crate_New", menuName = "AstroCore/Data/Crate Definition")]
    public sealed class CrateDefinitionSO : ScriptableObject
    {
        public CrateType crateType = CrateType.SupplyCrate;
        public string displayName = "İkmal Sandığı";
        [TextArea(1, 2)] public string description = "Temel uzay kredisi ve kristal parçaları içerir.";

        [Header("Mağaza Fiyatı")]
        public CurrencyType costCurrency = CurrencyType.GalacticCredits;
        public double costAmount = 150d;

        [Header("Ağırlıklı Ödül Havuzu (Loot Table)")]
        public List<WeightedLootEntry> lootTable = new List<WeightedLootEntry>();
    }
}

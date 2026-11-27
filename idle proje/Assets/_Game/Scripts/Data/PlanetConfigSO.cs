using System.Collections.Generic;
using AstroCore.Art;
using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    /// <summary>
    /// Oyundaki 6 gezegenin (DESERT-01 .. CRYSTAL-06) her birini tanımlayan veri kartı.
    /// </summary>
    [CreateAssetMenu(fileName = "Planet_New", menuName = "AstroCore/Data/Planet Config")]
    public sealed class PlanetConfigSO : ScriptableObject
    {
        [Header("Gezegen Kimliği")]
        public int orderIndex = 0;
        public string planetId = "DESERT-01";
        public string displayName = "Kızıl Çöl (DESERT-01)";
        [TextArea(2, 3)] public string subtitle = "Sıcak kum fırtınaları altında bakır ve demir damarları.";

        [Header("Görsel Tema ve Çarpan")]
        public ColonyPaletteSO palette;
        public Color groundTint = new Color(0.72f, 0.33f, 0.22f, 1f);
        public Color accentTint = new Color(0.10f, 0.90f, 1.00f, 1f);
        [Min(1f)] public float incomeMultiplier = 1.0f;

        [Header("Tamamlama Hedefi ve Madenler")]
        [Tooltip("Gezegenin %100 tamamlanması için kazılması gereken toplam cevher puanı")]
        public double completionTargetOre = 150d;
        public List<ResourceDefinitionSO> nativeResources = new List<ResourceDefinitionSO>();

        [Header("Özel Ödül")]
        public double completionBonusCredits = 500d;
        public double completionBonusShards = 15d;
    }
}

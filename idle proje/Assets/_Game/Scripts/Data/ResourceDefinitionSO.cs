using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    /// <summary>
    /// Gezegenden çıkarılan ham maden / kristal türünü tanımlar (Örn: Bakır Kristali, Demir, Sülfür).
    /// Tüm değerler kod yerine Inspector üzerinden veri kartıyla yönetilir.
    /// </summary>
    [CreateAssetMenu(fileName = "Ore_New", menuName = "AstroCore/Data/Resource Definition")]
    public sealed class ResourceDefinitionSO : ScriptableObject
    {
        [Header("Kimlik")]
        public string resourceId = "copper";
        public string displayName = "Bakır Kristali";

        [Header("Ekonomi Değerleri")]
        [Tooltip("Ham cevherin birim temel değeri")]
        public double rawUnitValue = 5d;

        [Tooltip("Rafineride işlendikten sonraki çarpan (Örn: 2.5x)")]
        [Min(1f)] public float refinedValueMultiplier = 2.5f;

        [Header("Görsel Tema")]
        public Color crystalColor = new Color(0.1f, 0.9f, 1f, 1f);

        public BigNumber GetRawValue() => new BigNumber(rawUnitValue);
        public BigNumber GetRefinedValue() => new BigNumber(rawUnitValue * refinedValueMultiplier);
    }
}

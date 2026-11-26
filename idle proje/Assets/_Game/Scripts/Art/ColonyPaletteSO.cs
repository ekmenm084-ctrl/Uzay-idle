using UnityEngine;

namespace AstroCore.Art
{
    /// <summary>
    /// Gezegen bazlı renk paleti veri kartı (ScriptableObject).
    /// Milestone M5'te yeni gezegenlere (Buzul Uydu, Volkanik Kuşak) geçildiğinde
    /// kod değiştirmeden tüm atmosferi değiştirmemizi sağlar.
    /// </summary>
    [CreateAssetMenu(fileName = "Palette_Planet", menuName = "AstroCore/Art/Colony Palette")]
    public sealed class ColonyPaletteSO : ScriptableObject
    {
        [Header("Sanat İncili Özeti")]
        [TextArea(2, 4)]
        public string styleStatement =
            "Stilize low-poly dış gezegen üssü: sıcak kızıl-toprak krater zemini, derin uzay laciverti gölgeler ve parlayan camgöbeği kristaller.";

        [Header("Zemin ve Gökyüzü")]
        public Color terrainPrimary = ColonyPalette.TerrainPrimary;
        public Color terrainSecondary = ColonyPalette.TerrainSecondary;
        public Color skyAndShadow = ColonyPalette.ShadowVoid;

        [Header("Üs ve Birimler")]
        public Color hullPrimary = ColonyPalette.HullPrimary;
        public Color hullSecondary = ColonyPalette.HullSecondary;
        public Color droneAccent = ColonyPalette.DroneAmber;

        [Header("Enerji ve Işıklandırma")]
        public Color crystalGlow = ColonyPalette.CrystalCyan;
        [Min(1f)] public float crystalHdrIntensity = 2.4f;
        public Color keyLightColor = ColonyPalette.SunlightWarm;
        public Color ambientSky = ColonyPalette.AmbientSky;
        public Color ambientEquator = ColonyPalette.AmbientEquator;
        public Color ambientGround = ColonyPalette.AmbientGround;
    }
}

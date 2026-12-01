using UnityEngine;

namespace AstroCore.Art
{
    /// <summary>
    /// Sanat İncili (Art Bible) — Tek Renk Kaynağı.
    /// Stil İfadesi: "Stilize low-poly dış gezegen üssü: keskin geometrik silüetler, derin uzay laciverti gölgeler,
    /// sıcak kızıl-toprak krater zemini ve parlayan elektrik mavisi kuantum kristalleri."
    /// </summary>
    public static class ColonyPalette
    {
        // Zemin ve Çevre (Red Dust Planet)
        public static readonly Color TerrainPrimary = FromHex(0xB8, 0x53, 0x38);     // #B85338 Mars Kızıl Toprak
        public static readonly Color TerrainSecondary = FromHex(0x7A, 0x34, 0x26);   // #7A3426 Krater Kayası
        public static readonly Color ShadowVoid = FromHex(0x16, 0x1E, 0x36);         // #161E36 Uzay Laciverti Gölge / Gökyüzü

        // Üs Yapıları ve Drone Filosu
        public static readonly Color HullPrimary = FromHex(0xDC, 0xE3, 0xEC);        // #DCE3EC Seramik Gövde
        public static readonly Color HullSecondary = FromHex(0x3E, 0x4A, 0x5E);      // #3E4A5E Titanyum Koyu Gri-Mavi
        public static readonly Color DroneAmber = FromHex(0xF2, 0xA9, 0x3B);         // #F2A93B Endüstriyel Kehribar

        // Enerji, Kristal ve Işıklandırma
        public static readonly Color CrystalCyan = FromHex(0x19, 0xE6, 0xFF);        // #19E6FF Kuantum Kristal Camgöbeği
        public static readonly Color CrystalGold = FromHex(0xFF, 0xD8, 0x3B);        // #FFD83B Altın Cevher Parıltısı
        public static readonly Color SparkOrange = FromHex(0xFF, 0x8E, 0x29);        // #FF8E29 Plazma Kesim Kıvılcımı
        public static readonly Color DustTerracotta = FromHex(0xCF, 0x6B, 0x46);     // #CF6B46 Adım Mars Tozu Açık Ton
        public static readonly Color SunlightWarm = FromHex(0xFF, 0xEC, 0xD4);       // #FFECD4 Sıcak Güneş Anahtar Işığı
        public static readonly Color AmbientSky = FromHex(0x3B, 0x4F, 0x7A);         // #3B4F7A Soğuk Gökyüzü Yansıması
        public static readonly Color AmbientEquator = FromHex(0x52, 0x43, 0x4E);     // #52434E Dengeli Orta Ton
        public static readonly Color AmbientGround = FromHex(0x2E, 0x1D, 0x24);      // #2E1D24 Sıcak Koyu Zemin Yansıması

        private static Color FromHex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}

using System.Collections.Generic;
using AstroCore.Buildings;
using AstroCore.Drones;
using AstroCore.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Gezegen yüzeyini, merkez komuta üssünü, yürüyüş yollarını, maden/rafineri/roket binalarını
    /// ve uzay-çöl çevre detaylarını canlı, renkli ve modern 3D bilim-kurgu stilinde inşa eder.
    /// </summary>
    public static class ColonyWorldVisualBuilder
    {
        private const string MatDir = "Assets/_Game/Art/Materials/Colony3D";

        public static Dictionary<string, Material> EnsureColonyMaterials()
        {
            EnsureFolder("Assets/_Game/Art/Materials");
            EnsureFolder(MatDir);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");

            var m = new Dictionary<string, Material>
            {
                // Gezegen Zemin & Kaya Tonları (Zengin Kızıl-Turuncu Mars + Koyu Bazalt + Kanyon Kumtaşı)
                ["MarsPlateau"]     = MakeMat("Mat_Col_MarsPlateau",     lit, new Color(0.78f, 0.36f, 0.21f), 0.18f, 0.02f),
                ["MarsSand"]        = MakeMat("Mat_Col_MarsSand",        lit, new Color(0.87f, 0.48f, 0.27f), 0.14f, 0.00f),
                ["CanyonRock"]      = MakeMat("Mat_Col_CanyonRock",      lit, new Color(0.62f, 0.26f, 0.16f), 0.16f, 0.04f),
                ["DarkBasalt"]      = MakeMat("Mat_Col_DarkBasalt",      lit, new Color(0.20f, 0.22f, 0.29f), 0.25f, 0.12f),
                ["CraterDeep"]      = MakeMat("Mat_Col_CraterDeep",      lit, new Color(0.46f, 0.19f, 0.13f), 0.10f, 0.02f),

                // Bilim-Kurgu Bina Gövde & Metal Tonları
                ["CeramicWhite"]    = MakeMat("Mat_Col_CeramicWhite",    lit, new Color(0.92f, 0.95f, 0.99f), 0.68f, 0.12f),
                ["AlloySilver"]     = MakeMat("Mat_Col_AlloySilver",     lit, new Color(0.62f, 0.70f, 0.80f), 0.62f, 0.45f),
                ["SlateNavy"]       = MakeMat("Mat_Col_SlateNavy",       lit, new Color(0.15f, 0.21f, 0.32f), 0.52f, 0.35f),
                ["TechCobalt"]      = MakeMat("Mat_Col_TechCobalt",      lit, new Color(0.16f, 0.44f, 0.82f), 0.64f, 0.25f),
                ["IndustrialAmber"] = MakeMat("Mat_Col_IndustrialAmber", lit, new Color(0.96f, 0.62f, 0.14f), 0.58f, 0.20f),
                ["RocketCrimson"]   = MakeMat("Mat_Col_RocketCrimson",   lit, new Color(0.92f, 0.26f, 0.22f), 0.64f, 0.18f),
                ["SolarPanelBlue"]  = MakeMat("Mat_Col_SolarBlue",       lit, new Color(0.09f, 0.28f, 0.64f), 0.82f, 0.40f),
                ["AlienFloraGreen"] = MakeMat("Mat_Col_AlienGreen",      lit, new Color(0.18f, 0.66f, 0.38f), 0.35f, 0.04f),

                // Parlayan (HDR Emissive) Enerji & Kristal Tonları
                ["GlowCyan"]        = MakeMat("Mat_Col_GlowCyan",        lit, new Color(0.15f, 0.92f, 1.00f), 0.88f, 0.10f, new Color(0.10f, 0.88f, 1.00f) * 2.4f),
                ["GlowEmerald"]     = MakeMat("Mat_Col_GlowEmerald",     lit, new Color(0.18f, 0.96f, 0.56f), 0.86f, 0.10f, new Color(0.14f, 0.92f, 0.50f) * 2.1f),
                ["GlowPlasma"]      = MakeMat("Mat_Col_GlowPlasma",      lit, new Color(1.00f, 0.48f, 0.12f), 0.85f, 0.10f, new Color(1.00f, 0.42f, 0.08f) * 2.5f),
                ["GlowGold"]        = MakeMat("Mat_Col_GlowGold",        lit, new Color(1.00f, 0.82f, 0.20f), 0.86f, 0.15f, new Color(1.00f, 0.76f, 0.14f) * 2.2f),
                ["GlowViolet"]      = MakeMat("Mat_Col_GlowViolet",      lit, new Color(0.76f, 0.30f, 1.00f), 0.88f, 0.10f, new Color(0.72f, 0.24f, 1.00f) * 2.3f),
            };

            return m;
        }

        public static void BuildRichColonyEnvironment(Scene scene, Dictionary<string, Material> m)
        {
            GameObject envRoot = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name.StartsWith("--- ENVIRONMENT"))
                {
                    envRoot = go;
                    break;
                }
            }
            if (envRoot == null)
            {
                envRoot = new GameObject("--- ENVIRONMENT (PLANET 01: RED DUST) ---");
            }

            // Eski çevre alt objelerini temizle (Planet_MainPlateau ismini PlanetManager için koruyacağız)
            for (int i = envRoot.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(envRoot.transform.GetChild(i).gameObject);
            }

            // 1. Alt Krater Katmanı + Ana Gezegen Platosu + Dış Kanyon Çemberi
            Part("Planet_LowerCrater", PrimitiveType.Cylinder, envRoot.transform, new Vector3(0f, -1.65f, 0f), Vector3.zero, new Vector3(46f, 1.0f, 46f), m["CraterDeep"]);
            GameObject mainPlateau = Part("Planet_MainPlateau", PrimitiveType.Cylinder, envRoot.transform, new Vector3(0f, -0.50f, 0f), Vector3.zero, new Vector3(28.5f, 0.50f, 28.5f), m["MarsPlateau"], keepCollider: true);
            Part("Planet_InnerSandRing", PrimitiveType.Cylinder, envRoot.transform, new Vector3(0f, 0.005f, 0f), Vector3.zero, new Vector3(19.5f, 0.01f, 19.5f), m["MarsSand"]);

            // 2. Merkez Komuta Üssü Platformu + Konseptteki Parlak Neon Camgöbeği Halka!
            var hubPadRoot = new GameObject("Colony_CentralHub_Visuals");
            hubPadRoot.transform.SetParent(envRoot.transform, false);

            Part("Colony_CentralPad", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(6.2f, 0.08f, 6.2f), m["SlateNavy"]);
            Part("Colony_OuterNeonRing", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(5.75f, 0.065f, 5.75f), m["GlowCyan"]);
            Part("Colony_MidDeck", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(5.30f, 0.07f, 5.30f), m["AlloySilver"]);
            Part("Colony_CentralCoreRing", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(3.55f, 0.07f, 3.55f), m["CeramicWhite"]);
            Part("Colony_InnerHoloRing", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.225f, 0f), Vector3.zero, new Vector3(2.35f, 0.045f, 2.35f), m["GlowCyan"]);
            Part("Colony_InnerPadCap", PrimitiveType.Cylinder, hubPadRoot.transform, new Vector3(0f, 0.235f, 0f), Vector3.zero, new Vector3(2.05f, 0.045f, 2.05f), m["SlateNavy"]);

            // Merkez Üs Çevresi 4 Işıklı Rehber Pilonu
            float[] beaconAngles = { 45f, 135f, 225f, 315f };
            for (int i = 0; i < beaconAngles.Length; i++)
            {
                float rad = beaconAngles[i] * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(Mathf.Cos(rad) * 2.75f, 0.14f, Mathf.Sin(rad) * 2.75f);
                Part($"HubBeaconBase_{i}", PrimitiveType.Cube, hubPadRoot.transform, bp + Vector3.up * 0.18f, new Vector3(0f, -beaconAngles[i], 0f), new Vector3(0.28f, 0.36f, 0.28f), m["TechCobalt"]);
                Part($"HubBeaconLight_{i}", PrimitiveType.Sphere, hubPadRoot.transform, bp + Vector3.up * 0.42f, Vector3.zero, new Vector3(0.20f, 0.20f, 0.20f), m["GlowGold"]);
            }

            // 3. Merkez Üssü 4 Ana İstasyona Bağlayan Işıklı Bilim-Kurgu Yürüyüş / Enerji Yolları
            BuildTechWalkway(envRoot.transform, "Walkway_ToRefinery",  Vector3.zero, new Vector3(-4.2f, 0f,  3.6f), m["SlateNavy"], m["GlowCyan"]);
            BuildTechWalkway(envRoot.transform, "Walkway_ToLaunchpad", Vector3.zero, new Vector3( 4.5f, 0f,  3.6f), m["SlateNavy"], m["GlowGold"]);
            BuildTechWalkway(envRoot.transform, "Walkway_ToMine01",    Vector3.zero, new Vector3(-6.2f, 0f, -4.5f), m["SlateNavy"], m["GlowCyan"]);
            BuildTechWalkway(envRoot.transform, "Walkway_ToMine02",    Vector3.zero, new Vector3( 6.2f, 0f, -4.5f), m["SlateNavy"], m["GlowViolet"]);

            // 4. Gezegen Çevresi Renkli Kaya Kütleleri, Kristal Damarları, Uzay Kaktüsleri, Kraterler ve Güneş Panelleri
            var propsRoot = new GameObject("Planet_ScenicProps");
            propsRoot.transform.SetParent(envRoot.transform, false);

            // Sol-Üst & Sağ-Üst & Güney Kanyon Kayaları + Parlayan Kristaller (Referans görseldeki gibi)
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3(-9.8f, 0f,  4.2f), 25f, 1.25f, m["CanyonRock"], m["GlowCyan"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3(10.2f, 0f,  3.4f), -35f, 1.20f, m["DarkBasalt"], m["GlowGold"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3(-9.5f, 0f, -2.2f), 65f, 1.05f, m["CanyonRock"], m["GlowCyan"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3( 9.8f, 0f, -2.0f), -50f, 1.10f, m["CanyonRock"], m["GlowViolet"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3( 0.0f, 0f,  9.8f), 12f, 1.30f, m["CanyonRock"], m["GlowPlasma"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3(-2.6f, 0f, -9.6f), -18f, 1.00f, m["DarkBasalt"], m["GlowEmerald"]);
            BuildMesaRockOutcrop(propsRoot.transform, new Vector3( 3.2f, 0f, -9.8f), 42f, 1.05f, m["CanyonRock"], m["GlowGold"]);

            // Uzay Çölü Kaktüsleri (Mor/Eflatun Çiçekli — referans görseldeki ikonik detay!)
            BuildAlienCactus(propsRoot.transform, new Vector3(-8.2f, 0f,  6.4f),  18f, 1.10f, m["AlienFloraGreen"], m["GlowViolet"]);
            BuildAlienCactus(propsRoot.transform, new Vector3( 8.4f, 0f,  6.2f), -28f, 1.05f, m["AlienFloraGreen"], m["GlowViolet"]);
            BuildAlienCactus(propsRoot.transform, new Vector3(-10.4f, 0f, -6.0f), 40f, 0.95f, m["AlienFloraGreen"], m["GlowCyan"]);
            BuildAlienCactus(propsRoot.transform, new Vector3( 10.2f, 0f, -6.2f), -15f, 1.00f, m["AlienFloraGreen"], m["GlowGold"]);

            // Güneş Enerjisi Panelleri (Koloni atmosferini zenginleştirir)
            BuildSolarArray(propsRoot.transform, new Vector3(-4.4f, 0f, 8.2f), 155f, m["AlloySilver"], m["SolarPanelBlue"], m["GlowCyan"]);
            BuildSolarArray(propsRoot.transform, new Vector3( 4.6f, 0f, 8.2f), 205f, m["AlloySilver"], m["SolarPanelBlue"], m["GlowCyan"]);

            // Yüzey Kraterleri (Düz, yürüyüşü engellemez)
            BuildFlatCrater(propsRoot.transform, new Vector3(-3.6f, 0.01f, -1.6f), 1.35f, m["CanyonRock"], m["CraterDeep"]);
            BuildFlatCrater(propsRoot.transform, new Vector3( 3.8f, 0.01f, -1.2f), 1.15f, m["CanyonRock"], m["CraterDeep"]);
            BuildFlatCrater(propsRoot.transform, new Vector3( 0.2f, 0.01f, -6.8f), 1.55f, m["CanyonRock"], m["CraterDeep"]);

            // Koloni sıcaklığını artıran hafif nokta ışıkları
            AddWarmColonyPointLight(envRoot.transform, "Hub_CyanGlowLight", new Vector3(0f, 1.8f, 0f), new Color(0.20f, 0.88f, 1.0f), 2.2f, 9f);
            AddWarmColonyPointLight(envRoot.transform, "Refinery_WarmLight", new Vector3(-4.2f, 2.2f, 3.6f), new Color(1.0f, 0.55f, 0.18f), 2.0f, 8f);
            AddWarmColonyPointLight(envRoot.transform, "Launchpad_RimLight", new Vector3(4.5f, 2.4f, 3.6f), new Color(1.0f, 0.78f, 0.28f), 1.8f, 8f);

            EditorUtility.SetDirty(mainPlateau);
        }

        public static void UpgradeColonyBuildingsInScene(Scene scene, Dictionary<string, Material> m)
        {
            // 1. DroneHub (Merkez Komuta Kulesi / Holo-Anten + BoxCollider dokunma desteği)
            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
            if (hub != null)
            {
                ClearVisualChildrenKeepComponents(hub.transform, keepNames: null);
                // Merkezde yürüyüşü kapatmamak için komuta kemeri üssün kuzey kenarında (z = +1.35) yükselir
                var archRoot = new GameObject("HubCommandArch");
                archRoot.transform.SetParent(hub.transform, false);
                archRoot.transform.localPosition = new Vector3(0f, 0.20f, 1.35f);

                Part("CommandPedestal", PrimitiveType.Cylinder, archRoot.transform, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(1.45f, 0.28f, 1.45f), m["TechCobalt"]);
                Part("CommandDome", PrimitiveType.Sphere, archRoot.transform, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(1.18f, 0.68f, 1.18f), m["CeramicWhite"]);
                Part("CommandVisorBand", PrimitiveType.Cylinder, archRoot.transform, new Vector3(0f, 0.64f, 0f), Vector3.zero, new Vector3(1.22f, 0.10f, 1.22f), m["GlowCyan"]);
                Part("RadarMast", PrimitiveType.Cylinder, archRoot.transform, new Vector3(0f, 1.18f, 0f), Vector3.zero, new Vector3(0.10f, 0.36f, 0.10f), m["AlloySilver"]);
                Part("RadarOrb", PrimitiveType.Sphere, archRoot.transform, new Vector3(0f, 1.56f, 0f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), m["GlowGold"]);

                EnsureBoxCollider(hub.gameObject, new Vector3(0f, 0.85f, 0.4f), new Vector3(3.6f, 1.7f, 3.6f));
                EditorUtility.SetDirty(hub.gameObject);
            }

            // 2. Maden İstasyonları (Mine 01: Turkuaz/Bakır Sondajı, Mine 02: Ametist-Altın Demir Sondajı)
            MiningStation[] mines = Object.FindObjectsByType<MiningStation>(FindObjectsSortMode.None);
            foreach (MiningStation mine in mines)
            {
                bool isSecondMine = mine.name.Contains("02") || mine.transform.position.x > 0f;
                RebuildMiningStationVisuals(mine, m, isSecondMine);
            }

            // 3. Rafineri İstasyonu (Plazma Fırını + Çift Baca + Enerji Tankları)
            RefineryStation refinery = Object.FindAnyObjectByType<RefineryStation>();
            if (refinery != null)
            {
                RebuildRefineryVisuals(refinery, m);
            }

            // 4. Kargo Roketi Rampası (Fırlatma Kulesi + 3 Kanatlı Kırmızı-Beyaz Bilim-Kurgu Roketi)
            LaunchpadStation launchpad = Object.FindAnyObjectByType<LaunchpadStation>();
            if (launchpad != null)
            {
                RebuildLaunchpadVisuals(launchpad, m);
            }

            // 5. Otonom Drone'ları daha canlı renklerle güncelle
            DroneController[] drones = Object.FindObjectsByType<DroneController>(FindObjectsSortMode.None);
            foreach (DroneController d in drones)
            {
                Transform vr = d.transform.Find("VisualRoot");
                if (vr != null)
                {
                    SetRendererMat(vr.Find("BodyShell"), m["CeramicWhite"]);
                    SetRendererMat(vr.Find("TopCap"), m["IndustrialAmber"]);
                    SetRendererMat(vr.Find("FrontEye"), m["GlowCyan"]);
                    SetRendererMat(vr.Find("CargoCrystal"), m["GlowEmerald"]);
                    SetRendererMat(vr.Find("MiningLaser"), m["GlowCyan"]);
                }
            }
        }

        public static void AttachAllWorldStatusBars(Sprite worldBarBg)
        {
            MiningStation[] mines = Object.FindObjectsByType<MiningStation>(FindObjectsSortMode.None);
            foreach (MiningStation mine in mines)
            {
                bool second = mine.name.Contains("02") || mine.transform.position.x > 0f;
                AttachSingleWorldBar(mine.transform, new Vector3(0f, 2.55f, 0f), worldBarBg, second ? "Demir Madeni" : "Bakır Madeni");
            }

            RefineryStation refSt = Object.FindAnyObjectByType<RefineryStation>();
            if (refSt != null)
            {
                AttachSingleWorldBar(refSt.transform, new Vector3(0f, 3.15f, 0f), worldBarBg, "Plazma Rafineri");
            }

            LaunchpadStation padSt = Object.FindAnyObjectByType<LaunchpadStation>();
            if (padSt != null)
            {
                AttachSingleWorldBar(padSt.transform, new Vector3(0f, 3.65f, 0f), worldBarBg, "Kargo Roketi");
            }

            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
            if (hub != null)
            {
                AttachSingleWorldBar(hub.transform, new Vector3(0f, 2.35f, 1.35f), worldBarBg, "Komuta & Hangar");
            }
        }

        private static void AttachSingleWorldBar(Transform stationRoot, Vector3 localOffset, Sprite bgSprite, string customTitle)
        {
            Transform existing = stationRoot.Find("WorldStatusBillboard");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var root = new GameObject("WorldStatusBillboard");
            root.transform.SetParent(stationRoot, false);
            root.transform.localPosition = localOffset;
            root.transform.localScale = Vector3.one * 0.0082f;

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(330f, 94f);

            var bgImg = root.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = bgSprite != null ? Color.white : new Color(0.05f, 0.11f, 0.20f, 0.90f);
            bgImg.raycastTarget = false;

            var hdrGo = new GameObject("HeaderText");
            hdrGo.transform.SetParent(root.transform, false);
            var hRt = hdrGo.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -10f);
            hRt.sizeDelta = new Vector2(-24f, 30f);
            var hdrTmp = hdrGo.AddComponent<TextMeshProUGUI>();
            hdrTmp.text = $"{customTitle} · Lv.1";
            hdrTmp.fontSize = 22f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.color = Color.white;
            hdrTmp.alignment = TextAlignmentOptions.Center;
            hdrTmp.textWrappingMode = TextWrappingModes.NoWrap;
            hdrTmp.raycastTarget = false;

            // Doluluk Barı Arka Planı + Dolgu
            var barTrack = new GameObject("BarTrack");
            barTrack.transform.SetParent(root.transform, false);
            var btRt = barTrack.AddComponent<RectTransform>();
            btRt.anchorMin = new Vector2(0f, 0.5f);
            btRt.anchorMax = new Vector2(1f, 0.5f);
            btRt.pivot = new Vector2(0.5f, 0.5f);
            btRt.anchoredPosition = new Vector2(0f, -3f);
            btRt.sizeDelta = new Vector2(-34f, 15f);
            var btImg = barTrack.AddComponent<Image>();
            btImg.color = new Color(0.03f, 0.07f, 0.14f, 0.95f);
            btImg.raycastTarget = false;

            var barFill = new GameObject("BarFill");
            barFill.transform.SetParent(barTrack.transform, false);
            var bfRt = barFill.AddComponent<RectTransform>();
            bfRt.anchorMin = Vector2.zero;
            bfRt.anchorMax = new Vector2(0.35f, 1f);
            bfRt.offsetMin = new Vector2(2f, 2f);
            bfRt.offsetMax = new Vector2(-2f, -2f);
            var bfImg = barFill.AddComponent<Image>();
            bfImg.color = new Color(0.18f, 0.88f, 1.00f, 1f);
            bfImg.raycastTarget = false;

            var stGo = new GameObject("StatusText");
            stGo.transform.SetParent(root.transform, false);
            var sRt = stGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 9f);
            sRt.sizeDelta = new Vector2(-20f, 24f);
            var stTmp = stGo.AddComponent<TextMeshProUGUI>();
            stTmp.text = "Hazır";
            stTmp.fontSize = 17f;
            stTmp.fontStyle = FontStyles.Bold;
            stTmp.color = new Color(0.72f, 0.94f, 1.00f, 1f);
            stTmp.alignment = TextAlignmentOptions.Center;
            stTmp.textWrappingMode = TextWrappingModes.NoWrap;
            stTmp.raycastTarget = false;

            var statusCtrl = root.AddComponent<BuildingWorldStatusUI>();
            statusCtrl.WireReferences(canvas, hdrTmp, stTmp, bfRt, bfImg, customTitle);
            EditorUtility.SetDirty(root);
        }

        private static void RebuildMiningStationVisuals(MiningStation mine, Dictionary<string, Material> m, bool amethystTheme)
        {
            Transform hover = mine.transform.Find("DroneHoverPoint");
            ClearVisualChildrenKeepComponents(mine.transform, hover != null ? new HashSet<string> { "DroneHoverPoint" } : null);
            if (hover == null)
            {
                var hp = new GameObject("DroneHoverPoint");
                hp.transform.SetParent(mine.transform, false);
                hp.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            }

            Material crystalMat = amethystTheme ? m["GlowViolet"] : m["GlowCyan"];
            Material rigColor = amethystTheme ? m["TechCobalt"] : m["IndustrialAmber"];

            // Çift katmanlı ışıklı endüstriyel platform
            Part("PadOuter", PrimitiveType.Cylinder, mine.transform, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(3.15f, 0.08f, 3.15f), m["SlateNavy"]);
            Part("PadNeonRim", PrimitiveType.Cylinder, mine.transform, new Vector3(0f, 0.11f, 0f), Vector3.zero, new Vector3(2.92f, 0.06f, 2.92f), crystalMat);
            Part("RockBed", PrimitiveType.Cylinder, mine.transform, new Vector3(-0.22f, 0.22f, 0.18f), new Vector3(0f, 22f, 0f), new Vector3(2.20f, 0.15f, 1.95f), amethystTheme ? m["DarkBasalt"] : m["CanyonRock"]);

            // Zengin 4'lü Parlayan Kristal Kümesi
            Part("Crystal_Tall", PrimitiveType.Cube, mine.transform, new Vector3(-0.52f, 0.98f, 0.28f), new Vector3(12f, 25f, -10f), new Vector3(0.44f, 1.65f, 0.44f), crystalMat);
            Part("Crystal_Mid",  PrimitiveType.Cube, mine.transform, new Vector3(-0.08f, 0.74f, 0.56f), new Vector3(-16f, 42f, 14f), new Vector3(0.35f, 1.18f, 0.35f), crystalMat);
            Part("Crystal_Side", PrimitiveType.Cube, mine.transform, new Vector3(-0.82f, 0.58f, -0.10f), new Vector3(18f, -20f, 22f), new Vector3(0.30f, 0.88f, 0.30f), amethystTheme ? m["GlowGold"] : m["GlowEmerald"]);

            // Endüstriyel Lazer Sondaj Kulesi
            Part("DrillChassis", PrimitiveType.Cube, mine.transform, new Vector3(0.52f, 0.58f, -0.36f), new Vector3(0f, -25f, 0f), new Vector3(1.02f, 0.76f, 0.92f), m["CeramicWhite"]);
            Part("DrillHood",    PrimitiveType.Cube, mine.transform, new Vector3(0.52f, 1.08f, -0.36f), new Vector3(0f, -25f, 0f), new Vector3(0.84f, 0.36f, 0.76f), rigColor);
            Part("DrillArm",     PrimitiveType.Cube, mine.transform, new Vector3(0.08f, 1.24f, -0.05f), new Vector3(22f, -35f, 0f), new Vector3(0.22f, 0.22f, 0.95f), m["AlloySilver"]);
            Part("LaserEmitter", PrimitiveType.Sphere, mine.transform, new Vector3(-0.22f, 1.06f, 0.18f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), m["GlowPlasma"]);
            Part("OreHopper",    PrimitiveType.Cylinder, mine.transform, new Vector3(0.88f, 0.52f, 0.22f), Vector3.zero, new Vector3(0.52f, 0.38f, 0.52f), m["TechCobalt"]);

            EnsureBoxCollider(mine.gameObject, new Vector3(0f, 0.9f, 0f), new Vector3(3.1f, 1.9f, 3.1f));
            EditorUtility.SetDirty(mine.gameObject);
        }

        private static void RebuildRefineryVisuals(RefineryStation refinery, Dictionary<string, Material> m)
        {
            Transform drop = refinery.transform.Find("DroneDropPoint");
            ClearVisualChildrenKeepComponents(refinery.transform, drop != null ? new HashSet<string> { "DroneDropPoint" } : null);
            if (drop == null)
            {
                var dp = new GameObject("DroneDropPoint");
                dp.transform.SetParent(refinery.transform, false);
                dp.transform.localPosition = new Vector3(0f, 2.95f, 0f);
            }

            // Taban ve Plazma Turuncu-Camgöbeği Çerçeve
            Part("RefineryPad", PrimitiveType.Cylinder, refinery.transform, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(4.05f, 0.10f, 4.05f), m["SlateNavy"]);
            Part("RefineryRim", PrimitiveType.Cylinder, refinery.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(3.82f, 0.07f, 3.82f), m["GlowCyan"]);

            // Ana İzabe Gövdesi + Kobalt Mavi Üst Zırh + Parlayan Erimiş Plazma Çekirdeği
            Part("SmelterBody", PrimitiveType.Cube, refinery.transform, new Vector3(0f, 0.88f, 0.05f), Vector3.zero, new Vector3(2.45f, 1.38f, 2.15f), m["CeramicWhite"]);
            Part("SmelterRoof", PrimitiveType.Cube, refinery.transform, new Vector3(0f, 1.66f, 0.05f), Vector3.zero, new Vector3(2.15f, 0.28f, 1.90f), m["TechCobalt"]);
            Part("PlasmaWindow", PrimitiveType.Cube, refinery.transform, new Vector3(0f, 0.82f, -1.02f), Vector3.zero, new Vector3(1.35f, 0.58f, 0.12f), m["GlowPlasma"]);
            Part("DroneDropPad", PrimitiveType.Cylinder, refinery.transform, new Vector3(0f, 1.88f, 0.15f), Vector3.zero, new Vector3(1.22f, 0.10f, 1.22f), m["SlateNavy"]);
            Part("DroneDropGlow", PrimitiveType.Cylinder, refinery.transform, new Vector3(0f, 1.96f, 0.15f), Vector3.zero, new Vector3(0.88f, 0.06f, 0.88f), m["GlowEmerald"]);

            // Çift Rafineri Bacası + Yan Basınç Tankı
            Part("Stack_L", PrimitiveType.Cylinder, refinery.transform, new Vector3(-0.85f, 1.55f, 0.68f), Vector3.zero, new Vector3(0.44f, 1.15f, 0.44f), m["AlloySilver"]);
            Part("Stack_L_Tip", PrimitiveType.Cylinder, refinery.transform, new Vector3(-0.85f, 2.55f, 0.68f), Vector3.zero, new Vector3(0.50f, 0.14f, 0.50f), m["IndustrialAmber"]);
            Part("Stack_R", PrimitiveType.Cylinder, refinery.transform, new Vector3( 0.85f, 1.42f, 0.68f), Vector3.zero, new Vector3(0.44f, 1.02f, 0.44f), m["AlloySilver"]);
            Part("Stack_R_Tip", PrimitiveType.Cylinder, refinery.transform, new Vector3( 0.85f, 2.30f, 0.68f), Vector3.zero, new Vector3(0.50f, 0.14f, 0.50f), m["IndustrialAmber"]);
            Part("SideTank", PrimitiveType.Cylinder, refinery.transform, new Vector3(1.38f, 0.72f, -0.20f), Vector3.zero, new Vector3(0.68f, 0.58f, 0.68f), m["IndustrialAmber"]);
            Part("SideTankBand", PrimitiveType.Cylinder, refinery.transform, new Vector3(1.38f, 0.78f, -0.20f), Vector3.zero, new Vector3(0.72f, 0.10f, 0.72f), m["GlowCyan"]);

            EnsureBoxCollider(refinery.gameObject, new Vector3(0f, 1.15f, 0f), new Vector3(3.8f, 2.3f, 3.8f));
            EditorUtility.SetDirty(refinery.gameObject);
        }

        private static void RebuildLaunchpadVisuals(LaunchpadStation launchpad, Dictionary<string, Material> m)
        {
            ClearVisualChildrenKeepComponents(launchpad.transform, keepNames: null);

            // Sekizgen Hissi Veren Ağır Kargo Fırlatma Platformu
            Part("PadBase", PrimitiveType.Cylinder, launchpad.transform, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(4.10f, 0.10f, 4.10f), m["SlateNavy"]);
            Part("PadHazardRing", PrimitiveType.Cylinder, launchpad.transform, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(3.85f, 0.06f, 3.85f), m["GlowGold"]);
            Part("BlastDeflector", PrimitiveType.Cylinder, launchpad.transform, new Vector3(0.18f, 0.20f, 0f), Vector3.zero, new Vector3(2.35f, 0.08f, 2.35f), m["DarkBasalt"]);

            // Kırmızı-Gümüş Fırlatma Kulesi (Gantry Tower) + Yakıt Kolu
            Part("GantryPillar", PrimitiveType.Cube, launchpad.transform, new Vector3(-1.22f, 1.62f, 0f), Vector3.zero, new Vector3(0.46f, 2.95f, 0.56f), m["RocketCrimson"]);
            Part("GantryStripe", PrimitiveType.Cube, launchpad.transform, new Vector3(-1.22f, 2.25f, 0f), Vector3.zero, new Vector3(0.50f, 0.30f, 0.60f), m["CeramicWhite"]);
            Part("UmbilicalArm", PrimitiveType.Cube, launchpad.transform, new Vector3(-0.68f, 2.35f, 0f), Vector3.zero, new Vector3(0.88f, 0.16f, 0.22f), m["AlloySilver"]);
            Part("GantryBeacon", PrimitiveType.Sphere, launchpad.transform, new Vector3(-1.22f, 3.22f, 0f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), m["GlowGold"]);

            // Hareketli 3D Kargo Roketi ("CargoRocket" — LaunchpadStation.rocketTransform referansı!)
            var rocket = new GameObject("CargoRocket");
            rocket.transform.SetParent(launchpad.transform, false);
            rocket.transform.localPosition = new Vector3(0.20f, 0.35f, 0f);

            Part("FuselageLower", PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(1.06f, 0.68f, 1.06f), m["CeramicWhite"]);
            Part("FuselageBand",  PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 1.42f, 0f), Vector3.zero, new Vector3(1.09f, 0.14f, 1.09f), m["RocketCrimson"]);
            Part("FuselageUpper", PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 1.88f, 0f), Vector3.zero, new Vector3(0.96f, 0.42f, 0.96f), m["CeramicWhite"]);
            Part("NoseCone",      PrimitiveType.Sphere,   rocket.transform, new Vector3(0f, 2.38f, 0f), Vector3.zero, new Vector3(0.94f, 1.05f, 0.94f), m["RocketCrimson"]);
            Part("CockpitWindow", PrimitiveType.Sphere,   rocket.transform, new Vector3(0f, 1.88f, -0.44f), Vector3.zero, new Vector3(0.36f, 0.36f, 0.18f), m["GlowCyan"]);
            Part("IonThruster",   PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.66f, 0.16f, 0.66f), m["GlowPlasma"]);

            // 3 Simetrik Roket Kanatçığı (Fins)
            for (int f = 0; f < 3; f++)
            {
                float ang = f * 120f;
                var finPivot = new GameObject($"RocketFin_{f}");
                finPivot.transform.SetParent(rocket.transform, false);
                finPivot.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                Part("FinWing", PrimitiveType.Cube, finPivot.transform, new Vector3(0.62f, 0.36f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.46f, 0.72f, 0.10f), m["RocketCrimson"]);
            }

            var so = new SerializedObject(launchpad);
            so.FindProperty("rocketTransform").objectReferenceValue = rocket.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureBoxCollider(launchpad.gameObject, new Vector3(0f, 1.4f, 0f), new Vector3(3.8f, 2.8f, 3.8f));
            EditorUtility.SetDirty(launchpad.gameObject);
        }

        private static void BuildTechWalkway(Transform parent, string name, Vector3 from, Vector3 to, Material deckMat, Material glowMat)
        {
            Vector3 flatFrom = new Vector3(from.x, 0.03f, from.z);
            Vector3 flatTo = new Vector3(to.x, 0.03f, to.z);
            Vector3 delta = flatTo - flatFrom;
            float dist = delta.magnitude;
            if (dist < 1f) return;

            Vector3 mid = (flatFrom + flatTo) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(mid, rot);

            Part("Deck", PrimitiveType.Cube, root.transform, Vector3.zero, Vector3.zero, new Vector3(0.92f, 0.04f, dist - 2.2f), deckMat);
            Part("GlowStripL", PrimitiveType.Cube, root.transform, new Vector3(-0.38f, 0.015f, 0f), Vector3.zero, new Vector3(0.06f, 0.04f, dist - 2.3f), glowMat);
            Part("GlowStripR", PrimitiveType.Cube, root.transform, new Vector3( 0.38f, 0.015f, 0f), Vector3.zero, new Vector3(0.06f, 0.04f, dist - 2.3f), glowMat);
        }

        private static void BuildMesaRockOutcrop(Transform parent, Vector3 pos, float yaw, float scale, Material rockMat, Material crystalMat)
        {
            var r = new GameObject("MesaCrystalOutcrop");
            r.transform.SetParent(parent, false);
            r.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            r.transform.localScale = Vector3.one * scale;

            Part("MesaMain", PrimitiveType.Cube, r.transform, new Vector3(0f, 0.65f, 0f), new Vector3(4f, 12f, -5f), new Vector3(1.85f, 1.35f, 1.55f), rockMat);
            Part("MesaStep", PrimitiveType.Cube, r.transform, new Vector3(0.85f, 0.38f, 0.35f), new Vector3(-5f, 28f, 6f), new Vector3(1.25f, 0.78f, 1.15f), rockMat);
            Part("ShardA", PrimitiveType.Cube, r.transform, new Vector3(-0.35f, 1.35f, 0.25f), new Vector3(16f, 20f, -18f), new Vector3(0.32f, 1.15f, 0.32f), crystalMat);
            Part("ShardB", PrimitiveType.Cube, r.transform, new Vector3(0.22f, 1.15f, -0.25f), new Vector3(-14f, -30f, 15f), new Vector3(0.24f, 0.85f, 0.24f), crystalMat);
        }

        private static void BuildAlienCactus(Transform parent, Vector3 pos, float yaw, float scale, Material greenMat, Material bloomMat)
        {
            var c = new GameObject("AlienSpaceCactus");
            c.transform.SetParent(parent, false);
            c.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            c.transform.localScale = Vector3.one * scale;

            Part("Trunk", PrimitiveType.Capsule, c.transform, new Vector3(0f, 0.78f, 0f), Vector3.zero, new Vector3(0.42f, 0.78f, 0.42f), greenMat);
            Part("ArmL", PrimitiveType.Capsule, c.transform, new Vector3(-0.36f, 0.88f, 0f), new Vector3(0f, 0f, 32f), new Vector3(0.26f, 0.42f, 0.26f), greenMat);
            Part("ArmR", PrimitiveType.Capsule, c.transform, new Vector3( 0.34f, 0.72f, 0f), new Vector3(0f, 0f, -34f), new Vector3(0.24f, 0.38f, 0.24f), greenMat);
            Part("CrystalBloom", PrimitiveType.Sphere, c.transform, new Vector3(0f, 1.56f, 0f), Vector3.zero, new Vector3(0.30f, 0.22f, 0.30f), bloomMat);
        }

        private static void BuildSolarArray(Transform parent, Vector3 pos, float yaw, Material frameMat, Material panelMat, Material glowMat)
        {
            var s = new GameObject("ColonySolarArray");
            s.transform.SetParent(parent, false);
            s.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            Part("Base", PrimitiveType.Cylinder, s.transform, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.95f, 0.08f, 0.95f), frameMat);
            Part("Mast", PrimitiveType.Cylinder, s.transform, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.16f, 0.48f, 0.16f), frameMat);
            Part("PanelFrame", PrimitiveType.Cube, s.transform, new Vector3(0f, 1.02f, 0f), new Vector3(28f, 0f, 0f), new Vector3(1.95f, 0.08f, 1.18f), frameMat);
            Part("SolarCells", PrimitiveType.Cube, s.transform, new Vector3(0f, 1.05f, 0.01f), new Vector3(28f, 0f, 0f), new Vector3(1.82f, 0.06f, 1.06f), panelMat);
            Part("PowerCore", PrimitiveType.Sphere, s.transform, new Vector3(0f, 0.28f, 0.32f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), glowMat);
        }

        private static void BuildFlatCrater(Transform parent, Vector3 pos, float radius, Material rimMat, Material floorMat)
        {
            var cr = new GameObject("MarsCrater");
            cr.transform.SetParent(parent, false);
            cr.transform.position = pos;

            Part("Rim", PrimitiveType.Cylinder, cr.transform, Vector3.zero, Vector3.zero, new Vector3(radius * 2f, 0.035f, radius * 2f), rimMat);
            Part("Pit", PrimitiveType.Cylinder, cr.transform, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(radius * 1.48f, 0.03f, radius * 1.48f), floorMat);
        }

        private static void AddWarmColonyPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var lGo = new GameObject(name);
            lGo.transform.SetParent(parent, false);
            lGo.transform.position = pos;
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void ClearVisualChildrenKeepComponents(Transform root, HashSet<string> keepNames)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform ch = root.GetChild(i);
                if (keepNames != null && keepNames.Contains(ch.name)) continue;
                Object.DestroyImmediate(ch.gameObject);
            }
        }

        private static void EnsureBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            col.isTrigger = false;
        }

        private static void SetRendererMat(Transform t, Material mat)
        {
            if (t == null || mat == null) return;
            var r = t.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;

            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;

            if (!keepCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            return go;
        }

        private static Material MakeMat(string name, Shader shader, Color baseCol, float smoothness, float metallic, Color? hdrEmission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (hdrEmission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", hdrEmission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            int idx = assetFolder.LastIndexOf('/');
            string parent = assetFolder.Substring(0, idx);
            string child = assetFolder.Substring(idx + 1);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}

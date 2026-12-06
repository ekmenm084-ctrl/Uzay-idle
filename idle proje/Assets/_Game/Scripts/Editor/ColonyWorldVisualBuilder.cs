using System.Collections.Generic;
using AstroCore.Buildings;
using AstroCore.Characters;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.Planets;
using AstroCore.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Referans görsellerle (Resim 1, 2, 3) birebir aynı modern & renkli içine girilebilir Koloni Üssünü
    /// (Kubbeli Sol Kanat, X-Kirişli Şimşek Enerji Kapısı, Çatı Drone İniş Pisti, 4 Şeffaf Cam Cevher Silosu,
    /// Konveyör Bantlar ve Kavisli Hologram Konsol) inşa eder.
    /// </summary>
    public static class ColonyWorldVisualBuilder
    {
        private const string MatDir = "Assets/_Game/Art/Materials/Colony3D";
        private const string TexDir = "Assets/_Game/Art/Textures/ColonyBase";

        // Ölçek Çarpanları: Yapılar, Üs İçeriği ve Öğeler 5x | Harita 20x (Geniş Yürünebilir Mars Alanı)
        public const float StructureScale = 5f;
        public const float MapScale = 20f;

        // Ana Üs Dünya Konumu ve Boyutları
        public static readonly Vector3 BaseWorldOrigin = new Vector3(0f, 0f, 1.40f * StructureScale);

        // Küre üzerindeki tüm dağlar, kanyonlar, kraterler ve madenlerin çakışmaması için 3D (x, y, z, yarıçap) kayıt listesi
        private static readonly List<Vector4> OccupiedSphereFeatures = new List<Vector4>(220);

        public static Dictionary<string, Material> EnsureColonyMaterials()
        {
            EnsureFolder("Assets/_Game/Art/Materials");
            EnsureFolder(MatDir);
            AssetDatabase.Refresh();

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = lit;
            Shader skyPano = Shader.Find("Skybox/Panoramic");

            Texture2D skyTex = ImportTexture($"{TexDir}/Tex_CosmicNebulaSky.png", srgb: true, clamp: false);
            Texture2D gateTex = ImportTexture($"{TexDir}/Tex_ForcefieldHexBolt.png", srgb: true, clamp: true);
            Texture2D holoTex = ImportTexture($"{TexDir}/Tex_HoloConsoleScreen.png", srgb: true, clamp: true);
            Texture2D softDiscTex = EnsureSoftParticleDiscTexture($"{TexDir}/Tex_SoftParticleDisc.asset");
            Shader spriteDefault = Shader.Find("Sprites/Default");
            if (spriteDefault == null) spriteDefault = unlit;

            var m = new Dictionary<string, Material>
            {
                // Mars Zemin & Kanyon Kaya Tonları (Resim 1, 2, 3 birebir sıcak terakota tonları)
                ["MarsPlateau"]     = MakeOpaque("Mat_Col_MarsPlateau",     lit, new Color(0.84f, 0.43f, 0.24f), 0.16f, 0.00f),
                ["MarsSand"]        = MakeOpaque("Mat_Col_MarsSand",        lit, new Color(0.88f, 0.48f, 0.28f), 0.14f, 0.00f),
                ["CanyonRock"]      = MakeOpaque("Mat_Col_CanyonRock",      lit, new Color(0.66f, 0.32f, 0.20f), 0.18f, 0.02f),
                ["CanyonShadow"]    = MakeOpaque("Mat_Col_CanyonShadow",    lit, new Color(0.45f, 0.22f, 0.17f), 0.15f, 0.04f),
                ["DarkBasalt"]      = MakeOpaque("Mat_Col_DarkBasalt",      lit, new Color(0.22f, 0.24f, 0.32f), 0.30f, 0.15f),
                ["CraterDeep"]      = MakeOpaque("Mat_Col_CraterDeep",      lit, new Color(0.68f, 0.33f, 0.19f), 0.12f, 0.00f),

                // Referans Üs Gövde Renkleri (İnci Beyazı, Kobalt-Periwinkle Mavi, Mandalina Turuncu, Arduvaz Gri-Mavi)
                ["CeramicWhite"]    = MakeOpaque("Mat_Col_CeramicWhite",    lit, new Color(0.91f, 0.94f, 0.99f), 0.62f, 0.08f),
                ["HabitatCobalt"]   = MakeOpaque("Mat_Col_HabitatCobalt",   lit, new Color(0.30f, 0.47f, 0.80f), 0.58f, 0.16f),
                ["HabitatOrange"]   = MakeOpaque("Mat_Col_HabitatOrange",   lit, new Color(0.94f, 0.50f, 0.22f), 0.56f, 0.12f),
                ["SlateTrim"]       = MakeOpaque("Mat_Col_SlateTrim",       lit, new Color(0.38f, 0.45f, 0.58f), 0.50f, 0.28f),
                ["HelipadDeck"]     = MakeOpaque("Mat_Col_HelipadDeck",     lit, new Color(0.47f, 0.51f, 0.64f), 0.56f, 0.25f),
                ["FloorTile"]       = MakeOpaque("Mat_Col_FloorTile",       lit, new Color(0.54f, 0.60f, 0.71f), 0.60f, 0.18f),
                ["WallInterior"]    = MakeOpaque("Mat_Col_WallInterior",    lit, new Color(0.46f, 0.54f, 0.66f), 0.52f, 0.22f),
                ["ConveyorBelt"]    = MakeOpaque("Mat_Col_ConveyorBelt",    lit, new Color(0.16f, 0.19f, 0.25f), 0.35f, 0.20f),
                ["AlloySilver"]     = MakeOpaque("Mat_Col_AlloySilver",     lit, new Color(0.68f, 0.74f, 0.84f), 0.66f, 0.42f),
                ["SlateNavy"]       = MakeOpaque("Mat_Col_SlateNavy",       lit, new Color(0.18f, 0.22f, 0.32f), 0.50f, 0.32f),
                ["RocketCrimson"]   = MakeOpaque("Mat_Col_RocketCrimson",   lit, new Color(0.92f, 0.28f, 0.22f), 0.64f, 0.18f),
                ["OreCopperRaw"]    = MakeOpaque("Mat_Col_OreCopperRaw",    lit, new Color(0.84f, 0.44f, 0.26f), 0.52f, 0.25f, new Color(0.55f, 0.20f, 0.06f)),

                // Parlayan Neon Işık & Kristal Materyalleri (Camgöbeği, Macenta-Pembe, Altın, Zümrüt, Ametist)
                ["GlowCyan"]        = MakeOpaque("Mat_Col_GlowCyan",        lit, new Color(0.22f, 0.96f, 1.00f), 0.90f, 0.08f, new Color(0.16f, 0.92f, 1.00f) * 2.5f),
                ["GlowMagenta"]     = MakeOpaque("Mat_Col_GlowMagenta",     lit, new Color(0.92f, 0.36f, 1.00f), 0.88f, 0.08f, new Color(0.88f, 0.28f, 1.00f) * 2.4f),
                ["GlowOrange"]      = MakeOpaque("Mat_Col_GlowOrange",      lit, new Color(1.00f, 0.56f, 0.16f), 0.86f, 0.08f, new Color(1.00f, 0.48f, 0.12f) * 2.3f),
                ["GlowGold"]        = MakeOpaque("Mat_Col_GlowGold",        lit, new Color(1.00f, 0.86f, 0.22f), 0.88f, 0.12f, new Color(1.00f, 0.80f, 0.15f) * 2.1f),
                ["GlowEmerald"]     = MakeOpaque("Mat_Col_GlowEmerald",     lit, new Color(0.20f, 0.98f, 0.62f), 0.88f, 0.08f, new Color(0.15f, 0.92f, 0.55f) * 2.1f),
                ["GlowViolet"]      = MakeOpaque("Mat_Col_GlowViolet",      lit, new Color(0.76f, 0.32f, 1.00f), 0.88f, 0.10f, new Color(0.70f, 0.24f, 0.98f) * 2.2f),

                // Şeffaf Cam Silo, Enerji Kapısı, Hologram Ekran ve Karakter VFX Materyalleri
                ["SiloGlass"]       = MakeTransparent("Mat_Col_SiloGlass",       lit,   new Color(0.32f, 0.90f, 0.98f, 0.28f), 0.95f, null, new Color(0.08f, 0.48f, 0.58f)),
                ["ForcefieldGate"]  = MakeTransparent("Mat_Col_ForcefieldGate",  unlit, new Color(0.55f, 0.96f, 1.00f, 0.62f), 0.90f, gateTex, new Color(0.25f, 0.88f, 1.00f)),
                ["HoloScreen"]      = MakeTransparent("Mat_Col_HoloScreen",      unlit, new Color(0.52f, 0.96f, 1.00f, 0.72f), 0.92f, holoTex, new Color(0.30f, 0.92f, 1.00f)),
                ["VfxParticleSoft"] = MakeSpriteParticleMat("Mat_Col_VfxParticleSoft", spriteDefault, softDiscTex),
                ["VfxPlasmaBeam"]   = MakeTransparent("Mat_Col_VfxPlasmaBeam",   unlit, new Color(0.45f, 0.98f, 1.00f, 0.94f), 0.95f, null, new Color(0.30f, 0.95f, 1.00f) * 2.8f),
            };

            if (skyPano != null && skyTex != null)
            {
                string skyPath = $"{MatDir}/Mat_Sky_CosmicNebulaPano.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyPano);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                skyMat.shader = skyPano;
                if (skyMat.HasProperty("_MainTex")) skyMat.SetTexture("_MainTex", skyTex);
                if (skyMat.HasProperty("_Tint")) skyMat.SetColor("_Tint", new Color(0.55f, 0.58f, 0.65f, 1f));
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.05f);
                EditorUtility.SetDirty(skyMat);
                m["CosmicSky"] = skyMat;
            }

            return m;
        }

        public static void BuildRichColonyEnvironment(Scene scene, Dictionary<string, Material> m)
        {
            Dictionary<string, Mesh> meshes = ColonyHabitatMeshBuilder.BuildOrLoadAllMeshes();

            // Gökyüzü ve Kamera Arka Planını Yıldızlı Kozmik Bulutsuya (Nebula) Bağla (Resim 1, 2, 3)
            if (m.TryGetValue("CosmicSky", out Material skyMat) && skyMat != null)
            {
                RenderSettings.skybox = skyMat;
                RenderSettings.fog = false;
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.clearFlags = CameraClearFlags.Skybox;
                }
            }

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

            for (int i = envRoot.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(envRoot.transform.GetChild(i).gameObject);
            }

            // 1. TAM KÜRE 3D MARS GEZEGENİ (Merkez: (0, -210, 0), Kuzey Kutbu: (0, 0, 0))
            // Referans görseldeki sıcak iki tonlu low-poly terakota yüzey tüm 360° küre boyunca kesintisiz devam eder!
            var globeGo = new GameObject("Planet_SphericalGlobe");
            globeGo.transform.SetParent(envRoot.transform, false);
            globeGo.transform.position = SphericalPlanetMath.PlanetCenter;
            globeGo.transform.rotation = Quaternion.identity;
            globeGo.transform.localScale = Vector3.one;

            var globeMf = globeGo.AddComponent<MeshFilter>();
            globeMf.sharedMesh = meshes["Planet_Sphere"];
            var globeMr = globeGo.AddComponent<MeshRenderer>();
            globeMr.sharedMaterials = new[] { m["MarsSand"], m["MarsPlateau"] };
            var globeMc = globeGo.AddComponent<MeshCollider>();
            globeMc.sharedMesh = meshes["Planet_Sphere"];

            OccupiedSphereFeatures.Clear();
            // Kuzey Kutbu Ana Üssü, Ön Avlu, Roket Rampası ve 2 Başlangıç Madeni için açıklık rezervasyonu
            OccupiedSphereFeatures.Add(new Vector4(BaseWorldOrigin.x, BaseWorldOrigin.y, BaseWorldOrigin.z, 38f));
            OccupiedSphereFeatures.Add(new Vector4(0f, 0f, -15f, 22f));
            Vector3 reservedPad = SphericalPlanetMath.ProjectToSurface(new Vector3(-42f, 0f, 18f));
            Vector3 reservedMine1 = SphericalPlanetMath.ProjectToSurface(new Vector3(-38f, 0f, -27f));
            Vector3 reservedMine2 = SphericalPlanetMath.ProjectToSurface(new Vector3( 37f, 0f, -28f));
            OccupiedSphereFeatures.Add(new Vector4(reservedPad.x, reservedPad.y, reservedPad.z, 21f));
            OccupiedSphereFeatures.Add(new Vector4(reservedMine1.x, reservedMine1.y, reservedMine1.z, 21f));
            OccupiedSphereFeatures.Add(new Vector4(reservedMine2.x, reservedMine2.y, reservedMine2.z, 21f));

            // 2. KÜRE YÜZEYİ KAYALIK KANYONLAR, SİVRİ DAĞLAR VE ÇARPMA KRATERLERİ (Referans Görsel Birebir Stili!)
            var landmarksRoot = new GameObject("SphericalPlanetLandmarks");
            landmarksRoot.transform.SetParent(envRoot.transform, false);

            Material[] mesaAndSpireMats = { m["CanyonRock"], m["CanyonShadow"] };
            Material[] craterMats = { m["CanyonRock"], m["CraterDeep"] };

            // 2a. Kuzey Kutbu Üs Çevresi Kadraj Kayalıkları ve Kraterleri (Başlangıç ekranında görselle 1:1 kompozisyon!)
            PlaceSphericalLandmark("CuratedMesa_NW",    meshes["Rock_SteppedMesa"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3(-66f, 0f,  56f)),  26f, 7.2f, mesaAndSpireMats, obstacleRadiusFactor: 2.05f, reserveFactor: 2.35f);
            PlaceSphericalLandmark("CuratedMesa_NE",    meshes["Rock_SteppedMesa"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3( 62f, 0f,  68f)), -32f, 7.5f, mesaAndSpireMats, obstacleRadiusFactor: 2.05f, reserveFactor: 2.35f);
            PlaceSphericalLandmark("CuratedSpire_NNW",  meshes["Rock_JaggedSpire"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3(-24f, 0f,  58f)),  18f, 5.8f, mesaAndSpireMats, obstacleRadiusFactor: 1.55f, reserveFactor: 1.95f);
            PlaceSphericalLandmark("CuratedSpire_E",    meshes["Rock_JaggedSpire"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3( 52f, 0f,  16f)), -42f, 5.4f, mesaAndSpireMats, obstacleRadiusFactor: 1.55f, reserveFactor: 1.95f);
            PlaceSphericalLandmark("CuratedMesa_SE",    meshes["Rock_SteppedMesa"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3( 60f, 0f, -34f)), -18f, 6.6f, mesaAndSpireMats, obstacleRadiusFactor: 2.05f, reserveFactor: 2.35f);
            PlaceSphericalLandmark("CuratedSpire_S",    meshes["Rock_JaggedSpire"],  landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3( -8f, 0f, -58f)),  12f, 5.5f, mesaAndSpireMats, obstacleRadiusFactor: 1.55f, reserveFactor: 1.95f);
            PlaceSphericalLandmark("CuratedCrater_W",   meshes["Rock_ImpactCrater"], landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3(-62f, 0f,   2f)),  15f, 5.2f, craterMats,       obstacleRadiusFactor: 0f,    reserveFactor: 2.15f);
            PlaceSphericalLandmark("CuratedCrater_ENE", meshes["Rock_ImpactCrater"], landmarksRoot.transform, SphericalPlanetMath.GetSurfaceNormal(new Vector3( 82f, 0f,  -6f)), -25f, 5.0f, craterMats,       obstacleRadiusFactor: 0f,    reserveFactor: 2.15f);

            // 2b. TÜM 360° KÜRE YÜZEYİ BOYUNCA RASTGELE KANYON KAYALARI, SİVRİ DAĞLAR VE KRATERLER (Kuzey -> Ekvator -> Güney Kutbu!)
            var envRng = new System.Random(System.Environment.TickCount ^ 0x5A3C91);

            for (int i = 0; i < 38; i++)
            {
                float scale = Mathf.Lerp(5.4f, 8.6f, (float)envRng.NextDouble());
                float reserveRadius = scale * 2.40f + 10f;
                if (TrySampleClearSphereDirection(envRng, reserveRadius, out Vector3 dir))
                {
                    PlaceSphericalLandmark($"SphereMesa_{i:00}", meshes["Rock_SteppedMesa"], landmarksRoot.transform, dir, (float)(envRng.NextDouble() * 360.0), scale, mesaAndSpireMats, obstacleRadiusFactor: 2.05f, reserveFactor: 2.40f);
                }
            }

            for (int i = 0; i < 44; i++)
            {
                float scale = Mathf.Lerp(4.8f, 7.8f, (float)envRng.NextDouble());
                float reserveRadius = scale * 1.95f + 9f;
                if (TrySampleClearSphereDirection(envRng, reserveRadius, out Vector3 dir))
                {
                    PlaceSphericalLandmark($"SphereSpire_{i:00}", meshes["Rock_JaggedSpire"], landmarksRoot.transform, dir, (float)(envRng.NextDouble() * 360.0), scale, mesaAndSpireMats, obstacleRadiusFactor: 1.55f, reserveFactor: 1.95f);
                }
            }

            for (int i = 0; i < 40; i++)
            {
                float scale = Mathf.Lerp(4.4f, 7.5f, (float)envRng.NextDouble());
                float reserveRadius = scale * 2.15f + 6f;
                if (TrySampleClearSphereDirection(envRng, reserveRadius, out Vector3 dir))
                {
                    PlaceSphericalLandmark($"SphereCrater_{i:00}", meshes["Rock_ImpactCrater"], landmarksRoot.transform, dir, (float)(envRng.NextDouble() * 360.0), scale, craterMats, obstacleRadiusFactor: 0f, reserveFactor: 2.15f);
                }
            }

            // 3. TÜM KÜRE YÜZEYİNDE ÇÖL ÇAKIL KÜMELERİ, KÖŞELİ TAŞLAR VE PARLAYAN KRİSTAL ÖBEKLERİ
            var propsRoot = new GameObject("SphericalDesertDetails");
            propsRoot.transform.SetParent(envRoot.transform, false);

            // Üs avlusu yakınındaki parlayan kristal öbekleri ve çakıl taşları
            BuildSphericalCrystalPatch(propsRoot.transform, meshes["CrystalChunk"], SphericalPlanetMath.GetSurfaceNormal(new Vector3(-2.65f * StructureScale, 0f, -1.55f * StructureScale)), 1.00f * StructureScale, m["GlowGold"], m["GlowOrange"]);
            BuildSphericalCrystalPatch(propsRoot.transform, meshes["CrystalChunk"], SphericalPlanetMath.GetSurfaceNormal(new Vector3( 4.15f * StructureScale, 0f, -0.55f * StructureScale)), 0.95f * StructureScale, m["GlowGold"], m["GlowMagenta"]);
            BuildSphericalCrystalPatch(propsRoot.transform, meshes["CrystalChunk"], SphericalPlanetMath.GetSurfaceNormal(new Vector3(-4.55f * StructureScale, 0f,  1.20f * StructureScale)), 0.85f * StructureScale, m["GlowViolet"], m["GlowOrange"]);

            BuildSphericalGravelCluster(propsRoot.transform, "CourtyardGravel_A", meshes["Rock_AngularBoulder"], SphericalPlanetMath.GetSurfaceNormal(new Vector3(-16f, 0f, -10f)), envRng, m["CanyonRock"], m["CanyonShadow"]);
            BuildSphericalGravelCluster(propsRoot.transform, "CourtyardGravel_B", meshes["Rock_AngularBoulder"], SphericalPlanetMath.GetSurfaceNormal(new Vector3( 18f, 0f, -26f)), envRng, m["CanyonRock"], m["CanyonShadow"]);
            BuildSphericalGravelCluster(propsRoot.transform, "CourtyardGravel_C", meshes["Rock_AngularBoulder"], SphericalPlanetMath.GetSurfaceNormal(new Vector3(-28f, 0f,  28f)), envRng, m["CanyonRock"], m["CanyonShadow"]);

            Material[] patchPrimaries = { m["GlowCyan"], m["GlowGold"], m["GlowViolet"], m["GlowEmerald"] };
            Material[] patchAccents = { m["GlowOrange"], m["GlowMagenta"], m["GlowCyan"] };

            for (int k = 0; k < 96; k++)
            {
                Vector3 dir = SampleRandomUnitSphere(envRng);
                Vector3 surfPos = SphericalPlanetMath.GetSurfacePointFromNormal(dir, 0f);
                // Yalnızca Ana Koloni Üssü iç zemininden uzak tut
                if (Vector3.Distance(surfPos, BaseWorldOrigin) < 34f) continue;

                if (k % 4 == 0)
                {
                    BuildSphericalCrystalPatch(
                        propsRoot.transform,
                        meshes["CrystalChunk"],
                        dir,
                        Mathf.Lerp(0.75f, 1.30f, (float)envRng.NextDouble()) * StructureScale,
                        patchPrimaries[k % patchPrimaries.Length],
                        patchAccents[k % patchAccents.Length]);
                }
                else
                {
                    BuildSphericalGravelCluster(
                        propsRoot.transform,
                        $"SphereGravel_{k:00}",
                        meshes["Rock_AngularBoulder"],
                        dir,
                        envRng,
                        m["CanyonRock"],
                        m["CanyonShadow"]);
                }
            }

            EditorUtility.SetDirty(globeGo);
        }

        public static void UpgradeColonyBuildingsInScene(Scene scene, Dictionary<string, Material> m)
        {
            Dictionary<string, Mesh> meshes = ColonyHabitatMeshBuilder.BuildOrLoadAllMeshes();

            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
            RefineryStation refinery = Object.FindAnyObjectByType<RefineryStation>();
            LaunchpadStation launchpad = Object.FindAnyObjectByType<LaunchpadStation>();
            MiningStation[] mines = Object.FindObjectsByType<MiningStation>();

            // 1. ANA İÇİNE GİRİLEBİLİR MODERN ÜS (Resim 1, 2 ve 3 ile Birebir!)
            BuildWalkInColonyBase(scene, m, meshes, hub, refinery);

            // 2. Dış Sahadaki 2 Ana Maden + Haritanın Çeşitli Yerlerine Rastgele Dağıtılmış 10 Gerçekçi Maden (Toplam 12 Maden, 5x Ölçek)
            Transform colonyRoot = hub != null && hub.transform.parent != null
                ? hub.transform.parent
                : GameObject.Find("--- COLONY BUILDINGS & DRONES ---")?.transform;

            // Eski ekstra rastgele madenleri temizle (01 ve 02 korunur, 03..12 taze rastgele konumlarla kurulur)
            var coreMines = new List<MiningStation>();
            foreach (MiningStation existingMine in mines)
            {
                if (existingMine == null) continue;
                if (existingMine.name == "MiningStation_01_Copper" || existingMine.name == "MiningStation_02_Iron")
                {
                    coreMines.Add(existingMine);
                }
                else
                {
                    Object.DestroyImmediate(existingMine.gameObject);
                }
            }

            BuildingConfigSO miningCfg = AssetDatabase.LoadAssetAtPath<BuildingConfigSO>("Assets/_Game/Data/Buildings/Building_MiningStation.asset");
            ResourceDefinitionSO copperRes = AssetDatabase.LoadAssetAtPath<ResourceDefinitionSO>("Assets/_Game/Data/Resources/Ore_Copper.asset");
            ResourceDefinitionSO ironRes = AssetDatabase.LoadAssetAtPath<ResourceDefinitionSO>("Assets/_Game/Data/Resources/Ore_Iron.asset");
            ResourceDefinitionSO sulfurRes = AssetDatabase.LoadAssetAtPath<ResourceDefinitionSO>("Assets/_Game/Data/Resources/Ore_Sulfur.asset");
            ResourceDefinitionSO[] orePool = { copperRes, ironRes, sulfurRes };

            var allActiveMines = new List<MiningStation>(24);

            foreach (MiningStation mine in coreMines)
            {
                bool second = mine.name.Contains("02") || mine.transform.position.x > 0f;
                Vector3 rawSpot = (second ? new Vector3(7.4f, 0f, -5.6f) : new Vector3(-7.6f, 0f, -5.4f)) * StructureScale;
                Vector3 surfNormal = SphericalPlanetMath.GetSurfaceNormal(rawSpot);
                mine.transform.position = SphericalPlanetMath.GetSurfacePointFromNormal(surfNormal, -0.18f);
                mine.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(surfNormal, second ? -24f : 24f);
                mine.transform.localScale = Vector3.one * StructureScale;
                RebuildMiningStationVisuals(mine, m, meshes, second ? 1 : 0);
                allActiveMines.Add(mine);
            }

            // Küre yüzeyinin her yarımküresine (Kuzey, Ekvator, Güney Kutbu) rastgele dağılmış 22 gerçekçi maden kuyusu (Toplam 24 Maden!)
            var mineRng = new System.Random(System.Environment.TickCount ^ 0x2F71D3);
            const int extraMineCount = 22;
            for (int idx = 0; idx < extraMineCount; idx++)
            {
                if (!TrySampleClearSphereDirection(mineRng, featureRadius: 25f, out Vector3 mineDir))
                {
                    continue;
                }

                Vector3 spawnPos = SphericalPlanetMath.GetSurfacePointFromNormal(mineDir, -0.18f);
                OccupiedSphereFeatures.Add(new Vector4(spawnPos.x, spawnPos.y, spawnPos.z, 28f));

                int variant = idx % 3; // 0: Bakır, 1: Demir, 2: Sülfür
                ResourceDefinitionSO res = orePool[variant] != null ? orePool[variant] : copperRes;
                string suffix = variant == 0 ? "Copper" : (variant == 1 ? "Iron" : "Sulfur");

                var mineGo = new GameObject($"MiningStation_{idx + 3:00}_{suffix}");
                if (colonyRoot != null) mineGo.transform.SetParent(colonyRoot, false);
                mineGo.transform.position = spawnPos;
                mineGo.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(mineDir, (float)(mineRng.NextDouble() * 360.0));
                mineGo.transform.localScale = Vector3.one * StructureScale;

                var newMine = mineGo.AddComponent<MiningStation>();
                mineGo.AddComponent<Mining.OreVeinDepletion>();

                RebuildMiningStationVisuals(newMine, m, meshes, variant);

                var mSo = new SerializedObject(newMine);
                mSo.FindProperty("config").objectReferenceValue = miningCfg;
                mSo.FindProperty("resourceDefinition").objectReferenceValue = res;
                mSo.FindProperty("level").intValue = 1;
                mSo.FindProperty("isUnlocked").boolValue = true;
                mSo.FindProperty("droneHoverPoint").objectReferenceValue = mineGo.transform.Find("DroneHoverPoint");
                mSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(newMine);

                allActiveMines.Add(newMine);
            }

            if (hub != null)
            {
                var hSo = new SerializedObject(hub);
                SerializedProperty listProp = hSo.FindProperty("miningStations");
                listProp.arraySize = allActiveMines.Count;
                for (int i = 0; i < allActiveMines.Count; i++)
                {
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = allActiveMines[i];
                }
                hSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hub);
            }

            if (launchpad != null)
            {
                Vector3 rawPad = new Vector3(-8.4f, 0f, 3.6f) * StructureScale;
                Vector3 padNormal = SphericalPlanetMath.GetSurfaceNormal(rawPad);
                launchpad.transform.position = SphericalPlanetMath.GetSurfacePointFromNormal(padNormal, -0.16f);
                launchpad.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(padNormal, 0f);
                launchpad.transform.localScale = Vector3.one * StructureScale;
                RebuildLaunchpadVisuals(launchpad, m, meshes);
            }

            // 3. Başlangıçta Otonom Dronelar Kaldırılır (Oyuncu ilerledikçe Hangar'dan drone üretebilir)
            DroneController[] drones = Object.FindObjectsByType<DroneController>();
            for (int i = 0; i < drones.Length; i++)
            {
                if (drones[i] != null)
                {
                    Object.DestroyImmediate(drones[i].gameObject);
                }
            }
            if (hub != null)
            {
                var hSo = new SerializedObject(hub);
                SerializedProperty dronesProp = hSo.FindProperty("activeDrones");
                if (dronesProp != null) dronesProp.arraySize = 0;
                hSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hub);
            }
        }

        private static void BuildWalkInColonyBase(
            Scene scene,
            Dictionary<string, Material> m,
            Dictionary<string, Mesh> meshes,
            DroneHub hub,
            RefineryStation refinery)
        {
            GameObject colonyRoot = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "--- COLONY BUILDINGS & DRONES ---")
                {
                    colonyRoot = go;
                    break;
                }
            }
            if (colonyRoot == null) colonyRoot = new GameObject("--- COLONY BUILDINGS & DRONES ---");

            Transform oldBase = colonyRoot.transform.Find("ColonyHabitatBase");
            if (oldBase != null) Object.DestroyImmediate(oldBase.gameObject);

            var baseGo = new GameObject("ColonyHabitatBase");
            baseGo.transform.SetParent(colonyRoot.transform, false);
            baseGo.transform.position = BaseWorldOrigin;
            baseGo.transform.localScale = Vector3.one * StructureScale;

            var baseCtrl = baseGo.AddComponent<ColonyBaseController>();

            // =========================================================================
            // A. İÇ MEKAN VE KESİT (CUTAWAY) BÖLÜMÜ — RESİM 3 İLE BİREBİR AYNI!
            // =========================================================================
            var interiorRoot = new GameObject("InteriorRoomRoot");
            interiorRoot.transform.SetParent(baseGo.transform, false);

            // 1. Modüler İç Zemin + Çevre Neon Camgöbeği Şerit + Silo Çevresi Neon Çizgi
            MeshPart("FloorSlab", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(0f, 0.08f, 0.55f), Vector3.zero, new Vector3(7.90f, 0.16f, 6.35f), m["SlateTrim"]);
            MeshPart("FloorTiles", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(0f, 0.15f, 0.55f), Vector3.zero, new Vector3(7.46f, 0.06f, 5.92f), m["FloorTile"]);

            // Çevreleyen parlak camgöbeği zemin konturu (Resim 3!)
            MeshPart("FloorNeon_N", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(0f, 0.175f, 3.44f), Vector3.zero, new Vector3(7.36f, 0.03f, 0.09f), m["GlowCyan"]);
            MeshPart("FloorNeon_E", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(3.66f, 0.175f, 0.55f), Vector3.zero, new Vector3(0.09f, 0.03f, 5.82f), m["GlowCyan"]);
            MeshPart("FloorNeon_W", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(-3.66f, 0.175f, 0.55f), Vector3.zero, new Vector3(0.09f, 0.03f, 5.82f), m["GlowCyan"]);
            MeshPart("FloorNeon_SL", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3(-2.52f, 0.175f, -2.34f), Vector3.zero, new Vector3(2.32f, 0.03f, 0.09f), m["GlowCyan"]);
            MeshPart("FloorNeon_SR", meshes["BevelBox_Flat"], interiorRoot.transform, new Vector3( 2.28f, 0.175f, -2.34f), Vector3.zero, new Vector3(2.80f, 0.03f, 0.09f), m["GlowCyan"]);

            // Kesit (Cutaway) modunda görünen alçak beyaz ön bordür duvarları + Arka duvarlar (Dışarıdayken gizlenir ki Kubbe silüeti 1:1 temiz kalsın!)
            var cutawayWallsOnly = new GameObject("InteriorCutawayWallsGroup");
            cutawayWallsOnly.transform.SetParent(interiorRoot.transform, false);

            MeshPart("CutawayCurb_SL", meshes["BevelBox_Unit"], cutawayWallsOnly.transform, new Vector3(-2.62f, 0.28f, -2.48f), Vector3.zero, new Vector3(2.45f, 0.34f, 0.34f), m["CeramicWhite"]);
            MeshPart("CutawayCurb_SR", meshes["BevelBox_Unit"], cutawayWallsOnly.transform, new Vector3( 2.38f, 0.28f, -2.48f), Vector3.zero, new Vector3(2.95f, 0.34f, 0.34f), m["CeramicWhite"]);
            MeshPart("CutawayCurb_W_Front", meshes["BevelBox_Unit"], cutawayWallsOnly.transform, new Vector3(-3.82f, 0.28f, -1.55f), Vector3.zero, new Vector3(0.34f, 0.34f, 1.95f), m["CeramicWhite"]);

            // 2. Uzun Kesit Arka Duvarlar (+Z Kuzey Duvarı ve +X Doğu Duvarı — Resim 3'te tam boy durur!)
            BuildInteriorBackWalls(cutawayWallsOnly.transform, meshes, m);
            cutawayWallsOnly.SetActive(false);

            // 3. Sol-Ön Kemerli Yan Kapı Bölmesi (Hem Resim 2 dışta hem Resim 3 kesitte sol önde durur!)
            BuildLeftSideBulkheadHatch(interiorRoot.transform, meshes, m, new Vector3(-3.82f, 0f, 0.25f));

            // 4. MERKEZ 4'LÜ ŞEFFAF CAM CEVHER DEPOLAMA SİLOLARI (2x2 Cluster — Resim 3'ün Kalbi!)
            var siloClusterRoot = new GameObject("CentralGlassSilos");
            siloClusterRoot.transform.SetParent(interiorRoot.transform, false);
            siloClusterRoot.transform.localPosition = new Vector3(-0.32f, 0.18f, 0.88f);
            // 1. Şahıs crosshair etkileşimi için temiz collider
            EnsureBoxCollider(siloClusterRoot, new Vector3(0f, 1.15f, 0f), new Vector3(3.35f, 2.35f, 3.35f));

            MeshPart("SiloPadBase", meshes["BevelBox_Flat"], siloClusterRoot.transform, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(3.35f, 0.09f, 3.35f), m["SlateTrim"]);
            MeshPart("SiloPadRing", meshes["Torus_Outer"], siloClusterRoot.transform, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(1.02f, 0.6f, 1.02f), m["GlowCyan"]);

            Vector3[] siloOffsets =
            {
                new Vector3(-0.74f, 0.08f, -0.74f), // Sol-Ön: Bakır / Ham Kızıl Cevher
                new Vector3( 0.74f, 0.08f, -0.74f), // Sağ-Ön: Parlayan Altın Kristal
                new Vector3(-0.74f, 0.08f,  0.74f), // Sol-Arka: Turkuaz / Zümrüt Kristal
                new Vector3( 0.74f, 0.08f,  0.74f), // Sağ-Arka: Ametist / Yakut Kristal
            };
            Material[] pilePrimaryMats = { m["OreCopperRaw"], m["GlowGold"], m["GlowEmerald"], m["GlowViolet"] };
            Material[] pileAccentMats  = { m["GlowOrange"],   m["GlowOrange"], m["GlowCyan"],   m["GlowMagenta"] };

            var orePiles = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                orePiles[i] = BuildSingleGlassSilo(
                    siloClusterRoot.transform,
                    $"GlassSilo_{i + 1}",
                    siloOffsets[i],
                    meshes,
                    m,
                    pilePrimaryMats[i],
                    pileAccentMats[i]);
            }

            // 5. İki Hareketli Konveyör Bandı (Sol-Ön Giriş Bandı & Sağ-Arka Çıkış Bandı — Resim 3!)
            Transform[] convIn = BuildConveyorBelt(
                interiorRoot.transform, "Conveyor_Intake",
                new Vector3(-2.35f, 0.18f, -0.05f), 90f,
                meshes, m, m["OreCopperRaw"], m["GlowGold"]);

            Transform[] convOut = BuildConveyorBelt(
                interiorRoot.transform, "Conveyor_Output",
                new Vector3(1.38f, 0.18f, 1.95f), 0f,
                meshes, m, m["GlowGold"], m["GlowCyan"]);

            // 6. Sağ-Ön Kavisli Hologram Komuta ve Depo Konsolu (Resim 3'te karakterin başında durduğu konsol!)
            var consoleRoot = new GameObject("HoloCommandConsole");
            consoleRoot.transform.SetParent(interiorRoot.transform, false);
            consoleRoot.transform.localPosition = new Vector3(1.05f, 0.18f, -0.45f);
            consoleRoot.transform.localRotation = Quaternion.Euler(0f, 140f, 0f);

            MeshPart("ConsoleDesk", meshes["CurvedDesk"], consoleRoot.transform, Vector3.zero, Vector3.zero, Vector3.one, m["CeramicWhite"]);
            MeshPart("ConsoleBaseTrim", meshes["CurvedDesk"], consoleRoot.transform, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(0.98f, 0.32f, 0.98f), m["SlateTrim"]);
            MeshPart("HoloCurvedDisplay", meshes["CurvedHoloScreen"], consoleRoot.transform, new Vector3(0f, 0.78f, 0f), Vector3.zero, Vector3.one, m["HoloScreen"]);

            var consoleStandSpot = new GameObject("ConsoleStandAnchor");
            consoleStandSpot.transform.SetParent(interiorRoot.transform, false);
            consoleStandSpot.transform.localPosition = new Vector3(2.15f, 0.18f, -1.45f);

            // İç mekan aydınlatması (5x iç mekan hacmini tam aydınlatacak menzil)
            AddPointLight(interiorRoot.transform, "SiloCyanInteriorLight", new Vector3(-0.3f, 1.8f, 0.7f), new Color(0.25f, 0.92f, 1.0f), 2.8f, 7.5f * StructureScale);
            AddPointLight(interiorRoot.transform, "ConsoleHoloLight", new Vector3(1.8f, 1.3f, -1.1f), new Color(0.30f, 0.90f, 1.0f), 1.8f, 5.0f * StructureScale);

            // İç mekan ön giriş holü doğma noktası ve ışıklı Çıkış Paspası (1x karakter ayak hizasıyla sıfır gömülme)
            var insideFoyerSpot = new GameObject("DoorwayInsideSpawn");
            insideFoyerSpot.transform.SetParent(interiorRoot.transform, false);
            insideFoyerSpot.transform.localPosition = new Vector3(-0.15f, 0.18f, -1.25f);

            var exitPadGo = new GameObject("InteriorExitPadTrigger");
            exitPadGo.transform.SetParent(interiorRoot.transform, false);
            exitPadGo.transform.localPosition = new Vector3(-0.20f, 0.181f, -2.05f);
            MeshPart("ExitPadPlate", meshes["BevelBox_Flat"], exitPadGo.transform, Vector3.zero, Vector3.zero, new Vector3(2.10f, 0.008f, 0.56f), m["SlateNavy"]);
            MeshPart("ExitPadGlow", meshes["BevelBox_Flat"], exitPadGo.transform, new Vector3(0f, 0.004f, 0f), Vector3.zero, new Vector3(1.86f, 0.006f, 0.14f), m["GlowOrange"]);
            EnsureBoxCollider(exitPadGo, Vector3.zero, new Vector3(2.2f, 0.4f, 0.8f));

            // Dış kapı önü parlak Camgöbeği Giriş Platformu (Her zaman görünür, tıklanabilir!)
            var outsidePadGo = new GameObject("DoorEntryPadTrigger");
            outsidePadGo.transform.SetParent(baseGo.transform, false);
            outsidePadGo.transform.localPosition = new Vector3(-0.20f, 0.025f, -3.28f);
            MeshPart("EntryPadBase", meshes["BevelBox_Flat"], outsidePadGo.transform, Vector3.zero, Vector3.zero, new Vector3(2.65f, 0.06f, 1.05f), m["SlateTrim"]);
            MeshPart("EntryPadNeonRim", meshes["BevelBox_Flat"], outsidePadGo.transform, new Vector3(0f, 0.035f, 0f), Vector3.zero, new Vector3(2.38f, 0.03f, 0.78f), m["GlowCyan"]);
            MeshPart("EntryPadCore", meshes["BevelBox_Flat"], outsidePadGo.transform, new Vector3(0f, 0.042f, 0f), Vector3.zero, new Vector3(2.14f, 0.03f, 0.56f), m["SlateNavy"]);
            EnsureBoxCollider(outsidePadGo, new Vector3(0f, 0.25f, 0f), new Vector3(2.75f, 0.6f, 1.2f));

            // =========================================================================
            // B. DIŞ KABUK: KUBBELİ SOL KANAT + SAĞ KARGO KANADI + ÇATI DRONE PİSTİ + ÖN X-ŞİMŞEK KAPISI (RESİM 1 & 2!)
            // =========================================================================
            var exteriorShell = new GameObject("ExteriorCutawayShell");
            exteriorShell.transform.SetParent(baseGo.transform, false);

            BuildExteriorDomedHabitatAndHelipad(exteriorShell.transform, meshes, m);

            BuildFrontAirlockPortal(
                exteriorShell.transform,
                new Vector3(-0.20f, 0f, -2.62f),
                meshes,
                m,
                out Transform doorLeftWing,
                out Transform doorRightWing,
                out _);

            // Çatı Drone İniş Noktası (ExteriorCutawayShell dışında tutulur ki oyuncu içerideyken de dronelar çatıya inmeye devam etsin!)
            var helipadDropAnchor = new GameObject("RooftopHelipadDropPoint");
            helipadDropAnchor.transform.SetParent(baseGo.transform, false);
            helipadDropAnchor.transform.localPosition = new Vector3(1.92f, 3.28f, 0.55f);

            // Dış tıklama için temiz BoxCollider
            var clickCol = baseGo.AddComponent<BoxCollider>();
            clickCol.center = new Vector3(0f, 1.45f, 0.55f);
            clickCol.size = new Vector3(7.8f, 2.9f, 6.4f);

            // DroneHub ve RefineryStation'ı bu Ana Üsse bağla!
            if (refinery != null)
            {
                ClearChildren(refinery.transform);
                refinery.transform.position = BaseWorldOrigin;
                refinery.transform.localScale = Vector3.one * StructureScale;
                var rSo = new SerializedObject(refinery);
                rSo.FindProperty("droneDropPoint").objectReferenceValue = helipadDropAnchor.transform;
                rSo.ApplyModifiedPropertiesWithoutUndo();
                EnsureTriggerlessBounds(refinery.gameObject);
                EditorUtility.SetDirty(refinery);
            }

            if (hub != null)
            {
                // ColonyHeroSpawnPoint hub altında olabilir; onu koru veya sahne köküne taşı
                Transform heroSpawn = hub.transform.Find("ColonyHeroSpawnPoint");
                if (heroSpawn != null) heroSpawn.SetParent(colonyRoot.transform, true);

                ClearChildren(hub.transform);
                // HubHoverPosition = hub.position + up*12.5 -> tam 5x çatı pistinin üstü!
                hub.transform.position = BaseWorldOrigin + new Vector3(1.92f, 0.95f, 0.55f) * StructureScale;
                hub.transform.localScale = Vector3.one * StructureScale;
                EnsureTriggerlessBounds(hub.gameObject);
                EditorUtility.SetDirty(hub);
            }

            baseCtrl.WireReferences(
                exteriorShell,
                cutawayWallsOnly,
                doorLeftWing,
                doorRightWing,
                outsidePadGo.transform,
                insideFoyerSpot.transform,
                consoleStandSpot.transform,
                siloClusterRoot.transform,
                helipadDropAnchor.transform,
                orePiles,
                convIn,
                convOut,
                refinery);

            EditorUtility.SetDirty(baseGo);
        }

        private static void BuildExteriorDomedHabitatAndHelipad(Transform parent, Dictionary<string, Mesh> meshes, Dictionary<string, Material> m)
        {
            // 1. SOL KANAT: Yuvarlatılmış İnci-Beyaz Alt Gövde + Kobalt Kaburgalar + Turuncu Kapaklar + Kubbe (Resim 1 & 2!)
            var domeWing = new GameObject("LeftDomedHabitatWing");
            domeWing.transform.SetParent(parent, false);
            domeWing.transform.localPosition = new Vector3(-1.35f, 0f, 0.45f);

            // Alt silindirik/sekizgen gövde
            Prim("LowerBaseCollar", PrimitiveType.Cylinder, domeWing.transform, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(5.45f, 0.22f, 5.45f), m["SlateTrim"]);
            Prim("LowerWhiteWall", PrimitiveType.Cylinder, domeWing.transform, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(5.18f, 0.92f, 5.18f), m["CeramicWhite"]);
            Prim("UpperCollarRing", PrimitiveType.Cylinder, domeWing.transform, new Vector3(0f, 2.02f, 0f), Vector3.zero, new Vector3(5.32f, 0.14f, 5.32f), m["CeramicWhite"]);

            // Sol-ön turuncu zırh kapağı + üzerindeki pembe-mor neon şerit (Resim 1 & 2 sol alt!)
            MeshPart("FrontOrangeHatch", meshes["BevelBox_Unit"], domeWing.transform, new Vector3(-1.32f, 0.88f, -2.26f), new Vector3(0f, 28f, 0f), new Vector3(1.12f, 0.95f, 0.28f), m["HabitatOrange"]);
            MeshPart("FrontMagentaStrip", meshes["BevelBox_Flat"], domeWing.transform, new Vector3(-1.32f, 1.52f, -2.28f), new Vector3(0f, 28f, 0f), new Vector3(1.06f, 0.11f, 0.22f), m["GlowMagenta"]);

            // Üst Jeodezik Yuvarlak Kubbe + 8 Kobalt Mavi Kaburga + Turuncu Plakalar + Neon Işıklar!
            var domeTop = new GameObject("GeodesicDomeRoof");
            domeTop.transform.SetParent(domeWing.transform, false);
            domeTop.transform.localPosition = new Vector3(0f, 2.08f, 0f);

            MeshPart("DomeWhiteShell", meshes["Dome_Shell"], domeTop.transform, Vector3.zero, Vector3.zero, Vector3.one, m["CeramicWhite"]);

            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f;
                MeshPart($"CobaltRib_{i}", meshes["Dome_Rib"], domeTop.transform, Vector3.zero, new Vector3(0f, ang, 0f), Vector3.one, m["HabitatCobalt"]);

                // Aralardaki turuncu kubbe plakaları ve camgöbeği + macenta neon ışık çizgileri (Resim 1 & 2!)
                if (i % 2 == 1)
                {
                    var sector = new GameObject($"DomeAccentSector_{i}");
                    sector.transform.SetParent(domeTop.transform, false);
                    sector.transform.localRotation = Quaternion.Euler(0f, ang + 22.5f, 0f);

                    MeshPart("OrangePad", meshes["BevelBox_Unit"], sector.transform, new Vector3(0f, 1.26f, -2.02f), new Vector3(36f, 0f, 0f), new Vector3(0.95f, 0.48f, 0.18f), m["HabitatOrange"]);
                    MeshPart("CyanSlot", meshes["BevelBox_Flat"], sector.transform, new Vector3(0f, 0.86f, -2.34f), new Vector3(24f, 0f, 0f), new Vector3(0.92f, 0.11f, 0.14f), m["GlowCyan"]);
                    MeshPart("MagentaSlot", meshes["BevelBox_Flat"], sector.transform, new Vector3(0f, 0.48f, -2.52f), new Vector3(14f, 0f, 0f), new Vector3(1.08f, 0.11f, 0.14f), m["GlowMagenta"]);
                }
                else
                {
                    var sector = new GameObject($"DomeWindowSector_{i}");
                    sector.transform.SetParent(domeTop.transform, false);
                    sector.transform.localRotation = Quaternion.Euler(0f, ang + 22.5f, 0f);

                    MeshPart("VertCyanWin", meshes["BevelBox_Flat"], sector.transform, new Vector3(0f, 0.88f, -2.34f), new Vector3(24f, 0f, 0f), new Vector3(0.32f, 0.52f, 0.14f), m["GlowCyan"]);
                    MeshPart("BotCyanStrip", meshes["BevelBox_Flat"], sector.transform, new Vector3(0f, 0.22f, -2.58f), Vector3.zero, new Vector3(0.98f, 0.10f, 0.14f), m["GlowCyan"]);
                }
            }

            // Kubbe Tepe Kare Camgöbeği Tavan Penceresi + 4 Turuncu Klips (Resim 1 & 2 tepe detayı!)
            MeshPart("SkylightFrame", meshes["BevelBox_Unit"], domeTop.transform, new Vector3(0f, 2.08f, 0f), new Vector3(0f, 45f, 0f), new Vector3(1.58f, 0.24f, 1.58f), m["SlateTrim"]);
            MeshPart("SkylightGlow", meshes["BevelBox_Flat"], domeTop.transform, new Vector3(0f, 2.16f, 0f), new Vector3(0f, 45f, 0f), new Vector3(1.18f, 0.14f, 1.18f), m["GlowCyan"]);
            for (int c = 0; c < 4; c++)
            {
                var clampPivot = new GameObject($"SkylightClamp_{c}");
                clampPivot.transform.SetParent(domeTop.transform, false);
                clampPivot.transform.localRotation = Quaternion.Euler(0f, c * 90f + 45f, 0f);
                MeshPart("OrangeClamp", meshes["BevelBox_Unit"], clampPivot.transform, new Vector3(0f, 1.98f, -1.02f), new Vector3(22f, 0f, 0f), new Vector3(0.62f, 0.22f, 0.42f), m["HabitatOrange"]);
            }

            // 2. SAĞ KANAT: Kobalt-Beyaz-Turuncu Kargo Modülü + Üst Dairesel Neon Drone İniş Pisti (Resim 1 & 2!)
            var rightWing = new GameObject("RightCargoAndHelipadWing");
            rightWing.transform.SetParent(parent, false);
            rightWing.transform.localPosition = new Vector3(1.92f, 0f, 0.62f);

            MeshPart("RightWingBase", meshes["BevelBox_Unit"], rightWing.transform, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(3.85f, 0.42f, 5.75f), m["SlateNavy"]);
            MeshPart("RightWingHull", meshes["BevelBox_Soft"], rightWing.transform, new Vector3(0f, 1.28f, 0f), Vector3.zero, new Vector3(3.68f, 1.82f, 5.55f), m["CeramicWhite"]);
            MeshPart("RightCobaltBand", meshes["BevelBox_Unit"], rightWing.transform, new Vector3(0.45f, 1.24f, -0.35f), Vector3.zero, new Vector3(2.88f, 1.88f, 2.65f), m["HabitatCobalt"]);
            MeshPart("RightOrangeCargo", meshes["BevelBox_Unit"], rightWing.transform, new Vector3(1.42f, 1.15f, -0.35f), Vector3.zero, new Vector3(1.05f, 1.48f, 1.15f), m["HabitatOrange"]);
            MeshPart("RightUnderglow", meshes["BevelBox_Flat"], rightWing.transform, new Vector3(1.82f, 0.42f, -0.35f), Vector3.zero, new Vector3(0.16f, 0.10f, 1.85f), m["GlowMagenta"]);

            // Çatıdaki Geniş Yuvarlak Neon Drone İniş Pisti (Resim 1'deki konsol/helipad!)
            var helipad = new GameObject("RooftopDroneHelipad");
            helipad.transform.SetParent(rightWing.transform, false);
            helipad.transform.localPosition = new Vector3(0.0f, 2.38f, -0.08f);

            Prim("HelipadCollar", PrimitiveType.Cylinder, helipad.transform, new Vector3(0f, -0.08f, 0f), Vector3.zero, new Vector3(4.36f, 0.16f, 4.36f), m["SlateTrim"]);
            Prim("HelipadRimCyan", PrimitiveType.Cylinder, helipad.transform, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(4.42f, 0.045f, 4.42f), m["GlowCyan"]);
            Prim("HelipadTopSurface", PrimitiveType.Cylinder, helipad.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(4.24f, 0.08f, 4.24f), m["HelipadDeck"]);

            // Eşmerkezli Camgöbeği ve Pembe-Mor Işıklı İniş Halkaları (Resim 1 birebir!)
            MeshPart("HeliRing_OuterCyan", meshes["Torus_Outer"], helipad.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, Vector3.one, m["GlowCyan"]);
            MeshPart("HeliRing_MidMagenta", meshes["Torus_Mid"], helipad.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, Vector3.one, m["GlowMagenta"]);
            MeshPart("HeliRing_InnerCyan", meshes["Torus_Inner"], helipad.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, Vector3.one, m["GlowCyan"]);

            // Merkezde Drone Cevher Vakum / Teslimat Cam Tüpü (Resim 1'de drone'un altındaki ışıklı kristal kapsül!)
            Prim("IntakeBase", PrimitiveType.Cylinder, helipad.transform, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.56f, 0.08f, 0.56f), m["SlateTrim"]);
            MeshPart("IntakeGlass", meshes["HollowSiloGlass"], helipad.transform, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.38f, 0.24f, 0.38f), m["SiloGlass"]);
            MeshPart("IntakeGlowingCore", meshes["CrystalChunk"], helipad.transform, new Vector3(0f, 0.24f, 0f), new Vector3(12f, 30f, 0f), new Vector3(0.55f, 0.45f, 0.55f), m["GlowOrange"]);
        }

        private static void BuildFrontAirlockPortal(
            Transform baseTransform,
            Vector3 localPos,
            Dictionary<string, Mesh> meshes,
            Dictionary<string, Material> m,
            out Transform leftWing,
            out Transform rightWing,
            out Transform doorwayCenter)
        {
            var portal = new GameObject("FrontEnergyAirlockPortal");
            portal.transform.SetParent(baseTransform, false);
            portal.transform.localPosition = localPos;
            EnsureBoxCollider(portal, new Vector3(0f, 1.25f, 0f), new Vector3(3.4f, 2.5f, 1.1f));

            doorwayCenter = new GameObject("DoorwayCenterAnchor").transform;
            doorwayCenter.SetParent(portal.transform, false);
            doorwayCenter.localPosition = new Vector3(0f, 0.2f, 0f);

            // Kapı arkasında koyu iç koridor derinliği (Beyaz kubbe duvarının kapıyı kapalı göstermesini engeller!)
            MeshPart("VestibuleDarkTunnel", meshes["BevelBox_Flat"], portal.transform, new Vector3(0f, 1.12f, 0.34f), Vector3.zero, new Vector3(2.32f, 2.02f, 0.65f), m["SlateNavy"]);

            // Eşik rampası (yürüyerek takılmadan giriş!)
            MeshPart("ThresholdRamp", meshes["BevelBox_Flat"], portal.transform, new Vector3(0f, 0.08f, -0.32f), new Vector3(8f, 0f, 0f), new Vector3(2.85f, 0.14f, 0.85f), m["SlateTrim"]);

            // Dış Beyaz & Arduvaz Pahlı Kapı Kemeri + Turuncu Üst Klips + Dikey Neon Camgöbeği Çizgiler (Resim 1 & 2!)
            MeshPart("PillarLeft", meshes["BevelBox_Unit"], portal.transform, new Vector3(-1.42f, 1.18f, 0f), Vector3.zero, new Vector3(0.58f, 2.36f, 0.72f), m["CeramicWhite"]);
            MeshPart("PillarRight", meshes["BevelBox_Unit"], portal.transform, new Vector3( 1.42f, 1.18f, 0f), Vector3.zero, new Vector3(0.58f, 2.36f, 0.72f), m["CeramicWhite"]);
            MeshPart("HeaderBeam", meshes["BevelBox_Unit"], portal.transform, new Vector3(0f, 2.26f, 0f), Vector3.zero, new Vector3(3.42f, 0.46f, 0.76f), m["CeramicWhite"]);
            MeshPart("HeaderOrangeCap", meshes["BevelBox_Unit"], portal.transform, new Vector3(0f, 2.46f, -0.04f), Vector3.zero, new Vector3(1.36f, 0.22f, 0.78f), m["HabitatOrange"]);

            MeshPart("LeftCyanStrip", meshes["BevelBox_Flat"], portal.transform, new Vector3(-1.48f, 1.05f, -0.34f), Vector3.zero, new Vector3(0.11f, 1.62f, 0.10f), m["GlowCyan"]);
            MeshPart("RightCyanStrip", meshes["BevelBox_Flat"], portal.transform, new Vector3( 1.48f, 1.05f, -0.34f), Vector3.zero, new Vector3(0.11f, 1.62f, 0.10f), m["GlowCyan"]);
            MeshPart("TopCyanStrip", meshes["BevelBox_Flat"], portal.transform, new Vector3(0f, 2.22f, -0.35f), Vector3.zero, new Vector3(1.22f, 0.11f, 0.10f), m["GlowCyan"]);

            // İki Yana Açılan Şeffaf X-Kirişli Hologram Enerji Kapısı Kanatları!
            var lwGo = new GameObject("DoorWingLeft");
            lwGo.transform.SetParent(portal.transform, false);
            lwGo.transform.localPosition = new Vector3(-0.56f, 1.08f, 0f);
            leftWing = lwGo.transform;

            Prim("ForcefieldPaneL", PrimitiveType.Cube, leftWing, Vector3.zero, Vector3.zero, new Vector3(1.12f, 1.88f, 0.05f), m["ForcefieldGate"]);
            MeshPart("StrutDiagL1", meshes["BevelBox_Flat"], leftWing, new Vector3(0.02f, 0.42f, -0.04f), new Vector3(0f, 0f, -38f), new Vector3(1.32f, 0.14f, 0.08f), m["AlloySilver"]);
            MeshPart("StrutDiagL2", meshes["BevelBox_Flat"], leftWing, new Vector3(0.02f, -0.42f, -0.04f), new Vector3(0f, 0f, 38f), new Vector3(1.32f, 0.14f, 0.08f), m["AlloySilver"]);

            var rwGo = new GameObject("DoorWingRight");
            rwGo.transform.SetParent(portal.transform, false);
            rwGo.transform.localPosition = new Vector3(0.56f, 1.08f, 0f);
            rightWing = rwGo.transform;

            Prim("ForcefieldPaneR", PrimitiveType.Cube, rightWing, Vector3.zero, Vector3.zero, new Vector3(1.12f, 1.88f, 0.05f), m["ForcefieldGate"]);
            MeshPart("StrutDiagR1", meshes["BevelBox_Flat"], rightWing, new Vector3(-0.02f, 0.42f, -0.04f), new Vector3(0f, 0f, 38f), new Vector3(1.32f, 0.14f, 0.08f), m["AlloySilver"]);
            MeshPart("StrutDiagR2", meshes["BevelBox_Flat"], rightWing, new Vector3(-0.02f, -0.42f, -0.04f), new Vector3(0f, 0f, -38f), new Vector3(1.32f, 0.14f, 0.08f), m["AlloySilver"]);

            // Merkezde Yuvarlak Şimşek Rozeti (Sol kanatla birlikte kayar)
            Prim("CenterBoltDisc", PrimitiveType.Cylinder, leftWing, new Vector3(0.56f, 0f, -0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.54f, 0.05f, 0.54f), m["SlateTrim"]);
            Prim("CenterBoltGlow", PrimitiveType.Cylinder, leftWing, new Vector3(0.56f, 0f, -0.07f), new Vector3(90f, 0f, 0f), new Vector3(0.36f, 0.04f, 0.36f), m["GlowCyan"]);
        }

        private static void BuildInteriorBackWalls(Transform parent, Dictionary<string, Mesh> meshes, Dictionary<string, Material> m)
        {
            var walls = new GameObject("CutawayBackWalls");
            walls.transform.SetParent(parent, false);

            // 1. Kuzey (+Z) Sol-Üst Arka Duvar (3 Modüler Bölme + Üst/Dikey Camgöbeği Işık Şeritleri — Resim 3!)
            MeshPart("WallNorth_Core", meshes["BevelBox_Unit"], walls.transform, new Vector3(0f, 1.24f, 3.62f), Vector3.zero, new Vector3(7.92f, 2.25f, 0.36f), m["WallInterior"]);
            MeshPart("WallNorth_TopCrown", meshes["BevelBox_Unit"], walls.transform, new Vector3(0f, 2.28f, 3.62f), Vector3.zero, new Vector3(7.98f, 0.32f, 0.44f), m["CeramicWhite"]);

            float[] bayX = { -2.45f, 0f, 2.45f };
            for (int i = 0; i < bayX.Length; i++)
            {
                MeshPart($"NorthTopLight_{i}", meshes["BevelBox_Flat"], walls.transform, new Vector3(bayX[i], 2.02f, 3.42f), Vector3.zero, new Vector3(1.42f, 0.11f, 0.08f), m["GlowCyan"]);
                MeshPart($"NorthBayPanel_{i}", meshes["BevelBox_Unit"], walls.transform, new Vector3(bayX[i], 1.08f, 3.45f), Vector3.zero, new Vector3(1.78f, 1.38f, 0.12f), m["SlateTrim"]);
            }
            float[] pillarX = { -1.25f, 1.25f };
            for (int i = 0; i < pillarX.Length; i++)
            {
                MeshPart($"NorthPillar_{i}", meshes["BevelBox_Unit"], walls.transform, new Vector3(pillarX[i], 1.20f, 3.40f), Vector3.zero, new Vector3(0.32f, 2.05f, 0.22f), m["CeramicWhite"]);
                MeshPart($"NorthVertNeon_{i}", meshes["BevelBox_Flat"], walls.transform, new Vector3(pillarX[i], 1.15f, 3.29f), Vector3.zero, new Vector3(0.08f, 1.45f, 0.06f), m["GlowCyan"]);
            }

            // 2. Doğu (+X) Sağ-Üst Arka Duvar + Turuncu Çerçeveli Endüstriyel Duvar Terminali (Resim 3 sağ duvar!)
            MeshPart("WallEast_Core", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.82f, 1.24f, 0.55f), Vector3.zero, new Vector3(0.36f, 2.25f, 6.38f), m["WallInterior"]);
            MeshPart("WallEast_TopCrown", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.82f, 2.28f, 0.55f), Vector3.zero, new Vector3(0.44f, 0.32f, 6.44f), m["CeramicWhite"]);

            float[] bayZ = { 2.15f, -0.65f };
            for (int i = 0; i < bayZ.Length; i++)
            {
                MeshPart($"EastTopLight_{i}", meshes["BevelBox_Flat"], walls.transform, new Vector3(3.62f, 2.02f, bayZ[i]), Vector3.zero, new Vector3(0.08f, 0.11f, 1.48f), m["GlowCyan"]);
            }
            MeshPart("EastMidPillar", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.60f, 1.20f, 0.78f), Vector3.zero, new Vector3(0.22f, 2.05f, 0.32f), m["CeramicWhite"]);
            MeshPart("EastVertNeon", meshes["BevelBox_Flat"], walls.transform, new Vector3(3.49f, 1.15f, 0.78f), Vector3.zero, new Vector3(0.06f, 1.45f, 0.08f), m["GlowCyan"]);

            // Sağ duvardaki ikonik turuncu çerçeveli havalandırma/işleme ünitesi (Resim 3!)
            MeshPart("EastOrangeFrame", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.58f, 1.12f, -0.78f), Vector3.zero, new Vector3(0.20f, 1.25f, 1.88f), m["HabitatOrange"]);
            MeshPart("EastVentRecess", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.52f, 1.12f, -0.78f), Vector3.zero, new Vector3(0.18f, 0.92f, 1.48f), m["SlateTrim"]);
            MeshPart("EastSubBench", meshes["BevelBox_Unit"], walls.transform, new Vector3(3.32f, 0.42f, -0.78f), Vector3.zero, new Vector3(0.55f, 0.45f, 1.25f), m["AlloySilver"]);
        }

        private static void BuildLeftSideBulkheadHatch(Transform parent, Dictionary<string, Mesh> meshes, Dictionary<string, Material> m, Vector3 localPos)
        {
            var bh = new GameObject("LeftSideBulkheadHatch");
            bh.transform.SetParent(parent, false);
            bh.transform.localPosition = localPos;

            MeshPart("BulkheadWall", meshes["BevelBox_Unit"], bh.transform, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.42f, 2.10f, 2.25f), m["CeramicWhite"]);
            MeshPart("ArchFrame", meshes["BevelBox_Unit"], bh.transform, new Vector3(-0.14f, 0.96f, 0f), Vector3.zero, new Vector3(0.36f, 1.75f, 1.65f), m["SlateTrim"]);
            MeshPart("HatchDoor", meshes["BevelBox_Unit"], bh.transform, new Vector3(-0.22f, 0.86f, 0f), Vector3.zero, new Vector3(0.24f, 1.18f, 1.12f), m["CeramicWhite"]);
            MeshPart("HatchOrangeTop", meshes["BevelBox_Unit"], bh.transform, new Vector3(-0.24f, 1.28f, 0f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.92f), m["HabitatOrange"]);
            MeshPart("HatchCyanBar", meshes["BevelBox_Flat"], bh.transform, new Vector3(-0.34f, 0.84f, 0f), Vector3.zero, new Vector3(0.06f, 0.10f, 0.56f), m["GlowCyan"]);
        }

        private static Transform BuildSingleGlassSilo(
            Transform parent,
            string name,
            Vector3 localPos,
            Dictionary<string, Mesh> meshes,
            Dictionary<string, Material> m,
            Material orePrimary,
            Material oreAccent)
        {
            var silo = new GameObject(name);
            silo.transform.SetParent(parent, false);
            silo.transform.localPosition = localPos;

            // Alt kaide + parlak camgöbeği halka
            MeshPart("BaseCollar", meshes["BevelBox_Unit"], silo.transform, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(1.36f, 0.28f, 1.36f), m["SlateTrim"]);
            MeshPart("BaseNeon", meshes["BevelBox_Flat"], silo.transform, new Vector3(0f, 0.30f, 0f), Vector3.zero, new Vector3(1.24f, 0.06f, 1.24f), m["GlowCyan"]);

            // 4 Köşe Beyaz/Gri Taşıyıcı Kolon + Mor/Turuncu Durum Işıkları (Resim 3!)
            Vector2[] corners = { new Vector2(-0.54f, -0.54f), new Vector2(0.54f, -0.54f), new Vector2(-0.54f, 0.54f), new Vector2(0.54f, 0.54f) };
            for (int c = 0; c < 4; c++)
            {
                MeshPart($"CornerPost_{c}", meshes["BevelBox_Unit"], silo.transform, new Vector3(corners[c].x, 1.16f, corners[c].y), Vector3.zero, new Vector3(0.24f, 1.78f, 0.24f), m["CeramicWhite"]);
                MeshPart($"PostLed_{c}", meshes["BevelBox_Flat"], silo.transform, new Vector3(corners[c].x * 1.16f, 0.48f, corners[c].y * 1.16f), Vector3.zero, new Vector3(0.08f, 0.24f, 0.08f), c % 2 == 0 ? m["GlowViolet"] : m["GlowOrange"]);
            }

            // Üst Kapak + Camgöbeği Tavan Halkası
            MeshPart("TopNeon", meshes["BevelBox_Flat"], silo.transform, new Vector3(0f, 2.02f, 0f), Vector3.zero, new Vector3(1.24f, 0.06f, 1.24f), m["GlowCyan"]);
            MeshPart("TopCap", meshes["BevelBox_Unit"], silo.transform, new Vector3(0f, 2.16f, 0f), Vector3.zero, new Vector3(1.34f, 0.24f, 1.34f), m["AlloySilver"]);

            // İÇERİDEKİ DİNAMİK 3D KRİSTAL / CEVHER YIĞINI (Doluluk oranına göre yükselir!)
            var pilePivot = new GameObject("StoredOrePile");
            pilePivot.transform.SetParent(silo.transform, false);
            pilePivot.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            pilePivot.transform.localScale = new Vector3(1f, 0.45f, 1f);

            Vector3[] chunkPositions =
            {
                new Vector3( 0.00f, 0.02f,  0.00f),
                new Vector3(-0.24f, 0.02f, -0.20f),
                new Vector3( 0.24f, 0.02f, -0.18f),
                new Vector3(-0.20f, 0.02f,  0.24f),
                new Vector3( 0.22f, 0.02f,  0.22f),
                new Vector3( 0.04f, 0.42f, -0.06f),
                new Vector3(-0.12f, 0.38f,  0.10f),
            };
            for (int k = 0; k < chunkPositions.Length; k++)
            {
                float s = k == 0 ? 1.35f : 0.95f;
                MeshPart($"OreChunk_{k}", meshes["CrystalChunk"], pilePivot.transform, chunkPositions[k], new Vector3(k * 9f - 12f, k * 53f, (k % 3 - 1) * 14f), new Vector3(s, s * 1.35f, s), k % 3 == 0 ? oreAccent : orePrimary);
            }

            // ŞEFFAF CAM GÖVDE (En son eklenir ki içindeki cevherler net görünsün!)
            MeshPart("TransparentGlassChamber", meshes["HollowSiloGlass"], silo.transform, new Vector3(0f, 0.30f, 0f), Vector3.zero, Vector3.one, m["SiloGlass"]);

            return pilePivot.transform;
        }

        private static Transform[] BuildConveyorBelt(
            Transform parent,
            string name,
            Vector3 localPos,
            float yaw,
            Dictionary<string, Mesh> meshes,
            Dictionary<string, Material> m,
            Material matA,
            Material matB)
        {
            var conv = new GameObject(name);
            conv.transform.SetParent(parent, false);
            conv.transform.localPosition = localPos;
            conv.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            MeshPart("Leg1", meshes["BevelBox_Unit"], conv.transform, new Vector3(0f, 0.16f, -0.45f), Vector3.zero, new Vector3(0.46f, 0.32f, 0.14f), m["SlateTrim"]);
            MeshPart("Leg2", meshes["BevelBox_Unit"], conv.transform, new Vector3(0f, 0.16f,  0.45f), Vector3.zero, new Vector3(0.46f, 0.32f, 0.14f), m["SlateTrim"]);
            MeshPart("Frame", meshes["BevelBox_Unit"], conv.transform, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.58f, 0.12f, 1.48f), m["AlloySilver"]);

            var beltSurface = new GameObject("BeltTrack");
            beltSurface.transform.SetParent(conv.transform, false);
            beltSurface.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            MeshPart("RubberTrack", meshes["BevelBox_Flat"], beltSurface.transform, Vector3.zero, Vector3.zero, new Vector3(0.44f, 0.08f, 1.40f), m["ConveyorBelt"]);

            var items = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var item = MeshPart($"MovingOre_{i}", meshes["CrystalChunk"], beltSurface.transform, new Vector3(0f, 0.18f, i == 0 ? -0.35f : 0.35f), new Vector3(10f, i * 70f, -8f), new Vector3(0.55f, 0.42f, 0.55f), i == 0 ? matA : matB);
                items[i] = item.transform;
            }
            return items;
        }

        private static void UpgradeDroneToDuctedQuadcopter(DroneController drone, Dictionary<string, Material> m, Dictionary<string, Mesh> meshes)
        {
            Transform vr = drone.transform.Find("VisualRoot");
            if (vr == null) return;

            SetMat(vr.Find("BodyShell"), m["CeramicWhite"]);
            SetMat(vr.Find("TopCap"), m["HabitatOrange"]);
            SetMat(vr.Find("FrontEye"), m["GlowCyan"]);
            SetMat(vr.Find("CargoCrystal"), m["GlowGold"]);
            SetMat(vr.Find("MiningLaser"), m["GlowCyan"]);

            // Resim 1 & 2'deki 4 Beyaz Dairesel Pervane Koruma Halkası (Ducted Shroud)
            Vector3[] armOffsets =
            {
                new Vector3( 0.48f, 0.05f,  0.48f),
                new Vector3(-0.48f, 0.05f,  0.48f),
                new Vector3( 0.48f, 0.05f, -0.48f),
                new Vector3(-0.48f, 0.05f, -0.48f)
            };
            for (int i = 0; i < armOffsets.Length; i++)
            {
                string shroudName = $"DuctShroud_{i}";
                Transform old = vr.Find(shroudName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                MeshPart(shroudName, meshes["Torus_RotorDuct"], vr, armOffsets[i] + Vector3.up * 0.04f, Vector3.zero, Vector3.one, m["CeramicWhite"]);
            }
        }

        private static Vector3 SampleRandomUnitSphere(System.Random rng)
        {
            float u = (float)rng.NextDouble() * 2f - 1f; // cos(theta) in [-1, 1] -> tam küre üzerinde düzgün (uniform) dağılım!
            float phi = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float s = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
            return new Vector3(s * Mathf.Cos(phi), u, s * Mathf.Sin(phi));
        }

        private static bool TrySampleClearSphereDirection(System.Random rng, float featureRadius, out Vector3 clearDir)
        {
            for (int attempt = 0; attempt < 90; attempt++)
            {
                Vector3 dir = SampleRandomUnitSphere(rng);
                Vector3 candidatePos = SphericalPlanetMath.GetSurfacePointFromNormal(dir, 0f);

                bool overlaps = false;
                for (int i = 0; i < OccupiedSphereFeatures.Count; i++)
                {
                    Vector4 occ = OccupiedSphereFeatures[i];
                    float dx = candidatePos.x - occ.x;
                    float dy = candidatePos.y - occ.y;
                    float dz = candidatePos.z - occ.z;
                    float minD = featureRadius + occ.w;
                    if (dx * dx + dy * dy + dz * dz < minD * minD)
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                {
                    clearDir = dir;
                    return true;
                }
            }

            clearDir = Vector3.down;
            return false;
        }

        private static GameObject PlaceSphericalLandmark(
            string name,
            Mesh mesh,
            Transform parent,
            Vector3 unitNormal,
            float yawDegrees,
            float uniformScale,
            Material[] submeshMaterials,
            float obstacleRadiusFactor,
            float reserveFactor)
        {
            Vector3 n = unitNormal.normalized;
            // Küre eğriliği nedeniyle geniş tabanların havada kalmaması için hafifçe (-0.28m) yüzeye göm
            Vector3 worldPos = SphericalPlanetMath.GetSurfacePointFromNormal(n, -0.28f);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(n, yawDegrees);
            go.transform.localScale = Vector3.one * uniformScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = submeshMaterials;

            if (obstacleRadiusFactor > 0.01f)
            {
                var obs = go.AddComponent<SphericalSurfaceObstacle>();
                obs.Configure(uniformScale * obstacleRadiusFactor);
                EditorUtility.SetDirty(obs);
            }

            OccupiedSphereFeatures.Add(new Vector4(worldPos.x, worldPos.y, worldPos.z, uniformScale * reserveFactor));
            return go;
        }

        private static void BuildSphericalCrystalPatch(
            Transform parent,
            Mesh crystalMesh,
            Vector3 unitNormal,
            float scale,
            Material primaryGlow,
            Material secondaryGlow)
        {
            Vector3 n = unitNormal.normalized;
            var p = new GameObject("SurfaceCrystalPatch");
            p.transform.SetParent(parent, false);
            p.transform.position = SphericalPlanetMath.GetSurfacePointFromNormal(n, -0.04f);
            p.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(n, 0f);
            p.transform.localScale = Vector3.one * scale;

            MeshPart("MainCluster", crystalMesh, p.transform, Vector3.zero, new Vector3(8f, 20f, -6f), new Vector3(0.95f, 0.92f, 0.95f), primaryGlow);
            MeshPart("SubClusterA", crystalMesh, p.transform, new Vector3(0.32f, 0f, 0.14f), new Vector3(-12f, 65f, 14f), new Vector3(0.62f, 0.65f, 0.62f), primaryGlow);
            MeshPart("SubClusterB", crystalMesh, p.transform, new Vector3(-0.28f, 0f, -0.18f), new Vector3(14f, -35f, -12f), new Vector3(0.55f, 0.48f, 0.55f), secondaryGlow);
        }

        private static void BuildSphericalGravelCluster(
            Transform parent,
            string name,
            Mesh boulderMesh,
            Vector3 unitNormal,
            System.Random rng,
            Material rockMat,
            Material shadowMat)
        {
            Vector3 n = unitNormal.normalized;
            var cluster = new GameObject(name);
            cluster.transform.SetParent(parent, false);
            cluster.transform.position = SphericalPlanetMath.GetSurfacePointFromNormal(n, -0.05f);
            cluster.transform.rotation = SphericalPlanetMath.CreateSurfaceRotation(n, (float)(rng.NextDouble() * 360.0));

            // Referans görseldeki doğal çöl çakıl ve kaya kümesi (1-2 orta boy kaya + 6-9 ufak çakıl taşı)
            float mainScale = Mathf.Lerp(1.6f, 3.4f, (float)rng.NextDouble());
            MeshPart(
                "MainBoulder",
                boulderMesh,
                cluster.transform,
                Vector3.zero,
                new Vector3(0f, (float)(rng.NextDouble() * 360.0), 0f),
                new Vector3(mainScale, mainScale * Mathf.Lerp(0.55f, 0.85f, (float)rng.NextDouble()), mainScale * 0.88f),
                rockMat);

            int pebbleCount = 5 + rng.Next(5);
            for (int i = 0; i < pebbleCount; i++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = Mathf.Lerp(2.2f, 9.5f, (float)rng.NextDouble());
                float ps = Mathf.Lerp(0.55f, 1.45f, (float)rng.NextDouble());
                MeshPart(
                    $"Pebble_{i}",
                    boulderMesh,
                    cluster.transform,
                    new Vector3(Mathf.Cos(ang) * dist, -0.04f, Mathf.Sin(ang) * dist),
                    new Vector3(0f, (float)(rng.NextDouble() * 360.0), 0f),
                    new Vector3(ps, ps * 0.55f, ps * 0.82f),
                    (i % 3 == 0) ? shadowMat : rockMat);
            }
        }

        private static void RebuildMiningStationVisuals(MiningStation mine, Dictionary<string, Material> m, Dictionary<string, Mesh> meshes, int oreVariant)
        {
            Transform hover = mine.transform.Find("DroneHoverPoint");
            ClearChildren(mine.transform, hover != null ? new HashSet<string> { "DroneHoverPoint" } : null);
            if (hover == null)
            {
                var hp = new GameObject("DroneHoverPoint");
                hp.transform.SetParent(mine.transform, false);
                hp.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            }
            else
            {
                hover.localPosition = new Vector3(0f, 2.75f, 0f);
            }

            Material crystalMat = oreVariant == 1 ? m["GlowGold"] : (oreVariant == 2 ? m["GlowOrange"] : m["GlowCyan"]);
            Material secondaryCrystalMat = oreVariant == 1 ? m["GlowViolet"] : (oreVariant == 2 ? m["GlowGold"] : m["GlowEmerald"]);
            Material accentMat = oreVariant == 1 ? m["HabitatCobalt"] : (oreVariant == 2 ? m["RocketCrimson"] : m["HabitatOrange"]);

            // 1. Doğal Katmanlı Krater Çukuru & Kaya Damarı Tabanı (Gerçekçi Jeolojik Görünüm)
            Prim("CraterRimOuter", PrimitiveType.Cylinder, mine.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(3.65f, 0.06f, 3.65f), m["CanyonShadow"]);
            Prim("PadOuter", PrimitiveType.Cylinder, mine.transform, new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(3.25f, 0.07f, 3.25f), m["DarkBasalt"]);
            Prim("PadNeonRim", PrimitiveType.Cylinder, mine.transform, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(2.96f, 0.035f, 2.96f), crystalMat);
            Prim("OreCraterBed", PrimitiveType.Cylinder, mine.transform, new Vector3(-0.18f, 0.15f, 0.14f), Vector3.zero, new Vector3(2.45f, 0.04f, 2.45f), m["CraterDeep"]);

            // Doğal çok katmanlı kaya oluşumu + çevre taşları
            MeshPart("RockMound_Main", meshes["BevelBox_Soft"], mine.transform, new Vector3(-0.32f, 0.30f, 0.22f), new Vector3(4f, 22f, -3f), new Vector3(2.15f, 0.52f, 1.92f), m["CanyonRock"]);
            MeshPart("RockMound_Back", meshes["BevelBox_Soft"], mine.transform, new Vector3(-0.68f, 0.44f, 0.45f), new Vector3(-8f, 54f, 6f), new Vector3(1.32f, 0.68f, 1.18f), m["CanyonShadow"]);
            MeshPart("RockMound_Side", meshes["BevelBox_Soft"], mine.transform, new Vector3( 0.25f, 0.26f, 0.68f), new Vector3(6f, -32f, -5f), new Vector3(1.12f, 0.40f, 0.96f), m["CanyonRock"]);
            MeshPart("OreBoulder_A", meshes["BevelBox_Soft"], mine.transform, new Vector3(-1.22f, 0.22f, -0.68f), new Vector3(12f, 18f, 8f), new Vector3(0.55f, 0.34f, 0.48f), m["CanyonShadow"]);
            MeshPart("OreBoulder_B", meshes["BevelBox_Soft"], mine.transform, new Vector3( 1.05f, 0.20f,  0.88f), new Vector3(-10f, 70f, 4f), new Vector3(0.48f, 0.28f, 0.44f), m["CanyonRock"]);

            // 2. Zengin Çoklu Kristal Damarı Kümesi (6 Asimetrik Kristal)
            MeshPart("Crystal_Tall",  meshes["CrystalChunk"], mine.transform, new Vector3(-0.48f, 0.36f,  0.24f), new Vector3(10f, 25f, -8f),   new Vector3(1.68f, 2.65f, 1.68f), crystalMat);
            MeshPart("Crystal_Mid",   meshes["CrystalChunk"], mine.transform, new Vector3(-0.04f, 0.34f,  0.58f), new Vector3(-14f, 48f, 12f), new Vector3(1.28f, 1.92f, 1.28f), crystalMat);
            MeshPart("Crystal_Side",  meshes["CrystalChunk"], mine.transform, new Vector3(-0.84f, 0.32f, -0.14f), new Vector3(16f, -20f, 18f), new Vector3(1.12f, 1.48f, 1.12f), secondaryCrystalMat);
            MeshPart("Crystal_Back",  meshes["CrystalChunk"], mine.transform, new Vector3(-0.56f, 0.42f,  0.66f), new Vector3(-18f, 85f, -12f),new Vector3(1.05f, 1.65f, 1.05f), secondaryCrystalMat);
            MeshPart("Crystal_LowA",  meshes["CrystalChunk"], mine.transform, new Vector3(-0.22f, 0.28f, -0.32f), new Vector3(24f, 15f, -18f), new Vector3(0.86f, 1.15f, 0.86f), crystalMat);
            MeshPart("Crystal_LowB",  meshes["CrystalChunk"], mine.transform, new Vector3(-0.98f, 0.28f,  0.38f), new Vector3(-12f, -55f, 22f),new Vector3(0.78f, 1.02f, 0.78f), crystalMat);

            // 3. Gerçekçi Mekanik Sondaj / Ekskavatör Makinesi (Dönen Matkap + Hareketli Kol + Durum Feneri)
            var rigRoot = new GameObject("ExcavatorRig");
            rigRoot.transform.SetParent(mine.transform, false);
            rigRoot.transform.localPosition = new Vector3(0.68f, 0.16f, -0.44f);
            rigRoot.transform.localRotation = Quaternion.Euler(0f, -34f, 0f);

            MeshPart("RigChassis", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(1.18f, 0.36f, 1.14f), m["SlateTrim"]);
            MeshPart("RigReactorBody", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3(0.08f, 0.66f, 0.12f), Vector3.zero, new Vector3(0.92f, 0.68f, 0.88f), m["CeramicWhite"]);
            MeshPart("RigArmorCap", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3(0.08f, 1.06f, 0.12f), Vector3.zero, new Vector3(0.82f, 0.26f, 0.78f), accentMat);
            MeshPart("OreHopper", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3(0.42f, 0.56f, -0.24f), new Vector3(0f, 0f, -12f), new Vector3(0.44f, 0.52f, 0.56f), m["AlloySilver"]);

            // Gantry & Hidrolik Matkap Kolu
            MeshPart("GantryPostL", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3(-0.34f, 0.92f, -0.32f), new Vector3(12f, 0f, 0f), new Vector3(0.16f, 1.24f, 0.16f), m["SlateNavy"]);
            MeshPart("GantryPostR", meshes["BevelBox_Unit"], rigRoot.transform, new Vector3( 0.24f, 0.92f, -0.32f), new Vector3(12f, 0f, 0f), new Vector3(0.16f, 1.24f, 0.16f), m["SlateNavy"]);

            var drillArm = new GameObject("DrillArmPivot");
            drillArm.transform.SetParent(rigRoot.transform, false);
            drillArm.transform.localPosition = new Vector3(-0.08f, 1.18f, -0.44f);
            drillArm.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            MeshPart("DrillSleeve", meshes["BevelBox_Unit"], drillArm.transform, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.44f, 0.42f), m["AlloySilver"]);

            var drillHead = new GameObject("DrillAugerHead");
            drillHead.transform.SetParent(drillArm.transform, false);
            drillHead.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            Prim("AugerShaft", PrimitiveType.Cylinder, drillHead.transform, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.34f, 0.24f), m["SlateTrim"]);
            MeshPart("AugerFinA", meshes["BevelBox_Flat"], drillHead.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.44f, 0.08f, 0.14f), m["AlloySilver"]);
            MeshPart("AugerFinB", meshes["BevelBox_Flat"], drillHead.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0f, 90f, 22f), new Vector3(0.36f, 0.08f, 0.14f), m["AlloySilver"]);
            Prim("PlasmaDrillTip", PrimitiveType.Sphere, drillHead.transform, new Vector3(0f, -0.36f, 0f), Vector3.zero, new Vector3(0.26f, 0.28f, 0.26f), m["GlowOrange"]);

            // Durum Feneri Direği
            MeshPart("BeaconPole", meshes["BevelBox_Flat"], rigRoot.transform, new Vector3(0.36f, 1.38f, 0.34f), Vector3.zero, new Vector3(0.09f, 0.62f, 0.09f), m["SlateNavy"]);
            GameObject beaconGlow = Prim("BeaconGlow", PrimitiveType.Sphere, rigRoot.transform, new Vector3(0.36f, 1.72f, 0.34f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), crystalMat);

            // Başlangıçta hazır otomatik kazıcı kapalıdır; oyuncu yapı olarak kurduğunda açılır ve dönmeye başlar!
            double rigBuildCost = oreVariant == 0 ? 100d : (oreVariant == 1 ? 180d : 280d);
            rigRoot.SetActive(false);
            mine.ConfigureVisualAnimators(drillHead.transform, drillArm.transform, beaconGlow.transform, rigRoot, startAutomated: false, buildCost: rigBuildCost);

            var mineSo = new SerializedObject(mine);
            mineSo.FindProperty("hasAutomatedRig").boolValue = false;
            mineSo.FindProperty("rigBuildCostCredits").doubleValue = rigBuildCost;
            mineSo.FindProperty("automatedRigVisualRoot").objectReferenceValue = rigRoot;
            mineSo.FindProperty("drillHeadTransform").objectReferenceValue = drillHead.transform;
            mineSo.FindProperty("drillArmTransform").objectReferenceValue = drillArm.transform;
            mineSo.FindProperty("beaconGlowTransform").objectReferenceValue = beaconGlow.transform;
            mineSo.ApplyModifiedPropertiesWithoutUndo();

            EnsureBoxCollider(mine.gameObject, new Vector3(0f, 1.0f, 0f), new Vector3(3.3f, 2.2f, 3.3f));
            EditorUtility.SetDirty(mine.gameObject);
        }

        private static void RebuildLaunchpadVisuals(LaunchpadStation launchpad, Dictionary<string, Material> m, Dictionary<string, Mesh> meshes)
        {
            ClearChildren(launchpad.transform);

            Prim("PadBase", PrimitiveType.Cylinder, launchpad.transform, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(4.05f, 0.10f, 4.05f), m["SlateTrim"]);
            Prim("PadHazardRing", PrimitiveType.Cylinder, launchpad.transform, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(3.82f, 0.055f, 3.82f), m["GlowGold"]);
            MeshPart("GantryPillar", meshes["BevelBox_Unit"], launchpad.transform, new Vector3(-1.22f, 1.60f, 0f), Vector3.zero, new Vector3(0.48f, 2.90f, 0.56f), m["HabitatOrange"]);
            MeshPart("UmbilicalArm", meshes["BevelBox_Unit"], launchpad.transform, new Vector3(-0.68f, 2.32f, 0f), Vector3.zero, new Vector3(0.88f, 0.18f, 0.24f), m["AlloySilver"]);

            var rocket = new GameObject("CargoRocket");
            rocket.transform.SetParent(launchpad.transform, false);
            rocket.transform.localPosition = new Vector3(0.20f, 0.32f, 0f);

            Prim("FuselageLower", PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(1.04f, 0.68f, 1.04f), m["CeramicWhite"]);
            Prim("FuselageBand",  PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 1.42f, 0f), Vector3.zero, new Vector3(1.08f, 0.14f, 1.08f), m["HabitatCobalt"]);
            Prim("NoseCone",      PrimitiveType.Sphere,   rocket.transform, new Vector3(0f, 2.08f, 0f), Vector3.zero, new Vector3(0.96f, 1.05f, 0.96f), m["HabitatOrange"]);
            Prim("CockpitWindow", PrimitiveType.Sphere,   rocket.transform, new Vector3(0f, 1.68f, -0.44f), Vector3.zero, new Vector3(0.36f, 0.36f, 0.18f), m["GlowCyan"]);
            Prim("IonThruster",   PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.64f, 0.16f, 0.64f), m["GlowCyan"]);

            for (int f = 0; f < 3; f++)
            {
                var finPivot = new GameObject($"RocketFin_{f}");
                finPivot.transform.SetParent(rocket.transform, false);
                finPivot.transform.localRotation = Quaternion.Euler(0f, f * 120f, 0f);
                MeshPart("FinWing", meshes["BevelBox_Unit"], finPivot.transform, new Vector3(0.60f, 0.36f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.46f, 0.72f, 0.12f), m["HabitatOrange"]);
            }

            var so = new SerializedObject(launchpad);
            so.FindProperty("rocketTransform").objectReferenceValue = rocket.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureBoxCollider(launchpad.gameObject, new Vector3(0f, 1.4f, 0f), new Vector3(3.8f, 2.8f, 3.8f));
            EditorUtility.SetDirty(launchpad.gameObject);
        }

        public static void AttachAllWorldStatusBars(Sprite worldBarBg)
        {
            MiningStation[] mines = Object.FindObjectsByType<MiningStation>();
            foreach (MiningStation mine in mines)
            {
                string label = mine.Resource != null ? mine.Resource.displayName : (mine.name.Contains("Iron") || mine.name.Contains("02") ? "Demir Madeni" : (mine.name.Contains("Sulfur") ? "Sülfür Madeni" : "Bakır Madeni"));
                AttachSingleWorldBar(mine.transform, new Vector3(0f, 2.75f, 0f), worldBarBg, label);
            }

            LaunchpadStation padSt = Object.FindAnyObjectByType<LaunchpadStation>();
            if (padSt != null)
            {
                AttachSingleWorldBar(padSt.transform, new Vector3(0f, 3.65f, 0f), worldBarBg, "Kargo Roketi");
            }

            ColonyBaseController baseCtrl = Object.FindAnyObjectByType<ColonyBaseController>();
            if (baseCtrl != null)
            {
                AttachSingleWorldBar(baseCtrl.transform, new Vector3(-1.35f, 4.95f, 0.45f), worldBarBg, "Ana Koloni Üssü & Depo");
            }
        }

        private static void AttachSingleWorldBar(Transform stationRoot, Vector3 localOffset, Sprite bgSprite, string customTitle)
        {
            Transform existing = stationRoot.Find("WorldStatusBillboard");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var root = new GameObject("WorldStatusBillboard");
            root.transform.SetParent(stationRoot, false);
            root.transform.localPosition = localOffset;
            root.transform.localScale = Vector3.one * 0.0110f;

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 94f);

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
            hdrTmp.fontSize = 21f;
            hdrTmp.fontStyle = FontStyles.Bold;
            hdrTmp.color = Color.white;
            hdrTmp.alignment = TextAlignmentOptions.Center;
            hdrTmp.textWrappingMode = TextWrappingModes.NoWrap;
            hdrTmp.raycastTarget = false;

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

        private static void BuildMesaCliffGroup(Transform parent, Mesh softBox, Vector3 pos, float yaw, float scale, Material rockA, Material rockB)
        {
            var g = new GameObject("MesaCliffFormation");
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            g.transform.localScale = Vector3.one * scale;

            MeshPart("Tier1", softBox, g.transform, new Vector3(0f, 0.75f, 0f), Vector3.zero, new Vector3(3.8f, 1.55f, 2.8f), rockA);
            MeshPart("Tier2", softBox, g.transform, new Vector3(-0.35f, 1.75f, 0.25f), new Vector3(0f, 8f, 0f), new Vector3(2.8f, 1.45f, 2.2f), rockB);
            MeshPart("Tier3", softBox, g.transform, new Vector3(1.45f, 0.95f, -0.45f), new Vector3(0f, -14f, 0f), new Vector3(2.1f, 1.85f, 1.9f), rockB);
        }

        private static void BuildGlowingCrystalPatch(Transform parent, Mesh crystalMesh, Vector3 pos, float scale, Material primaryGlow, Material secondaryGlow)
        {
            var p = new GameObject("SurfaceCrystalPatch");
            p.transform.SetParent(parent, false);
            p.transform.position = pos;
            p.transform.localScale = Vector3.one * scale;

            MeshPart("MainCluster", crystalMesh, p.transform, Vector3.zero, new Vector3(8f, 20f, -6f), new Vector3(0.95f, 0.92f, 0.95f), primaryGlow);
            MeshPart("SubClusterA", crystalMesh, p.transform, new Vector3(0.32f, 0f, 0.14f), new Vector3(-12f, 65f, 14f), new Vector3(0.62f, 0.65f, 0.62f), primaryGlow);
            MeshPart("SubClusterB", crystalMesh, p.transform, new Vector3(-0.28f, 0f, -0.18f), new Vector3(14f, -35f, -12f), new Vector3(0.55f, 0.48f, 0.55f), secondaryGlow);
        }

        private static void BuildFlatCrater(Transform parent, Vector3 pos, float radius, Material rimMat, Material floorMat)
        {
            var cr = new GameObject("MarsCrater");
            cr.transform.SetParent(parent, false);
            cr.transform.position = pos;
            cr.transform.localScale = Vector3.one * StructureScale;

            Prim("Rim", PrimitiveType.Cylinder, cr.transform, Vector3.zero, Vector3.zero, new Vector3(radius * 2f, 0.04f, radius * 2f), rimMat);
            Prim("Pit", PrimitiveType.Cylinder, cr.transform, new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(radius * 1.45f, 0.035f, radius * 1.45f), floorMat);
        }

        private static void AddPointLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static GameObject MeshPart(string name, Mesh mesh, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject Prim(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;

            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (!keepCollider && go.TryGetComponent<Collider>(out var col)) Object.DestroyImmediate(col);
            return go;
        }

        private static void ClearChildren(Transform root, HashSet<string> keep = null)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform ch = root.GetChild(i);
                if (keep != null && keep.Contains(ch.name)) continue;
                Object.DestroyImmediate(ch.gameObject);
            }
        }

        private static void EnsureBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        private static void EnsureTriggerlessBounds(GameObject go)
        {
            if (go.TryGetComponent<Collider>(out var col)) Object.DestroyImmediate(col);
        }

        private static void SetMat(Transform t, Material mat)
        {
            if (t == null || mat == null) return;
            var r = t.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static Texture2D ImportTexture(string path, bool srgb, bool clamp)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = srgb;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material MakeOpaque(string name, Shader shader, Color baseCol, float smoothness, float metallic, Color? hdrEmission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = LoadOrCreateMat(path, shader);
            mat.SetFloat("_Surface", 0f);
            mat.renderQueue = (int)RenderQueue.Geometry;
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

        private static Material MakeTransparent(string name, Shader shader, Color baseCol, float smoothness, Texture2D tex, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = LoadOrCreateMat(path, shader);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", 0);          // Double-sided glass & holo!
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex") && tex != null) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D EnsureSoftParticleDiscTexture(string assetPath)
        {
            EnsureFolder("Assets/_Game/Art/Textures");
            EnsureFolder(TexDir);

            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing != null) return existing;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_SoftParticleDisc",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float center = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            AssetDatabase.CreateAsset(tex, assetPath);
            EditorUtility.SetDirty(tex);
            return tex;
        }

        private static Material MakeSpriteParticleMat(string name, Shader shader, Texture2D tex)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = LoadOrCreateMat(path, shader);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_MainTex") && tex != null) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateMat(string path, Shader shader)
        {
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
            return mat;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int idx = folder.LastIndexOf('/');
            AssetDatabase.CreateFolder(folder.Substring(0, idx), folder.Substring(idx + 1));
        }
    }
}

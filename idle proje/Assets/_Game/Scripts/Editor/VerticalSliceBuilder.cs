using System.Collections.Generic;
using AstroCore.Art;
using AstroCore.Buildings;
using AstroCore.CameraInput;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.Economy;
using AstroCore.Mining;
using AstroCore.Planets;
using AstroCore.Rewards;
using AstroCore.SaveSystem;
using AstroCore.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// ASTRO DRONE MINER Vertical Slice ve Konsept Ana Menü Kurucusu.
    /// modeller/ klasöründeki sprite ve konsept görsellerini yükler,
    /// 6 Gezegeni, Yükseltmeleri, Sandıkları, Hangarı ve birebir konsept Ana Menüyü kurar.
    /// </summary>
    public static class VerticalSliceBuilder
    {
        private const string MainScenePath = "Assets/_Game/Scenes/MainColony.unity";
        private const string UiArtFolder = "Assets/_Game/Art/UI";

        [MenuItem("AstroCore/Setup/Build ASTRO DRONE MINER Vertical Slice")]
        public static void BuildAllMenu()
        {
            BuildAll();
        }

        public static string BuildAll()
        {
            EnsureTmpEssentialsImported();
            ConfigureLandscapePlayerSettings();
            ToolAssetsBuilder.EnsureMiningPickaxeAssets(out Sprite pickaxeIcon);
            var sprites = ImportAndLoadUISprites();
            if (pickaxeIcon != null) sprites["Icon_Tool_MiningPickaxe"] = pickaxeIcon;

            var resources = CreateResources();
            var planets = CreatePlanets(resources);
            var upgrades = CreateUpgrades();
            var crates = CreateCrates();
            var daily = CreateDailySchedule();
            var characters = CharacterSystemBuilder.BuildAssetsAndPrefabs(sprites);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            ConfigureUrpShadowDistances();
            M1CoreLoopBuilder.RefreshPrefabsAndDroneConfig();
            var colonyMats = ColonyWorldVisualBuilder.EnsureColonyMaterials();
            ColonyWorldVisualBuilder.BuildRichColonyEnvironment(scene, colonyMats);
            ColonyWorldVisualBuilder.UpgradeColonyBuildingsInScene(scene, colonyMats);
            ColonyWorldVisualBuilder.AttachAllWorldStatusBars(GetSprite(sprites, "Hud_WorldBar_Bg_Exact"));
            ConfigureSceneCameraRigForWorldScale();
            WireManagers(scene, planets, upgrades, crates, daily);
            GameObject coreRoot = FindOrCreateRoot(scene, "--- CORE & MANAGERS ---");
            CharacterSystemBuilder.WireSceneAndPreviewStage(scene, coreRoot, characters, out GameObject stageRoot, out Camera prevCam, out Transform turntableMount);
            EnsureMiningDepletionComponents(scene);
            BuildAndWireCanvasUI(scene, planets, crates, sprites, characters, stageRoot, prevCam, turntableMount);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AstroCore VerticalSlice] Konsept Ana Menü, Hangar, 6 Gezegen ve tüm UI ekranları kuruldu!");
            return "VERTICAL_SLICE_OK";
        }

        private static void EnsureTmpEssentialsImported()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
            }
        }

        private static void ConfigureLandscapePlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
        }

        private static void ConfigureUrpShadowDistances()
        {
            string[] rpPaths =
            {
                "Assets/Settings/Mobile_RPAsset.asset",
                "Assets/Settings/PC_RPAsset.asset"
            };
            for (int i = 0; i < rpPaths.Length; i++)
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPaths[i]);
                if (rp != null)
                {
                    rp.shadowDistance = 650f;
                    EditorUtility.SetDirty(rp);
                }
            }
        }

        private static void ConfigureSceneCameraRigForWorldScale()
        {
            var camRig = Object.FindAnyObjectByType<IsometricCameraRig>();
            if (camRig == null) return;

            camRig.ConfigureWorldScale(
                camDist: 260f,
                defOrtho: 48f,
                orthoLimits: new Vector2(10f, 280f),
                boundsX: new Vector2(-500f, 500f),
                boundsZ: new Vector2(-500f, 500f),
                fpEyeHeight: 2.96f);
            EditorUtility.SetDirty(camRig);
            if (camRig.TargetCamera != null)
            {
                EditorUtility.SetDirty(camRig.TargetCamera);
            }
        }

        private static Dictionary<string, Sprite> ImportAndLoadUISprites()
        {
            var borders = new Dictionary<string, Vector4>
            {
                ["UI_Btn_Bevel"] = new Vector4(32, 32, 32, 32),
                ["UI_Btn_Blue3D"] = new Vector4(32, 32, 32, 32),
                ["UI_Btn_Orange3D"] = new Vector4(32, 32, 32, 32),
                ["UI_Btn_Green3D"] = new Vector4(34, 34, 34, 34),
                ["UI_Settings_Frame"] = new Vector4(48, 48, 48, 48),
                ["UI_Pill_Capsule"] = new Vector4(36, 10, 36, 10),
                ["UI_Quality_Active"] = new Vector4(34, 24, 34, 24),
                ["UI_Quality_Idle"] = new Vector4(34, 24, 34, 24),
                ["UI_Card_Neon"] = new Vector4(32, 32, 32, 32),
                ["UI_Slider_Track"] = new Vector4(14, 4, 14, 4),
                ["UI_Slider_Fill"] = new Vector4(14, 4, 14, 4),
                ["Settings_SliderTrack_Exact"] = new Vector4(20, 4, 20, 4),
                ["Settings_SliderFill_Exact"] = new Vector4(20, 4, 20, 4),
                ["Hud_Planet_ProgTrack_Exact"] = new Vector4(16, 4, 16, 4),
                ["Hud_Planet_ProgFill_Exact"] = new Vector4(16, 4, 16, 4),
                ["UI_Dropdown_Box"] = new Vector4(24, 16, 24, 16)
            };

            var dict = new Dictionary<string, Sprite>();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UiArtFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    bool highResExact = fileName == "MainMenu_Backdrop_Exact"
                        || fileName == "Settings_Dialog_Exact"
                        || fileName == "GalaxyMap_Backdrop_Exact"
                        || fileName == "DailyReward_Dialog_Exact"
                        || fileName == "Hangar_Dialog_Exact"
                        || fileName == "Shop_Dialog_Exact"
                        || fileName == "CharacterSelect_Dialog_Exact"
                        || fileName == "Pause_Dialog_Exact"
                        || fileName == "Pause_Btn_HUD_Exact"
                        || fileName.StartsWith("Hud_");
                    int targetMaxSize = highResExact ? 2048 : importer.maxTextureSize;
                    TextureImporterCompression targetComp = highResExact ? TextureImporterCompression.Uncompressed : importer.textureCompression;

                    bool needsReimport = importer.textureType != TextureImporterType.Sprite
                        || importer.mipmapEnabled
                        || importer.maxTextureSize != targetMaxSize
                        || importer.textureCompression != targetComp;

                    if (borders.TryGetValue(fileName, out Vector4 b) && importer.spriteBorder != b)
                    {
                        importer.spriteBorder = b;
                        needsReimport = true;
                    }
                    if (needsReimport)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.mipmapEnabled = false;
                        importer.maxTextureSize = targetMaxSize;
                        importer.textureCompression = targetComp;
                        importer.SaveAndReimport();
                    }
                }

                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                {
                    dict[sp.name] = sp;
                }
            }
            return dict;
        }

        private static Sprite GetSprite(Dictionary<string, Sprite> sprites, string key)
        {
            return sprites != null && sprites.TryGetValue(key, out Sprite sp) ? sp : null;
        }

        private static List<ResourceDefinitionSO> CreateResources()
        {
            var copper = CreateOrUpdateResource("Assets/_Game/Data/Resources/Ore_Copper.asset", "copper", "Bakır Kristali", 6d, 2.5f, new Color(0.1f, 0.9f, 1f));
            var iron = CreateOrUpdateResource("Assets/_Game/Data/Resources/Ore_Iron.asset", "iron", "Demir Cevheri", 10d, 2.5f, new Color(0.75f, 0.8f, 0.85f));
            var sulfur = CreateOrUpdateResource("Assets/_Game/Data/Resources/Ore_Sulfur.asset", "sulfur", "Sülfür Kristali", 15d, 3.0f, new Color(1f, 0.9f, 0.15f));
            return new List<ResourceDefinitionSO> { copper, iron, sulfur };
        }

        private static ResourceDefinitionSO CreateOrUpdateResource(string path, string id, string name, double val, float mult, Color c)
        {
            var so = AssetDatabase.LoadAssetAtPath<ResourceDefinitionSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ResourceDefinitionSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.resourceId = id;
            so.displayName = name;
            so.rawUnitValue = val;
            so.refinedValueMultiplier = mult;
            so.crystalColor = c;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static List<PlanetConfigSO> CreatePlanets(List<ResourceDefinitionSO> res)
        {
            var palette01 = AssetDatabase.LoadAssetAtPath<ColonyPaletteSO>("Assets/_Game/Data/Planets/Palette_Planet01_RedDust.asset");
            var defs = new (string id, string title, float mult, double target, Color ground, Color accent)[]
            {
                ("DESERT-01", "Kızıl Çöl (DESERT-01)", 1.0f, 120d, new Color(0.87f, 0.47f, 0.27f), new Color(0.10f, 0.90f, 1.00f)),
                ("ICE-02", "Buzul Uydu (ICE-02)", 1.8f, 350d, new Color(0.45f, 0.68f, 0.85f), new Color(0.40f, 0.95f, 1.00f)),
                ("VOLCANIC-03", "Volkanik Kuşak (VOLCANIC-03)", 3.0f, 800d, new Color(0.28f, 0.22f, 0.24f), new Color(1.00f, 0.42f, 0.12f)),
                ("MUSHROOM-04", "Mantar Vadisi (MUSHROOM-04)", 5.0f, 1600d, new Color(0.32f, 0.24f, 0.48f), new Color(0.85f, 0.35f, 1.00f)),
                ("CYBER-05", "Siber Çekirdek (CYBER-05)", 8.5f, 3200d, new Color(0.12f, 0.16f, 0.24f), new Color(0.15f, 1.00f, 0.65f)),
                ("CRYSTAL-06", "Kristal Zirve (CRYSTAL-06)", 14.0f, 6500d, new Color(0.20f, 0.18f, 0.38f), new Color(0.95f, 0.25f, 0.85f))
            };

            var list = new List<PlanetConfigSO>();
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string path = $"Assets/_Game/Data/Planets/Planet_{i + 1:00}_{d.id}.asset";
                var p = AssetDatabase.LoadAssetAtPath<PlanetConfigSO>(path);
                if (p == null)
                {
                    p = ScriptableObject.CreateInstance<PlanetConfigSO>();
                    AssetDatabase.CreateAsset(p, path);
                }
                p.orderIndex = i;
                p.planetId = d.id;
                p.displayName = d.title;
                p.palette = palette01;
                p.groundTint = d.ground;
                p.accentTint = d.accent;
                p.incomeMultiplier = d.mult;
                p.completionTargetOre = d.target;
                p.nativeResources = new List<ResourceDefinitionSO>(res);
                p.completionBonusCredits = 500d * (i + 1);
                p.completionBonusShards = 15d * (i + 1);
                EditorUtility.SetDirty(p);
                list.Add(p);
            }
            return list;
        }

        private static List<UpgradeDefinitionSO> CreateUpgrades()
        {
            return new List<UpgradeDefinitionSO>
            {
                CreateOrUpdateUpgrade("Assets/_Game/Data/Upgrades/Upgrade_MiningSpeed.asset", UpgradeCategory.MiningSpeed, "Kazı Hızı", 35d, 1.16f, 0.25f),
                CreateOrUpdateUpgrade("Assets/_Game/Data/Upgrades/Upgrade_CargoCapacity.asset", UpgradeCategory.CargoCapacity, "Kargo Kapasitesi", 45d, 1.17f, 0.30f),
                CreateOrUpdateUpgrade("Assets/_Game/Data/Upgrades/Upgrade_DroneHangar.asset", UpgradeCategory.DroneHangar, "Yeni Drone", 120d, 1.45f, 1.0f),
                CreateOrUpdateUpgrade("Assets/_Game/Data/Upgrades/Upgrade_FlightThrusters.asset", UpgradeCategory.FlightThrusters, "Uçuş İticileri", 55d, 1.18f, 0.20f)
            };
        }

        private static UpgradeDefinitionSO CreateOrUpdateUpgrade(string path, UpgradeCategory cat, string name, double baseCost, float growth, float bonus)
        {
            var u = AssetDatabase.LoadAssetAtPath<UpgradeDefinitionSO>(path);
            if (u == null)
            {
                u = ScriptableObject.CreateInstance<UpgradeDefinitionSO>();
                AssetDatabase.CreateAsset(u, path);
            }
            u.category = cat;
            u.displayName = name;
            u.costCurrency = CurrencyType.GalacticCredits;
            u.baseCost = baseCost;
            u.costGrowthRate = growth;
            u.bonusPerLevel = bonus;
            EditorUtility.SetDirty(u);
            return u;
        }

        private static List<CrateDefinitionSO> CreateCrates()
        {
            var specs = new (CrateType type, string name, CurrencyType costCur, double cost, CurrencyType rewardCur, double minR, double maxR)[]
            {
                (CrateType.SupplyCrate,    "Supply Crate",     CurrencyType.GalacticCredits,  5000d, CurrencyType.GalacticCredits,  6500d,  9500d),
                (CrateType.RareChest,      "Rare Chest",       CurrencyType.CrystalShards,     100d, CurrencyType.GoldIngots,         15d,    35d),
                (CrateType.LegendaryVault, "Legendary Vault",  CurrencyType.GalacticCredits,     0d, CurrencyType.GoldIngots,         60d,   120d),
                (CrateType.DroneCapsule,   "Drone Capsule",    CurrencyType.CrystalShards,     200d, CurrencyType.PlasmaFuel,         45d,    90d),
                (CrateType.PlanetReward,   "Plasma Fuel Pack", CurrencyType.GalacticCredits, 12000d, CurrencyType.PlasmaFuel,         80d,   140d),
                (CrateType.MysteryPod,     "2X Speed Boost",   CurrencyType.CrystalShards,     150d, CurrencyType.GalacticCredits, 10000d, 18000d)
            };

            var list = new List<CrateDefinitionSO>();
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                string path = $"Assets/_Game/Data/Upgrades/Crate_{s.type}.asset";
                var c = AssetDatabase.LoadAssetAtPath<CrateDefinitionSO>(path);
                if (c == null)
                {
                    c = ScriptableObject.CreateInstance<CrateDefinitionSO>();
                    AssetDatabase.CreateAsset(c, path);
                }
                c.crateType = s.type;
                c.displayName = s.name;
                c.costCurrency = s.costCur;
                c.costAmount = s.cost;
                c.lootTable = new List<WeightedLootEntry>
                {
                    new WeightedLootEntry { label = "Ana Ödül", currency = s.rewardCur, minAmount = s.minR, maxAmount = s.maxR, weight = 75f },
                    new WeightedLootEntry { label = "Bonus Kredi", currency = CurrencyType.GalacticCredits, minAmount = 150d, maxAmount = 400d, weight = 25f }
                };
                EditorUtility.SetDirty(c);
                list.Add(c);
            }
            return list;
        }

        private static DailyRewardScheduleSO CreateDailySchedule()
        {
            string path = "Assets/_Game/Data/Upgrades/DailyRewards_7Day.asset";
            var d = AssetDatabase.LoadAssetAtPath<DailyRewardScheduleSO>(path);
            if (d == null)
            {
                d = ScriptableObject.CreateInstance<DailyRewardScheduleSO>();
                AssetDatabase.CreateAsset(d, path);
            }
            d.days = new List<DailyRewardEntry>
            {
                new DailyRewardEntry { dayNumber = 1, label = "Space Credits", currency = CurrencyType.GalacticCredits, amount = 250d },
                new DailyRewardEntry { dayNumber = 2, label = "Crystal Shards", currency = CurrencyType.CrystalShards, amount = 25d },
                new DailyRewardEntry { dayNumber = 3, label = "Plasma Fuel", currency = CurrencyType.PlasmaFuel, amount = 30d },
                new DailyRewardEntry { dayNumber = 4, label = "Gold Ingot", currency = CurrencyType.GoldIngots, amount = 15d },
                new DailyRewardEntry { dayNumber = 5, label = "Rare Chest", currency = CurrencyType.GalacticCredits, amount = 600d },
                new DailyRewardEntry { dayNumber = 6, label = "Mystery Pod", currency = CurrencyType.CrystalShards, amount = 50d },
                new DailyRewardEntry { dayNumber = 7, label = "Grand Prize", currency = CurrencyType.GalacticCredits, amount = 2000d }
            };
            EditorUtility.SetDirty(d);
            return d;
        }

        private static void WireManagers(Scene scene, List<PlanetConfigSO> planets, List<UpgradeDefinitionSO> upgrades, List<CrateDefinitionSO> crates, DailyRewardScheduleSO daily)
        {
            GameObject coreRoot = FindOrCreateRoot(scene, "--- CORE & MANAGERS ---");
            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();

            Renderer plateauRenderer = null;
            GameObject plateau = GameObject.Find("Planet_SphericalGlobe");
            if (plateau == null) plateau = GameObject.Find("Planet_MainPlateau");
            if (plateau != null) plateauRenderer = plateau.GetComponent<Renderer>();

            var planetMgr = EnsureManager<PlanetManager>(coreRoot, "PlanetManager");
            planetMgr.Configure(planets, plateauRenderer);
            EditorUtility.SetDirty(planetMgr);

            var upgradeMgr = EnsureManager<UpgradeManager>(coreRoot, "UpgradeManager");
            upgradeMgr.Configure(upgrades, hub);
            EditorUtility.SetDirty(upgradeMgr);

            var rewardSvc = EnsureManager<RewardService>(coreRoot, "RewardService");
            rewardSvc.Configure(crates, daily);
            EditorUtility.SetDirty(rewardSvc);

            var saveMgr = EnsureManager<SaveManager>(coreRoot, "SaveManager");
            EditorUtility.SetDirty(saveMgr);
        }

        private static void EnsureMiningDepletionComponents(Scene scene)
        {
            var mines = Object.FindObjectsByType<MiningStation>();
            foreach (var m in mines)
            {
                if (m.GetComponent<OreVeinDepletion>() == null)
                {
                    var dep = m.gameObject.AddComponent<OreVeinDepletion>();
                    EditorUtility.SetDirty(m.gameObject);
                    EditorUtility.SetDirty(dep);
                }
            }
        }

        private static void BuildAndWireCanvasUI(
            Scene scene,
            List<PlanetConfigSO> planets,
            List<CrateDefinitionSO> crates,
            Dictionary<string, Sprite> sprites,
            List<CharacterDefinitionSO> characters = null,
            GameObject charStageRoot = null,
            Camera charPrevCam = null,
            Transform charTurntableMount = null)
        {
            foreach (var rootObj in scene.GetRootGameObjects())
            {
                if (rootObj.name == "--- UI CANVAS ---" || rootObj.name == "EventSystem")
                {
                    Object.DestroyImmediate(rootObj);
                }
            }

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("--- UI CANVAS ---");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var uiMgr = canvasGo.AddComponent<UIManager>();

            // 1. Konsept Giriş / Ana Menü Ekranı (Görselle Birebir Düzen)
            GameObject menuPanel = CreateFullscreenPanel("MainMenuPanel", canvasGo.transform, Color.black);
            var menuView = menuPanel.AddComponent<MainMenuView>();
            BuildConceptMainMenuPanel(menuPanel.transform, menuView, sprites);

            // 2. Oyun İçi HUD Paneli (1920x1080 Yatay)
            GameObject hudPanel = CreateFullscreenPanel("GameplayHUDPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0f));
            var hudView = hudPanel.AddComponent<GameplayHUDView>();
            BuildHUDPanel(hudPanel.transform, hudView, sprites);

            // 3. Galaksi Haritası Paneli (modeller/harita.jpg Birebir Düzen)
            GameObject mapPanel = CreateFullscreenPanel("GalaxyMapPanel", canvasGo.transform, Color.black);
            var mapView = mapPanel.AddComponent<GalaxyMapView>();
            BuildGalaxyMapPanel(mapPanel.transform, mapView, planets, sprites);

            // 4. Hangar Paneli (1:1 Modal Overlay)
            GameObject hangarPanel = CreateFullscreenPanel("HangarPanel", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.66f));
            var hangarView = hangarPanel.AddComponent<HangarView>();
            BuildHangarPanel(hangarPanel.transform, hangarView, sprites);

            // 5. Mağaza & Günlük Ödül Panelleri (1:1 Modal Overlay)
            var shopDailyController = canvasGo.AddComponent<ShopAndDailyView>();
            GameObject shopPanel = CreateFullscreenPanel("ShopPanel", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.68f));
            BuildShopPanel(shopPanel.transform, shopDailyController, crates, sprites);

            GameObject dailyPanel = CreateFullscreenPanel("DailyRewardPanel", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.66f));
            BuildDailyPanel(dailyPanel.transform, shopDailyController, sprites);

            // 6. Ayarlar Paneli (Modal Overlay)
            GameObject settingsPanel = CreateFullscreenPanel("SettingsPanel", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.72f));
            var settingsView = settingsPanel.AddComponent<SettingsView>();
            BuildSettingsPanel(settingsPanel.transform, settingsView, sprites);

            // 7. 3D Karakter Seçim Paneli ("KARAKTER SEÇ" Modal Overlay)
            GameObject charSelectPanel = null;
            if (characters != null)
            {
                charSelectPanel = CharacterSystemBuilder.BuildCharacterSelectPanel(canvasGo.transform, sprites, characters, charStageRoot, charPrevCam, charTurntableMount);
            }

            // 8. Duraklatma (Pause) Menüsü Paneli (Modal Overlay - 1:1 Referans Tasarım)
            GameObject pausePanel = CreateFullscreenPanel("PausePanel", canvasGo.transform, new Color(0.03f, 0.05f, 0.10f, 0.68f));
            var pauseView = pausePanel.AddComponent<PauseView>();
            BuildPausePanel(pausePanel.transform, pauseView, sprites);

            // Tüm alt menülere (Galaksi Haritası, Hangar, Mağaza, Günlük Ödül, Ayarlar, Karakter Seç, Pause) ortak görünür "GERİ DÖN" butonu ekle
            Sprite backBtnSprite = GetSprite(sprites, "Hud_Btn_Back_Exact");
            AttachUniversalMenuBackButton(mapPanel.transform, backBtnSprite);
            AttachUniversalMenuBackButton(hangarPanel.transform, backBtnSprite);
            AttachUniversalMenuBackButton(shopPanel.transform, backBtnSprite);
            AttachUniversalMenuBackButton(dailyPanel.transform, backBtnSprite);
            AttachUniversalMenuBackButton(settingsPanel.transform, backBtnSprite);
            if (charSelectPanel != null)
            {
                AttachUniversalMenuBackButton(charSelectPanel.transform, backBtnSprite);
            }
            AttachUniversalMenuBackButton(pausePanel.transform, backBtnSprite);

            // Oyun Ana Menü ile başlar!
            uiMgr.ConfigurePanels(menuPanel, hudPanel, mapPanel, shopPanel, dailyPanel, settingsPanel, hangarPanel, UIScreenType.MainMenu, charSelectPanel, pausePanel);
            EditorUtility.SetDirty(canvasGo);
        }

        private static void BuildConceptMainMenuPanel(Transform parent, MainMenuView view, Dictionary<string, Sprite> sprites)
        {
            // Tam ekran 1:1 konsept ana menü tuvali (siyah kenar boşluğu olmadan %100 tam ekran kaplar)
            GameObject artRoot = CreateFullscreenPanel("MainMenuArtRoot", parent, Color.white);
            var bgImg = artRoot.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = GetSprite(sprites, "MainMenu_Backdrop_Exact");
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // ÜST 3 PARA BİRİMİ KAPSÜLÜ (Birebir konsept renkleri ve dikey-orta hizalı sayaçlar)
            TMP_Text crTxt = CreateNormalizedMenuCounter(
                "CreditsValueText", artRoot.transform,
                154f, 58f, 296f, 118f,
                "18,760", 36f, new Color(1.00f, 0.87f, 0.45f, 1f), TextAlignmentOptions.MidlineLeft);

            TMP_Text shTxt = CreateNormalizedMenuCounter(
                "ShardsValueText", artRoot.transform,
                426f, 58f, 572f, 118f,
                "201", 36f, new Color(0.84f, 0.64f, 1.00f, 1f), TextAlignmentOptions.MidlineLeft);

            TMP_Text rightGoldTxt = CreateNormalizedMenuCounter(
                "RightGoldValueText", artRoot.transform,
                1654f, 58f, 1774f, 118f,
                "180", 36f, new Color(0.52f, 0.91f, 1.00f, 1f), TextAlignmentOptions.Midline);

            // SOL ORTA: "KARAKTER SEÇ" 3D Karakter Seçim Kartı (Sağdaki DAILY REWARD kartıyla tam simetrik!)
            var charSelectBtn = CreateExactMainMenuButton("CharacterSelectCard", artRoot.transform, 70f, 666f, 230f, 804f, GetSprite(sprites, "MainMenu_Btn_Characters_Exact"), includeBottomLabelHitbox: true);
            TMP_Text charBtnLbl = CreateNormalizedMenuCounter("CharacterSelectLabel", artRoot.transform, 52f, 806f, 248f, 844f, "KARAKTER SEÇ", 24f, Color.white, TextAlignmentOptions.Midline);
            charBtnLbl.outlineWidth = 0.2f;
            charBtnLbl.outlineColor = new Color(0.02f, 0.06f, 0.14f, 0.95f);

            // SOL ALT 3 KART: GALAXY MAP | HANGAR | SHOP (Tek ve temiz GALAXY MAP butonu)
            var mapBtn = CreateExactMainMenuButton("GalaxyMapCard", artRoot.transform, 70f, 868f, 230f, 1028f, GetSprite(sprites, "MainMenu_Btn_GalaxyMap_Exact"), includeBottomLabelHitbox: true);
            var hangarBtn = CreateExactMainMenuButton("HangarCard", artRoot.transform, 256f, 868f, 416f, 1028f, GetSprite(sprites, "MainMenu_Btn_Hangar_Exact"), includeBottomLabelHitbox: true);
            var shopBtn = CreateExactMainMenuButton("ShopCard", artRoot.transform, 442f, 868f, 602f, 1028f, GetSprite(sprites, "MainMenu_Btn_Shop_Exact"), includeBottomLabelHitbox: true);

            // ORTA ALT: Parlak Neon Yeşil 3D PLAY Butonu
            var playBtn = CreateExactMainMenuButton("PlayButton", artRoot.transform, 742f, 878f, 1178f, 1024f, GetSprite(sprites, "MainMenu_Btn_Play_Exact"), includeBottomLabelHitbox: false);

            // SAĞ ALT 2 KART: DAILY REWARD | SETTINGS (Tek ve temiz DAILY REWARD butonu!)
            var dailyBtn = CreateExactMainMenuButton("DailyRewardCard", artRoot.transform, 1506f, 868f, 1666f, 1028f, GetSprite(sprites, "MainMenu_Btn_DailyReward_Exact"), includeBottomLabelHitbox: true);
            var settingsBtn = CreateExactMainMenuButton("SettingsCard", artRoot.transform, 1692f, 868f, 1852f, 1028f, GetSprite(sprites, "MainMenu_Btn_Settings_Exact"), includeBottomLabelHitbox: true);

            view.WireReferences(playBtn, mapBtn, null, hangarBtn, shopBtn, dailyBtn, null, settingsBtn, crTxt, shTxt, rightGoldTxt, charSelectBtn);
        }

        private static void SetNormalizedMenuBox1080(GameObject go, float x1, float y1, float x2, float y2)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(x1 / 1920f, 1f - (y2 / 1080f));
            rt.anchorMax = new Vector2(x2 / 1920f, 1f - (y1 / 1080f));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateNormalizedMenuCounter(
            string name, Transform parent,
            float x1, float y1, float x2, float y2,
            string defaultText, float fontSize, Color textColor, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetNormalizedMenuBox1080(go, x1, y1, x2, y2);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = fontSize;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateExactMainMenuButton(
            string name, Transform parent,
            float x1, float y1, float x2, float y2,
            Sprite exactSprite, bool includeBottomLabelHitbox)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetNormalizedMenuBox1080(go, x1, y1, x2, y2);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = exactSprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.90f, 0.98f, 1f, 1f);
            cb.pressedColor = new Color(0.74f, 0.80f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            if (includeBottomLabelHitbox)
            {
                var hitGo = new GameObject("LabelHitbox");
                hitGo.transform.SetParent(go.transform, false);
                var hitRt = hitGo.AddComponent<RectTransform>();
                hitRt.anchorMin = new Vector2(-0.08f, -0.26f);
                hitRt.anchorMax = new Vector2(1.08f, 0f);
                hitRt.offsetMin = Vector2.zero;
                hitRt.offsetMax = Vector2.zero;
                var hitImg = hitGo.AddComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(0f, 0f, 0f, 0f);
                hitImg.raycastTarget = true;
            }

            return btn;
        }

        private static void BuildHUDPanel(Transform parent, GameplayHUDView view, Dictionary<string, Sprite> sprites)
        {
            // Üst mavi şerit kaldırıldı: her bilgi öğesi üst hizada bağımsız, renkli ve modern bilim-kurgu kapsülleri olarak dizilir
            UnityEngine.UI.Slider progSlider = CreateHudPlanetBadge(
                parent,
                new Vector2(24f, -14f),
                new Vector2(500f, 94f),
                GetSprite(sprites, "Hud_Planet_Card_Exact"),
                GetSprite(sprites, "Hud_Planet_ProgTrack_Exact"),
                GetSprite(sprites, "Hud_Planet_ProgFill_Exact"),
                out TMP_Text pName,
                out TMP_Text pPct);

            TMP_Text crTxt = CreateHudCurrencyBadge("CreditsBadge", "CreditsText", parent, new Vector2(544f, -18f), new Vector2(276f, 86f), GetSprite(sprites, "Hud_Pill_Credits_Exact"), "0");
            TMP_Text shTxt = CreateHudCurrencyBadge("ShardsBadge", "ShardsText", parent, new Vector2(838f, -18f), new Vector2(268f, 86f), GetSprite(sprites, "Hud_Pill_Shards_Exact"), "0");
            TMP_Text fuTxt = CreateHudCurrencyBadge("FuelBadge", "FuelText", parent, new Vector2(1124f, -18f), new Vector2(268f, 86f), GetSprite(sprites, "Hud_Pill_Fuel_Exact"), "0");
            TMP_Text goTxt = CreateHudCurrencyBadge("GoldBadge", "GoldText", parent, new Vector2(1410f, -18f), new Vector2(268f, 86f), GetSprite(sprites, "Hud_Pill_Gold_Exact"), "0");

            // Sağ Üst Duraklatma (Pause) Butonu - üst kapsüllerle aynı hizada
            var pauseBtn = CreateHudPauseButton(parent, GetSprite(sprites, "Pause_Btn_HUD_Exact"));

            view.WireReferences(pName, pPct, progSlider, crTxt, shTxt, fuTxt, goTxt, null, null, null, null, null, null, null, null, null, null, null, pauseBtn);
            CharacterSystemBuilder.BuildOrUpdateMovementControlUI(parent);
            BuildInventoryHotbarUI(parent, sprites);
            BuildFirstPersonCrosshairUI(parent);
            BuildStage1ProgressionHUD(parent);
            BuildBuildingInteractionSheet(parent, sprites);
            BuildBaseDoorPromptUI(parent, sprites);
            BuildBackpackInventoryUI(parent);
        }

        private static void BuildGalaxyMapPanel(Transform parent, GalaxyMapView view, List<PlanetConfigSO> planets, Dictionary<string, Sprite> sprites)
        {
            // Tam ekran 1:1 konsept Galaksi Haritası tuvali (siyah kenar boşluğu olmadan %100 tam ekran kaplar)
            GameObject artRoot = CreateFullscreenPanel("GalaxyMapArtRoot", parent, Color.white);
            var bgImg = artRoot.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = GetSprite(sprites, "GalaxyMap_Backdrop_Exact");
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // Üst kaynak barına tıklandığında (veya ESC tuşuyla) önceki ekrana (Ana Menü / HUD) dönüş sağlar
            var backGo = new GameObject("TopDockReturnHitbox");
            backGo.transform.SetParent(artRoot.transform, false);
            SetNormalizedMenuBox1080(backGo, 460f, 0f, 1460f, 88f);
            var backImg = backGo.AddComponent<UnityEngine.UI.Image>();
            backImg.color = new Color(1f, 1f, 1f, 0f);
            backImg.raycastTarget = true;
            var backBtn = backGo.AddComponent<UnityEngine.UI.Button>();
            backBtn.targetGraphic = backImg;

            // 6 Gezegen Düğümü (modeller/harita.jpg üzerindeki tam piksel koordinatlarıyla)
            var nodeSpecs = new (string id, string spriteKey, float x1, float y1, float x2, float y2, bool hasBottomLabel)[]
            {
                ("DESERT-01",   "GalaxyMap_Node_01_Desert",   84f,  96f,  568f, 468f, true),
                ("ICE-02",      "GalaxyMap_Node_02_Ice",     720f,  68f, 1204f, 468f, true),
                ("VOLCANIC-03", "GalaxyMap_Node_03_Volcanic",1348f, 80f, 1844f, 468f, true),
                ("MUSHROOM-04", "GalaxyMap_Node_04_Mushroom", 76f, 566f,  576f, 972f, true),
                ("CYBER-05",    "GalaxyMap_Node_05_Cyber",   718f, 574f, 1210f, 956f, false),
                ("CRYSTAL-06",  "GalaxyMap_Node_06_Crystal",1348f, 566f, 1844f, 972f, true),
            };

            var slots = new List<GalaxyMapView.PlanetCardSlot>(nodeSpecs.Length);
            for (int i = 0; i < nodeSpecs.Length; i++)
            {
                var spec = nodeSpecs[i];
                string pId = i < planets.Count && planets[i] != null ? planets[i].planetId : spec.id;
                UnityEngine.UI.Button nodeBtn = CreateExactPlanetNodeButton(
                    $"PlanetNode_{pId}",
                    artRoot.transform,
                    spec.x1, spec.y1, spec.x2, spec.y2,
                    GetSprite(sprites, spec.spriteKey),
                    spec.hasBottomLabel,
                    out RectTransform nodeRt);

                slots.Add(new GalaxyMapView.PlanetCardSlot
                {
                    planetId = pId,
                    warpButton = nodeBtn,
                    nodeTransform = nodeRt
                });
            }

            // Alt Orta: Parlak Neon Yeşil 3D "WARP TO PLANET" Aksiyon Butonu
            UnityEngine.UI.Button warpConfirmBtn = CreateExactMainMenuButton(
                "WarpToPlanetButton",
                artRoot.transform,
                985f, 972f, 1363f, 1054f,
                GetSprite(sprites, "GalaxyMap_Btn_Warp_Exact"),
                includeBottomLabelHitbox: false);

            view.WireReferences(backBtn, warpConfirmBtn, slots);
        }

        private static UnityEngine.UI.Button CreateExactPlanetNodeButton(
            string name, Transform parent,
            float x1, float y1, float x2, float y2,
            Sprite nodeSprite, bool includeBottomLabelHitbox,
            out RectTransform rt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetNormalizedMenuBox1080(go, x1, y1, x2, y2);
            rt = go.GetComponent<RectTransform>();

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = nodeSprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.76f, 0.84f, 0.92f, 1f);
            cb.disabledColor = Color.white;
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            if (includeBottomLabelHitbox)
            {
                var hitGo = new GameObject("PlanetTitleHitbox");
                hitGo.transform.SetParent(go.transform, false);
                var hitRt = hitGo.AddComponent<RectTransform>();
                hitRt.anchorMin = new Vector2(0.10f, -0.16f);
                hitRt.anchorMax = new Vector2(0.90f, 0f);
                hitRt.offsetMin = Vector2.zero;
                hitRt.offsetMax = Vector2.zero;
                var hitImg = hitGo.AddComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(0f, 0f, 0f, 0f);
                hitImg.raycastTarget = true;
            }

            return btn;
        }

        private static void BuildHangarPanel(Transform parent, HangarView view, Dictionary<string, Sprite> sprites)
        {
            Sprite dialogSp = GetSprite(sprites, "Hangar_Dialog_Exact");
            Sprite closeSp = GetSprite(sprites, "Hangar_CloseX_Exact");
            Sprite upgBtnSp = GetSprite(sprites, "Hangar_Btn_Upgrade_Exact");
            Sprite deploySp = GetSprite(sprites, "Hangar_Btn_Deploy_Exact");
            Sprite fillBlueSp = GetSprite(sprites, "Hangar_BarFill_Blue");
            Sprite fillGreenSp = GetSprite(sprites, "Hangar_BarFill_Green");
            Sprite fillOrangeSp = GetSprite(sprites, "Hangar_BarFill_Orange");
            Sprite slot1Sp = GetSprite(sprites, "Hangar_Slot01_Exact");
            Sprite slot2Sp = GetSprite(sprites, "Hangar_Slot02_Exact");
            Sprite slot3Sp = GetSprite(sprites, "Hangar_Slot03_Exact");
            Sprite slot4LockedSp = GetSprite(sprites, "Hangar_Slot04_Locked");

            var safeFrame = new GameObject("HangarSafeBounds");
            safeFrame.transform.SetParent(parent, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.03f, 0.02f);
            safeRt.anchorMax = new Vector2(0.97f, 0.97f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("HangarWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1794f / 1042f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = dialogSp;
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            // Sağ Üst Kırmızı X Kapatma Butonu
            UnityEngine.UI.Button closeBtn = CreateNormalizedHangarButton("HangarCloseButton", win.transform, 1762f, 46f, 1864f, 148f, closeSp, dimWhenDisabled: false, out _);

            // Sol Önizleme < ve > Hologram Ok Butonları
            UnityEngine.UI.Button prevArrowBtn = CreateNormalizedHangarInvisibleButton("PrevDroneArrowBtn", win.transform, 160f, 380f, 240f, 520f);
            UnityEngine.UI.Button nextArrowBtn = CreateNormalizedHangarInvisibleButton("NextDroneArrowBtn", win.transform, 858f, 380f, 938f, 520f);

            // Sol Alt 4 Drone Filo Yuvası (DRONE 01, DRONE 02, DRONE 03, LOCKED / DRONE 04)
            var slot1Btn = CreateNormalizedHangarButton("DroneSlot01", win.transform, 148f, 798f, 336f, 975f, slot1Sp, dimWhenDisabled: false, out _);
            var slot2Btn = CreateNormalizedHangarButton("DroneSlot02", win.transform, 356f, 798f, 540f, 975f, slot2Sp, dimWhenDisabled: false, out _);
            var slot3Btn = CreateNormalizedHangarButton("DroneSlot03", win.transform, 562f, 798f, 748f, 975f, slot3Sp, dimWhenDisabled: false, out _);
            var slot4Btn = CreateNormalizedHangarButton("DroneSlot04", win.transform, 770f, 798f, 954f, 975f, slot4LockedSp, dimWhenDisabled: false, out var slot4Img);

            var slotBtns = new List<UnityEngine.UI.Button> { slot1Btn, slot2Btn, slot3Btn, slot4Btn };
            var slotRts = new List<RectTransform>
            {
                slot1Btn.GetComponent<RectTransform>(),
                slot2Btn.GetComponent<RectTransform>(),
                slot3Btn.GetComponent<RectTransform>(),
                slot4Btn.GetComponent<RectTransform>()
            };

            // Sağ Sütun 3 Canlı Yükseltme Kartı (MINING SPEED, CARGO CAPACITY, FLIGHT THRUSTERS)
            var rows = new List<HangarView.HangarUpgradeRow>
            {
                BuildHangarUpgradeRow("MiningSpeedRow", win.transform, UpgradeCategory.MiningSpeed, fillBlueSp, upgBtnSp,
                    lvlBox: (1026f, 350f, 1150f, 402f),
                    costBox: (1540f, 248f, 1756f, 296f),
                    barBox: (1162f, 342f, 1464f, 378f),
                    btnBox: (1488f, 313f, 1748f, 396f)),

                BuildHangarUpgradeRow("CargoCapacityRow", win.transform, UpgradeCategory.CargoCapacity, fillGreenSp, upgBtnSp,
                    lvlBox: (1026f, 596f, 1150f, 650f),
                    costBox: (1540f, 496f, 1756f, 544f),
                    barBox: (1162f, 587f, 1464f, 623f),
                    btnBox: (1488f, 548f, 1748f, 632f)),

                BuildHangarUpgradeRow("FlightThrustersRow", win.transform, UpgradeCategory.FlightThrusters, fillOrangeSp, upgBtnSp,
                    lvlBox: (1026f, 812f, 1150f, 868f),
                    costBox: (1540f, 716f, 1756f, 764f),
                    barBox: (1162f, 809f, 1464f, 845f),
                    btnBox: (1488f, 766f, 1748f, 850f))
            };

            // Sağ Alt Parlak Neon Yeşil "DEPLOY NEW DRONE" Butonu
            UnityEngine.UI.Button deployBtn = CreateNormalizedHangarButton("DeployNewDroneBtn", win.transform, 1434f, 848f, 1776f, 990f, deploySp, dimWhenDisabled: true, out _);

            view.WireExactReferences(closeBtn, prevArrowBtn, nextArrowBtn, slotBtns, slotRts, slot4Img, slot3Sp, slot4LockedSp, rows, deployBtn);
        }

        private static HangarView.HangarUpgradeRow BuildHangarUpgradeRow(
            string prefix,
            Transform winParent,
            UpgradeCategory category,
            Sprite barFillSp,
            Sprite upgBtnSp,
            (float x1, float y1, float x2, float y2) lvlBox,
            (float x1, float y1, float x2, float y2) costBox,
            (float x1, float y1, float x2, float y2) barBox,
            (float x1, float y1, float x2, float y2) btnBox)
        {
            TMP_Text lvlTxt = CreateNormalizedHangarLabel($"{prefix}_LevelText", winParent, lvlBox.x1, lvlBox.y1, lvlBox.x2, lvlBox.y2, "LVL 1", 30f, TextAlignmentOptions.Midline);
            TMP_Text costTxt = CreateNormalizedHangarLabel($"{prefix}_CostText", winParent, costBox.x1, costBox.y1, costBox.x2, costBox.y2, "35 CREDITS", 26f, TextAlignmentOptions.MidlineLeft);

            var trackGo = new GameObject($"{prefix}_BarContainer");
            trackGo.transform.SetParent(winParent, false);
            SetNormalizedHangarBox(trackGo, barBox.x1, barBox.y1, barBox.x2, barBox.y2);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.55f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = barFillSp;
            fillImg.preserveAspect = false;
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            UnityEngine.UI.Button upgBtn = CreateNormalizedHangarButton($"{prefix}_UpgradeBtn", winParent, btnBox.x1, btnBox.y1, btnBox.x2, btnBox.y2, upgBtnSp, dimWhenDisabled: true, out _);

            return new HangarView.HangarUpgradeRow
            {
                category = category,
                levelText = lvlTxt,
                costText = costTxt,
                barFillRect = fillRt,
                upgradeButton = upgBtn
            };
        }

        private static void SetNormalizedHangarBox(GameObject go, float x1, float y1, float x2, float y2)
        {
            const float WX = 74f, WY = 18f, WW = 1794f, WH = 1042f;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2((x1 - WX) / WW, 1f - ((y2 - WY) / WH));
            rt.anchorMax = new Vector2((x2 - WX) / WW, 1f - ((y1 - WY) / WH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateNormalizedHangarLabel(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            string text, float maxFontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedHangarBox(go, x1, y1, x2, y2);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = maxFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = maxFontSize;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateNormalizedHangarButton(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            Sprite sprite, bool dimWhenDisabled,
            out UnityEngine.UI.Image img)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedHangarBox(go, x1, y1, x2, y2);

            img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.75f, 0.82f, 0.90f, 1f);
            cb.disabledColor = dimWhenDisabled ? new Color(0.62f, 0.68f, 0.75f, 0.92f) : Color.white;
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }

        private static UnityEngine.UI.Button CreateNormalizedHangarInvisibleButton(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedHangarBox(go, x1, y1, x2, y2);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            return btn;
        }

        private static void BuildShopPanel(Transform parent, ShopAndDailyView view, List<CrateDefinitionSO> crates, Dictionary<string, Sprite> sprites)
        {
            Sprite dialogSp = GetSprite(sprites, "Shop_Dialog_Exact");
            Sprite closeSp = GetSprite(sprites, "Shop_CloseX_Exact");
            Sprite tabActiveSp = GetSprite(sprites, "Shop_Tab_ActiveBlank");
            Sprite tabIdleSp = GetSprite(sprites, "Shop_Tab_IdleBlank");

            // Her ekran oranında kesilmeyi önleyen güvenli modal çerçeve (modeller/shop.jpg 1499x1246 orantısıyla birebir)
            var safeFrame = new GameObject("ShopSafeBounds");
            safeFrame.transform.SetParent(parent, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.06f, 0.03f);
            safeRt.anchorMax = new Vector2(0.94f, 0.96f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("ShopWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1499f / 1246f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = dialogSp;
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            // Sağ Üst Kırmızı X Kapatma Butonu
            UnityEngine.UI.Button closeBtn = CreateNormalizedShopButton("ShopCloseButton", win.transform, 1420f, 45f, 1499f, 146f, closeSp, includeUpperCardHitbox: false, out _);

            // Dinamik Sekme Katmanı (CURRENCIES veya BOOSTS seçildiğinde aktifleşir; CHESTS seçiliyken orijinal piksel görünüm korunur)
            var tabOverlayRoot = new GameObject("DynamicTabOverlay");
            tabOverlayRoot.transform.SetParent(win.transform, false);
            var torRt = tabOverlayRoot.AddComponent<RectTransform>();
            torRt.anchorMin = Vector2.zero;
            torRt.anchorMax = Vector2.one;
            torRt.offsetMin = Vector2.zero;
            torRt.offsetMax = Vector2.zero;

            var tabDefs = new (string title, float x1, float y1, float x2, float y2)[]
            {
                ("CHESTS",     243f, 149f,  565f, 237f),
                ("CURRENCIES", 577f, 149f,  899f, 237f),
                ("BOOSTS",     911f, 149f, 1233f, 237f),
            };

            var tabImgs = new List<UnityEngine.UI.Image>(3);
            for (int i = 0; i < tabDefs.Length; i++)
            {
                var td = tabDefs[i];
                var tGo = new GameObject($"TabVisual_{td.title}");
                tGo.transform.SetParent(tabOverlayRoot.transform, false);
                SetNormalizedShopBox(tGo, td.x1, td.y1, td.x2, td.y2);
                var tImg = tGo.AddComponent<UnityEngine.UI.Image>();
                tImg.sprite = i == 0 ? tabActiveSp : tabIdleSp;
                tImg.preserveAspect = false;
                tImg.color = Color.white;
                tImg.raycastTarget = false;
                tabImgs.Add(tImg);

                TMP_Text tLbl = CreateLabel("Label", tGo.transform, td.title, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 28f, TextAlignmentOptions.Midline);
                tLbl.fontStyle = FontStyles.Bold;
                tLbl.textWrappingMode = TextWrappingModes.NoWrap;
                tLbl.enableAutoSizing = true;
                tLbl.fontSizeMin = 12f;
                tLbl.fontSizeMax = 28f;
            }
            tabOverlayRoot.SetActive(false);

            // 3 Sekme Tıklama Butonu (CHESTS | CURRENCIES | BOOSTS)
            var tabBtns = new List<UnityEngine.UI.Button>(3);
            for (int i = 0; i < tabDefs.Length; i++)
            {
                var td = tabDefs[i];
                var hitGo = new GameObject($"ShopTabBtn_{td.title}");
                hitGo.transform.SetParent(win.transform, false);
                SetNormalizedShopBox(hitGo, td.x1, td.y1, td.x2, td.y2);
                var hitImg = hitGo.AddComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(1f, 1f, 1f, 0f);
                hitImg.raycastTarget = true;
                var tBtn = hitGo.AddComponent<UnityEngine.UI.Button>();
                tBtn.targetGraphic = hitImg;
                tabBtns.Add(tBtn);
            }

            // 6 Mağaza Öğesi (SUPPLY CRATE, RARE CHEST, LEGENDARY VAULT, DRONE CAPSULE, PLASMA FUEL PACK, 2X SPEED BOOST)
            var itemSpecs = new (string spriteKey, float x1, float y1, float x2, float y2, int tabCat)[]
            {
                ("Shop_Btn_Item01",  120f,  597f,  463f,  687f, 0),
                ("Shop_Btn_Item02",  577f,  597f,  919f,  687f, 0),
                ("Shop_Btn_Item03", 1019f,  597f, 1361f,  687f, 0),
                ("Shop_Btn_Item04",  120f, 1057f,  463f, 1146f, 0),
                ("Shop_Btn_Item05",  577f, 1057f,  919f, 1146f, 1),
                ("Shop_Btn_Item06", 1019f, 1057f, 1361f, 1146f, 2),
            };

            var slots = new List<ShopAndDailyView.CrateButtonSlot>(itemSpecs.Length);
            for (int i = 0; i < itemSpecs.Length && i < crates.Count; i++)
            {
                var sp = itemSpecs[i];
                UnityEngine.UI.Button buyBtn = CreateNormalizedShopButton(
                    $"ShopItemBtn_{crates[i].crateType}",
                    win.transform,
                    sp.x1, sp.y1, sp.x2, sp.y2,
                    GetSprite(sprites, sp.spriteKey),
                    includeUpperCardHitbox: true,
                    out RectTransform btnRt);

                slots.Add(new ShopAndDailyView.CrateButtonSlot
                {
                    crate = crates[i],
                    buyButton = buyBtn,
                    buttonTransform = btnRt,
                    tabCategoryIndex = sp.tabCat
                });
            }

            view.WireShopExactReferences(closeBtn, slots, tabBtns, tabOverlayRoot, tabImgs, tabActiveSp, tabIdleSp);
        }

        private static void SetNormalizedShopBox(GameObject go, float x1, float y1, float x2, float y2)
        {
            const float SW = 1499f, SH = 1246f;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(x1 / SW, 1f - (y2 / SH));
            rt.anchorMax = new Vector2(x2 / SW, 1f - (y1 / SH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static UnityEngine.UI.Button CreateNormalizedShopButton(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            Sprite sprite, bool includeUpperCardHitbox,
            out RectTransform rt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedShopBox(go, x1, y1, x2, y2);
            rt = go.GetComponent<RectTransform>();

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.75f, 0.82f, 0.90f, 1f);
            cb.disabledColor = Color.white;
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            if (includeUpperCardHitbox)
            {
                var cardHit = new GameObject("CardBodyHitbox");
                cardHit.transform.SetParent(go.transform, false);
                var cRt = cardHit.AddComponent<RectTransform>();
                cRt.anchorMin = new Vector2(-0.10f, 1f);
                cRt.anchorMax = new Vector2(1.10f, 4.35f);
                cRt.offsetMin = Vector2.zero;
                cRt.offsetMax = Vector2.zero;
                var cImg = cardHit.AddComponent<UnityEngine.UI.Image>();
                cImg.color = new Color(0f, 0f, 0f, 0f);
                cImg.raycastTarget = true;
            }

            return btn;
        }

        private static void BuildDailyPanel(Transform parent, ShopAndDailyView view, Dictionary<string, Sprite> sprites)
        {
            Sprite dialogSp = GetSprite(sprites, "DailyReward_Dialog_Exact");
            Sprite closeSp = GetSprite(sprites, "DailyReward_CloseX_Exact");
            Sprite claimSp = GetSprite(sprites, "DailyReward_BtnClaim_Exact");
            Sprite checkSp = GetSprite(sprites, "DailyReward_Checkmark_Exact");

            // Her ekran oranında üstten/alttan/yandan kesilmeyi önleyen güvenli modal çerçeve (modeller/GÜNLÜK-ÖDÜL EKRAN.jpg orantısıyla birebir)
            var safeFrame = new GameObject("DailyRewardSafeBounds");
            safeFrame.transform.SetParent(parent, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.05f, 0.035f);
            safeRt.anchorMax = new Vector2(0.95f, 0.945f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("DailyRewardWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1456f / 974f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = dialogSp;
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            // Sağ Üst Kırmızı X Kapatma Butonu
            UnityEngine.UI.Button closeBtn = CreateNormalizedDailyButton("DailyCloseButton", win.transform, 1590f, 95f, 1692f, 197f, closeSp, dimWhenDisabled: false);

            // Alt Orta Parlak Neon Yeşil "CLAIM REWARD" + Hediye Kutusu Butonu
            UnityEngine.UI.Button claimBtn = CreateNormalizedDailyButton("ClaimDailyButton", win.transform, 736f, 886f, 1202f, 1030f, claimSp, dimWhenDisabled: true);

            // DAY 3 .. DAY 7 Kartları Üzerinde Dinamik 3D Yeşil Onay İşareti (Ödül alındığında anında belirir!)
            var checkPositions = new (string name, float x1, float y1, float x2, float y2)[]
            {
                ("Day3Checkmark", 1016f, 326f, 1138f, 438f),
                ("Day4Checkmark",  402f, 646f,  524f, 758f),
                ("Day5Checkmark",  712f, 646f,  834f, 758f),
                ("Day6Checkmark", 1016f, 646f, 1138f, 758f),
                ("Day7Checkmark", 1378f, 460f, 1518f, 588f),
            };

            var checkImgs = new List<UnityEngine.UI.Image>(checkPositions.Length);
            for (int i = 0; i < checkPositions.Length; i++)
            {
                var cp = checkPositions[i];
                var chkGo = new GameObject(cp.name);
                chkGo.transform.SetParent(win.transform, false);
                SetNormalizedDailyBox(chkGo, cp.x1, cp.y1, cp.x2, cp.y2);
                var chkImg = chkGo.AddComponent<UnityEngine.UI.Image>();
                chkImg.sprite = checkSp;
                chkImg.preserveAspect = true;
                chkImg.color = Color.white;
                chkImg.raycastTarget = false;
                chkGo.SetActive(false);
                checkImgs.Add(chkImg);
            }

            view.WireDailyReferences(closeBtn, claimBtn, null, checkImgs);
        }

        private static void SetNormalizedDailyBox(GameObject go, float x1, float y1, float x2, float y2)
        {
            const float WX = 242f, WY = 62f, WW = 1456f, WH = 974f;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2((x1 - WX) / WW, 1f - ((y2 - WY) / WH));
            rt.anchorMax = new Vector2((x2 - WX) / WW, 1f - ((y1 - WY) / WH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static UnityEngine.UI.Button CreateNormalizedDailyButton(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            Sprite sprite, bool dimWhenDisabled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedDailyBox(go, x1, y1, x2, y2);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.75f, 0.82f, 0.90f, 1f);
            cb.disabledColor = dimWhenDisabled ? new Color(0.62f, 0.68f, 0.72f, 0.92f) : Color.white;
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }

        private static void BuildSettingsPanel(Transform parent, SettingsView view, Dictionary<string, Sprite> sprites)
        {
            Sprite dialogBaseSprite = GetSprite(sprites, "Settings_Dialog_Exact");
            Sprite closeSp = GetSprite(sprites, "Settings_CloseX_Exact");
            Sprite toggleOnSp = GetSprite(sprites, "Settings_ToggleOn_Exact");
            Sprite toggleOffSp = GetSprite(sprites, "Settings_ToggleOff_Exact");
            Sprite qActiveSp = GetSprite(sprites, "Settings_QualityActive_Exact");
            Sprite qIdleSp = GetSprite(sprites, "Settings_QualityIdle_Exact");
            Sprite trackSp = GetSprite(sprites, "Settings_SliderTrack_Exact");
            Sprite fillSp = GetSprite(sprites, "Settings_SliderFill_Exact");
            Sprite knobSp = GetSprite(sprites, "Settings_SliderKnob_Exact");
            Sprite langBoxSp = GetSprite(sprites, "Settings_LangBox_Exact");
            Sprite cloudSp = GetSprite(sprites, "Settings_BtnCloudSave_Exact");
            Sprite supSp = GetSprite(sprites, "Settings_BtnSupport_Exact");

            // Güvenli dış çerçeve alanı (sol/sağ %14, alt %8, üst %9 boşluk -> her ekran oranında tam sığar ve arkadaki menü kartları görünür!)
            var safeFrame = new GameObject("SettingsSafeBounds");
            safeFrame.transform.SetParent(parent, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.14f, 0.07f);
            safeRt.anchorMax = new Vector2(0.86f, 0.92f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("SettingsWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1350f / 940f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = dialogBaseSprite;
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            // Sağ Üst Kapatma (X)
            var closeBtn = CreateNormalizedSpriteButton("CloseButton", win.transform, 1525f, 113f, 1635f, 223f, closeSp, string.Empty, 0f, out _, out _);

            // Sol Sütun: Music & SFX Sliders
            var musicSlider = CreateNormalizedSlider("MusicSlider", win.transform, 514f, 352f, 946f, 388f, trackSp, fillSp, knobSp, 0.72f);
            var sfxSlider = CreateNormalizedSlider("SfxSlider", win.transform, 514f, 509f, 946f, 545f, trackSp, fillSp, knobSp, 0.66f);

            // Sol Alt: Graphics Quality (LOW / MEDIUM / HIGH)
            var lowBtn = CreateNormalizedSpriteButton("QualityLowBtn", win.transform, 378f, 680f, 584f, 786f, qIdleSp, "LOW", 26f, out var lowImg, out var lowLbl);
            var medBtn = CreateNormalizedSpriteButton("QualityMedBtn", win.transform, 578f, 680f, 784f, 786f, qIdleSp, "MEDIUM", 26f, out var medImg, out var medLbl);
            var highBtn = CreateNormalizedSpriteButton("QualityHighBtn", win.transform, 775f, 680f, 981f, 786f, qActiveSp, "HIGH", 27f, out var highImg, out var highLbl);

            // Sağ Sütun: Vibration, Notifications, Battery Saver Toggles
            var vibBtn = CreateNormalizedSpriteButton("VibrationToggleBtn", win.transform, 1371f, 278f, 1531f, 362f, toggleOnSp, string.Empty, 0f, out var vibImg, out _);
            var notifBtn = CreateNormalizedSpriteButton("NotificationsToggleBtn", win.transform, 1371f, 384f, 1531f, 468f, toggleOnSp, string.Empty, 0f, out var notifImg, out _);
            var batBtn = CreateNormalizedSpriteButton("BatteryToggleBtn", win.transform, 1371f, 489f, 1531f, 573f, toggleOffSp, string.Empty, 0f, out var batImg, out _);

            // Sağ Alt: Language Dropdown
            var langBtn = CreateNormalizedSpriteButton("LanguageDropdownBtn", win.transform, 1122f, 689f, 1530f, 776f, langBoxSp, "ENGLISH / TÜRKÇE", 24f, out _, out var langTxt);
            if (langTxt != null)
            {
                langTxt.alignment = TextAlignmentOptions.Left;
                langTxt.rectTransform.offsetMin = new Vector2(24f, 0f);
                langTxt.rectTransform.offsetMax = new Vector2(-62f, 0f);
            }

            // Alt Orta: Cloud Save & Support
            var cloudBtn = CreateNormalizedSpriteButton("CloudSaveBtn", win.transform, 540f, 845f, 952f, 956f, cloudSp, string.Empty, 0f, out _, out _);
            var supportBtn = CreateNormalizedSpriteButton("SupportBtn", win.transform, 968f, 845f, 1380f, 956f, supSp, string.Empty, 0f, out _, out _);

            view.WireExactReferences(
                closeBtn, musicSlider, sfxSlider,
                toggleOnSp, toggleOffSp,
                vibBtn, vibImg,
                notifBtn, notifImg,
                batBtn, batImg,
                qActiveSp, qIdleSp,
                lowBtn, lowImg, lowLbl,
                medBtn, medImg, medLbl,
                highBtn, highImg, highLbl,
                langBtn, langTxt,
                cloudBtn, supportBtn);
        }

        private static UnityEngine.UI.Slider CreateHudPlanetBadge(
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite cardSprite,
            Sprite trackSprite,
            Sprite fillSprite,
            out TMP_Text planetNameText,
            out TMP_Text planetPctText)
        {
            var go = new GameObject("PlanetProgressBadge");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = cardSprite;
            bg.preserveAspect = false;
            bg.color = Color.white;
            bg.raycastTarget = false;

            planetNameText = CreateLabel(
                "PlanetNameText", go.transform, "Kızıl Çöl (DESERT-01)",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-6f, -15f), new Vector2(-194f, 34f),
                22, TextAlignmentOptions.Left);
            planetNameText.fontStyle = FontStyles.Bold;
            planetNameText.textWrappingMode = TextWrappingModes.NoWrap;
            planetNameText.overflowMode = TextOverflowModes.Ellipsis;

            planetPctText = CreateLabel(
                "PlanetPercentText", go.transform, "%0",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -15f), new Vector2(75f, 28f),
                20, TextAlignmentOptions.Center);
            planetPctText.fontStyle = FontStyles.Bold;
            planetPctText.color = new Color(0.45f, 1.00f, 0.90f, 1f);

            // Alt kısımda parlak camgöbeği-zümrüt ilerleme çubuğu
            var sliderGo = new GameObject("PlanetProgressSlider");
            sliderGo.transform.SetParent(go.transform, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.offsetMin = new Vector2(86f, 17f);
            sRt.offsetMax = new Vector2(-20f, 35f);

            var trackImg = sliderGo.AddComponent<UnityEngine.UI.Image>();
            trackImg.sprite = trackSprite;
            trackImg.type = trackSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            trackImg.color = Color.white;
            trackImg.raycastTarget = false;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(2f, 2f);
            faRt.offsetMax = new Vector2(-2f, -2f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var fRt = fillGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = fillSprite;
            fillImg.type = fillSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            var slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.interactable = false;
            slider.transition = UnityEngine.UI.Selectable.Transition.None;
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            return slider;
        }

        private static TMP_Text CreateHudCurrencyBadge(
            string badgeName,
            string textName,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite pillSprite,
            string initialValue)
        {
            var go = new GameObject(badgeName);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = pillSprite;
            bg.preserveAspect = false;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var valGo = new GameObject(textName);
            valGo.transform.SetParent(go.transform, false);
            var vrt = valGo.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = new Vector2(76f, 10f);
            vrt.offsetMax = new Vector2(-20f, -32f);

            var tmp = valGo.AddComponent<TextMeshProUGUI>();
            tmp.text = initialValue;
            tmp.fontSize = 27f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;

            var sh = valGo.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.88f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return tmp;
        }

        private static UnityEngine.UI.Button CreateHudPauseButton(Transform parent, Sprite hudPauseSprite)
        {
            var go = new GameObject("PauseButton");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -18f);
            rt.sizeDelta = new Vector2(180f, 86f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = hudPauseSprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.76f, 0.86f, 0.94f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }

        private static UnityEngine.UI.Button AttachUniversalMenuBackButton(Transform menuPanel, Sprite backSprite)
        {
            if (menuPanel == null) return null;

            Transform existing = menuPanel.Find("UniversalBackButton");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("UniversalBackButton");
            go.transform.SetParent(menuPanel, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -18f);
            rt.sizeDelta = new Vector2(204f, 72f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = backSprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.99f, 1f, 1f);
            cb.pressedColor = new Color(0.76f, 0.86f, 0.94f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            go.AddComponent<MenuBackNavigationButton>();
            return btn;
        }

        private static void BuildBuildingInteractionSheet(Transform hudParent, Dictionary<string, Sprite> sprites)
        {
            var controllerGo = new GameObject("BuildingInteractionController");
            controllerGo.transform.SetParent(hudParent, false);
            var ctrlRt = controllerGo.AddComponent<RectTransform>();
            ctrlRt.anchorMin = Vector2.zero;
            ctrlRt.anchorMax = Vector2.one;
            ctrlRt.offsetMin = Vector2.zero;
            ctrlRt.offsetMax = Vector2.zero;
            var sheetView = controllerGo.AddComponent<BuildingInteractionSheetView>();

            Sprite rounded14 = CreateRoundedRectSprite("Hud_ModernCard_R14", 14);
            Sprite rounded10 = CreateRoundedRectSprite("Hud_ModernBtn_R10", 10);
            Sprite rounded6  = CreateRoundedRectSprite("Hud_ModernPill_R6", 6);

            // 2. Referans Görselle Birebir Modern Koyu Kart (İnce Çelik-Mavi Kontur + Mat Lacivert Zemin)
            var cardGo = new GameObject("BuildingInspectorCard");
            cardGo.transform.SetParent(controllerGo.transform, false);
            var cRt = cardGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 142f);
            cRt.sizeDelta = new Vector2(760f, 258f);

            var cardOutline = cardGo.AddComponent<UnityEngine.UI.Image>();
            cardOutline.sprite = rounded14;
            cardOutline.type = UnityEngine.UI.Image.Type.Sliced;
            cardOutline.color = new Color(0.20f, 0.38f, 0.48f, 0.96f); // Zarif çelik-mavi 2px çerçeve
            cardOutline.raycastTarget = true;

            var cardInner = new GameObject("CardInnerFill");
            cardInner.transform.SetParent(cardGo.transform, false);
            var ciRt = cardInner.AddComponent<RectTransform>();
            ciRt.anchorMin = Vector2.zero;
            ciRt.anchorMax = Vector2.one;
            ciRt.offsetMin = new Vector2(2f, 2f);
            ciRt.offsetMax = new Vector2(-2f, -2f);
            var cardBg = cardInner.AddComponent<UnityEngine.UI.Image>();
            cardBg.sprite = rounded14;
            cardBg.type = UnityEngine.UI.Image.Type.Sliced;
            cardBg.color = new Color(0.055f, 0.088f, 0.128f, 0.96f); // Mat koyu antrasit-lacivert zemin
            cardBg.raycastTarget = false;

            TMP_Text titleTxt = CreateLabel(
                "TitleText", cardGo.transform, "DEMİR CEVHERİ - HAM DAMAR",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), new Vector2(-240f, 36f),
                27, TextAlignmentOptions.Left);
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(0.97f, 0.98f, 1.00f, 1f);

            // Sağ Üst x1 / x10 / MAX mod butonları (Ham damarda otomatik gizlenir, otomasyon kurulunca görünür!) + Temiz Mercan Kırmızı X
            var b1 = CreateModernModePill("Buy1Btn", cardGo.transform, new Vector2(-212f, -20f), "x1", rounded6, out var b1Img, width: 48f, height: 34f);
            var b10 = CreateModernModePill("Buy10Btn", cardGo.transform, new Vector2(-158f, -20f), "x10", rounded6, out var b10Img, width: 52f, height: 34f);
            var bMax = CreateModernModePill("BuyMaxBtn", cardGo.transform, new Vector2(-98f, -20f), "MAX", rounded6, out var bMaxImg, width: 58f, height: 34f);
            var closeBtn = CreateModernModePill("CloseSheetBtn", cardGo.transform, new Vector2(-24f, -18f), "X", rounded6, out var closeImg, width: 40f, height: 40f);
            closeImg.color = new Color(0.68f, 0.29f, 0.30f, 1f); // Referans mat mercan-kırmızı X butonu

            TMP_Text statsTxt = CreateLabel(
                "StatsText", cardGo.transform, "Durum: <color=#D9A754>Elle Kazım (Kazma ile Vur)</color>  |  Otomasyon: <color=#8A99AA>Kurulmadı</color>",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(-56f, 28f),
                19, TextAlignmentOptions.Left);
            statsTxt.color = new Color(0.88f, 0.92f, 0.96f, 1f);

            // Bilgi Bandı / İlerleme Çubuğu (Koyu antrasit-siyah ferah şerit)
            var mileTrack = new GameObject("MilestoneBarTrack");
            mileTrack.transform.SetParent(cardGo.transform, false);
            var mtRt = mileTrack.AddComponent<RectTransform>();
            mtRt.anchorMin = new Vector2(0f, 1f);
            mtRt.anchorMax = new Vector2(1f, 1f);
            mtRt.pivot = new Vector2(0.5f, 1f);
            mtRt.anchoredPosition = new Vector2(0f, -104f);
            mtRt.sizeDelta = new Vector2(-56f, 34f);
            var mtImg = mileTrack.AddComponent<UnityEngine.UI.Image>();
            mtImg.sprite = rounded6;
            mtImg.type = UnityEngine.UI.Image.Type.Sliced;
            mtImg.color = new Color(0.028f, 0.052f, 0.082f, 0.98f);

            var mileFill = new GameObject("MilestoneFill");
            mileFill.transform.SetParent(mileTrack.transform, false);
            var mfRt = mileFill.AddComponent<RectTransform>();
            mfRt.anchorMin = Vector2.zero;
            mfRt.anchorMax = new Vector2(0f, 1f);
            mfRt.offsetMin = new Vector2(2f, 2f);
            mfRt.offsetMax = new Vector2(-2f, -2f);
            var mfImg = mileFill.AddComponent<UnityEngine.UI.Image>();
            mfImg.sprite = rounded6;
            mfImg.type = UnityEngine.UI.Image.Type.Sliced;
            mfImg.color = new Color(0.14f, 0.56f, 0.72f, 0.85f);

            TMP_Text mileLbl = CreateLabel(
                "MilestoneLabel", mileTrack.transform, "Otomatik Kazıcı kurulduğunda bu maden kendi kendine üretim yapmaya başlar.",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, 0f),
                16, TextAlignmentOptions.Center);
            mileLbl.color = new Color(0.92f, 0.95f, 0.98f, 0.96f);

            // Alt 2 Modern Temiz Aksiyon Butonu (Sol: Zümrüt Yeşil, Sağ: Zengin Kehribar-Turuncu)
            var primBtn = CreateModernSheetButton(
                "PrimaryUpgradeBtn", cardGo.transform,
                new Vector2(28f, 22f), new Vector2(0f, 0f), new Vector2(340f, 82f),
                rounded10,
                new Color(0.11f, 0.48f, 0.26f, 1f),
                new Color(0.10f, 0.24f, 0.18f, 0.88f),
                "+ OTOMATİK KAZICI KUR\n100 Kredi", out TMP_Text primLbl);

            var secBtn = CreateModernSheetButton(
                "SecondaryActionBtn", cardGo.transform,
                new Vector2(-28f, 22f), new Vector2(1f, 0f), new Vector2(340f, 82f),
                rounded10,
                new Color(0.77f, 0.47f, 0.03f, 1f),
                new Color(0.32f, 0.22f, 0.08f, 0.88f),
                ">> 1. ŞAHIS KAZI\n(Crosshair Modu)", out TMP_Text secLbl);

            sheetView.WireReferences(
                cardGo, titleTxt, statsTxt, mileLbl, mfRt, closeBtn,
                b1, b1Img, b10, b10Img, bMax, bMaxImg,
                primBtn, primLbl, secBtn, secLbl);

            cardGo.SetActive(false);
        }

        private static UnityEngine.UI.Button CreateModernModePill(
            string name, Transform parent, Vector2 topRightPos, string label,
            Sprite roundedSprite, out UnityEngine.UI.Image bgImg, float width = 52f, float height = 34f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            rt.sizeDelta = new Vector2(width, height);

            bgImg = go.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = roundedSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = new Color(0.10f, 0.20f, 0.34f, 0.94f);

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImg;

            TMP_Text lbl = CreateLabel("Text", go.transform, label, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 17, TextAlignmentOptions.Center);
            lbl.fontStyle = FontStyles.Bold;
            lbl.color = Color.white;
            return btn;
        }

        private static UnityEngine.UI.Button CreateModernSheetButton(
            string name, Transform parent,
            Vector2 anchoredPos, Vector2 anchorAndPivot, Vector2 size,
            Sprite roundedSprite, Color normalColor, Color disabledColor,
            string initialText, out TMP_Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = roundedSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = Color.white;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = normalColor;
            cb.highlightedColor = normalColor * 1.12f;
            cb.pressedColor = normalColor * 0.85f;
            cb.selectedColor = normalColor;
            cb.disabledColor = disabledColor;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            label = CreateLabel("Label", go.transform, initialText, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, -10f), 21, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.lineSpacing = 4f;
            return btn;
        }

        private static Sprite CreateRoundedRectSprite(string assetName, int radiusPx)
        {
            string spPath = $"Assets/_Game/Art/UI/{assetName}.asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(spPath);
            if (existing != null) return existing;

            const int sz = 64;
            int r = Mathf.Clamp(radiusPx, 4, 24);
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                name = $"Tex_{assetName}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (sz - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (sz - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            AssetDatabase.CreateAsset(tex, $"Assets/_Game/Art/UI/Tex_{assetName}.asset");
            int b = r + 2;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sp.name = assetName;
            AssetDatabase.CreateAsset(sp, spPath);
            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(sp);
            return sp;
        }

        private static void BuildBaseDoorPromptUI(Transform hudParent, Dictionary<string, Sprite> sprites)
        {
            var ctrlGo = new GameObject("BaseDoorPromptController");
            ctrlGo.transform.SetParent(hudParent, false);
            var ctrlRt = ctrlGo.AddComponent<RectTransform>();
            ctrlRt.anchorMin = Vector2.zero;
            ctrlRt.anchorMax = Vector2.one;
            ctrlRt.offsetMin = Vector2.zero;
            ctrlRt.offsetMax = Vector2.zero;

            var promptUi = ctrlGo.AddComponent<BaseDoorPromptUI>();

            Sprite enterSp = GetSprite(sprites, "Hud_Btn_ActionGreen");
            Sprite exitSp = GetSprite(sprites, "Hud_Btn_ActionAmber");

            var btnGo = new GameObject("BaseDoorActionButton");
            btnGo.transform.SetParent(ctrlGo.transform, false);
            var bRt = btnGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0f);
            bRt.anchorMax = new Vector2(1f, 0f);
            bRt.pivot = new Vector2(1f, 0f);
            bRt.anchoredPosition = new Vector2(-36f, 44f);
            bRt.sizeDelta = new Vector2(304f, 76f);

            var bgImg = btnGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = enterSp;
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            var btn = btnGo.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.80f, 0.88f, 0.94f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            TMP_Text lbl = CreateLabel(
                "DoorActionLabel", btnGo.transform, ">> ÜSSE GİR  [E]",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, -8f),
                22, TextAlignmentOptions.Center);
            lbl.fontStyle = FontStyles.Bold;

            promptUi.WireReferences(btnGo, btn, bgImg, lbl, enterSp, exitSp);
            btnGo.SetActive(false);
        }

        private static void BuildInventoryHotbarUI(Transform hudParent, Dictionary<string, Sprite> sprites)
        {
            var barGo = new GameObject("InventoryHotbarPanel");
            barGo.transform.SetParent(hudParent, false);
            var barRt = barGo.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 22f);
            barRt.sizeDelta = new Vector2(408f, 106f);

            var barBg = barGo.AddComponent<UnityEngine.UI.Image>();
            barBg.color = new Color(0.03f, 0.08f, 0.16f, 0.86f);
            barBg.raycastTarget = true;

            var topAccent = new GameObject("TopNeonLine");
            topAccent.transform.SetParent(barGo.transform, false);
            var taRt = topAccent.AddComponent<RectTransform>();
            taRt.anchorMin = new Vector2(0f, 1f);
            taRt.anchorMax = new Vector2(1f, 1f);
            taRt.pivot = new Vector2(0.5f, 1f);
            taRt.anchoredPosition = Vector2.zero;
            taRt.sizeDelta = new Vector2(0f, 3f);
            var taImg = topAccent.AddComponent<UnityEngine.UI.Image>();
            taImg.color = new Color(0.18f, 0.86f, 1.00f, 0.90f);
            taImg.raycastTarget = false;

            var hotbarUi = barGo.AddComponent<InventoryHotbarUI>();
            var slotRefs = new InventoryHotbarUI.HotbarSlotRefs[4];

            Sprite pickaxeIcon = GetSprite(sprites, "Icon_Tool_MiningPickaxe");
            const float slotSize = 84f;
            const float gap = 12f;
            float startX = -((4f * slotSize + 3f * gap) * 0.5f) + (slotSize * 0.5f);

            for (int i = 0; i < 4; i++)
            {
                var slotGo = new GameObject($"HotbarSlot_{i + 1}");
                slotGo.transform.SetParent(barGo.transform, false);
                var sRt = slotGo.AddComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.5f, 0.5f);
                sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.anchoredPosition = new Vector2(startX + i * (slotSize + gap), -1f);
                sRt.sizeDelta = new Vector2(slotSize, slotSize);

                var borderImg = slotGo.AddComponent<UnityEngine.UI.Image>();
                borderImg.color = new Color(0.20f, 0.56f, 0.80f, 0.55f);
                borderImg.raycastTarget = true;

                var btn = slotGo.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = borderImg;

                var innerGo = new GameObject("InnerBg");
                innerGo.transform.SetParent(slotGo.transform, false);
                var inRt = innerGo.AddComponent<RectTransform>();
                inRt.anchorMin = Vector2.zero;
                inRt.anchorMax = Vector2.one;
                inRt.offsetMin = new Vector2(3f, 3f);
                inRt.offsetMax = new Vector2(-3f, -3f);
                var innerImg = innerGo.AddComponent<UnityEngine.UI.Image>();
                innerImg.color = new Color(0.05f, 0.11f, 0.21f, 0.92f);
                innerImg.raycastTarget = false;

                UnityEngine.UI.Image iconImg = null;
                if (i == 0 && pickaxeIcon != null)
                {
                    var iconGo = new GameObject("ItemIcon");
                    iconGo.transform.SetParent(innerGo.transform, false);
                    var icRt = iconGo.AddComponent<RectTransform>();
                    icRt.anchorMin = new Vector2(0.12f, 0.20f);
                    icRt.anchorMax = new Vector2(0.88f, 0.94f);
                    icRt.offsetMin = Vector2.zero;
                    icRt.offsetMax = Vector2.zero;
                    iconImg = iconGo.AddComponent<UnityEngine.UI.Image>();
                    iconImg.sprite = pickaxeIcon;
                    iconImg.preserveAspect = true;
                    iconImg.color = Color.white;
                    iconImg.raycastTarget = false;
                }

                TMP_Text keyTxt = CreateLabel(
                    "KeyNum", innerGo.transform, (i + 1).ToString(),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(6f, -3f), new Vector2(22f, 20f),
                    13, TextAlignmentOptions.TopLeft);
                keyTxt.color = new Color(0.60f, 0.84f, 0.98f, 0.85f);
                keyTxt.fontStyle = FontStyles.Bold;

                string slotLabel = i == 0 ? "KAZMA" : "BOŞ";
                TMP_Text lblTxt = CreateLabel(
                    "SlotLabel", innerGo.transform, slotLabel,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 2f), new Vector2(-4f, 20f),
                    12, TextAlignmentOptions.Bottom);
                lblTxt.color = i == 0 ? new Color(0.76f, 0.92f, 1.00f, 0.92f) : new Color(0.45f, 0.56f, 0.68f, 0.55f);
                lblTxt.fontStyle = FontStyles.Bold;

                slotRefs[i] = new InventoryHotbarUI.HotbarSlotRefs
                {
                    button = btn,
                    background = innerImg,
                    borderGlow = borderImg,
                    iconImage = iconImg,
                    keyText = keyTxt,
                    labelText = lblTxt
                };
            }

            hotbarUi.WireSlots(slotRefs);
        }

        private static void BuildFirstPersonCrosshairUI(Transform hudParent)
        {
            var ctrlGo = new GameObject("FirstPersonCrosshairController");
            ctrlGo.transform.SetParent(hudParent, false);
            var ctrlRt = ctrlGo.AddComponent<RectTransform>();
            ctrlRt.anchorMin = Vector2.zero;
            ctrlRt.anchorMax = Vector2.one;
            ctrlRt.offsetMin = Vector2.zero;
            ctrlRt.offsetMax = Vector2.zero;

            var crosshairUi = ctrlGo.AddComponent<FirstPersonCrosshairUI>();

            var rootGo = new GameObject("CrosshairCenterRoot");
            rootGo.transform.SetParent(ctrlGo.transform, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.sizeDelta = new Vector2(280f, 80f);

            var dotContainerGo = new GameObject("DotContainer");
            dotContainerGo.transform.SetParent(rootGo.transform, false);
            var dotRt = dotContainerGo.AddComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.pivot = new Vector2(0.5f, 0.5f);
            dotRt.anchoredPosition = Vector2.zero;
            dotRt.sizeDelta = new Vector2(14f, 14f);

            Sprite dotSprite = CreateCircleDotSprite();

            var outlineImg = dotContainerGo.AddComponent<UnityEngine.UI.Image>();
            outlineImg.sprite = dotSprite;
            outlineImg.color = new Color(0.02f, 0.05f, 0.10f, 0.78f);
            outlineImg.raycastTarget = false;

            var coreGo = new GameObject("DotCore");
            coreGo.transform.SetParent(dotContainerGo.transform, false);
            var coreRt = coreGo.AddComponent<RectTransform>();
            coreRt.anchorMin = new Vector2(0.5f, 0.5f);
            coreRt.anchorMax = new Vector2(0.5f, 0.5f);
            coreRt.pivot = new Vector2(0.5f, 0.5f);
            coreRt.anchoredPosition = Vector2.zero;
            coreRt.sizeDelta = new Vector2(8f, 8f);
            var coreImg = coreGo.AddComponent<UnityEngine.UI.Image>();
            coreImg.sprite = dotSprite;
            coreImg.color = Color.white;
            coreImg.raycastTarget = false;

            TMP_Text promptTxt = CreateLabel(
                "CrosshairTargetPrompt", rootGo.transform, "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(280f, 28f),
                17, TextAlignmentOptions.Top);
            promptTxt.fontStyle = FontStyles.Bold;
            promptTxt.color = new Color(0.90f, 0.98f, 1.00f, 0.96f);
            promptTxt.outlineWidth = 0.22f;
            promptTxt.outlineColor = new Color(0.02f, 0.06f, 0.12f, 0.95f);
            promptTxt.gameObject.SetActive(false);

            crosshairUi.WireReferences(rootGo, dotRt, outlineImg, coreImg, promptTxt);
        }

        private static void BuildStage1ProgressionHUD(Transform hudParent)
        {
            var panelGo = new GameObject("Stage1ProgressionPanel");
            panelGo.transform.SetParent(hudParent, false);
            var pRt = panelGo.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 1f);
            pRt.anchorMax = new Vector2(0f, 1f);
            pRt.pivot = new Vector2(0f, 1f);
            pRt.anchoredPosition = new Vector2(24f, -118f);
            pRt.sizeDelta = new Vector2(410f, 114f);

            var bgImg = panelGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.03f, 0.09f, 0.18f, 0.84f);
            bgImg.raycastTarget = false;

            var accent = new GameObject("LeftNeonStrip");
            accent.transform.SetParent(panelGo.transform, false);
            var aRt = accent.AddComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f);
            aRt.anchorMax = new Vector2(0f, 1f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.anchoredPosition = Vector2.zero;
            aRt.sizeDelta = new Vector2(4f, 0f);
            var aImg = accent.AddComponent<UnityEngine.UI.Image>();
            aImg.color = new Color(0.22f, 0.90f, 1.00f, 0.95f);
            aImg.raycastTarget = false;

            TMP_Text packTxt = CreateLabel(
                "BackpackLabel", panelGo.transform, "SIRT ÇANTASI: 0 / 40 Cevher",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -10f), new Vector2(-28f, 22f),
                15, TextAlignmentOptions.Left);
            packTxt.fontStyle = FontStyles.Bold;
            packTxt.color = new Color(0.84f, 0.96f, 1.00f, 1f);

            var trackGo = new GameObject("BackpackBarTrack");
            trackGo.transform.SetParent(panelGo.transform, false);
            var trRt = trackGo.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.anchoredPosition = new Vector2(2f, -36f);
            trRt.sizeDelta = new Vector2(-32f, 12f);
            var trImg = trackGo.AddComponent<UnityEngine.UI.Image>();
            trImg.color = new Color(0.06f, 0.14f, 0.25f, 0.96f);
            trImg.raycastTarget = false;

            var fillGo = new GameObject("BackpackBarFill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var fRt = fillGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = new Vector2(0f, 1f);
            fRt.offsetMin = new Vector2(2f, 2f);
            fRt.offsetMax = new Vector2(-2f, -2f);
            var fImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fImg.color = new Color(0.22f, 0.88f, 1.00f, 1f);
            fImg.raycastTarget = false;

            TMP_Text stageHdr = CreateLabel(
                "StageHeader", panelGo.transform, "AŞAMA 1 (1/4) · MANUEL KEŞİF & İLK KAZI",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(16f, 34f), new Vector2(-28f, 20f),
                13, TextAlignmentOptions.Left);
            stageHdr.fontStyle = FontStyles.Bold;
            stageHdr.color = new Color(0.42f, 0.88f, 1.00f, 0.95f);

            TMP_Text objTxt = CreateLabel(
                "ObjectiveText", panelGo.transform, "Bakır veya Demir damarına bakıp Sol Tık ile kazmayla vur",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(16f, 10f), new Vector2(-28f, 22f),
                14, TextAlignmentOptions.Left);
            objTxt.color = new Color(0.94f, 0.98f, 1.00f, 0.96f);

            // Ekran ortası üstünde kısa geri bildirim bandı (Toast)
            var toastGo = new GameObject("Stage1ToastBanner");
            toastGo.transform.SetParent(hudParent, false);
            var tRt = toastGo.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -124f);
            tRt.sizeDelta = new Vector2(580f, 44f);

            var tBg = toastGo.AddComponent<UnityEngine.UI.Image>();
            tBg.color = new Color(0.03f, 0.08f, 0.16f, 0.88f);
            tBg.raycastTarget = false;
            var tGroup = toastGo.AddComponent<CanvasGroup>();
            tGroup.blocksRaycasts = false;

            TMP_Text tLbl = CreateLabel(
                "ToastText", toastGo.transform, "",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-24f, -6f),
                18, TextAlignmentOptions.Center);
            tLbl.fontStyle = FontStyles.Bold;

            var progHud = panelGo.AddComponent<Stage1ProgressionHUD>();
            progHud.WireReferences(packTxt, fRt, fImg, stageHdr, objTxt, toastGo, tGroup, tLbl);
        }

        private static void BuildBackpackInventoryUI(Transform hudParent)
        {
            var ctrlGo = new GameObject("BackpackInventoryController");
            ctrlGo.transform.SetParent(hudParent, false);
            var ctrlRt = ctrlGo.AddComponent<RectTransform>();
            ctrlRt.anchorMin = Vector2.zero;
            ctrlRt.anchorMax = Vector2.one;
            ctrlRt.offsetMin = Vector2.zero;
            ctrlRt.offsetMax = Vector2.zero;

            var ui = ctrlGo.AddComponent<BackpackInventoryModalUI>();

            Sprite rounded14 = CreateRoundedRectSprite("Hud_ModernCard_R14", 14);
            Sprite rounded10 = CreateRoundedRectSprite("Hud_ModernBtn_R10", 10);
            Sprite rounded6  = CreateRoundedRectSprite("Hud_ModernPill_R6", 6);

            // 1. Alt Envanter Barının Hemen Sağında Modern Yuvarlatılmış "ÇANTA [B]" Butonu
            var btnGo = new GameObject("BackpackHudButton");
            btnGo.transform.SetParent(ctrlGo.transform, false);
            var bRt = btnGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(276f, 22f);
            bRt.sizeDelta = new Vector2(124f, 106f);

            var borderImg = btnGo.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = rounded10;
            borderImg.type = UnityEngine.UI.Image.Type.Sliced;
            borderImg.color = new Color(0.20f, 0.38f, 0.48f, 0.96f);
            borderImg.raycastTarget = true;

            var openBtn = btnGo.AddComponent<UnityEngine.UI.Button>();
            openBtn.targetGraphic = borderImg;

            var innerGo = new GameObject("Inner");
            innerGo.transform.SetParent(btnGo.transform, false);
            var inRt = innerGo.AddComponent<RectTransform>();
            inRt.anchorMin = Vector2.zero;
            inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(2f, 2f);
            inRt.offsetMax = new Vector2(-2f, -2f);
            var inImg = innerGo.AddComponent<UnityEngine.UI.Image>();
            inImg.sprite = rounded10;
            inImg.type = UnityEngine.UI.Image.Type.Sliced;
            inImg.color = new Color(0.055f, 0.088f, 0.128f, 0.96f);
            inImg.raycastTarget = false;

            TMP_Text btnTitle = CreateLabel(
                "Title", innerGo.transform, "ÇANTA [B]",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(-8f, 24f),
                15, TextAlignmentOptions.Center);
            btnTitle.fontStyle = FontStyles.Bold;
            btnTitle.color = new Color(0.42f, 0.92f, 1.00f, 1f);

            TMP_Text badgeTxt = CreateLabel(
                "Badge", innerGo.transform, "0 / 40",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -12f), new Vector2(-10f, -34f),
                20, TextAlignmentOptions.Center);
            badgeTxt.fontStyle = FontStyles.Bold;
            badgeTxt.color = Color.white;

            // 2. Referans Görselle Birebir Modern Yuvarlatılmış Sırt Çantası Envanteri Penceresi
            var modalOverlay = new GameObject("BackpackModalOverlay");
            modalOverlay.transform.SetParent(ctrlGo.transform, false);
            var moRt = modalOverlay.AddComponent<RectTransform>();
            moRt.anchorMin = Vector2.zero;
            moRt.anchorMax = Vector2.one;
            moRt.offsetMin = Vector2.zero;
            moRt.offsetMax = Vector2.zero;
            var moBg = modalOverlay.AddComponent<UnityEngine.UI.Image>();
            moBg.color = new Color(0.02f, 0.04f, 0.08f, 0.72f);
            moBg.raycastTarget = true;

            var winGo = new GameObject("BackpackWindow");
            winGo.transform.SetParent(modalOverlay.transform, false);
            var wRt = winGo.AddComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.5f, 0.5f);
            wRt.anchorMax = new Vector2(0.5f, 0.5f);
            wRt.pivot = new Vector2(0.5f, 0.5f);
            wRt.anchoredPosition = Vector2.zero;
            wRt.sizeDelta = new Vector2(740f, 476f);

            var winBorder = winGo.AddComponent<UnityEngine.UI.Image>();
            winBorder.sprite = rounded14;
            winBorder.type = UnityEngine.UI.Image.Type.Sliced;
            winBorder.color = new Color(0.20f, 0.38f, 0.48f, 0.96f);

            var winBody = new GameObject("Body");
            winBody.transform.SetParent(winGo.transform, false);
            var wbRt = winBody.AddComponent<RectTransform>();
            wbRt.anchorMin = Vector2.zero;
            wbRt.anchorMax = Vector2.one;
            wbRt.offsetMin = new Vector2(2f, 2f);
            wbRt.offsetMax = new Vector2(-2f, -2f);
            var wbImg = winBody.AddComponent<UnityEngine.UI.Image>();
            wbImg.sprite = rounded14;
            wbImg.type = UnityEngine.UI.Image.Type.Sliced;
            wbImg.color = new Color(0.048f, 0.082f, 0.125f, 0.98f);

            TMP_Text hdr = CreateLabel(
                "ModalHeader", winBody.transform, "SIRT ÇANTASI ENVANTERİ",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -22f), new Vector2(-110f, 38f),
                29, TextAlignmentOptions.Left);
            hdr.fontStyle = FontStyles.Bold;
            hdr.color = new Color(0.97f, 0.98f, 1.00f, 1f);

            var closeGo = new GameObject("CloseButton");
            closeGo.transform.SetParent(winBody.transform, false);
            var cRt = closeGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-22f, -20f);
            cRt.sizeDelta = new Vector2(44f, 44f);
            var cImg = closeGo.AddComponent<UnityEngine.UI.Image>();
            cImg.sprite = rounded6;
            cImg.type = UnityEngine.UI.Image.Type.Sliced;
            cImg.color = new Color(0.76f, 0.24f, 0.25f, 1f);
            var closeBtn = closeGo.AddComponent<UnityEngine.UI.Button>();
            closeBtn.targetGraphic = cImg;
            TMP_Text cTxt = CreateLabel("X", closeGo.transform, "X", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, TextAlignmentOptions.Center);
            cTxt.fontStyle = FontStyles.Bold;
            cTxt.color = Color.white;

            TMP_Text capHeader = CreateLabel(
                "CapacityHeader", winBody.transform, "ÇANTA KAPASİTESİ: 0 / 40 Cevher (%0)",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -72f), new Vector2(-56f, 26f),
                18, TextAlignmentOptions.Left);
            capHeader.color = new Color(0.84f, 0.90f, 0.96f, 1f);

            var capTrack = new GameObject("CapacityTrack");
            capTrack.transform.SetParent(winBody.transform, false);
            var ctRt = capTrack.AddComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.anchoredPosition = new Vector2(0f, -104f);
            ctRt.sizeDelta = new Vector2(-56f, 15f);
            var ctImg = capTrack.AddComponent<UnityEngine.UI.Image>();
            ctImg.sprite = rounded6;
            ctImg.type = UnityEngine.UI.Image.Type.Sliced;
            ctImg.color = new Color(0.10f, 0.165f, 0.24f, 1f);

            var capFill = new GameObject("CapacityFill");
            capFill.transform.SetParent(capTrack.transform, false);
            var cfRt = capFill.AddComponent<RectTransform>();
            cfRt.anchorMin = Vector2.zero;
            cfRt.anchorMax = new Vector2(0f, 1f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;
            var cfImg = capFill.AddComponent<UnityEngine.UI.Image>();
            cfImg.sprite = rounded6;
            cfImg.type = UnityEngine.UI.Image.Type.Sliced;
            cfImg.color = new Color(0.20f, 0.84f, 0.94f, 1f);

            TMP_Text copperRow = CreateInventoryItemRow(winBody.transform, "RowCopper", -140f, rounded6, new Color(0.72f, 0.47f, 0.33f, 1f));
            TMP_Text ironRow   = CreateInventoryItemRow(winBody.transform, "RowIron",   -210f, rounded6, new Color(0.41f, 0.50f, 0.59f, 1f));
            TMP_Text sulfurRow = CreateInventoryItemRow(winBody.transform, "RowSulfur", -280f, rounded6, new Color(0.96f, 0.83f, 0.23f, 1f));

            TMP_Text footerTxt = CreateLabel(
                "SummaryFooter", winBody.transform, "Çanta Değeri: 0 Kredi  |  Üs 4 Cam Silo: 0 Cevher (0 Kredi)",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 94f), new Vector2(-56f, 28f),
                18, TextAlignmentOptions.Center);
            footerTxt.color = new Color(0.88f, 0.93f, 0.98f, 1f);

            // Camgöbeği Çerçeveli Koyu Petrol Alt Aksiyon Butonu (Referans Görselle Birebir!)
            var sellGo = new GameObject("SellAtBaseButton");
            sellGo.transform.SetParent(winBody.transform, false);
            var sRt = sellGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 24f);
            sRt.sizeDelta = new Vector2(486f, 58f);

            var sellBorderImg = sellGo.AddComponent<UnityEngine.UI.Image>();
            sellBorderImg.sprite = rounded10;
            sellBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
            sellBorderImg.color = new Color(0.23f, 0.75f, 0.82f, 0.96f);

            var sellInnerGo = new GameObject("Fill");
            sellInnerGo.transform.SetParent(sellGo.transform, false);
            var siRt = sellInnerGo.AddComponent<RectTransform>();
            siRt.anchorMin = Vector2.zero;
            siRt.anchorMax = Vector2.one;
            siRt.offsetMin = new Vector2(2f, 2f);
            siRt.offsetMax = new Vector2(-2f, -2f);
            var sellFillImg = sellInnerGo.AddComponent<UnityEngine.UI.Image>();
            sellFillImg.sprite = rounded10;
            sellFillImg.type = UnityEngine.UI.Image.Type.Sliced;
            sellFillImg.color = new Color(0.02f, 0.165f, 0.20f, 0.96f);
            sellFillImg.raycastTarget = false;

            var sellBtn = sellGo.AddComponent<UnityEngine.UI.Button>();
            sellBtn.targetGraphic = sellBorderImg;
            var scb = sellBtn.colors;
            scb.normalColor = Color.white;
            scb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            scb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            scb.disabledColor = Color.white;
            sellBtn.colors = scb;

            TMP_Text sellLbl = CreateLabel("SellLabel", sellGo.transform, "SATMAK İÇİN ANA ÜSSE GİR [E]", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, -6f), 20, TextAlignmentOptions.Center);
            sellLbl.fontStyle = FontStyles.Bold;
            sellLbl.color = new Color(0.43f, 0.91f, 0.96f, 1f);

            ui.WireReferences(openBtn, borderImg, badgeTxt, modalOverlay, closeBtn, capHeader, cfRt, cfImg, copperRow, ironRow, sulfurRow, footerTxt, sellBtn, sellLbl, sellBorderImg, sellFillImg);
        }

        private static TMP_Text CreateInventoryItemRow(Transform parent, string name, float yOffset, Sprite roundedSprite, Color leftBarColor)
        {
            var rowGo = new GameObject(name);
            rowGo.transform.SetParent(parent, false);
            var rt = rowGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(-56f, 56f);

            var bg = rowGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = roundedSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = new Color(0.088f, 0.135f, 0.184f, 0.96f);
            bg.raycastTarget = false;

            // Sol kenardaki yuvarlatılmış renkli şerit (Bakır/Demir/Sülfür kimlik çizgisi!)
            var barGo = new GameObject("ColorAccentBar");
            barGo.transform.SetParent(rowGo.transform, false);
            var brt = barGo.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(9f, 0f);
            var bImg = barGo.AddComponent<UnityEngine.UI.Image>();
            bImg.sprite = roundedSprite;
            bImg.type = UnityEngine.UI.Image.Type.Sliced;
            bImg.color = leftBarColor;
            bImg.raycastTarget = false;

            TMP_Text txt = CreateLabel("Text", rowGo.transform, "", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(-38f, -6f), 19, TextAlignmentOptions.Left);
            txt.fontStyle = FontStyles.Bold;
            return txt;
        }

        private static Sprite CreateCircleDotSprite()
        {
            const string path = "Assets/_Game/Art/UI/Hud_Crosshair_Dot.asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                name = "Tex_CrosshairDot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float c = (sz - 1) * 0.5f;
            var pixels = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((0.92f - r) / 0.16f);
                    pixels[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            AssetDatabase.CreateAsset(tex, "Assets/_Game/Art/UI/Tex_CrosshairDot.asset");
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "Hud_Crosshair_Dot";
            AssetDatabase.CreateAsset(sp, path);
            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(sp);
            return sp;
        }

        private static UnityEngine.UI.Button CreateModePill(string name, Transform parent, Vector2 topRightPos, string label, out UnityEngine.UI.Image bgImg, float width = 52f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            rt.sizeDelta = new Vector2(width, 30f);

            bgImg = go.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.10f, 0.20f, 0.34f, 0.92f);

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImg;

            TMP_Text lbl = CreateLabel("Text", go.transform, label, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 16, TextAlignmentOptions.Center);
            lbl.fontStyle = FontStyles.Bold;
            return btn;
        }

        private static UnityEngine.UI.Button CreateSheetActionButton(
            string name, Transform parent,
            Vector2 anchoredPos, Vector2 anchorAndPivot, Vector2 size,
            Sprite sprite, string initialText, out TMP_Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 1.0f, 1.0f, 1f);
            cb.pressedColor = new Color(0.80f, 0.86f, 0.92f, 1f);
            cb.disabledColor = new Color(0.45f, 0.50f, 0.58f, 0.85f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            label = CreateLabel("Label", go.transform, initialText, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, -8f), 19, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            return btn;
        }

        private static void BuildPausePanel(Transform parent, PauseView view, Dictionary<string, Sprite> sprites)
        {
            var safeFrame = new GameObject("PauseSafeBounds");
            safeFrame.transform.SetParent(parent, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.20f, 0.09f);
            safeRt.anchorMax = new Vector2(0.80f, 0.91f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("PauseWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 900f / 1020f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = GetSprite(sprites, "Pause_Dialog_Exact");
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            var resumeBtn = CreatePauseMenuButton("ResumeButton", win.transform, 0.12f, 0.665f, 0.88f, 0.810f, GetSprite(sprites, "Pause_Btn_Resume_Exact"));
            var settingsBtn = CreatePauseMenuButton("SettingsButton", win.transform, 0.12f, 0.505f, 0.88f, 0.650f, GetSprite(sprites, "Pause_Btn_Settings_Exact"));
            var galaxyMapBtn = CreatePauseMenuButton("GalaxyMapButton", win.transform, 0.12f, 0.345f, 0.88f, 0.490f, GetSprite(sprites, "Pause_Btn_GalaxyMap_Exact"));
            var mainMenuBtn = CreatePauseMenuButton("MainMenuButton", win.transform, 0.12f, 0.185f, 0.88f, 0.330f, GetSprite(sprites, "Pause_Btn_MainMenu_Exact"));

            view.WireReferences(resumeBtn, settingsBtn, galaxyMapBtn, mainMenuBtn);
        }

        private static UnityEngine.UI.Button CreatePauseMenuButton(
            string name, Transform parent,
            float xMin, float yMin, float xMax, float yMax,
            Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.0f, 1.0f, 1.0f, 0.94f);
            cb.pressedColor = new Color(0.80f, 0.86f, 0.92f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }

        private static RectTransform SetNormalizedWindowBox(GameObject go, float x1, float y1, float x2, float y2)
        {
            const float WinX = 295f, WinY = 72f, WinW = 1350f, WinH = 940f;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2((x1 - WinX) / WinW, 1f - ((y2 - WinY) / WinH));
            rt.anchorMax = new Vector2((x2 - WinX) / WinW, 1f - ((y1 - WinY) / WinH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static UnityEngine.UI.Button CreateNormalizedSpriteButton(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            Sprite sprite, string text, float fontSize,
            out UnityEngine.UI.Image img, out TMP_Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedWindowBox(go, x1, y1, x2, y2);

            img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.color = Color.white;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            if (!string.IsNullOrEmpty(text))
            {
                label = CreateLabel("Label", go.transform, text, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, fontSize, TextAlignmentOptions.Center);
                label.fontStyle = FontStyles.Bold;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = fontSize;
            }
            else
            {
                label = null;
            }
            return btn;
        }

        private static UnityEngine.UI.Slider CreateNormalizedSlider(
            string name, Transform winParent,
            float x1, float y1, float x2, float y2,
            Sprite trackSprite, Sprite fillSprite, Sprite knobSprite, float initialVal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(winParent, false);
            SetNormalizedWindowBox(go, x1, y1, x2, y2);

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = trackSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = Color.white;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(0f, -2f); faRt.offsetMax = new Vector2(0f, 2f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = fillSprite;
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;
            fillImg.color = Color.white;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(16f, -10f); haRt.offsetMax = new Vector2(-16f, 10f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(56f, 0f);
            var hImg = handle.AddComponent<UnityEngine.UI.Image>();
            hImg.sprite = knobSprite;
            hImg.preserveAspect = true;
            hImg.color = Color.white;

            var slider = go.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialVal;
            return slider;
        }

        #region UI Factory Helpers

        private static GameObject CreateFullscreenPanel(string name, Transform parent, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (bgColor.a > 0.001f)
            {
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.color = bgColor;
            }
            return go;
        }

        private static GameObject CreateStyledCard(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color fill, Color border, Sprite customSprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = fill;
            img.raycastTarget = false;

            if (customSprite != null)
            {
                img.sprite = customSprite;
                img.type = UnityEngine.UI.Image.Type.Sliced;
            }
            else
            {
                var outline = go.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = border;
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return go;
        }

        private static UnityEngine.UI.Button CreateIconMenuCard(string name, Transform parent, string title, Sprite icon, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color fill, Color border, Sprite cardSprite = null)
        {
            GameObject card = CreateStyledCard(name, parent, aMin, aMax, pivot, pos, size, fill, border, cardSprite);
            var img = card.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            var btn = card.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            CreateIconImage("Icon", card.transform, icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(size.x * 0.62f, size.x * 0.62f));
            TMP_Text lbl = CreateLabel("Label", card.transform, title, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-12f, 40f), 20f, TextAlignmentOptions.Center);
            lbl.fontStyle = FontStyles.Bold;
            return btn;
        }

        private static UnityEngine.UI.Image CreateIconImage(string name, Transform parent, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateLabel(string name, Transform parent, string text, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateButton(string name, Transform parent, string text, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bgColor, out TMP_Text label, Sprite customSprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = bgColor;
            if (customSprite != null)
            {
                img.sprite = customSprite;
                img.type = UnityEngine.UI.Image.Type.Sliced;
            }
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            label = CreateLabel("Label", go.transform, text, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 26f, TextAlignmentOptions.Center);
            return btn;
        }

        private static UnityEngine.UI.Slider CreateSimpleSlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.15f, 0.2f, 0.3f, 1f);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<UnityEngine.UI.Image>();
            fillImg.color = new Color(0.1f, 0.85f, 1f, 1f);

            var slider = go.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            return slider;
        }

        private static GameObject FindOrCreateRoot(Scene scene, string name)
        {
            foreach (var r in scene.GetRootGameObjects())
            {
                if (r.name == name) return r;
            }
            return new GameObject(name);
        }

        private static T EnsureManager<T>(GameObject parent, string name) where T : Component
        {
            Transform child = parent.transform.Find(name);
            if (child != null && child.TryGetComponent<T>(out T existing))
            {
                return existing;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go.AddComponent<T>();
        }

        #endregion
    }
}

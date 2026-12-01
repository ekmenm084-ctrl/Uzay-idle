using System.Collections.Generic;
using AstroCore.Buildings;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Milestone M1 (Issue #5 - #9) kurulum otomasyonu.
    /// ScriptableObject veri kartlarını, konsept görsellerine (desert1 & ui-ikonlar) uygun
    /// stilize 3D Prefab'ları oluşturur ve MainColony.unity sahnesinde uçtan uca
    /// çalışan Maden -> Drone -> Rafineri -> Kargo Roketi döngüsünü kurar.
    /// </summary>
    public static class M1CoreLoopBuilder
    {
        private const string MainScenePath = "Assets/_Game/Scenes/MainColony.unity";

        private const string CopperAssetPath = "Assets/_Game/Data/Resources/Ore_Copper.asset";
        private const string IronAssetPath = "Assets/_Game/Data/Resources/Ore_Iron.asset";
        private const string MiningConfigPath = "Assets/_Game/Data/Buildings/Building_MiningStation.asset";
        private const string RefineryConfigPath = "Assets/_Game/Data/Buildings/Building_Refinery.asset";
        private const string LaunchpadConfigPath = "Assets/_Game/Data/Buildings/Building_Launchpad.asset";
        private const string DroneConfigPath = "Assets/_Game/Data/Drones/Drone_HarvesterMk1.asset";

        [MenuItem("AstroCore/Setup/Build M1 Core Loop (Data, Prefabs & Scene)")]
        public static void BuildAllMenu()
        {
            BuildAll();
        }

        public static string BuildAll()
        {
            // 1. Veri Varlıklarını (ScriptableObject) Oluştur
            ResourceDefinitionSO copper = CreateOrUpdateResource(CopperAssetPath, "copper", "Bakır Kristali", 6d, 2.5f, new Color(0.1f, 0.9f, 1f, 1f));
            ResourceDefinitionSO iron = CreateOrUpdateResource(IronAssetPath, "iron", "Demir Cevheri", 10d, 2.5f, new Color(0.75f, 0.8f, 0.85f, 1f));

            BuildingConfigSO miningCfg = CreateOrUpdateBuildingConfig(MiningConfigPath, "mining_station", "Maden Kuyusu", BuildingType.MiningStation, 2.5f, 25f, 25d);
            BuildingConfigSO refineryCfg = CreateOrUpdateBuildingConfig(RefineryConfigPath, "refinery", "Rafineri", BuildingType.Refinery, 4.0f, 50f, 60d);
            BuildingConfigSO launchpadCfg = CreateOrUpdateBuildingConfig(LaunchpadConfigPath, "launchpad", "Kargo Rampası", BuildingType.Launchpad, 1.0f, 30f, 100d);

            DroneConfigSO droneCfg = CreateOrUpdateDroneConfig(DroneConfigPath, "harvester_mk1", "Toplayıcı Drone Mk1");

            // 2. Mevcut M0 Palet Materyallerini Yükle
            Material matHullPrimary = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Hull_Ceramic.mat");
            Material matHullSecondary = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Hull_Slate.mat");
            Material matDroneAmber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Drone_Amber.mat");
            Material matCrystalGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Crystal_CyanGlow.mat");
            Material matTerrainRim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Terrain_CraterRim.mat");

            // 3. Prefab'ları İnşa Et
            GameObject miningPrefab = BuildMiningStationPrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow, matTerrainRim);
            GameObject refineryPrefab = BuildRefineryPrefab(matHullPrimary, matHullSecondary, matCrystalGlow);
            GameObject launchpadPrefab = BuildLaunchpadPrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow);
            GameObject dronePrefab = BuildDronePrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow);

            // 4. MainColony Sahnesini Güncelle ve Bağla
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            CleanupPreviousM1Setup(scene);
            WireScene(scene, copper, iron, miningCfg, refineryCfg, launchpadCfg, droneCfg, miningPrefab, refineryPrefab, launchpadPrefab, dronePrefab);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AstroCore M1] Çekirdek döngü kuruldu: ScriptableObject verileri, 4 Prefab ve MainColony sahnesi hazır!");
            return "M1_CORE_LOOP_OK";
        }

        private static ResourceDefinitionSO CreateOrUpdateResource(string path, string id, string displayName, double rawVal, float mult, Color color)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResourceDefinitionSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ResourceDefinitionSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.resourceId = id;
            asset.displayName = displayName;
            asset.rawUnitValue = rawVal;
            asset.refinedValueMultiplier = mult;
            asset.crystalColor = color;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static BuildingConfigSO CreateOrUpdateBuildingConfig(string path, string id, string displayName, BuildingType type, float rate, float cap, double baseCost)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BuildingConfigSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BuildingConfigSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.buildingId = id;
            asset.displayName = displayName;
            asset.buildingType = type;
            asset.baseRatePerSecond = rate;
            asset.baseCapacity = cap;
            asset.baseUpgradeCost = baseCost;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static string RefreshPrefabsAndDroneConfig()
        {
            DroneConfigSO droneCfg = CreateOrUpdateDroneConfig(DroneConfigPath, "harvester_mk1", "Toplayıcı Drone Mk1");

            Material matHullPrimary = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Hull_Ceramic.mat");
            Material matHullSecondary = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Hull_Slate.mat");
            Material matDroneAmber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Drone_Amber.mat");
            Material matCrystalGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Crystal_CyanGlow.mat");
            Material matTerrainRim = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Mat_Terrain_CraterRim.mat");

            BuildMiningStationPrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow, matTerrainRim);
            BuildRefineryPrefab(matHullPrimary, matHullSecondary, matCrystalGlow);
            BuildLaunchpadPrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow);
            GameObject dronePrefab = BuildDronePrefab(matHullPrimary, matHullSecondary, matDroneAmber, matCrystalGlow);

            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
            if (hub != null && dronePrefab != null)
            {
                var hSo = new SerializedObject(hub);
                hSo.FindProperty("defaultDroneConfig").objectReferenceValue = droneCfg;
                hSo.FindProperty("dronePrefab").objectReferenceValue = dronePrefab.GetComponent<DroneController>();
                hSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hub);
            }

            return "M1_PREFABS_REFRESHED";
        }

        private static DroneConfigSO CreateOrUpdateDroneConfig(string path, string id, string displayName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DroneConfigSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DroneConfigSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.droneId = id;
            asset.displayName = displayName;
            asset.baseMoveSpeed = 7.0f * ColonyWorldVisualBuilder.StructureScale;
            asset.flightAltitude = 2.4f * ColonyWorldVisualBuilder.StructureScale;
            asset.harvestDuration = 0.9f;
            asset.unloadDuration = 0.5f;
            asset.baseCarryCapacity = 10d;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject BuildMiningStationPrefab(Material hullPrimary, Material hullSecondary, Material accent, Material crystal, Material rock)
        {
            var root = new GameObject("MiningStation");
            root.transform.localScale = Vector3.one * ColonyWorldVisualBuilder.StructureScale;
            root.AddComponent<MiningStation>();

            // Dairesel ışıklı platform + kaya tabanı
            CreateBlock("PlatformRing", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.1f, 0f), Quaternion.identity, new Vector3(2.8f, 0.1f, 2.8f), hullSecondary);
            CreateBlock("RockBase", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.25f, 0f), Quaternion.Euler(0f, 20f, 0f), new Vector3(2.1f, 0.16f, 1.9f), rock);

            // Kristal damarları
            CreateBlock("Crystal_Main", PrimitiveType.Cube, root.transform, new Vector3(-0.35f, 0.9f, 0.2f), Quaternion.Euler(10f, 25f, -12f), new Vector3(0.45f, 1.5f, 0.45f), crystal);
            CreateBlock("Crystal_Side", PrimitiveType.Cube, root.transform, new Vector3(0.35f, 0.65f, 0.35f), Quaternion.Euler(-15f, 40f, 18f), new Vector3(0.32f, 1.0f, 0.32f), crystal);

            // Maden sondaj kulesi
            CreateBlock("RigBase", PrimitiveType.Cube, root.transform, new Vector3(0.35f, 0.7f, -0.4f), Quaternion.identity, new Vector3(0.8f, 0.9f, 0.8f), hullPrimary);
            CreateBlock("RigAccent", PrimitiveType.Cube, root.transform, new Vector3(0.35f, 1.25f, -0.4f), Quaternion.identity, new Vector3(0.5f, 0.35f, 0.5f), accent);

            var hoverPoint = new GameObject("DroneHoverPoint");
            hoverPoint.transform.SetParent(root.transform, false);
            hoverPoint.transform.localPosition = new Vector3(0f, 2.4f, 0f);

            // Seçim için temiz BoxCollider
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(2.8f, 1.6f, 2.8f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Buildings/MiningStation.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildRefineryPrefab(Material hullPrimary, Material hullSecondary, Material crystal)
        {
            var root = new GameObject("RefineryStation");
            root.transform.localScale = Vector3.one * ColonyWorldVisualBuilder.StructureScale;
            root.AddComponent<RefineryStation>();

            CreateBlock("BasePad", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(3.8f, 0.12f, 3.8f), hullSecondary);
            CreateBlock("MainBody", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.0f, 0f), Quaternion.identity, new Vector3(2.4f, 1.7f, 2.2f), hullPrimary);
            CreateBlock("EnergyCore", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.9f, 0f), Quaternion.identity, new Vector3(0.95f, 0.45f, 0.95f), crystal);
            CreateBlock("SmelterStack_L", PrimitiveType.Cylinder, root.transform, new Vector3(-0.8f, 1.4f, -0.7f), Quaternion.identity, new Vector3(0.45f, 1.1f, 0.45f), hullSecondary);
            CreateBlock("SmelterStack_R", PrimitiveType.Cylinder, root.transform, new Vector3(0.8f, 1.4f, -0.7f), Quaternion.identity, new Vector3(0.45f, 1.1f, 0.45f), hullSecondary);

            var dropPoint = new GameObject("DroneDropPoint");
            dropPoint.transform.SetParent(root.transform, false);
            dropPoint.transform.localPosition = new Vector3(0f, 2.9f, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0f);
            col.size = new Vector3(3.6f, 2.2f, 3.6f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Buildings/RefineryStation.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildLaunchpadPrefab(Material hullPrimary, Material hullSecondary, Material accent, Material crystal)
        {
            var root = new GameObject("LaunchpadStation");
            root.transform.localScale = Vector3.one * ColonyWorldVisualBuilder.StructureScale;
            root.AddComponent<LaunchpadStation>();

            CreateBlock("LaunchBase", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(3.8f, 0.12f, 3.8f), hullSecondary);
            CreateBlock("GantryTower", PrimitiveType.Cube, root.transform, new Vector3(-1.15f, 1.4f, 0f), Quaternion.identity, new Vector3(0.45f, 2.6f, 0.55f), hullSecondary);

            // Kargo Roketi (Turuncu-Beyaz konsept tasarımı)
            var rocket = new GameObject("CargoRocket");
            rocket.transform.SetParent(root.transform, false);
            rocket.transform.localPosition = new Vector3(0.15f, 0.35f, 0f);

            CreateBlock("RocketBody", PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 1.0f, 0f), Quaternion.identity, new Vector3(0.95f, 1.0f, 0.95f), hullPrimary);
            CreateBlock("RocketNose", PrimitiveType.Sphere, rocket.transform, new Vector3(0f, 2.0f, 0f), Quaternion.identity, new Vector3(0.92f, 0.9f, 0.92f), accent);
            CreateBlock("RocketThruster", PrimitiveType.Cylinder, rocket.transform, new Vector3(0f, 0.0f, 0f), Quaternion.identity, new Vector3(0.55f, 0.2f, 0.55f), crystal);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(3.6f, 2.6f, 3.6f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Buildings/LaunchpadStation.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildDronePrefab(Material hullPrimary, Material hullSecondary, Material accent, Material crystal)
        {
            var root = new GameObject("HarvesterDrone");
            root.transform.localScale = Vector3.one * ColonyWorldVisualBuilder.StructureScale;
            root.AddComponent<DroneController>();

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            // Quad-drone gövdesi (uı-ikonlar.jpg referansına uygun turuncu-beyaz)
            CreateBlock("BodyShell", PrimitiveType.Sphere, visualRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.75f, 0.42f, 0.75f), hullPrimary);
            CreateBlock("TopCap", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 0.14f, 0f), Quaternion.identity, new Vector3(0.52f, 0.22f, 0.52f), accent);
            CreateBlock("FrontEye", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, -0.02f, 0.36f), Quaternion.identity, new Vector3(0.22f, 0.22f, 0.16f), crystal);

            // 4 Pervane kolu ve dönen pervane diskleri
            Vector3[] armOffsets =
            {
                new Vector3(0.48f, 0.05f, 0.48f),
                new Vector3(-0.48f, 0.05f, 0.48f),
                new Vector3(0.48f, 0.05f, -0.48f),
                new Vector3(-0.48f, 0.05f, -0.48f)
            };

            for (int i = 0; i < armOffsets.Length; i++)
            {
                Vector3 pos = armOffsets[i];
                CreateBlock($"RotorPod_{i}", PrimitiveType.Cylinder, visualRoot.transform, pos, Quaternion.identity, new Vector3(0.28f, 0.06f, 0.28f), hullSecondary);

                var rotorSpin = new GameObject($"RotorSpin_{i}");
                rotorSpin.transform.SetParent(visualRoot.transform, false);
                rotorSpin.transform.localPosition = pos + new Vector3(0f, 0.08f, 0f);
                CreateBlock("Blade", PrimitiveType.Cube, rotorSpin.transform, Vector3.zero, Quaternion.identity, new Vector3(0.48f, 0.02f, 0.08f), hullPrimary);
            }

            // Taşınan kristal görseli
            GameObject cargoVisual = CreateBlock("CargoCrystal", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, -0.35f, 0f), Quaternion.Euler(25f, 45f, 15f), new Vector3(0.28f, 0.38f, 0.28f), crystal);
            cargoVisual.SetActive(false);

            // Kazım lazeri
            GameObject laserVisual = CreateBlock("MiningLaser", PrimitiveType.Cylinder, visualRoot.transform, new Vector3(0f, -0.9f, 0.2f), Quaternion.Euler(15f, 0f, 0f), new Vector3(0.06f, 0.85f, 0.06f), crystal);
            laserVisual.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Drones/HarvesterDrone.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CleanupPreviousM1Setup(Scene scene)
        {
            foreach (GameObject rootObj in scene.GetRootGameObjects())
            {
                if (rootObj.name == "--- COLONY BUILDINGS & DRONES ---")
                {
                    Object.DestroyImmediate(rootObj);
                }
                else if (rootObj.name == "--- ENVIRONMENT (PLANET 01: RED DUST) ---")
                {
                    var toRemove = new List<Transform>();
                    foreach (Transform child in rootObj.transform)
                    {
                        if (child.name == "CrystalVein_Preview")
                        {
                            toRemove.Add(child);
                        }
                    }
                    foreach (Transform t in toRemove)
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }
                }
            }
        }

        private static void WireScene(
            Scene scene,
            ResourceDefinitionSO copper,
            ResourceDefinitionSO iron,
            BuildingConfigSO miningCfg,
            BuildingConfigSO refineryCfg,
            BuildingConfigSO launchpadCfg,
            DroneConfigSO droneCfg,
            GameObject miningPrefab,
            GameObject refineryPrefab,
            GameObject launchpadPrefab,
            GameObject dronePrefab)
        {
            GameObject coreRoot = null;
            foreach (GameObject rootObj in scene.GetRootGameObjects())
            {
                if (rootObj.name == "--- CORE & MANAGERS ---")
                {
                    coreRoot = rootObj;
                    break;
                }
            }

            if (coreRoot != null)
            {
                Transform econTransform = coreRoot.transform.Find("EconomyManager");
                if (econTransform == null)
                {
                    var econGo = new GameObject("EconomyManager");
                    econGo.transform.SetParent(coreRoot.transform, false);
                    econGo.AddComponent<EconomyManager>();
                }
            }

            var colonyRoot = new GameObject("--- COLONY BUILDINGS & DRONES ---");

            float s = ColonyWorldVisualBuilder.StructureScale;

            // 1. Drone Hub (Merkez Platformun Üzerinde)
            var hubGo = new GameObject("DroneHub");
            hubGo.transform.SetParent(colonyRoot.transform, false);
            hubGo.transform.position = Vector3.zero;
            hubGo.transform.localScale = Vector3.one * s;
            DroneHub hub = hubGo.AddComponent<DroneHub>();

            // 2. Rafineri (Sol Üst)
            var refineryGo = (GameObject)PrefabUtility.InstantiatePrefab(refineryPrefab, colonyRoot.transform);
            refineryGo.name = "RefineryStation_Main";
            refineryGo.transform.position = new Vector3(-4.2f, 0f, 3.6f) * s;
            refineryGo.transform.localScale = Vector3.one * s;
            RefineryStation refinery = refineryGo.GetComponent<RefineryStation>();
            AssignRefineryReferences(refinery, refineryCfg, refineryGo.transform.Find("DroneDropPoint"));

            // 3. Kargo Roketi Rampası (Sağ Üst)
            var launchpadGo = (GameObject)PrefabUtility.InstantiatePrefab(launchpadPrefab, colonyRoot.transform);
            launchpadGo.name = "LaunchpadStation_Main";
            launchpadGo.transform.position = new Vector3(4.5f, 0f, 3.6f) * s;
            launchpadGo.transform.localScale = Vector3.one * s;
            LaunchpadStation launchpad = launchpadGo.GetComponent<LaunchpadStation>();
            AssignLaunchpadReferences(launchpad, launchpadCfg, refinery, launchpadGo.transform.Find("CargoRocket"));

            // 4. Maden Kuyuları (Bakır ve Demir Damarları)
            var mine1Go = (GameObject)PrefabUtility.InstantiatePrefab(miningPrefab, colonyRoot.transform);
            mine1Go.name = "MiningStation_01_Copper";
            mine1Go.transform.position = new Vector3(-6.2f, 0f, -4.5f) * s;
            mine1Go.transform.localScale = Vector3.one * s;
            MiningStation mine1 = mine1Go.GetComponent<MiningStation>();
            AssignMiningReferences(mine1, miningCfg, copper, mine1Go.transform.Find("DroneHoverPoint"), 1, true);

            var mine2Go = (GameObject)PrefabUtility.InstantiatePrefab(miningPrefab, colonyRoot.transform);
            mine2Go.name = "MiningStation_02_Iron";
            mine2Go.transform.position = new Vector3(6.2f, 0f, -4.5f) * s;
            mine2Go.transform.localScale = Vector3.one * s;
            MiningStation mine2 = mine2Go.GetComponent<MiningStation>();
            AssignMiningReferences(mine2, miningCfg, iron, mine2Go.transform.Find("DroneHoverPoint"), 1, true);

            // 5. Başlangıç Otonom Drone Filosu (2 Drone)
            var drones = new List<DroneController>();
            Vector3[] spawnPositions = { new Vector3(-1.2f, 2.4f, 0.5f) * s, new Vector3(1.2f, 2.4f, -0.5f) * s };
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                var droneGo = (GameObject)PrefabUtility.InstantiatePrefab(dronePrefab, colonyRoot.transform);
                droneGo.name = $"HarvesterDrone_{i + 1:00}";
                droneGo.transform.position = spawnPositions[i];
                droneGo.transform.localScale = Vector3.one * s;
                DroneController controller = droneGo.GetComponent<DroneController>();
                AssignDroneReferences(controller, droneCfg, droneGo.transform);
                drones.Add(controller);
            }

            // 6. DroneHub Bağlantıları
            hub.Configure(droneCfg, refinery, new[] { mine1, mine2 }, drones, dronePrefab.GetComponent<DroneController>());
            EditorUtility.SetDirty(hub);
        }

        private static void AssignMiningReferences(MiningStation station, BuildingConfigSO cfg, ResourceDefinitionSO res, Transform hover, int lvl, bool unlocked)
        {
            var so = new SerializedObject(station);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("resourceDefinition").objectReferenceValue = res;
            so.FindProperty("level").intValue = lvl;
            so.FindProperty("isUnlocked").boolValue = unlocked;
            so.FindProperty("droneHoverPoint").objectReferenceValue = hover;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(station);
        }

        private static void AssignRefineryReferences(RefineryStation refinery, BuildingConfigSO cfg, Transform drop)
        {
            var so = new SerializedObject(refinery);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("level").intValue = 1;
            so.FindProperty("droneDropPoint").objectReferenceValue = drop;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(refinery);
        }

        private static void AssignLaunchpadReferences(LaunchpadStation pad, BuildingConfigSO cfg, RefineryStation refinery, Transform rocket)
        {
            var so = new SerializedObject(pad);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("sourceRefinery").objectReferenceValue = refinery;
            so.FindProperty("rocketTransform").objectReferenceValue = rocket;
            so.FindProperty("level").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pad);
        }

        private static void AssignDroneReferences(DroneController drone, DroneConfigSO cfg, Transform root)
        {
            Transform visualRoot = root.Find("VisualRoot");
            var rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                rotors[i] = visualRoot.Find($"RotorSpin_{i}");
            }
            GameObject cargo = visualRoot.Find("CargoCrystal").gameObject;
            GameObject laser = visualRoot.Find("MiningLaser").gameObject;

            var so = new SerializedObject(drone);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot;

            SerializedProperty rotorsProp = so.FindProperty("rotors");
            rotorsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                rotorsProp.GetArrayElementAtIndex(i).objectReferenceValue = rotors[i];
            }

            so.FindProperty("cargoCrystalVisual").objectReferenceValue = cargo;
            so.FindProperty("miningLaserVisual").objectReferenceValue = laser;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(drone);
        }

        private static GameObject CreateBlock(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }

            return go;
        }
    }
}

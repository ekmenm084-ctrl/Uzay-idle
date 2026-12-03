using System.Collections.Generic;
using System.IO;
using AstroCore.Art;
using AstroCore.CameraInput;
using AstroCore.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Milestone M0 (Issue #2 & #4) kurulum otomasyonu.
    /// Klasör ağacını, renk paleti ve URP materyallerini, Global Volume profilini,
    /// Boot.unity ve MainColony.unity sahnelerini sıfır hatayla oluşturur.
    /// Tekrar çalıştırılması güvenlidir (Idempotent).
    /// </summary>
    public static class M0ProjectSetupBuilder
    {
        private static readonly string[] RequiredFolders =
        {
            "Assets/_Game/Art/Materials",
            "Assets/_Game/Audio",
            "Assets/_Game/Data/Buildings",
            "Assets/_Game/Data/Drones",
            "Assets/_Game/Data/Planets",
            "Assets/_Game/Data/Resources",
            "Assets/_Game/Data/Upgrades",
            "Assets/_Game/Prefabs/Buildings",
            "Assets/_Game/Prefabs/Drones",
            "Assets/_Game/Prefabs/UI",
            "Assets/_Game/Prefabs/VFX",
            "Assets/_Game/Scenes",
            "Assets/_Game/Scripts/Buildings",
            "Assets/_Game/Scripts/Drones",
            "Assets/_Game/Scripts/Economy",
            "Assets/_Game/Scripts/Feedback",
            "Assets/_Game/Scripts/Progression",
            "Assets/_Game/Scripts/SaveSystem",
            "Assets/_Game/Scripts/UI",
            "Assets/_Game/Tests/PlayMode"
        };

        private const string PaletteAssetPath = "Assets/_Game/Data/Planets/Palette_Planet01_RedDust.asset";
        private const string VolumeProfilePath = "Assets/_Game/Art/ColonyGlobalVolumeProfile.asset";
        private const string BootScenePath = "Assets/_Game/Scenes/Boot.unity";
        private const string MainScenePath = "Assets/_Game/Scenes/MainColony.unity";

        [MenuItem("AstroCore/Setup/Build M0 Foundation (Folders, Scenes & Visual Baseline)")]
        public static void BuildAllMenu()
        {
            BuildAll();
        }

        public static string BuildAll()
        {
            EnsureFolderTree();
            ConfigureMobilePortraitPlayerSettings();
            ColonyPaletteSO palette = CreateOrUpdatePaletteAsset();
            Dictionary<string, Material> mats = CreateOrUpdatePaletteMaterials(palette);
            VolumeProfile volumeProfile = CreateOrUpdateGlobalVolumeProfile(palette);

            BuildBootScene();
            BuildMainColonyScene(palette, mats, volumeProfile);
            RegisterBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AstroCore M0] Kurulum tamamlandı: Klasörler, Materyaller, Volume, Boot.unity ve MainColony.unity hazır!");
            return "M0_SETUP_OK";
        }

        private static void EnsureFolderTree()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;

            foreach (string relPath in RequiredFolders)
            {
                string fullPath = Path.Combine(projectRoot, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }

                // Boş klasörlerin Git tarafından takip edilmesi için .gitkeep ekle
                bool hasFiles = Directory.GetFiles(fullPath).Length > 0 || Directory.GetDirectories(fullPath).Length > 0;
                if (!hasFiles)
                {
                    File.WriteAllText(Path.Combine(fullPath, ".gitkeep"), string.Empty);
                }
            }

            AssetDatabase.Refresh();
        }

        private static void ConfigureMobilePortraitPlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;
        }

        private static ColonyPaletteSO CreateOrUpdatePaletteAsset()
        {
            ColonyPaletteSO palette = AssetDatabase.LoadAssetAtPath<ColonyPaletteSO>(PaletteAssetPath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<ColonyPaletteSO>();
                AssetDatabase.CreateAsset(palette, PaletteAssetPath);
            }

            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static Dictionary<string, Material> CreateOrUpdatePaletteMaterials(ColonyPaletteSO palette)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader skyboxProcedural = Shader.Find("Skybox/Procedural");

            var mats = new Dictionary<string, Material>
            {
                ["TerrainPrimary"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Terrain_RedDust.mat",
                    urpLit,
                    palette.terrainPrimary,
                    smoothness: 0.15f,
                    metallic: 0.0f),

                ["TerrainSecondary"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Terrain_CraterRim.mat",
                    urpLit,
                    palette.terrainSecondary,
                    smoothness: 0.12f,
                    metallic: 0.05f),

                ["HullPrimary"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Hull_Ceramic.mat",
                    urpLit,
                    palette.hullPrimary,
                    smoothness: 0.55f,
                    metallic: 0.15f),

                ["HullSecondary"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Hull_Slate.mat",
                    urpLit,
                    palette.hullSecondary,
                    smoothness: 0.45f,
                    metallic: 0.35f),

                ["DroneAccent"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Drone_Amber.mat",
                    urpLit,
                    palette.droneAccent,
                    smoothness: 0.6f,
                    metallic: 0.2f),

                ["CrystalGlow"] = CreateOrUpdateLitMaterial(
                    "Assets/_Game/Art/Materials/Mat_Crystal_CyanGlow.mat",
                    urpLit,
                    palette.crystalGlow,
                    smoothness: 0.85f,
                    metallic: 0.1f,
                    emissionHdrColor: palette.crystalGlow * palette.crystalHdrIntensity)
            };

            // Varsayılan Skybox yerine palet tabanlı uzay gökyüzü materyali
            string skyPath = "Assets/_Game/Art/Materials/Mat_Sky_CosmicVoid.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyboxProcedural != null ? skyboxProcedural : urpLit);
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }

            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", palette.skyAndShadow);
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", palette.ambientGround);
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.35f);
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.85f);
            EditorUtility.SetDirty(skyMat);
            mats["Sky"] = skyMat;

            return mats;
        }

        private static Material CreateOrUpdateLitMaterial(
            string path,
            Shader shader,
            Color baseColor,
            float smoothness,
            float metallic,
            Color? emissionHdrColor = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emissionHdrColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emissionHdrColor.Value);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateGlobalVolumeProfile(ColonyPaletteSO palette)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(overrides: false);
            }
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(overrides: false);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.35f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(overrides: false);
            }
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.color.overrideState = true;
            vignette.color.value = palette.skyAndShadow;

            if (!profile.TryGet(out ColorAdjustments colorAdjust))
            {
                colorAdjust = profile.Add<ColorAdjustments>(overrides: false);
            }
            colorAdjust.active = true;
            colorAdjust.saturation.overrideState = true;
            colorAdjust.saturation.value = 8f;
            colorAdjust.contrast.overrideState = true;
            colorAdjust.contrast.value = 6f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildBootScene()
        {
            Scene bootScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootstrapGo = new GameObject("GameBootstrapper");
            var bootstrapper = bootstrapGo.AddComponent<GameBootstrapper>();

            SerializedObject so = new SerializedObject(bootstrapper);
            SerializedProperty loadOnBootProp = so.FindProperty("loadGameplaySceneOnBoot");
            if (loadOnBootProp != null) loadOnBootProp.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(bootScene, BootScenePath);
        }

        private static void BuildMainColonyScene(
            ColonyPaletteSO palette,
            Dictionary<string, Material> mats,
            VolumeProfile volumeProfile)
        {
            Scene colonyScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Gökyüzü ve Gradient Ortam Işığı (scene-lighting.md standardı)
            RenderSettings.skybox = mats["Sky"];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.ambientSky;
            RenderSettings.ambientEquatorColor = palette.ambientEquator;
            RenderSettings.ambientGroundColor = palette.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = palette.skyAndShadow;
            RenderSettings.fogStartDistance = 800f;
            RenderSettings.fogEndDistance = 1900f;

            // 1. Çekirdek Yönetici (Doğrudan MainColony'de Play basıldığında da çalışır)
            var coreRoot = new GameObject("--- CORE & MANAGERS ---");
            var bootstrapGo = new GameObject("GameBootstrapper");
            bootstrapGo.transform.SetParent(coreRoot.transform, false);
            bootstrapGo.AddComponent<GameBootstrapper>();

            // 2. Kamera, Işık ve Global Volume
            var camLightingRoot = new GameObject("--- CAMERA & LIGHTING ---");

            var rigGo = new GameObject("IsometricCameraRig");
            rigGo.transform.SetParent(camLightingRoot.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = palette.skyAndShadow;
            camGo.AddComponent<AudioListener>();

            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;

            var rig = rigGo.AddComponent<IsometricCameraRig>();
            rig.ApplyImmediate();

            var sunGo = new GameObject("Directional Key Light");
            sunGo.transform.SetParent(camLightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = palette.keyLightColor;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sunGo.AddComponent<UniversalAdditionalLightData>();

            var volumeGo = new GameObject("Colony Global Volume");
            volumeGo.transform.SetParent(camLightingRoot.transform, false);
            Volume globalVolume = volumeGo.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.sharedProfile = volumeProfile;

            // 3. Stilize Gezegen Yüzeyi (10x Harita) ve Kristal Damarı Önizlemesi (5x Yapılar)
            var envRoot = new GameObject("--- ENVIRONMENT (PLANET 01: RED DUST) ---");
            const float mScale = ColonyWorldVisualBuilder.MapScale;
            const float sScale = ColonyWorldVisualBuilder.StructureScale;

            CreatePrimitiveBlock(
                "Planet_LowerCrater",
                PrimitiveType.Cylinder,
                envRoot.transform,
                new Vector3(0f, -1.6f * mScale, 0f),
                Quaternion.identity,
                new Vector3(44f * mScale, 1.0f * mScale, 44f * mScale),
                mats["TerrainSecondary"]);

            CreatePrimitiveBlock(
                "Planet_MainPlateau",
                PrimitiveType.Cylinder,
                envRoot.transform,
                new Vector3(0f, -0.5f * mScale, 0f),
                Quaternion.identity,
                new Vector3(28f * mScale, 0.5f * mScale, 28f * mScale),
                mats["TerrainPrimary"]);

            // Merkez Üs Platformu (Colony Hub Pad - 5x)
            CreatePrimitiveBlock(
                "Colony_CentralPad",
                PrimitiveType.Cylinder,
                envRoot.transform,
                new Vector3(0f, 0.08f * sScale, 0f),
                Quaternion.identity,
                new Vector3(5.5f * sScale, 0.1f * sScale, 5.5f * sScale),
                mats["HullSecondary"]);

            CreatePrimitiveBlock(
                "Colony_CentralCoreRing",
                PrimitiveType.Cylinder,
                envRoot.transform,
                new Vector3(0f, 0.22f * sScale, 0f),
                Quaternion.identity,
                new Vector3(3.4f * sScale, 0.08f * sScale, 3.4f * sScale),
                mats["HullPrimary"]);

            // Parlayan Kuantum Kristal Damarları (5x)
            CreateCrystalCluster(envRoot.transform, new Vector3(-6.5f, 0f, 4.5f) * sScale, mats["CrystalGlow"], mats["TerrainSecondary"]);
            CreateCrystalCluster(envRoot.transform, new Vector3(6.8f, 0f, 3.8f) * sScale, mats["CrystalGlow"], mats["TerrainSecondary"]);
            CreateCrystalCluster(envRoot.transform, new Vector3(-4.8f, 0f, -6.2f) * sScale, mats["CrystalGlow"], mats["TerrainSecondary"]);

            EditorSceneManager.SaveScene(colonyScene, MainScenePath);
        }

        private static void CreateCrystalCluster(Transform parent, Vector3 position, Material crystalMat, Material rockMat)
        {
            var clusterRoot = new GameObject("CrystalVein_Preview");
            clusterRoot.transform.SetParent(parent, false);
            clusterRoot.transform.position = position;
            clusterRoot.transform.localScale = Vector3.one * ColonyWorldVisualBuilder.StructureScale;

            CreatePrimitiveBlock(
                "RockBase",
                PrimitiveType.Cylinder,
                clusterRoot.transform,
                new Vector3(0f, 0.15f, 0f),
                Quaternion.Euler(0f, 18f, 0f),
                new Vector3(2.4f, 0.16f, 2.2f),
                rockMat,
                removeCollider: true);

            CreatePrimitiveBlock(
                "Shard_Main",
                PrimitiveType.Cube,
                clusterRoot.transform,
                new Vector3(0f, 0.95f, 0f),
                Quaternion.Euler(10f, 25f, -8f),
                new Vector3(0.55f, 1.85f, 0.55f),
                crystalMat,
                removeCollider: true);

            CreatePrimitiveBlock(
                "Shard_Left",
                PrimitiveType.Cube,
                clusterRoot.transform,
                new Vector3(-0.55f, 0.62f, 0.2f),
                Quaternion.Euler(-14f, 40f, 18f),
                new Vector3(0.4f, 1.2f, 0.4f),
                crystalMat,
                removeCollider: true);

            CreatePrimitiveBlock(
                "Shard_Right",
                PrimitiveType.Cube,
                clusterRoot.transform,
                new Vector3(0.5f, 0.52f, -0.25f),
                Quaternion.Euler(16f, -15f, -22f),
                new Vector3(0.36f, 1.0f, 0.36f),
                crystalMat,
                removeCollider: true);
        }

        private static GameObject CreatePrimitiveBlock(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material material,
            bool removeCollider = false)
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

            if (removeCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }

            return go;
        }

        private static void RegisterBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }
    }
}

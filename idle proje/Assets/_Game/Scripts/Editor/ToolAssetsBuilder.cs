using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Kazma 3D modelini (MiningPickaxe.obj), URP materyallerini, UI ikonunu ve Prefab'ını Unity assetlerine ekler.
    /// </summary>
    public static class ToolAssetsBuilder
    {
        public const string PickaxeObjPath = "Assets/_Game/Art/Models/Tools/MiningPickaxe.obj";
        public const string PickaxeIconPath = "Assets/_Game/Art/UI/Icon_Tool_MiningPickaxe.png";
        public const string PickaxePrefabPath = "Assets/_Game/Prefabs/Tools/Prefab_MiningPickaxe.prefab";
        private const string ToolMatsDir = "Assets/_Game/Art/Materials/Tools";
        private const string ToolPrefabsDir = "Assets/_Game/Prefabs/Tools";

        public static GameObject EnsureMiningPickaxeAssets(out Sprite iconSprite)
        {
            EnsureFolder("Assets/_Game/Art/Materials");
            EnsureFolder(ToolMatsDir);
            EnsureFolder("Assets/_Game/Prefabs");
            EnsureFolder(ToolPrefabsDir);

            AssetDatabase.ImportAsset(PickaxeObjPath, ImportAssetOptions.ForceUpdate);
            var modelImp = AssetImporter.GetAtPath(PickaxeObjPath) as ModelImporter;
            if (modelImp != null)
            {
                bool changed = !modelImp.isReadable || modelImp.importBlendShapes || modelImp.materialImportMode != ModelImporterMaterialImportMode.None;
                if (changed)
                {
                    modelImp.isReadable = true;
                    modelImp.importBlendShapes = false;
                    modelImp.materialImportMode = ModelImporterMaterialImportMode.None;
                    modelImp.SaveAndReimport();
                }
            }

            AssetDatabase.ImportAsset(PickaxeIconPath, ImportAssetOptions.ForceUpdate);
            var texImp = AssetImporter.GetAtPath(PickaxeIconPath) as TextureImporter;
            if (texImp != null)
            {
                if (texImp.textureType != TextureImporterType.Sprite || texImp.mipmapEnabled)
                {
                    texImp.textureType = TextureImporterType.Sprite;
                    texImp.spriteImportMode = SpriteImportMode.Single;
                    texImp.mipmapEnabled = false;
                    texImp.alphaIsTransparency = true;
                    texImp.SaveAndReimport();
                }
            }
            iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PickaxeIconPath);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matOrange   = MakeToolMat("Mat_Tool_PlasmaOrange", lit, new Color(1.00f, 0.42f, 0.04f), 0.58f, 0.18f, new Color(1.00f, 0.36f, 0.04f) * 0.45f);
            Material matChassis  = MakeToolMat("Mat_Tool_DarkChassis",  lit, new Color(0.14f, 0.15f, 0.18f), 0.48f, 0.42f);
            Material matGrip     = MakeToolMat("Mat_Tool_GripRubber",   lit, new Color(0.24f, 0.27f, 0.32f), 0.28f, 0.08f);
            Material matCyan     = MakeToolMat("Mat_Tool_CyberCyan",    lit, new Color(0.06f, 0.85f, 1.00f), 0.88f, 0.12f, new Color(0.05f, 0.82f, 1.00f) * 1.65f);
            Material matTitanium = MakeToolMat("Mat_Tool_TitaniumHead", lit, new Color(0.51f, 0.55f, 0.61f), 0.68f, 0.65f);

            Mesh pickaxeMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PickaxeObjPath);
            if (pickaxeMesh == null)
            {
                Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(PickaxeObjPath);
                for (int i = 0; i < allAssets.Length; i++)
                {
                    if (allAssets[i] is Mesh m)
                    {
                        pickaxeMesh = m;
                        break;
                    }
                }
            }

            if (pickaxeMesh == null)
            {
                Debug.LogWarning("[ToolAssetsBuilder] MiningPickaxe.obj mesh yüklenemedi!");
                return AssetDatabase.LoadAssetAtPath<GameObject>(PickaxePrefabPath);
            }

            var matLookup = new Dictionary<string, Material>
            {
                ["plasma_orange"] = matOrange,
                ["dark_chassis"]  = matChassis,
                ["grip_rubber"]   = matGrip,
                ["cyber_cyan"]    = matCyan,
                ["titanium_head"] = matTitanium
            };

            // OBJ alt gruplarının sırasına göre materyal dizisi (varsayılan sıra: basematerials 0..4)
            Material[] defaultOrderedMats = { matOrange, matChassis, matGrip, matCyan, matTitanium };
            int subCount = Mathf.Max(1, pickaxeMesh.subMeshCount);
            var assignedMats = new Material[subCount];
            for (int i = 0; i < subCount; i++)
            {
                assignedMats[i] = i < defaultOrderedMats.Length ? defaultOrderedMats[i] : matChassis;
            }

            var tempRoot = new GameObject("Prefab_MiningPickaxe");
            var mf = tempRoot.AddComponent<MeshFilter>();
            mf.sharedMesh = pickaxeMesh;
            var mr = tempRoot.AddComponent<MeshRenderer>();
            mr.sharedMaterials = assignedMats;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            var tipAnchor = new GameObject("PickaxeStrikePoint");
            tipAnchor.transform.SetParent(tempRoot.transform, false);
            tipAnchor.transform.localPosition = new Vector3(0f, 0.58f, 0.46f);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, PickaxePrefabPath);
            Object.DestroyImmediate(tempRoot);

            AssetDatabase.SaveAssets();
            return savedPrefab;
        }

        private static Material MakeToolMat(string name, Shader shader, Color baseCol, float smoothness, float metallic, Color? emission = null)
        {
            string path = $"{ToolMatsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (shader != null && mat.shader != shader) mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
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

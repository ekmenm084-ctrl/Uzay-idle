using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Kazma 3D modelini (kazma-idle.3mf), 5 submesh'li Unity Mesh asset'ini, URP materyallerini,
    /// UI ikonunu ve Prefab'ını doğrudan .3mf arşivinden oluşturur.
    /// </summary>
    public static class ToolAssetsBuilder
    {
        public const string Pickaxe3mfPath = "Assets/_Game/Art/Models/Tools/kazma-idle.3mf";
        public const string PickaxeMeshAssetPath = "Assets/_Game/Art/Models/Tools/Mesh_Tools_MiningPickaxe.asset";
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

            Mesh pickaxeMesh = BuildOrUpdateMeshFrom3mf();
            if (pickaxeMesh == null)
            {
                Debug.LogWarning("[ToolAssetsBuilder] kazma-idle.3mf mesh oluşturulamadı!");
                return AssetDatabase.LoadAssetAtPath<GameObject>(PickaxePrefabPath);
            }

            Material[] submeshMats = { matOrange, matChassis, matGrip, matCyan, matTitanium };
            int subCount = Mathf.Max(1, pickaxeMesh.subMeshCount);
            var assignedMats = new Material[subCount];
            for (int i = 0; i < subCount; i++)
            {
                assignedMats[i] = i < submeshMats.Length ? submeshMats[i] : matChassis;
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
            tipAnchor.transform.localPosition = new Vector3(0f, 0.54f, 0.48f);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, PickaxePrefabPath);
            UnityEngine.Object.DestroyImmediate(tempRoot);

            AssetDatabase.SaveAssets();
            return savedPrefab;
        }

        private static Mesh BuildOrUpdateMeshFrom3mf()
        {
            string full3mfPath = Path.GetFullPath(Pickaxe3mfPath);
            if (!File.Exists(full3mfPath))
            {
                Debug.LogError($"[ToolAssetsBuilder] 3MF bulunamadı: {full3mfPath}");
                return AssetDatabase.LoadAssetAtPath<Mesh>(PickaxeMeshAssetPath);
            }

            XDocument doc;
            using (FileStream fs = File.OpenRead(full3mfPath))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                ZipArchiveEntry modelEntry = zip.GetEntry("3D/3dmodel.model");
                if (modelEntry == null) return null;
                using (Stream entryStream = modelEntry.Open())
                {
                    doc = XDocument.Load(entryStream);
                }
            }

            XNamespace ns = "http://schemas.microsoft.com/3dmanufacturing/core/2015/02";
            XElement objEl = doc.Root?.Element(ns + "resources")?.Element(ns + "object");
            XElement meshEl = objEl?.Element(ns + "mesh");
            if (meshEl == null) return null;

            var rawVerts = new List<Vector3>(1024);
            const float scale = 0.068f;
            foreach (XElement vEl in meshEl.Element(ns + "vertices").Elements(ns + "vertex"))
            {
                float x3 = float.Parse(vEl.Attribute("x").Value, CultureInfo.InvariantCulture);
                float y3 = float.Parse(vEl.Attribute("y").Value, CultureInfo.InvariantCulture);
                float z3 = float.Parse(vEl.Attribute("z").Value, CultureInfo.InvariantCulture);

                // .3mf: Z=[0..11.1] sap uzunluğu -> Unity +Y (tutma yeri y=0 civarı)
                // .3mf: X=[-7.5..+7.5] kazma başı -> Unity ±Z (ön/arka sivri uç)
                // .3mf: Y=[-1.02..+1.02] kalınlık -> Unity ±X
                rawVerts.Add(new Vector3(
                    y3 * scale,
                    (z3 - 1.5f) * scale,
                    x3 * scale));
            }

            var submeshTris = new List<int>[5];
            for (int i = 0; i < 5; i++) submeshTris[i] = new List<int>(256);

            // Flat-shaded keskin low-poly görünüm için her üçgene kendi köşe noktalarını ayır
            var flatVerts = new List<Vector3>(1024);
            var flatNormals = new List<Vector3>(1024);

            foreach (XElement tEl in meshEl.Element(ns + "triangles").Elements(ns + "triangle"))
            {
                int v1 = int.Parse(tEl.Attribute("v1").Value, CultureInfo.InvariantCulture);
                int v2 = int.Parse(tEl.Attribute("v2").Value, CultureInfo.InvariantCulture);
                int v3 = int.Parse(tEl.Attribute("v3").Value, CultureInfo.InvariantCulture);
                int matIdx = 0;
                XAttribute p1Attr = tEl.Attribute("p1");
                if (p1Attr != null) int.TryParse(p1Attr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out matIdx);
                matIdx = Mathf.Clamp(matIdx, 0, 4);

                Vector3 a = rawVerts[v1];
                Vector3 b = rawVerts[v3];
                Vector3 c = rawVerts[v2];

                // Sağ-el (.3mf) -> Sol-el (Unity) çift permütasyon (y,z,x) sonrası dışa bakan normal için v2<->v3 swap edilir
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude > 1e-10f) n.Normalize();

                int baseIdx = flatVerts.Count;
                flatVerts.Add(a);
                flatVerts.Add(b);
                flatVerts.Add(c);
                flatNormals.Add(n);
                flatNormals.Add(n);
                flatNormals.Add(n);

                submeshTris[matIdx].Add(baseIdx);
                submeshTris[matIdx].Add(baseIdx + 1);
                submeshTris[matIdx].Add(baseIdx + 2);
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PickaxeMeshAssetPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
                mesh.name = "Mesh_Tools_MiningPickaxe";
                AssetDatabase.CreateAsset(mesh, PickaxeMeshAssetPath);
            }
            else
            {
                mesh.Clear();
            }

            mesh.SetVertices(flatVerts);
            mesh.SetNormals(flatNormals);
            mesh.subMeshCount = 5;
            for (int s = 0; s < 5; s++)
            {
                mesh.SetTriangles(submeshTris[s], s);
            }
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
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

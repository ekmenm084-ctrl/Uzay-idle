using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// Referans görsellerdeki yumuşak pahlı (smooth-beveled) modern bilim-kurgu üs mimarisi için
    /// prosedürel yüksek detaylı 3D Mesh varlıkları (.asset) üretir.
    /// </summary>
    public static class ColonyHabitatMeshBuilder
    {
        private const string MeshFolder = "Assets/_Game/Art/Models/ColonyBase";

        public static Dictionary<string, Mesh> BuildOrLoadAllMeshes()
        {
            EnsureFolder("Assets/_Game/Art/Models");
            EnsureFolder(MeshFolder);

            var dict = new Dictionary<string, Mesh>
            {
                ["BevelBox_Unit"]      = SaveOrUpdateMesh("Mesh_Hab_BevelBox_Unit",      CreateRoundedBox(1f, 1f, 1f, 0.14f, 4)),
                ["BevelBox_Flat"]      = SaveOrUpdateMesh("Mesh_Hab_BevelBox_Flat",      CreateRoundedBox(1f, 1f, 1f, 0.08f, 3)),
                ["BevelBox_Soft"]      = SaveOrUpdateMesh("Mesh_Hab_BevelBox_Soft",      CreateRoundedBox(1f, 1f, 1f, 0.22f, 5)),
                ["Dome_Shell"]         = SaveOrUpdateMesh("Mesh_Hab_DomeShell",          CreateDomeShell(2.62f, 2.15f, 48, 18)),
                ["Dome_Rib"]           = SaveOrUpdateMesh("Mesh_Hab_DomeRib",            CreateDomeRibArch(2.68f, 2.18f, 0.34f, 0.14f, 20)),
                ["HollowSiloGlass"]    = SaveOrUpdateMesh("Mesh_Hab_HollowSiloGlass",    CreateRoundedHollowTube(0.58f, 1.72f, 0.04f, 32)),
                ["Torus_Outer"]        = SaveOrUpdateMesh("Mesh_Hab_TorusOuter",         CreateFlatRingOrTorus(1.82f, 0.055f, 56, 10)),
                ["Torus_Mid"]          = SaveOrUpdateMesh("Mesh_Hab_TorusMid",           CreateFlatRingOrTorus(1.36f, 0.050f, 48, 10)),
                ["Torus_Inner"]        = SaveOrUpdateMesh("Mesh_Hab_TorusInner",         CreateFlatRingOrTorus(0.92f, 0.048f, 44, 10)),
                ["Torus_RotorDuct"]    = SaveOrUpdateMesh("Mesh_Hab_RotorDuct",          CreateFlatRingOrTorus(0.24f, 0.045f, 28, 10)),
                ["CurvedDesk"]         = SaveOrUpdateMesh("Mesh_Hab_CurvedDesk",         CreateCurvedConsoleBody(1.05f, 1.48f, 0.78f, 98f, 22)),
                ["CurvedHoloScreen"]   = SaveOrUpdateMesh("Mesh_Hab_CurvedHoloScreen",   CreateCurvedVerticalQuad(1.26f, 0.62f, 94f, 22)),
                ["CrystalChunk"]       = SaveOrUpdateMesh("Mesh_Hab_CrystalChunk",       CreateFacetedCrystal(0.28f, 0.62f, 6)),
            };

            AssetDatabase.SaveAssets();
            return dict;
        }

        private static Mesh CreateRoundedBox(float sx, float sy, float sz, float radius, int segs)
        {
            float rx = Mathf.Min(radius, sx * 0.45f);
            float ry = Mathf.Min(radius, sy * 0.45f);
            float rz = Mathf.Min(radius, sz * 0.45f);
            float hx = sx * 0.5f - rx;
            float hy = sy * 0.5f - ry;
            float hz = sz * 0.5f - rz;

            int rings = segs * 2 + 1;
            int cols = segs * 4 + 4;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int iy = 0; iy <= rings; iy++)
            {
                float ty = (float)iy / rings;
                float phi = (ty - 0.5f) * Mathf.PI;
                float sinP = Mathf.Sin(phi);
                float cosP = Mathf.Cos(phi);
                float cy = (sinP >= 0f ? hy : -hy) + sinP * ry;

                for (int ix = 0; ix <= cols; ix++)
                {
                    float tx = (float)ix / cols;
                    float theta = tx * Mathf.PI * 2f;
                    float cosT = Mathf.Cos(theta);
                    float sinT = Mathf.Sin(theta);

                    Vector3 unit = new Vector3(cosP * cosT, sinP, cosP * sinT);
                    float cx = (unit.x >= 0f ? hx : -hx) + unit.x * rx;
                    float cz = (unit.z >= 0f ? hz : -hz) + unit.z * rz;

                    verts.Add(new Vector3(cx, cy, cz));
                    norms.Add(unit.normalized);
                    uvs.Add(new Vector2(tx, ty));
                }
            }

            int stride = cols + 1;
            for (int iy = 0; iy < rings; iy++)
            {
                for (int ix = 0; ix < cols; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Unity Left-Handed CW outward winding!
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateDomeShell(float radius, float height, int radialSegs, int latSegs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int iy = 0; iy <= latSegs; iy++)
            {
                float t = (float)iy / latSegs;
                float ang = t * (Mathf.PI * 0.44f); // Üstte kare tavan penceresi düzlüğü bırakır
                float r = Mathf.Cos(ang) * radius;
                float y = Mathf.Sin(ang) * height;

                // Hafif sekizgen-yuvarlak hibrit profil (referans kubbe formu)
                for (int ix = 0; ix <= radialSegs; ix++)
                {
                    float u = (float)ix / radialSegs;
                    float th = u * Mathf.PI * 2f;
                    float octMod = 1f + 0.028f * Mathf.Cos(th * 8f);
                    float px = Mathf.Cos(th) * r * octMod;
                    float pz = Mathf.Sin(th) * r * octMod;

                    verts.Add(new Vector3(px, y, pz));
                    norms.Add(new Vector3(Mathf.Cos(th) * Mathf.Cos(ang), Mathf.Sin(ang) * (radius / height), Mathf.Sin(th) * Mathf.Cos(ang)).normalized);
                    uvs.Add(new Vector2(u, t));
                }
            }

            int stride = radialSegs + 1;
            for (int iy = 0; iy < latSegs; iy++)
            {
                for (int ix = 0; ix < radialSegs; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Unity CW outward dome winding
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            }

            // Üst kapak halkasını merkezle kapat (CW yukarı bakan normal)
            int topStart = latSegs * stride;
            int centerIdx = verts.Count;
            float topY = verts[topStart].y + 0.04f;
            verts.Add(new Vector3(0f, topY, 0f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 1f));
            for (int ix = 0; ix < radialSegs; ix++)
            {
                tris.Add(topStart + ix);
                tris.Add(centerIdx);
                tris.Add(topStart + ix + 1);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateDomeRibArch(float radius, float height, float width, float thickness, int steps)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float hw = width * 0.5f;

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float ang = t * (Mathf.PI * 0.43f);
                Vector3 n = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f).normalized;
                Vector3 innerCenter = new Vector3(Mathf.Cos(ang) * (radius - 0.04f), Mathf.Sin(ang) * (height - 0.03f), 0f);
                Vector3 outerCenter = new Vector3(Mathf.Cos(ang) * (radius + thickness), Mathf.Sin(ang) * (height + thickness * 0.85f), 0f);

                verts.Add(innerCenter + new Vector3(0f, 0f, -hw));
                verts.Add(outerCenter + new Vector3(0f, 0f, -hw * 0.86f));
                verts.Add(outerCenter + new Vector3(0f, 0f,  hw * 0.86f));
                verts.Add(innerCenter + new Vector3(0f, 0f,  hw));
            }

            for (int i = 0; i < steps; i++)
            {
                int b0 = i * 4;
                int b1 = (i + 1) * 4;
                for (int k = 0; k < 3; k++)
                {
                    tris.Add(b0 + k); tris.Add(b1 + k + 1); tris.Add(b0 + k + 1);
                    tris.Add(b0 + k); tris.Add(b1 + k); tris.Add(b1 + k + 1);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateRoundedHollowTube(float radius, float height, float wallThick, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float rOut = radius;
            float rIn = radius - wallThick;

            // Dış yüzey ve iç yüzey (şeffaf cam tüp hissi için)
            for (int pass = 0; pass < 2; pass++)
            {
                float r = pass == 0 ? rOut : rIn;
                int baseIdx = verts.Count;
                for (int iy = 0; iy <= 1; iy++)
                {
                    float y = iy * height;
                    for (int ix = 0; ix <= segs; ix++)
                    {
                        float u = (float)ix / segs;
                        float th = u * Mathf.PI * 2f;
                        // Yuvarlatılmış kare (superellipse) kesiti — Resim 3'teki cam silo formu!
                        float cosT = Mathf.Cos(th);
                        float sinT = Mathf.Sin(th);
                        float sqScale = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(cosT), 3.2f) + Mathf.Pow(Mathf.Abs(sinT), 3.2f), 1f / 3.2f);
                        float rr = Mathf.Lerp(r, r * sqScale, 0.75f);
                        verts.Add(new Vector3(cosT * rr, y, sinT * rr));
                        uvs.Add(new Vector2(u, iy));
                    }
                }

                int stride = segs + 1;
                for (int ix = 0; ix < segs; ix++)
                {
                    int a = baseIdx + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    if (pass == 0)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(d);
                        tris.Add(a); tris.Add(d); tris.Add(c);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(d); tris.Add(b);
                        tris.Add(a); tris.Add(c); tris.Add(d);
                    }
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateFlatRingOrTorus(float majorR, float minorR, int majorSegs, int minorSegs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= majorSegs; i++)
            {
                float th = ((float)i / majorSegs) * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(th) * majorR, 0f, Mathf.Sin(th) * majorR);
                Vector3 radial = new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th));

                for (int j = 0; j <= minorSegs; j++)
                {
                    float ph = ((float)j / minorSegs) * Mathf.PI * 2f;
                    Vector3 n = radial * Mathf.Cos(ph) + Vector3.up * Mathf.Sin(ph);
                    verts.Add(center + n * minorR);
                    norms.Add(n);
                }
            }

            int stride = minorSegs + 1;
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Unity CW outward torus winding!
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(b); tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateCurvedConsoleBody(float rIn, float rOut, float height, float arcDegrees, int segs)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float halfArc = arcDegrees * 0.5f * Mathf.Deg2Rad;

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float ang = Mathf.Lerp(-halfArc, halfArc, t);
                Vector3 dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));

                verts.Add(dir * rIn);                                            // 0: inner bottom
                verts.Add(dir * (rIn - 0.06f) + Vector3.up * (height * 0.88f));  // 1: inner top
                verts.Add(dir * rOut + Vector3.up * height);                     // 2: outer top (sloped desk!)
                verts.Add(dir * (rOut - 0.05f));                                 // 3: outer bottom
            }

            for (int i = 0; i < segs; i++)
            {
                int b0 = i * 4;
                int b1 = (i + 1) * 4;
                for (int k = 0; k < 4; k++)
                {
                    int kn = (k + 1) % 4;
                    tris.Add(b0 + k); tris.Add(b1 + kn); tris.Add(b1 + k);
                    tris.Add(b0 + k); tris.Add(b0 + kn); tris.Add(b1 + kn);
                }
            }

            // Yan kapaklar
            tris.Add(0); tris.Add(2); tris.Add(1); tris.Add(0); tris.Add(3); tris.Add(2);
            int e = segs * 4;
            tris.Add(e); tris.Add(e + 1); tris.Add(e + 2); tris.Add(e); tris.Add(e + 2); tris.Add(e + 3);

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateCurvedVerticalQuad(float radius, float height, float arcDegrees, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float halfArc = arcDegrees * 0.5f * Mathf.Deg2Rad;

            // Çift taraflı (hem önden hem arkadan okunabilen kavisli hologram ekran)
            for (int side = 0; side < 2; side++)
            {
                int baseIdx = verts.Count;
                for (int iy = 0; iy <= 1; iy++)
                {
                    float y = iy * height;
                    float tiltR = radius + iy * 0.12f;
                    for (int ix = 0; ix <= segs; ix++)
                    {
                        float u = (float)ix / segs;
                        float ang = Mathf.Lerp(-halfArc, halfArc, u);
                        verts.Add(new Vector3(Mathf.Sin(ang) * tiltR, y, Mathf.Cos(ang) * tiltR));
                        uvs.Add(new Vector2(u, iy));
                    }
                }
                int stride = segs + 1;
                for (int ix = 0; ix < segs; ix++)
                {
                    int a = baseIdx + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    if (side == 0)
                    {
                        tris.Add(a); tris.Add(c); tris.Add(d);
                        tris.Add(a); tris.Add(d); tris.Add(b);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(d); tris.Add(c);
                        tris.Add(a); tris.Add(b); tris.Add(d);
                    }
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateFacetedCrystal(float radius, float height, int sides)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int botCenter = 0;
            verts.Add(Vector3.zero);
            for (int i = 0; i < sides; i++)
            {
                float th = ((float)i / sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(th) * radius, 0.05f, Mathf.Sin(th) * radius));
            }
            for (int i = 0; i < sides; i++)
            {
                float th = ((i + 0.35f) / sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(th) * (radius * 0.76f), height * 0.68f, Mathf.Sin(th) * (radius * 0.76f)));
            }
            int tip = verts.Count;
            verts.Add(new Vector3(0f, height, 0f));

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int b0 = 1 + i;
                int b1 = 1 + next;
                int m0 = 1 + sides + i;
                int m1 = 1 + sides + next;

                tris.Add(botCenter); tris.Add(b0); tris.Add(b1);
                tris.Add(b0); tris.Add(m1); tris.Add(b1);
                tris.Add(b0); tris.Add(m0); tris.Add(m1);
                tris.Add(m0); tris.Add(tip); tris.Add(m1);
            }

            // Keskin kristal yüzey normalleri (flat-shaded facets)
            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = verts[tris[i]];
                flatTris[i] = i;
            }

            var mesh = new Mesh();
            mesh.SetVertices(flatVerts);
            mesh.SetTriangles(flatTris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveOrUpdateMesh(string assetName, Mesh generated)
        {
            string path = $"{MeshFolder}/{assetName}.asset";
            generated.name = assetName;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }

            existing.Clear();
            existing.vertices = generated.vertices;
            existing.normals = generated.normals;
            existing.uv = generated.uv;
            existing.triangles = generated.triangles;
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(generated);
            return existing;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int idx = folder.LastIndexOf('/');
            AssetDatabase.CreateFolder(folder.Substring(0, idx), folder.Substring(idx + 1));
        }
    }
}

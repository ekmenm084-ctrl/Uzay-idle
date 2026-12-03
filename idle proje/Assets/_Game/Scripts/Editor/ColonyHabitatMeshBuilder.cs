using System.Collections.Generic;
using AstroCore.Planets;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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
                ["Planet_Sphere"]      = SaveOrUpdateMesh("Mesh_Planet_SphericalTerrain",CreateLowPolyPlanetSphere(40)),
                ["Rock_SteppedMesa"]   = SaveOrUpdateMesh("Mesh_Planet_SteppedMesa",     CreateSteppedMesaMesh()),
                ["Rock_JaggedSpire"]   = SaveOrUpdateMesh("Mesh_Planet_JaggedSpire",     CreateJaggedSpireClusterMesh()),
                ["Rock_ImpactCrater"]  = SaveOrUpdateMesh("Mesh_Planet_ImpactCrater",    CreateSculptedImpactCraterMesh()),
                ["Rock_AngularBoulder"]= SaveOrUpdateMesh("Mesh_Planet_AngularBoulder",  CreateAngularLowPolyBoulderMesh()),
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

        private static Mesh CreateLowPolyPlanetSphere(int res)
        {
            // 6 yüzlü normalize Cube-Sphere: kutuplarda sıkışma olmadan tüm kürede eşit boyutlu low-poly üçgenler üretir.
            // Merkez (0, 0, 0) yerel koordinattadır; sahnede PlanetCenter = (0, -R, 0) konumuna yerleştirilir.
            Vector3[] faceNormals =
            {
                Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back
            };

            var flatVerts = new List<Vector3>(res * res * 6 * 6);
            var sub0Tris = new List<int>(res * res * 6 * 6);
            var sub1Tris = new List<int>(res * res * 6 * 2);

            for (int f = 0; f < 6; f++)
            {
                Vector3 axisN = faceNormals[f];
                Vector3 axisA = new Vector3(axisN.y, axisN.z, axisN.x);
                Vector3 axisB = Vector3.Cross(axisN, axisA);

                var grid = new Vector3[res + 1, res + 1];
                for (int y = 0; y <= res; y++)
                {
                    for (int x = 0; x <= res; x++)
                    {
                        float u = (float)x / res * 2f - 1f;
                        float v = (float)y / res * 2f - 1f;

                        // Sınır dikişlerini bozmadan iç düğümlere doğal low-poly düzensizliği ekle
                        if (x > 0 && x < res && y > 0 && y < res)
                        {
                            float step = 2f / res;
                            float h1 = Mathf.Sin(f * 13.7f + x * 7.31f + y * 19.17f);
                            float h2 = Mathf.Cos(f * 29.3f + x * 17.91f + y * 5.73f);
                            u += h1 * step * 0.24f;
                            v += h2 * step * 0.24f;
                        }

                        // Küresel açı eşitliği (Spherified Cube warp)
                        float wx = Mathf.Tan(u * Mathf.PI * 0.25f);
                        float wy = Mathf.Tan(v * Mathf.PI * 0.25f);
                        Vector3 dir = (axisN + axisA * wx + axisB * wy).normalized;
                        float r = SphericalPlanetMath.GetTerrainRadiusAtNormal(dir);
                        grid[x, y] = dir * r;
                    }
                }

                for (int y = 0; y < res; y++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        Vector3 v00 = grid[x, y];
                        Vector3 v10 = grid[x + 1, y];
                        Vector3 v01 = grid[x, y + 1];
                        Vector3 v11 = grid[x + 1, y + 1];

                        Vector3 center = (v00 + v10 + v01 + v11) * 0.25f;
                        Vector3 nDir = center.normalized;

                        // Ekran görüntüsündeki iki tonlu doğal kum lekeleri (MarsSand + koyu MarsPlateau lekeleri)
                        float patchNoise =
                            Mathf.Sin(nDir.x * 11.4f + nDir.z * 9.2f) *
                            Mathf.Cos(nDir.y * 10.6f - nDir.x * 7.8f) +
                            0.45f * Mathf.Sin(nDir.z * 23.0f + nDir.y * 19.0f);
                        bool darkerSandPatch = patchNoise > 0.56f;
                        List<int> targetSub = darkerSandPatch ? sub1Tris : sub0Tris;

                        if (((x + y) & 1) == 0)
                        {
                            AddFlatOutwardTri(flatVerts, targetSub, v00, v10, v11, nDir);
                            AddFlatOutwardTri(flatVerts, targetSub, v00, v11, v01, nDir);
                        }
                        else
                        {
                            AddFlatOutwardTri(flatVerts, targetSub, v00, v10, v01, nDir);
                            AddFlatOutwardTri(flatVerts, targetSub, v10, v11, v01, nDir);
                        }
                    }
                }
            }

            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(flatVerts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sub0Tris, 0);
            mesh.SetTriangles(sub1Tris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateSteppedMesaMesh()
        {
            // Ekran görüntüsündeki 3 katmanlı teraslı kanyon / masa kayalığı (keskin flat-shaded yüzeyler)
            var flatVerts = new List<Vector3>(512);
            var rockTris = new List<int>(512);
            var shadowTris = new List<int>(256);

            AppendLowPolyTerraceBlock(flatVerts, shadowTris, new Vector3(0f, -0.35f, 0f), 2.55f, 2.05f, 1.35f, 0.86f, 9, 0.3f);
            AppendLowPolyTerraceBlock(flatVerts, rockTris,   new Vector3(-0.22f, 0.85f, 0.14f), 1.85f, 1.50f, 1.25f, 0.82f, 8, 1.7f);
            AppendLowPolyTerraceBlock(flatVerts, rockTris,   new Vector3(-0.38f, 1.92f, 0.22f), 1.18f, 0.98f, 0.95f, 0.78f, 7, 3.1f);
            AppendLowPolyTerraceBlock(flatVerts, shadowTris, new Vector3(1.15f, -0.25f, -0.38f), 1.35f, 1.15f, 1.45f, 0.76f, 7, 4.4f);

            var mesh = new Mesh();
            mesh.SetVertices(flatVerts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(rockTris, 0);
            mesh.SetTriangles(shadowTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateJaggedSpireClusterMesh()
        {
            // Ekran görüntüsündeki sivri piramidal low-poly kaya zirveleri (2-3 sivri uçlu dağ kümesi)
            var flatVerts = new List<Vector3>(512);
            var rockTris = new List<int>(512);
            var shadowTris = new List<int>(256);

            AppendLowPolySpirePeak(flatVerts, rockTris,   new Vector3(0f, -0.35f, 0f),      1.65f, 3.25f, 7, 0.5f, new Vector3(0.12f, 0f, -0.08f));
            AppendLowPolySpirePeak(flatVerts, shadowTris, new Vector3(-0.92f, -0.35f, 0.36f), 1.18f, 2.25f, 6, 2.1f, new Vector3(-0.18f, 0f, 0.14f));
            AppendLowPolySpirePeak(flatVerts, rockTris,   new Vector3(0.86f, -0.35f, -0.28f), 1.08f, 1.95f, 6, 3.8f, new Vector3(0.16f, 0f, -0.12f));
            AppendLowPolyTerraceBlock(flatVerts, shadowTris, new Vector3(0.15f, -0.35f, 0.75f), 1.05f, 0.85f, 0.85f, 0.72f, 6, 5.2f);

            var mesh = new Mesh();
            mesh.SetVertices(flatVerts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(rockTris, 0);
            mesh.SetTriangles(shadowTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateSculptedImpactCraterMesh()
        {
            // Ekran görüntüsündeki yükseltilmiş kırıklı kaya kenarlı ve çukur tabanlı krater modeli
            const int sides = 14;
            var flatVerts = new List<Vector3>(sides * 18);
            var rimTris = new List<int>(sides * 12);
            var pitTris = new List<int>(sides * 6);

            var outerBot = new Vector3[sides];
            var crest = new Vector3[sides];
            var innerBot = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float a = ((float)i / sides) * Mathf.PI * 2f;
                float mod = 1f + 0.11f * Mathf.Sin(i * 2.7f + 0.8f) + 0.06f * Mathf.Cos(i * 4.3f);
                float hMod = 1f + 0.24f * Mathf.Sin(i * 3.1f + 1.4f);

                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);

                outerBot[i] = new Vector3(cos * 1.95f * mod, -0.28f, sin * 1.95f * mod);
                crest[i]    = new Vector3(cos * 1.38f * mod,  0.38f * hMod, sin * 1.38f * mod);
                innerBot[i] = new Vector3(cos * 0.96f * mod,  0.03f, sin * 0.96f * mod);
            }

            Vector3 centerPit = new Vector3(0f, 0.02f, 0f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 radialOut = new Vector3(crest[i].x, 0.65f, crest[i].z).normalized;
                Vector3 radialIn = new Vector3(-crest[i].x, 0.85f, -crest[i].z).normalized;

                // Dış eğimli krater yamacı
                AddFlatOutwardTri(flatVerts, rimTris, outerBot[i], outerBot[next], crest[next], radialOut);
                AddFlatOutwardTri(flatVerts, rimTris, outerBot[i], crest[next], crest[i], radialOut);

                // İç dik krater duvarı
                AddFlatOutwardTri(flatVerts, rimTris, crest[i], crest[next], innerBot[next], radialIn);
                AddFlatOutwardTri(flatVerts, rimTris, crest[i], innerBot[next], innerBot[i], radialIn);

                // Krater tabanı (koyu çukur)
                AddFlatOutwardTri(flatVerts, pitTris, innerBot[i], innerBot[next], centerPit, Vector3.up);
            }

            var mesh = new Mesh();
            mesh.SetVertices(flatVerts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(rimTris, 0);
            mesh.SetTriangles(pitTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateAngularLowPolyBoulderMesh()
        {
            var flatVerts = new List<Vector3>(128);
            var tris = new List<int>(128);
            AppendLowPolyTerraceBlock(flatVerts, tris, new Vector3(0f, -0.18f, 0f), 0.56f, 0.48f, 0.62f, 0.68f, 7, 1.3f);

            var mesh = new Mesh();
            mesh.SetVertices(flatVerts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendLowPolyTerraceBlock(
            List<Vector3> verts,
            List<int> tris,
            Vector3 baseCenter,
            float rx,
            float rz,
            float height,
            float topTaper,
            int sides,
            float seed)
        {
            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var top = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float a = ((float)i / sides) * Mathf.PI * 2f;
                float mod = 1f + 0.15f * Mathf.Sin(i * 2.3f + seed) + 0.08f * Mathf.Cos(i * 3.7f - seed);
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);

                bot[i] = baseCenter + new Vector3(cos * rx * mod, 0f, sin * rz * mod);
                mid[i] = baseCenter + new Vector3(cos * rx * mod * Mathf.Lerp(1f, topTaper, 0.52f), height * 0.58f, sin * rz * mod * Mathf.Lerp(1f, topTaper, 0.52f));
                top[i] = baseCenter + new Vector3(cos * rx * mod * topTaper, height * (0.94f + 0.06f * Mathf.Sin(i + seed)), sin * rz * mod * topTaper);
            }

            Vector3 topCenter = baseCenter + new Vector3(0f, height, 0f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 outDir = new Vector3((bot[i].x + bot[next].x) * 0.5f - baseCenter.x, 0.25f, (bot[i].z + bot[next].z) * 0.5f - baseCenter.z).normalized;

                AddFlatOutwardTri(verts, tris, bot[i], bot[next], mid[next], outDir);
                AddFlatOutwardTri(verts, tris, bot[i], mid[next], mid[i], outDir);

                AddFlatOutwardTri(verts, tris, mid[i], mid[next], top[next], outDir);
                AddFlatOutwardTri(verts, tris, mid[i], top[next], top[i], outDir);

                AddFlatOutwardTri(verts, tris, top[i], top[next], topCenter, Vector3.up);
            }
        }

        private static void AppendLowPolySpirePeak(
            List<Vector3> verts,
            List<int> tris,
            Vector3 baseCenter,
            float radius,
            float height,
            int sides,
            float seed,
            Vector3 tipLean)
        {
            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = ((float)i / sides) * Mathf.PI * 2f;
                float mod = 1f + 0.18f * Mathf.Sin(i * 2.9f + seed);
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);

                bot[i] = baseCenter + new Vector3(cos * radius * mod, 0f, sin * radius * mod);
                mid[i] = baseCenter + tipLean * 0.45f + new Vector3(cos * radius * mod * 0.56f, height * 0.52f, sin * radius * mod * 0.56f);
            }

            Vector3 tip = baseCenter + tipLean + new Vector3(0f, height, 0f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 outDir = new Vector3((bot[i].x + bot[next].x) * 0.5f - baseCenter.x, 0.35f, (bot[i].z + bot[next].z) * 0.5f - baseCenter.z).normalized;

                AddFlatOutwardTri(verts, tris, bot[i], bot[next], mid[next], outDir);
                AddFlatOutwardTri(verts, tris, bot[i], mid[next], mid[i], outDir);
                AddFlatOutwardTri(verts, tris, mid[i], mid[next], tip, outDir + Vector3.up * 0.35f);
            }
        }

        private static void AddFlatOutwardTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outwardHint) < 0f)
            {
                Vector3 tmp = b;
                b = c;
                c = tmp;
            }
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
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
            existing.indexFormat = generated.indexFormat;
            existing.vertices = generated.vertices;
            existing.normals = generated.normals;
            existing.uv = generated.uv;
            existing.subMeshCount = generated.subMeshCount;
            for (int s = 0; s < generated.subMeshCount; s++)
            {
                existing.SetTriangles(generated.GetTriangles(s), s);
            }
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

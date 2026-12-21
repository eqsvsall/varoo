using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frenix
{
    /// <summary>
    /// Dunia prosedural: danau yang sangat luas (radius air ± 1.7 km), pulau-pulau,
    /// pantai, bukit dan pegunungan di tepi, plus hutan. Semua dari fungsi tinggi
    /// deterministik sehingga fisika dan gambar selalu konsisten.
    /// </summary>
    public static class WorldGen
    {
        public const float Size = 5600f;          // sisi dunia (m)
        public const float BasinDepth = -7f;
        const int ChunksPerSide = 4;
        const int CellsPerChunk = 80;             // 4*80 = 320 sel -> 17.5 m per sel

        struct Island { public float x, z, radius, peak; }
        static Island[] islands;

        static void Init()
        {
            if (islands != null) return;
            var r = new System.Random(7);
            var list = new List<Island>();
            for (int i = 0; i < 11; i++)
            {
                float ang = (float)(r.NextDouble() * Mathf.PI * 2);
                float dist = 260f + (float)r.NextDouble() * 1150f;
                list.Add(new Island
                {
                    x = Mathf.Cos(ang) * dist,
                    z = Mathf.Sin(ang) * dist,
                    radius = 70f + (float)r.NextDouble() * 150f,
                    peak = 8f + (float)r.NextDouble() * 22f
                });
            }
            islands = list.ToArray();
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Fbm(float x, float z, int oct)
        {
            float sum = 0f, amp = 0.5f, f = 1f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                sum += Mathf.PerlinNoise(x * f, z * f) * amp;
                norm += amp; amp *= 0.5f; f *= 2.03f;
            }
            return sum / norm;
        }

        public static float Height(float x, float z)
        {
            Init();
            float r = Mathf.Sqrt(x * x + z * z);
            float rim = Smooth(1650f, 2750f, r);
            float h = Mathf.Lerp(BasinDepth, 150f, rim * rim);
            float n = Fbm(x * 0.0016f + 31.7f, z * 0.0016f + 11.3f, 5);
            h += (n - 0.5f) * 2f * (5f + 95f * rim);
            h += (Fbm(x * 0.012f, z * 0.012f, 3) - 0.5f) * 3f * rim;

            for (int i = 0; i < islands.Length; i++)
            {
                float dx = x - islands[i].x, dz = z - islands[i].z;
                // bentuk tidak bulat sempurna
                float wob = 1f + 0.35f * (Mathf.PerlinNoise(dx * 0.02f + i * 9f, dz * 0.02f) - 0.5f);
                float d2 = (dx * dx + dz * dz) / (islands[i].radius * islands[i].radius * wob);
                float g = Mathf.Exp(-d2);
                h = Mathf.Max(h, BasinDepth + (islands[i].peak - BasinDepth) * g);
            }
            // area start selalu air dalam
            float clear = 1f - Smooth(90f, 220f, r);
            return Mathf.Lerp(h, BasinDepth, clear);
        }

        public static Vector3 Normal(float x, float z)
        {
            const float e = 2f;
            float hx = Height(x - e, z) - Height(x + e, z);
            float hz = Height(x, z - e) - Height(x, z + e);
            return new Vector3(hx, 2f * e, hz).normalized;
        }

        // ---------------------------------------------------------------- build

        /// <summary>Dibangun bertahap (satu potongan per frame) supaya layar "Memuat" tetap hidup.</summary>
        public static IEnumerator BuildAsync(Material terrainMat, Transform parent, System.Action<float> progress)
        {
            var root = new GameObject("World");
            root.transform.SetParent(parent, false);
            float chunkSize = Size / ChunksPerSide;
            float cell = chunkSize / CellsPerChunk;
            var rnd = new System.Random(1234);
            int total = ChunksPerSide * ChunksPerSide, done = 0;

            for (int cx = 0; cx < ChunksPerSide; cx++)
            for (int cz = 0; cz < ChunksPerSide; cz++)
            {
                float ox = -Size * 0.5f + cx * chunkSize;
                float oz = -Size * 0.5f + cz * chunkSize;
                var go = new GameObject("Terrain_" + cx + "_" + cz);
                go.transform.SetParent(root.transform, false);
                var mesh = BuildChunk(ox, oz, cell, rnd);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                done++;
                if (progress != null) progress(done / (float)total);
                yield return null;
            }
        }

        static Mesh BuildChunk(float ox, float oz, float cell, System.Random rnd)
        {
            int n = CellsPerChunk + 1;
            var verts = new List<Vector3>(n * n + 40000);
            var norms = new List<Vector3>(n * n + 40000);
            var cols = new List<Color>(n * n + 40000);
            var tris = new List<int>(CellsPerChunk * CellsPerChunk * 6 + 60000);

            // grid tinggi dengan 1 sel pembatas, normal dari selisih tetangga
            int m = n + 2;
            var hg = new float[m * m];
            for (int j = 0; j < m; j++)
            for (int i = 0; i < m; i++)
                hg[j * m + i] = Height(ox + (i - 1) * cell, oz + (j - 1) * cell);

            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = ox + i * cell, z = oz + j * cell;
                int k = (j + 1) * m + (i + 1);
                float h = hg[k];
                Vector3 nm = new Vector3(hg[k - 1] - hg[k + 1], 2f * cell, hg[k - m] - hg[k + m]).normalized;
                verts.Add(new Vector3(x, h, z));
                norms.Add(nm);
                cols.Add(GroundColor(x, z, h, nm.y));
            }
            for (int j = 0; j < CellsPerChunk; j++)
            for (int i = 0; i < CellsPerChunk; i++)
            {
                int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            // pohon
            float size = cell * CellsPerChunk;
            int attempts = 900;
            for (int t = 0; t < attempts; t++)
            {
                float x = ox + (float)rnd.NextDouble() * size;
                float z = oz + (float)rnd.NextDouble() * size;
                float h = Height(x, z);
                if (h < 1.4f || h > 70f) continue;
                if (Normal(x, z).y < 0.82f) continue;
                float density = Mathf.PerlinNoise(x * 0.004f + 5f, z * 0.004f + 9f);
                if (density < 0.38f) continue;
                float s = 0.8f + (float)rnd.NextDouble() * 1.1f;
                AddTree(verts, norms, cols, tris, new Vector3(x, h - 0.3f, z), s, rnd);
            }

            var mesh = new Mesh { name = "TerrainChunk", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Color GroundColor(float x, float z, float h, float up)
        {
            // warna dalam ruang linear (shader memakainya apa adanya)
            Color sand = new Color(0.36f, 0.30f, 0.17f);
            Color mud = new Color(0.07f, 0.09f, 0.06f);
            Color grass = new Color(0.050f, 0.115f, 0.028f);
            Color grass2 = new Color(0.085f, 0.150f, 0.040f);
            Color rock = new Color(0.13f, 0.125f, 0.12f);
            Color snow = new Color(0.62f, 0.64f, 0.68f);
            float n = Mathf.PerlinNoise(x * 0.03f, z * 0.03f);

            Color c = Color.Lerp(grass, grass2, n);
            c = Color.Lerp(mud, c, Smooth(-1.5f, 0.2f, h));
            c = Color.Lerp(c, sand, 1f - Smooth(0.4f, 2.4f, h));
            c = Color.Lerp(c, rock, Smooth(0.86f, 0.70f, up) * 0.95f);
            c = Color.Lerp(c, rock, Smooth(45f, 90f, h + n * 20f));
            c = Color.Lerp(c, snow, Smooth(115f, 135f, h + n * 18f));
            float detail = 0.88f + 0.24f * Mathf.PerlinNoise(x * 0.35f, z * 0.35f);
            return new Color(c.r * detail, c.g * detail, c.b * detail, 1f);
        }

        // ---------------------------------------------------------------- pohon

        static void AddTree(List<Vector3> v, List<Vector3> nrm, List<Color> col, List<int> t,
                            Vector3 p, float s, System.Random rnd)
        {
            Color bark = new Color(0.07f, 0.045f, 0.025f);
            float g = 0.85f + (float)rnd.NextDouble() * 0.3f;
            Color leaf = new Color(0.028f * g, 0.085f * g, 0.025f * g);
            Color leaf2 = new Color(0.040f * g, 0.110f * g, 0.030f * g);
            AddCone(v, nrm, col, t, p, 0.28f * s, 0.20f * s, 2.0f * s, 6, bark);
            AddCone(v, nrm, col, t, p + Vector3.up * 1.4f * s, 2.0f * s, 0.05f * s, 3.0f * s, 9, leaf);
            AddCone(v, nrm, col, t, p + Vector3.up * 3.0f * s, 1.6f * s, 0.04f * s, 2.8f * s, 9, leaf2);
            AddCone(v, nrm, col, t, p + Vector3.up * 4.5f * s, 1.1f * s, 0.02f * s, 2.4f * s, 8, leaf);
        }

        static void AddCone(List<Vector3> v, List<Vector3> nrm, List<Color> col, List<int> t,
                            Vector3 b, float rb, float rt, float h, int seg, Color c)
        {
            int start = v.Count;
            float slope = (rb - rt) / h;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Vector3 n = new Vector3(cs, slope, sn).normalized;
                v.Add(b + new Vector3(cs * rb, 0, sn * rb)); nrm.Add(n); col.Add(c);
                v.Add(b + new Vector3(cs * rt, h, sn * rt)); nrm.Add(n); col.Add(c);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                t.Add(a); t.Add(a + 1); t.Add(a + 2);
                t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
            }
        }
    }
}

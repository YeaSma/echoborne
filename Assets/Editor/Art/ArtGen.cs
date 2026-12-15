using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Koddan üretilen sanat: tekrarlanan taş zemin dokusu (renk + normal), yontma kayalar,
    // su birikintileri, ıslak lekeler ve paçavralar. Hepsi tohumlu; her çalıştırmada aynı sonuç.
    public static class ArtGen
    {
        public const string Folder = "Assets/Art/Generated";
        public const string FloorAlbedo = Folder + "/TasZemin_Renk.png";
        public const string FloorNormal = Folder + "/TasZemin_Normal.png";
        public const float FloorTileMeters = 6f;

        // ---------------- gürültü ----------------

        internal static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 2147483647 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)int.MaxValue;
            }
        }

        private static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
        private static float Smooth(float t) { return t * t * (3f - 2f * t); }

        // [0,1) karo koordinatında periyodik değer gürültüsü: kenarları eşleşir
        private static float PNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float sx = Smooth(x - x0), sy = Smooth(y - y0);
            int xa = Mod(x0, period), xb = Mod(x0 + 1, period), ya = Mod(y0, period), yb = Mod(y0 + 1, period);
            float a = Hash(xa, ya, 0, seed), b = Hash(xb, ya, 0, seed), c = Hash(xa, yb, 0, seed), d = Hash(xb, yb, 0, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        internal static float PFbm(float u, float v, int period, int seed, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * PNoise(u, v, period << o, seed + o * 31);
                norm += amp;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        private static float Noise3(Vector3 p, int seed)
        {
            int x0 = Mathf.FloorToInt(p.x), y0 = Mathf.FloorToInt(p.y), z0 = Mathf.FloorToInt(p.z);
            float fx = Smooth(p.x - x0), fy = Smooth(p.y - y0), fz = Smooth(p.z - z0);
            float Lerp2(int z)
            {
                float a = Hash(x0, y0, z, seed), b = Hash(x0 + 1, y0, z, seed);
                float c = Hash(x0, y0 + 1, z, seed), d = Hash(x0 + 1, y0 + 1, z, seed);
                return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
            }
            return Mathf.Lerp(Lerp2(z0), Lerp2(z0 + 1), fz);
        }

        // ---------------- zemin dokusu ----------------

        private struct Row { public float y0, y1, offset; public float[] edges; public float[] tones; public float[] warm; }

        // Düzensiz dikdörtgen taş levhalar; aralarında koyu derz. 1 karo = 4 m.
        public static void FloorTextures(int size = 1024)
        {
            Directory.CreateDirectory(Folder);
            Random rng = new Random(11);

            // sıralar: 0,45–0,75 m, toplam tam 1 karo (kenar eşleşmesi)
            List<float> heights = new List<float>();
            float total = 0f;
            while (total < 1f) { float h = (float)(0.11 + rng.NextDouble() * 0.08); heights.Add(h); total += h; }
            List<Row> rows = new List<Row>();
            float y = 0f;
            foreach (float h in heights)
            {
                float hn = h / total;
                List<float> widths = new List<float>();
                float wt = 0f;
                while (wt < 1f) { float w = (float)(0.13 + rng.NextDouble() * 0.13); widths.Add(w); wt += w; }
                float[] edges = new float[widths.Count + 1];
                float[] tones = new float[widths.Count];
                float[] warm = new float[widths.Count];
                for (int i = 0; i < widths.Count; i++)
                {
                    edges[i + 1] = edges[i] + widths[i] / wt;
                    tones[i] = (float)(0.20 + rng.NextDouble() * 0.09);
                    warm[i] = (float)(rng.NextDouble() * 2 - 1);
                }
                rows.Add(new Row { y0 = y, y1 = y + hn, offset = (float)rng.NextDouble(), edges = edges, tones = tones, warm = warm });
                y += hn;
            }

            float grout = 0.0045f;     // derz yarı genişliği (karo birimi)
            float bevel = 0.010f;      // taş kenarındaki yuvarlanma
            float[] height = new float[size * size];
            Color[] color = new Color[size * size];

            for (int py = 0; py < size; py++)
            {
                float v = (py + 0.5f) / size;
                int r = 0;
                while (r < rows.Count - 1 && v >= rows[r].y1) r++;
                Row row = rows[r];
                float dy = Mathf.Min(v - row.y0, row.y1 - v);
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size;
                    float ux = u + row.offset; ux -= Mathf.Floor(ux);
                    int k = 0;
                    while (k < row.tones.Length - 1 && ux >= row.edges[k + 1]) k++;
                    float dx = Mathf.Min(ux - row.edges[k], row.edges[k + 1] - ux);
                    float d = Mathf.Min(dx, dy);
                    // kenarları hafif düzensiz yap
                    d += (PFbm(u, v, 32, 3, 2) - 0.5f) * 0.007f;

                    float fine = PFbm(u, v, 64, 7, 3);
                    float coarse = PFbm(u, v, 4, 9, 3);
                    int idx = py * size + px;
                    if (d < grout)
                    {
                        float g = 0.07f + fine * 0.04f;
                        color[idx] = new Color(g, g * 0.98f, g * 0.95f, 1f);
                        height[idx] = 0f;
                        continue;
                    }
                    float t = Smooth(Mathf.Clamp01((d - grout) / bevel));
                    float tone = row.tones[k] * (0.82f + 0.36f * fine) * Mathf.Lerp(0.72f, 1f, t);
                    tone *= Mathf.Lerp(0.78f, 1.05f, coarse);     // geniş kir lekeleri
                    float wtint = row.warm[k] * 0.012f;
                    color[idx] = new Color(tone + wtint, tone, tone - wtint + 0.008f, 1f);
                    height[idx] = 0.55f + 0.45f * t + (fine - 0.5f) * 0.18f;
                }
            }

            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGB24, false);
            albedo.SetPixels(color);
            albedo.Apply();
            File.WriteAllBytes(FloorAlbedo, albedo.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(albedo);

            Color[] normal = new Color[size * size];
            const float strength = 3.5f;
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float hx = height[py * size + Mod(px + 1, size)] - height[py * size + Mod(px - 1, size)];
                    float hy = height[Mod(py + 1, size) * size + px] - height[Mod(py - 1, size) * size + px];
                    Vector3 n = new Vector3(-hx * strength, -hy * strength, 1f).normalized;
                    normal[py * size + px] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            Texture2D nm = new Texture2D(size, size, TextureFormat.RGB24, false, true);
            nm.SetPixels(normal);
            nm.Apply();
            File.WriteAllBytes(FloorNormal, nm.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(nm);

            AssetDatabase.ImportAsset(FloorAlbedo);
            AssetDatabase.ImportAsset(FloorNormal);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(FloorNormal);
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
            TextureImporter ta = (TextureImporter)AssetImporter.GetAtPath(FloorAlbedo);
            ta.sRGBTexture = true;
            ta.SaveAndReimport();
        }

        // ---------------- meshler ----------------

        // Yontma kaya: bir kez bölünmüş ikosaeder, gürültüyle şişirilir, rastgele düzlemlerle kesilir.
        public static Mesh Rock(int seed, float radius, Vector3 squash, float rough, int cuts, float flatBottom)
        {
            List<Vector3> verts;
            List<int> tris;
            Icosphere(out verts, out tris);
            Random rng = new Random(seed);
            Vector3 off = new Vector3(seed * 1.7f, seed * 3.1f, seed * 0.7f);

            Vector3[] planes = new Vector3[cuts];
            float[] dists = new float[cuts];
            for (int c = 0; c < cuts; c++)
            {
                Vector3 p = new Vector3((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1));
                planes[c] = p.sqrMagnitude > 0.01f ? p.normalized : Vector3.up;
                dists[c] = radius * (float)(0.55 + rng.NextDouble() * 0.25);
            }

            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 n = verts[i];
                float k = 1f + rough * (Noise3(n * 1.8f + off, seed) - 0.5f) * 2f;
                Vector3 p = n * radius * k;
                for (int c = 0; c < cuts; c++)
                {
                    float s = Vector3.Dot(p, planes[c]);
                    if (s > dists[c]) p -= (s - dists[c]) * planes[c];
                }
                p = Vector3.Scale(p, squash);
                float floorY = -flatBottom * radius * squash.y;
                if (p.y < floorY) p.y = floorY;
                verts[i] = p;
            }
            // tabana otur: en alt nokta y = 0
            float minY = float.MaxValue;
            foreach (Vector3 v in verts) minY = Mathf.Min(minY, v.y);
            for (int i = 0; i < verts.Count; i++) verts[i] -= new Vector3(0f, minY, 0f);
            return FlatMesh("Kaya_" + seed, verts, tris);
        }

        // Düzensiz kenarlı düz yama (su birikintisi ya da ıslak leke)
        public static Mesh Blob(int seed, float radius, float wobble, int points = 22)
        {
            Random rng = new Random(seed);
            float phase = (float)rng.NextDouble() * 10f;
            List<Vector3> v = new List<Vector3> { Vector3.zero };
            List<Vector2> uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                float n = Mathf.Sin(a * 2f + phase) * 0.5f + Mathf.Sin(a * 3f + phase * 1.7f) * 0.3f + Mathf.Sin(a * 5f + phase * 0.3f) * 0.2f;
                float r = radius * (1f + wobble * n + (float)(rng.NextDouble() - 0.5) * 0.08f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.75f);
                v.Add(p);
                uv.Add(new Vector2(p.x / (radius * 2f) + 0.5f, p.z / (radius * 2f) + 0.5f));
            }
            List<int> t = new List<int>();
            for (int i = 0; i < points; i++)
            {
                t.Add(0);
                t.Add(1 + (i + 1) % points);
                t.Add(1 + i);
            }
            Mesh m = new Mesh { name = "Yama_" + seed };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Yere atılmış ıslak paçavra: kırışık, kenarları yırtık bir ızgara
        public static Mesh Rag(int seed, float width, float length)
        {
            Random rng = new Random(seed);
            const int nx = 9, nz = 7;
            Vector3[,] g = new Vector3[nx, nz];
            float phase = (float)rng.NextDouble() * 6f;
            for (int i = 0; i < nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    float x = (i / (float)(nx - 1) - 0.5f) * width;
                    float z = (j / (float)(nz - 1) - 0.5f) * length;
                    bool edge = i == 0 || j == 0 || i == nx - 1 || j == nz - 1;
                    if (edge)
                    {
                        // yırtık kenar: içeri doğru rastgele çekilir
                        float pull = (float)rng.NextDouble() * 0.16f;
                        x *= 1f - pull;
                        z *= 1f - pull;
                    }
                    x += (float)(rng.NextDouble() - 0.5) * width * 0.05f;
                    z += (float)(rng.NextDouble() - 0.5) * length * 0.05f;
                    float fold = Mathf.Sin(x * 7f + phase) * Mathf.Cos(z * 5f + phase * 0.6f);
                    float h = edge ? 0.004f : 0.012f + 0.035f * Mathf.Max(0f, fold) + (float)rng.NextDouble() * 0.012f;
                    g[i, j] = new Vector3(x, h, z);
                }
            }
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    verts.Add(g[i, j]);
            for (int i = 0; i < nx - 1; i++)
            {
                for (int j = 0; j < nz - 1; j++)
                {
                    // köşelerden rastgele delikler
                    if ((i == 0 || i == nx - 2) && (j == 0 || j == nz - 2) && rng.NextDouble() < 0.5) continue;
                    int a = i * nz + j, b = (i + 1) * nz + j, c = (i + 1) * nz + j + 1, d = i * nz + j + 1;
                    tris.AddRange(new[] { a, d, c, a, c, b });
                }
            }
            return FlatMesh("Pacavra_" + seed, verts, tris);
        }

        private static Mesh FlatMesh(string name, List<Vector3> verts, List<int> tris)
        {
            List<Vector3> fv = new List<Vector3>(tris.Count);
            List<int> ft = new List<int>(tris.Count);
            for (int i = 0; i < tris.Count; i++)
            {
                fv.Add(verts[tris[i]]);
                ft.Add(i);
            }
            Mesh m = new Mesh { name = name };
            m.SetVertices(fv);
            m.SetTriangles(ft, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void Icosphere(out List<Vector3> verts, out List<int> tris)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            tris = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            // bir kez böl: 80 yüz, 42 köşe
            Dictionary<long, int> cache = new Dictionary<long, int>();
            List<Vector3> vs = verts;
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                int idx;
                if (cache.TryGetValue(key, out idx)) return idx;
                vs.Add(((vs[a] + vs[b]) * 0.5f).normalized);
                idx = vs.Count - 1;
                cache[key] = idx;
                return idx;
            }
            List<int> nt = new List<int>();
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            tris = nt;
        }

        // Yontulmuş blok: kenarları yuvarlatılmış kutu, hafif el işi pürüzü, düz gölgeli.
        // 1 x 1 x 1 birim; taban y = 0, x ve z -0,5..0,5. Ölçeği parçayı kuran verir.
        public static Mesh Block(int seed, float round, float rough, int seg = 4)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] u = { Vector3.up, Vector3.forward, Vector3.forward, Vector3.right, Vector3.right, Vector3.up };
            Vector3[] v = { Vector3.forward, Vector3.up, Vector3.right, Vector3.forward, Vector3.up, Vector3.right };
            const float half = 0.5f;
            float r = Mathf.Clamp01(round) * half;
            float inner = half - r;
            Vector3 off = new Vector3(seed * 2.3f, seed * 1.1f, seed * 3.7f);
            for (int f = 0; f < 6; f++)
            {
                int start = verts.Count;
                for (int j = 0; j <= seg; j++)
                    for (int i = 0; i <= seg; i++)
                    {
                        Vector3 p = (n[f] + u[f] * (-1f + 2f * i / seg) + v[f] * (-1f + 2f * j / seg)) * half;
                        Vector3 pi = new Vector3(Mathf.Clamp(p.x, -inner, inner), Mathf.Clamp(p.y, -inner, inner), Mathf.Clamp(p.z, -inner, inner));
                        Vector3 d = p - pi;
                        if (d.sqrMagnitude > 1e-8f) p = pi + d.normalized * r;
                        // yontma izi: yüzeye dik küçük oynama
                        p += p.normalized * rough * (Noise3(p * 4.5f + off, seed) - 0.5f) * 2f;
                        verts.Add(p);
                    }
                int row = seg + 1;
                for (int j = 0; j < seg; j++)
                    for (int i = 0; i < seg; i++)
                    {
                        int a = start + j * row + i, b = a + 1, c = a + row + 1, e = a + row;
                        tris.AddRange(new[] { a, b, c, a, c, e });
                    }
            }
            float minY = float.MaxValue;
            foreach (Vector3 p in verts) minY = Mathf.Min(minY, p.y);
            for (int i = 0; i < verts.Count; i++) verts[i] -= new Vector3(0f, minY, 0f);
            return FlatMesh("Blok_" + seed, verts, tris);
        }

        // Yankı halkası oyması: iç içe, uçları açık yaylar. XY düzleminde, +z'ye bakar; yarıçap ~1.
        public static Mesh EchoRings(int rings = 3, float width = 0.16f, int arcSeg = 20)
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int k = 0; k < rings; k++)
            {
                float rIn = 0.28f + k * 0.34f, rOut = rIn + width;
                float a0 = (k * 75f + 20f) * Mathf.Deg2Rad, span = (230f - k * 25f) * Mathf.Deg2Rad;
                int s0 = v.Count;
                for (int i = 0; i <= arcSeg; i++)
                {
                    float a = a0 + span * i / arcSeg;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(d * rIn);
                    v.Add(d * rOut);
                }
                for (int i = 0; i < arcSeg; i++)
                {
                    int ii = s0 + i * 2, io = ii + 1, ni = ii + 2, no = ii + 3;
                    t.AddRange(new[] { ii, io, ni, io, no, ni });
                }
            }
            Mesh m = new Mesh { name = "YankiOyma" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Zincir halkası: XY düzleminde elips bir yol boyunca boru. Uzunluk y ekseninde.
        public static Mesh ChainLink(float length, float width, float thickness, int pathSeg = 18, int tubeSeg = 7)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<int> t = new List<int>();
            float a = width * 0.5f, b = length * 0.5f;
            for (int i = 0; i < pathSeg; i++)
            {
                float u = i * Mathf.PI * 2f / pathSeg;
                Vector3 p = new Vector3(a * Mathf.Cos(u), b * Mathf.Sin(u), 0f);
                Vector3 tan = new Vector3(-a * Mathf.Sin(u), b * Mathf.Cos(u), 0f).normalized;
                Vector3 outward = Vector3.Cross(tan, Vector3.forward).normalized;
                if (Vector3.Dot(outward, p) < 0f) outward = -outward;
                for (int j = 0; j < tubeSeg; j++)
                {
                    float w = j * Mathf.PI * 2f / tubeSeg;
                    Vector3 dir = outward * Mathf.Cos(w) + Vector3.forward * Mathf.Sin(w);
                    v.Add(p + dir * thickness);
                    n.Add(dir);
                }
            }
            for (int i = 0; i < pathSeg; i++)
            {
                int i2 = (i + 1) % pathSeg;
                for (int j = 0; j < tubeSeg; j++)
                {
                    int j2 = (j + 1) % tubeSeg;
                    int p00 = i * tubeSeg + j, p01 = i * tubeSeg + j2, p10 = i2 * tubeSeg + j, p11 = i2 * tubeSeg + j2;
                    t.Add(p00); t.Add(p10); t.Add(p11);
                    t.Add(p00); t.Add(p11); t.Add(p01);
                }
            }
            Mesh m = new Mesh { name = "Zincir_Halka" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // ---------------- varlık kaydı ----------------

        // var olan varlığın üstüne yazar: GUID değişmez, sahne referansları kopmaz
        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        public static Material Mat(string name, Color color, float smoothness = 0.2f, float metallic = 0f,
            Color? emission = null, bool transparent = false)
        {
            string folder = "Assets/Art/Materials";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit shader bulunamadı.");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            SetTransparent(mat, transparent);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetTransparent(Material mat, bool on)
        {
            mat.SetFloat("_Surface", on ? 1f : 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", on ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            mat.SetFloat("_DstBlend", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            mat.SetFloat("_SrcBlendAlpha", on ? (float)BlendMode.One : (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", on ? 0f : 1f);
            if (on) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = on ? (int)RenderQueue.Transparent : -1;
            mat.SetOverrideTag("RenderType", on ? "Transparent" : "Opaque");
            mat.SetShaderPassEnabled("ShadowCaster", !on);
        }
    }
}

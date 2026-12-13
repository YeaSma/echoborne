using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Zemine oyulmuş lav havuzu ve katlı kayalar (Oda 2).
    public static partial class LavKit
    {
        // Havuzun kıyı çizgisi: merkezden her yöne uzaklık. Zemindeki delik, kıyı, lav ve çarpışma bundan çıkar.
        public sealed class PoolShape
        {
            public Vector3 Center;
            public float RadiusX, RadiusZ, Wobble, Phase;

            public Vector3 Edge(float angle, float grow = 1f)
            {
                float n = Mathf.Sin(angle * 2f + Phase) * 0.55f + Mathf.Sin(angle * 3f + Phase * 1.7f) * 0.45f;
                float k = (1f + Wobble * n) * grow;
                return new Vector3(Center.x + Mathf.Cos(angle) * RadiusX * k, 0f, Center.z + Mathf.Sin(angle) * RadiusZ * k);
            }

            // noktanın kıyıya uzaklığı (m, yaklaşık); içerideyse eksi
            public float Distance(float x, float z)
            {
                Vector2 d = new Vector2(x - Center.x, z - Center.z);
                float a = Mathf.Atan2(d.y / RadiusZ, d.x / RadiusX);
                Vector3 e = Edge(a);
                return d.magnitude - new Vector2(e.x - Center.x, e.z - Center.z).magnitude;
            }
        }

        private const int PoolPoints = 48;

        // dikdörtgen zemin, ortasında havuz biçiminde delik
        public static void FloorWithPool(GameObject parent, float x0, float x1, float z0, float z1, PoolShape pool, string meshName)
        {
            // kıyı noktalarının ve dikdörtgenin dört köşesinin yönleri, sırayla
            List<Vector3> inner = new List<Vector3>(), outer = new List<Vector3>();
            List<KeyValuePair<float, Vector3>> ring = new List<KeyValuePair<float, Vector3>>();
            for (int i = 0; i < PoolPoints * 2; i++)
            {
                Vector3 e = pool.Edge(i * Mathf.PI / PoolPoints);
                ring.Add(new KeyValuePair<float, Vector3>(Mathf.Atan2(e.z - pool.Center.z, e.x - pool.Center.x), e));
            }
            ring.Sort((a, b) => a.Key.CompareTo(b.Key));
            Vector3[] corners = { new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1) };
            for (int i = 0; i < ring.Count; i++)
            {
                float a = ring[i].Key;
                float next = i + 1 < ring.Count ? ring[i + 1].Key : ring[0].Key + Mathf.PI * 2f;
                inner.Add(ring[i].Value);
                outer.Add(ToRect(pool.Center, a, x0, x1, z0, z1));
                foreach (Vector3 c in corners)
                {
                    float ca = Mathf.Atan2(c.z - pool.Center.z, c.x - pool.Center.x);
                    if (ca < a) ca += Mathf.PI * 2f;
                    if (ca <= a || ca >= next) continue;
                    inner.Add(Vector3.Lerp(ring[i].Value, ring[(i + 1) % ring.Count].Value, (ca - a) / (next - a)));
                    outer.Add(c);
                }
            }
            int n = inner.Count;
            Vector3[] v = new Vector3[n * 2];
            Vector2[] uv = new Vector2[n * 2];
            int[] t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                v[i] = inner[i];
                v[n + i] = outer[i];
                int j = (i + 1) % n;
                t[i * 6] = i; t[i * 6 + 1] = j; t[i * 6 + 2] = n + i;
                t[i * 6 + 3] = j; t[i * 6 + 4] = n + j; t[i * 6 + 5] = n + i;
            }
            for (int i = 0; i < v.Length; i++)
                uv[i] = (new Vector2(v[i].x, v[i].z) - FloorOrigin) / FloorTileMeters;
            Piece(parent, "Zemin", Finish(meshName, v, uv, t), floorMat, true);
        }

        private static Vector3 ToRect(Vector3 c, float a, float x0, float x1, float z0, float z1)
        {
            float dx = Mathf.Cos(a), dz = Mathf.Sin(a);
            float kx = dx > 1e-5f ? (x1 - c.x) / dx : dx < -1e-5f ? (x0 - c.x) / dx : float.MaxValue;
            float kz = dz > 1e-5f ? (z1 - c.z) / dz : dz < -1e-5f ? (z0 - c.z) / dz : float.MaxValue;
            float k = Mathf.Min(kx, kz);
            return new Vector3(c.x + dx * k, 0f, c.z + dz * k);
        }

        // zemindeki delik: dik kıyı, alçakta lav, kıyı taşları, ışık ve çarpışma
        public static GameObject SunkenPool(GameObject parent, PoolShape pool, float lavaY, int seed)
        {
            GameObject g = new GameObject("Lav Havuzu");
            g.transform.SetParent(parent.transform, false);
            int n = PoolPoints;
            Vector3[] wall = new Vector3[n * 4];
            Vector2[] wuv = new Vector2[n * 4];
            int[] wt = new int[n * 6];
            Vector3[] lava = new Vector3[n + 1];
            Vector2[] luv = new Vector2[n + 1];
            int[] lt = new int[n * 3];
            Vector3[] block = new Vector3[n * 2];
            lava[n] = new Vector3(pool.Center.x, lavaY, pool.Center.z);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p = pool.Edge(a), q = pool.Edge(b), down = Vector3.up * (lavaY - 0.3f);
                wall[i * 4] = p; wall[i * 4 + 1] = q; wall[i * 4 + 2] = q + down; wall[i * 4 + 3] = p + down;
                // yüzü havuzun içine bakar
                wt[i * 6] = i * 4; wt[i * 6 + 1] = i * 4 + 2; wt[i * 6 + 2] = i * 4 + 1;
                wt[i * 6 + 3] = i * 4; wt[i * 6 + 4] = i * 4 + 3; wt[i * 6 + 5] = i * 4 + 2;
                lava[i] = new Vector3(p.x, lavaY, p.z);
                lt[i * 3] = n; lt[i * 3 + 1] = (i + 1) % n; lt[i * 3 + 2] = i;
                block[i * 2] = p + Vector3.down * 0.5f;
                block[i * 2 + 1] = p + Vector3.up * 3f;
            }
            for (int i = 0; i < luv.Length; i++)
                luv[i] = new Vector2(lava[i].x, lava[i].z) / 9f;
            Piece(g, "Havuz Kiyisi", Finish("HavuzKiyi", wall, wuv, wt), bankMat, false);
            GameObject surface = Piece(g, "Lav", Finish("HavuzLav", lava, luv, lt), lavaMat, false);
            Flow(surface, new Vector2(0.006f, 0.008f));
            Blocker(g, "Sinir (lav havuzu)", block, "HavuzSinir");

            // kıyı taşları: deliğin düz kenarını kırar
            Random r = new Random(seed);
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.1f + (float)r.NextDouble() * 0.14f)
            {
                Vector3 p = pool.Edge(a, 0.97f + (float)r.NextDouble() * 0.08f);
                Rock(g, "Kiyi Tasi", r.Next(RockCount), new Vector3(p.x, -0.2f, p.z), 0.35f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 360f, false);
            }
            LavaLight(g, "Havuz Isigi Sol", new Vector3(pool.Center.x - pool.RadiusX * 0.7f, 1f, pool.Center.z + 0.6f), 9f, 7.5f);
            LavaLight(g, "Havuz Isigi Sag", new Vector3(pool.Center.x + pool.RadiusX * 0.7f, 1f, pool.Center.z + 0.6f), 9f, 7.5f);
            LavaLight(g, "Havuz Isigi On", new Vector3(pool.Center.x, 0.9f, pool.Center.z - pool.RadiusZ * 0.95f), 8f, 6f);
            Embers(g, "Havuz Kivilcimlari", new Vector3(pool.Center.x, lavaY + 0.2f, pool.Center.z), new Vector2(pool.RadiusX * 1.6f, pool.RadiusZ * 1.6f), 9f, 0.9f);
            return g;
        }

        // düz tepeli, yanları yontma kaya katı. rx, rz taban yarıçapı; tepe biraz daralır
        public static GameObject Tier(GameObject parent, string name, Vector3 pos, float rx, float rz, float height, int seed, bool collide)
        {
            Random r = new Random(seed);
            const int n = 12;
            float tiltX = (float)(r.NextDouble() - 0.5) * 0.16f * height, tiltZ = (float)(r.NextDouble() - 0.5) * 0.16f * height;
            float[] level = { 0f, 0.5f, 0.88f, 1f }, width = { 1f, 0.95f, 0.87f, 0.78f };
            Vector3[,] p = new Vector3[level.Length, n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + (float)(r.NextDouble() - 0.5) * 0.8f) * Mathf.PI * 2f / n;
                float bulge = 1f + (float)(r.NextDouble() - 0.5) * 0.4f;
                for (int k = 0; k < level.Length; k++)
                {
                    float w = width[k] * bulge * (1f + (float)(r.NextDouble() - 0.5) * 0.12f);
                    // tepe hafif yatık, kenarı dişli
                    float y = level[k] * height + (k == 0 ? 0f : (float)(r.NextDouble() - 0.5) * 0.1f * height + level[k] * (Mathf.Cos(a) * tiltX + Mathf.Sin(a) * tiltZ));
                    p[k, i] = new Vector3(Mathf.Cos(a) * rx * w, y, Mathf.Sin(a) * rz * w);
                }
            }
            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                for (int k = 0; k + 1 < level.Length; k++)
                {
                    v.AddRange(new[] { p[k, i], p[k + 1, i], p[k + 1, j] });
                    v.AddRange(new[] { p[k, i], p[k + 1, j], p[k, j] });
                }
                v.AddRange(new[] { new Vector3(0f, height * 0.99f, 0f), p[level.Length - 1, j], p[level.Length - 1, i] });
            }
            int[] t = new int[v.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            GameObject go = Piece(parent, name, Finish("Kat_" + name.Replace(' ', '_'), v.ToArray(), new Vector2[v.Count], t), cliffMat, true);
            go.transform.localPosition = pos;
            if (collide)
                go.AddComponent<MeshCollider>().convex = true;
            return go;
        }

        // Katlı kayanın üstünden dökülen lav. Katların yüzeyini ışınla ölçer, şeridi basamak basamak üstüne yatırır.
        // rock: katların ebeveyni; akış rock'ın yerel −z yönüne iner. x0: şeridin yerel x'i.
        public static void TierFall(GameObject rock, float x0, float topWidth, float bottomWidth, float topHeight, string meshName)
        {
            List<MeshCollider> probes = new List<MeshCollider>();
            foreach (MeshFilter f in rock.GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.StartsWith("Kirik")) continue; // yalnız katlar
                MeshCollider c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                probes.Add(c);
            }
            Physics.SyncTransforms();
            List<Vector3> path = new List<Vector3>();
            for (float y = 0.02f; y < topHeight - 0.05f; y += 0.12f)
            {
                float w = Mathf.Lerp(bottomWidth, topWidth, y / topHeight) * 0.5f, z = float.MaxValue;
                foreach (float s in new[] { -1f, -0.5f, 0f, 0.5f, 1f })
                {
                    Ray ray = new Ray(rock.transform.TransformPoint(new Vector3(x0 + s * w, y, -12f)), rock.transform.forward);
                    foreach (MeshCollider c in probes)
                        if (c.Raycast(ray, out RaycastHit hit, 20f))
                            z = Mathf.Min(z, hit.distance - 12f);
                }
                if (z == float.MaxValue) break;
                z -= 0.09f;
                // kat bitti: önce basamağın üstünde geriye yürür, sonra tırmanır
                if (path.Count > 0 && z - path[path.Count - 1].z > 0.25f)
                {
                    float from = path[path.Count - 1].z + 0.12f;
                    for (float sz = from; sz < z; sz += 0.15f)
                        path.Add(new Vector3(x0, StepTop(rock, probes, x0, w, sz, y + 0.5f) + 0.06f, sz));
                    y = Mathf.Max(y, path[path.Count - 1].y);
                }
                path.Add(new Vector3(x0, y, z));
            }
            foreach (MeshCollider c in probes)
                UnityEngine.Object.DestroyImmediate(c);
            if (path.Count < 2)
                throw new InvalidOperationException("Lav akıntısı kayaya oturmadı: " + meshName);
            Vector3 last = path[path.Count - 1];
            path.Add(new Vector3(x0, topHeight, last.z + 0.2f)); // kenarı aşar
            path.Add(new Vector3(x0, topHeight, last.z + 0.9f)); // tepedeki gölün içinden çıkar

            Vector3[] v = new Vector3[path.Count * 2];
            Vector2[] uv = new Vector2[v.Length];
            int[] t = new int[(path.Count - 1) * 6];
            float run = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                float w = Mathf.Lerp(bottomWidth, topWidth, path[i].y / topHeight) * 0.5f;
                float l = w * (1f + 0.16f * Mathf.Sin(run * 2.1f) + 0.08f * Mathf.Sin(run * 5.3f)), m = w * (1f + 0.16f * Mathf.Sin(run * 1.7f + 2f) + 0.08f * Mathf.Sin(run * 4.6f + 1f));
                v[i * 2] = path[i] + Vector3.left * l;
                v[i * 2 + 1] = path[i] + Vector3.right * m;
                uv[i * 2] = new Vector2(-l / 3f, run / 3f);
                uv[i * 2 + 1] = new Vector2(m / 3f, run / 3f);
                if (i + 1 == path.Count) break;
                int k = i * 2;
                t[i * 6] = k; t[i * 6 + 1] = k + 2; t[i * 6 + 2] = k + 1;
                t[i * 6 + 3] = k + 1; t[i * 6 + 4] = k + 2; t[i * 6 + 5] = k + 3;
            }
            GameObject fall = Piece(rock, "Lav Akintisi", Finish(meshName, v, uv, t), lavaMat, false);
            Flow(fall, new Vector2(0f, 0.28f));
        }

        // basamağın o noktadaki en yüksek yeri (yerel y)
        private static float StepTop(GameObject rock, List<MeshCollider> probes, float x0, float w, float z, float from)
        {
            float top = 0f;
            foreach (float s in new[] { -1f, 0f, 1f })
            {
                Ray ray = new Ray(rock.transform.TransformPoint(new Vector3(x0 + s * w, from, z)), Vector3.down);
                foreach (MeshCollider c in probes)
                    if (c.Raycast(ray, out RaycastHit hit, from))
                        top = Mathf.Max(top, from - hit.distance);
            }
            return top;
        }

        // katın kenarına düşmüş kırık taşlar: basamakların düz halkasını bozar. Açı aralığı derece, 0 = +x, 90 = +z
        public static void LedgeRocks(GameObject rock, Vector3 center, float rx, float rz, float from, float to, int count, float size, int seed)
        {
            Random r = new Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(from, to, (i + (float)r.NextDouble()) / count) * Mathf.Deg2Rad;
                float s = size * (0.6f + (float)r.NextDouble() * 0.8f);
                Rock(rock, "Kirik " + i, r.Next(RockCount), center + new Vector3(Mathf.Cos(a) * rx, -0.1f, Mathf.Sin(a) * rz), s, (float)r.NextDouble() * 360f, false);
            }
        }

        // kayanın tepesindeki ya da dibindeki yayvan lav gölü
        public static void LavaPatch(GameObject parent, string name, Vector3 pos, float size, float yaw, int variant)
        {
            GameObject p = Flat(parent, name, blobs[variant % blobs.Length], lavaMat, pos, yaw, size);
            Flow(p, new Vector2(0.01f, -0.02f));
        }

        // ---------------- merdiven ----------------

        // Sağdan sola (−x) çıkan yontma taş merdiven; her basamak üç bloktur ve yarığın içine kadar iner.
        // foot: ilk basamağın önü, orta çizgide. Basamaklar görseldir, yürünen eğim ayrı çarpışmadadır.
        public static void Stairs(GameObject parent, Vector3 foot, int steps, float rise, float run, float width, int landing, int seed)
        {
            Mesh[] blocks = new Mesh[6];
            for (int i = 0; i < blocks.Length; i++)
                blocks[i] = StepBlock(seed + i, "BasamakBlok_" + i);
            Random r = new Random(seed);
            for (int s = 0; s < steps + landing; s++)
            {
                float top = Mathf.Min(s + 1, steps) * rise, at = 0f;
                float cutA = 0.26f + (float)r.NextDouble() * 0.16f, cutB = 0.6f + (float)r.NextDouble() * 0.14f;
                foreach (float cut in new[] { cutA, cutB, 1f })
                {
                    float w = (cut - at) * width, h = top + 0.9f - (float)r.NextDouble() * 0.05f;
                    GameObject b = Piece(parent, "Basamak " + s, blocks[r.Next(blocks.Length)], columnMat, true);
                    b.transform.localPosition = foot + new Vector3(-(s + 0.5f) * run, -0.9f, (at + cut - 1f) * 0.5f * width);
                    b.transform.localScale = new Vector3(run + 0.05f, h, w - 0.03f);
                    at = cut;
                }
                // iki yanda alçak kırık taşlar
                foreach (float side in new[] { -1f, 1f })
                    if (r.NextDouble() < 0.75)
                        Rock(parent, "Korkuluk", r.Next(RockCount), foot + new Vector3(-(s + (float)r.NextDouble()) * run, top - 0.2f, side * (width * 0.5f + 0.15f)), 0.45f + (float)r.NextDouble() * 0.4f, (float)r.NextDouble() * 360f, false);
            }
        }

        // birim taş blok: üst kenarı kırık, taban ortası (0,0,0), boyu 1
        private static Mesh StepBlock(int seed, string name)
        {
            Random r = new Random(seed);
            float[] level = { 0f, 0.94f, 1f };
            Vector3[,] p = new Vector3[3, 4];
            for (int i = 0; i < 4; i++)
            {
                float sx = i == 0 || i == 3 ? -0.5f : 0.5f, sz = i < 2 ? -0.5f : 0.5f;
                for (int k = 0; k < 3; k++)
                {
                    float inset = k == 2 ? 0.86f + (float)r.NextDouble() * 0.08f : 1f;
                    p[k, i] = new Vector3(sx * inset, level[k] - (k == 2 ? (float)r.NextDouble() * 0.012f : 0f), sz * inset);
                }
            }
            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                for (int k = 0; k < 2; k++)
                {
                    v.AddRange(new[] { p[k, i], p[k + 1, i], p[k + 1, j] });
                    v.AddRange(new[] { p[k, i], p[k + 1, j], p[k, j] });
                }
            }
            v.AddRange(new[] { p[2, 0], p[2, 3], p[2, 2], p[2, 0], p[2, 2], p[2, 1] });
            int[] t = new int[v.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            return Finish(name, v.ToArray(), new Vector2[v.Count], t);
        }

        // görünmez, dışbükey çarpışma
        private static void Blocker(GameObject parent, string name, Vector3[] points, string meshName)
        {
            int[] t = new int[(points.Length - 2) * 3];
            for (int i = 0; i + 2 < points.Length; i++) { t[i * 3] = i; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            MeshCollider c = go.AddComponent<MeshCollider>();
            c.sharedMesh = Finish(meshName, points, new Vector2[points.Length], t);
            c.convex = true;
            go.isStatic = true;
        }

        private static Mesh Finish(string name, Vector3[] v, Vector2[] uv, int[] t)
        {
            Mesh m = new Mesh { name = name };
            m.vertices = v;
            m.uv = uv;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, Folder + "/" + name + ".asset");
        }
    }
}

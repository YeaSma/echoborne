using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Köyün parçaları: boyanmış çim, toprak ve taş zemin, çim öbekleri, çit, fener, fıçı, odun, kuyu, araba, ağaç ve
    // yamaç kayaları. Yerleşim KoyEnvironment'ta; ne nerede çim, ne nerede yol, onu da o söyler.
    public static partial class DungeonKit
    {
        private const string VillageFolder = ArtGen.Folder + "/Koy/";
        private const string VillageVolume = "Assets/Settings/KoyVolume.asset";
        public const float GroundMap = 40f, GrassTile = 5f;     // boyanmış haritanın ve çim karosunun kenarı (m)
        public static readonly Vector2 GroundOrigin = new Vector2(-20f, -15f);

        private static Mesh[] villageRocks;
        private static Material cliffStone, iron, ropeMat;

        // ---------------- hazırlık ----------------

        public static void PrepareVillage()
        {
            Directory.CreateDirectory(VillageFolder);
            exitBlocks = new Mesh[6];
            for (int i = 0; i < exitBlocks.Length; i++)
                exitBlocks[i] = ArtGen.SaveMesh(ArtGen.Block(1400 + i, 0.16f, 0.007f, 3), VillageFolder + "Blok_" + i + ".asset");
            exitStone = new[]
            {
                ArtGen.Mat("KoyTasA", new Color(0.43f, 0.41f, 0.37f), 0.1f),
                ArtGen.Mat("KoyTasB", new Color(0.36f, 0.35f, 0.33f), 0.1f),
                ArtGen.Mat("KoyTasC", new Color(0.49f, 0.46f, 0.4f), 0.1f),
            };
            cliffStone = ArtGen.Mat("KoyYamac", new Color(0.6f, 0.635f, 0.66f), 0.08f);
            cliffStone.SetTexture("_BaseMap", MeshyTexture("AkiKayasi_Renk"));
            SetDoubleSided(cliffStone);
            iron = ArtGen.Mat("KoyDemir", new Color(0.16f, 0.16f, 0.17f), 0.4f, 0.6f);
            ropeMat = ArtGen.Mat("KoyCuval", new Color(0.5f, 0.42f, 0.28f), 0.05f);

            villageRocks = new Mesh[6];
            for (int i = 0; i < villageRocks.Length; i++)
            {
                Random r = new Random(1500 + i);
                Vector3 squash = new Vector3(1f + (float)r.NextDouble() * 0.4f, 0.6f + (float)r.NextDouble() * 0.25f, 1f + (float)r.NextDouble() * 0.3f);
                villageRocks[i] = ArtGen.SaveMesh(ArtGen.Rock(1500 + i, 0.5f, squash, 0.2f, 4, 0.35f), VillageFolder + "Kaya_" + i + ".asset");
            }
        }

        // ---------------- ışık ----------------

        // akşamüstü: solda alçak sıcak güneş, mavi gölge, hafif sis
        public static void EveningLight(Color haze)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.48f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.25f, 0.22f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.2f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.013f;
            RenderSettings.fogColor = haze;

            Light sun = new GameObject("Gunes").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.8f, 0.55f);
            sun.intensity = 2.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(33f, 58f, 0f);
        }

        public static void EveningVolume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VillageVolume);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VillageVolume);
            }
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(profile.components[i], true);
                profile.components.RemoveAt(i);
            }
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.68f);
            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(12f);
            color.saturation.Override(2f);
            color.colorFilter.Override(new Color(1f, 0.975f, 0.94f));
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.45f);
            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Volume volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static Light WarmLight(Transform parent, string name, Vector3 pos, float intensity, float range, bool flicker = true)
        {
            Light l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.67f, 0.36f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (flicker)
                l.gameObject.AddComponent<TorchFlicker>();
            return l;
        }

        // ---------------- zemin ----------------

        public struct GroundMix { public float Dirt, Stone; }   // gerisi çim

        // Zemin ızgarası: height(x, z) yükseklik, mix(x, z) neyle örtülü, hole: delik (zindan ağzı)
        public static void VillageGround(GameObject parent, Rect area, Func<float, float, float> height, Func<float, float, GroundMix> mix, Rect hole)
        {
            PaintGround(mix);
            const float cell = 0.5f;
            int nx = Mathf.RoundToInt(area.width / cell), nz = Mathf.RoundToInt(area.height / cell);
            Vector3[] v = new Vector3[(nx + 1) * (nz + 1)];
            Vector2[] uv = new Vector2[v.Length];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = area.xMin + i * cell, z = area.yMin + j * cell;
                    v[j * (nx + 1) + i] = new Vector3(x, height(x, z), z);
                    uv[j * (nx + 1) + i] = (new Vector2(x, z) - GroundOrigin) / GroundMap;
                }
            List<int> inner = new List<int>(), outer = new List<int>();
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = area.xMin + (i + 0.5f) * cell, z = area.yMin + (j + 0.5f) * cell;
                    if (hole.Contains(new Vector2(x, z)))
                        continue;
                    float u = (x - GroundOrigin.x) / GroundMap, w = (z - GroundOrigin.y) / GroundMap;
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 2, d = a + nx + 1;
                    (u > 0f && u < 1f && w > 0f && w < 1f ? inner : outer).AddRange(new[] { a, c, b, a, d, c });
                }
            Mesh m = new Mesh { name = "KoyZemin", indexFormat = IndexFormat.UInt32, subMeshCount = 2 };
            m.vertices = v;
            m.uv = uv;
            m.SetTriangles(inner, 0);
            m.SetTriangles(outer, 1);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            m = ArtGen.SaveMesh(m, VillageFolder + "KoyZemin.asset");

            GameObject go = new GameObject("Zemin");
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { GroundMat("KoyZemin", "Zemin_Renk", 1f, true), GroundMat("KoyCim", "Cim_Renk", GroundMap / GrassTile, false) };
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.isStatic = true;
        }

        private static Material GroundMat(string name, string map, float tiling, bool normal)
        {
            Material mat = ArtGen.Mat(name, Color.white, 0.06f);
            mat.SetTexture("_BaseMap", VillageTexture(map));
            mat.SetTextureScale("_BaseMap", Vector2.one * tiling);
            if (normal)
            {
                mat.SetTexture("_BumpMap", VillageTexture("Zemin_Normal"));
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            // yakın plan dokusu: 40 m'lik harita tek başına bulanık kalır
            mat.SetTexture("_DetailAlbedoMap", VillageTexture("Zemin_Ayrinti"));
            mat.SetTextureScale("_DetailAlbedoMap", Vector2.one * (GroundMap / 2.5f));
            mat.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D VillageTexture(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(VillageFolder + name + ".png"); }

        private static Color Grass(float x, float z)
        {
            float u = Mathf.Repeat(x / GrassTile, 1f), v = Mathf.Repeat(z / GrassTile, 1f);
            float broad = ArtGen.PFbm(u, v, 3, 21, 3), fine = ArtGen.PFbm(u, v, 28, 22, 3), dry = ArtGen.PFbm(u, v, 6, 23, 2);
            Color c = Color.Lerp(new Color(0.32f, 0.42f, 0.17f), new Color(0.5f, 0.6f, 0.25f), Mathf.Clamp01(broad * 1.2f - 0.15f));
            c = Color.Lerp(c, new Color(0.6f, 0.58f, 0.3f), Mathf.Clamp01(dry * 2.4f - 1.35f) * 0.55f);
            return c * (0.78f + 0.44f * fine);
        }

        // renk + normal + ayrıntı + dışarının çim karosu
        private static void PaintGround(Func<float, float, GroundMix> mix, int size = 2048)
        {
            Color[] color = new Color[size * size], normal = new Color[size * size];
            float[] high = new float[size * size];
            Parallel.For(0, size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    float x = GroundOrigin.x + u * GroundMap, z = GroundOrigin.y + v * GroundMap;
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 12f);   // kenarda çim karosuyla birebir
                    float fine = ArtGen.PFbm(u, v, 220, 31, 3), mid = ArtGen.PFbm(u, v, 46, 32, 3), broad = ArtGen.PFbm(u, v, 7, 33, 3);
                    GroundMix m = mix(x, z);
                    float dirt = Mathf.SmoothStep(0.36f, 0.62f, m.Dirt + (mid - 0.5f) * 0.75f + (fine - 0.5f) * 0.25f) * edge;

                    Color c = Grass(x, z) * Mathf.Lerp(1f, 0.72f + 0.56f * broad, edge);
                    float h = 0.35f + fine * 0.3f;
                    Color soil = Color.Lerp(new Color(0.54f, 0.42f, 0.285f), new Color(0.74f, 0.6f, 0.43f), mid) * (0.8f + 0.4f * fine);
                    // toprağın çimle buluştuğu yer nemli ve koyu
                    soil *= Mathf.Lerp(0.74f, 1f, Mathf.Clamp01(dirt * 1.6f - 0.6f));
                    c = Color.Lerp(c, soil, dirt);
                    h = Mathf.Lerp(h, 0.22f + fine * 0.14f, dirt);

                    // taşlar: hücreler, aralarında toprak; kenara doğru taşlar tek tek eksilir
                    float gap, id;
                    Cobble(x, z, 0.62f, out gap, out id);
                    float keep = m.Stone + (id - 0.5f) * 0.55f;
                    float stone = Mathf.Clamp01((gap - 0.06f - (fine - 0.5f) * 0.04f) / 0.09f) * (keep > 0.5f ? 1f : 0f) * edge;
                    if (stone > 0f)
                    {
                        float tone = 0.8f + 0.34f * Mathf.Repeat(id * 7.31f, 1f);
                        Color s = Color.Lerp(new Color(0.58f, 0.56f, 0.51f), new Color(0.67f, 0.62f, 0.53f), Mathf.Repeat(id * 3.7f, 1f)) * tone * (0.9f + 0.2f * fine);
                        s *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01((gap - 0.07f) / 0.14f));
                        // aralarda yosun
                        s = Color.Lerp(s, Grass(x, z), Mathf.Clamp01(broad * 2.2f - 1.25f) * 0.5f);
                        c = Color.Lerp(c * 0.78f, s, stone);
                        h = Mathf.Lerp(h, 0.72f + 0.2f * Mathf.Clamp01((gap - 0.07f) / 0.16f) + fine * 0.08f, stone);
                    }
                    c.a = 1f;
                    color[py * size + px] = c;
                    high[py * size + px] = h;
                }
            });
            Parallel.For(0, size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    int xa = Mathf.Max(0, px - 1), xb = Mathf.Min(size - 1, px + 1), ya = Mathf.Max(0, py - 1), yb = Mathf.Min(size - 1, py + 1);
                    Vector3 n = new Vector3((high[py * size + xa] - high[py * size + xb]) * 2.4f, (high[ya * size + px] - high[yb * size + px]) * 2.4f, 1f).normalized;
                    normal[py * size + px] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            });
            SavePicture("Zemin_Renk", size, color, t => t.wrapMode = TextureWrapMode.Clamp);
            SavePicture("Zemin_Normal", size, normal, t => { t.textureType = TextureImporterType.NormalMap; t.wrapMode = TextureWrapMode.Clamp; });

            const int small = 512;
            Color[] tile = new Color[small * small], detail = new Color[small * small];
            Parallel.For(0, small, py =>
            {
                for (int px = 0; px < small; px++)
                {
                    float u = (px + 0.5f) / small, v = (py + 0.5f) / small;
                    Color c = Grass(GroundOrigin.x + u * GrassTile, GroundOrigin.y + v * GrassTile);
                    c.a = 1f;
                    tile[py * small + px] = c;
                    float d = 0.5f + (ArtGen.PFbm(u, v, 40, 41, 3) - 0.5f) * 0.4f + (ArtGen.PFbm(u, v, 9, 42, 2) - 0.5f) * 0.2f;
                    detail[py * small + px] = new Color(d, d, d, 1f);
                }
            });
            SavePicture("Cim_Renk", small, tile, t => { });
            SavePicture("Zemin_Ayrinti", small, detail, t => t.sRGBTexture = false);
        }

        private static void SavePicture(string name, int size, Color[] pixels, Action<TextureImporter> set)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGB24, false);
            t.SetPixels(pixels);
            t.Apply();
            string path = VillageFolder + name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.anisoLevel = 8;   // kamera eğik bakıyor
            set(ti);
            ti.SaveAndReimport();
        }

        // gap: taşın kenarından uzaklık (hücre birimi), id: taşın kimliği 0..1
        private static void Cobble(float x, float z, float size, out float gap, out float id)
        {
            float px = x / size, pz = z / size;
            int cx = Mathf.FloorToInt(px), cz = Mathf.FloorToInt(pz);
            float f1 = 9f, f2 = 9f;
            id = 0f;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float hx = ArtGen.Hash(cx + i, cz + j, 0, 51), hz = ArtGen.Hash(cx + i, cz + j, 1, 51);
                    float dx = cx + i + 0.5f + (hx - 0.5f) * 0.72f - px, dz = cz + j + 0.5f + (hz - 0.5f) * 0.72f - pz;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < f1) { f2 = f1; f1 = d; id = ArtGen.Hash(cx + i, cz + j, 2, 51); }
                    else if (d < f2) f2 = d;
                }
            gap = f2 - f1;
        }

        // ---------------- çim öbekleri ----------------

        // density(x, z) 0..1: öbeğin orada bitme olasılığı. Yapraklar tek meshte toplanır, üç ton
        public static void GrassTufts(GameObject parent, Rect area, int tries, Func<float, float, float> density, Func<float, float, float> height)
        {
            Color[] tones =
            {
                new Color(0.3f, 0.42f, 0.15f), new Color(0.43f, 0.56f, 0.2f), new Color(0.62f, 0.64f, 0.3f),
                new Color(0.95f, 0.92f, 0.8f), new Color(0.95f, 0.75f, 0.25f), new Color(0.6f, 0.52f, 0.9f),   // çiçekler
            };
            const int leaves = 3;
            List<Vector3>[] v = tones.Select(t => new List<Vector3>()).ToArray();
            Random r = new Random(611);
            float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
            for (int i = 0; i < tries; i++)
            {
                float x = R(area.xMin, area.xMax), z = R(area.yMin, area.yMax), roll = R(0f, 1f);
                if (roll > density(x, z))
                    continue;
                int tone = r.NextDouble() < 0.12 ? 2 : r.Next(2), blades = 4 + r.Next(5);
                float tall = R(0.14f, 0.34f);
                for (int b = 0; b < blades; b++)
                {
                    float a = R(0f, Mathf.PI * 2f), d = R(0f, 0.13f), face = R(0f, Mathf.PI), w = R(0.018f, 0.034f), h = tall * R(0.6f, 1.15f);
                    Vector3 foot = new Vector3(x + Mathf.Cos(a) * d, 0f, z + Mathf.Sin(a) * d);
                    foot.y = height(foot.x, foot.z) - 0.02f;
                    Vector3 side = new Vector3(Mathf.Cos(face), 0f, Mathf.Sin(face)) * w;
                    Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * h * R(0.15f, 0.55f);
                    v[tone].Add(foot - side);
                    v[tone].Add(foot + lean + Vector3.up * h);
                    v[tone].Add(foot + side);
                    if (b > 1 || r.NextDouble() > 0.07)
                        continue;
                    // ucunda çiçek: beş yatık yaprakçık, aynı yerde aynı renk
                    int bloom = leaves + Mathf.Clamp((int)(Mathf.PerlinNoise(x * 0.16f + 31f, z * 0.16f + 5f) * 5f) - 1, 0, 2);
                    Vector3 top = foot + lean * 0.8f + Vector3.up * (h + 0.04f);
                    for (int k = 0; k < 5; k++)
                    {
                        float s = face + k * 1.2566f;
                        Vector3 p = new Vector3(Mathf.Cos(s), 0.25f, Mathf.Sin(s)) * 0.055f, q = new Vector3(-Mathf.Sin(s), 0f, Mathf.Cos(s)) * 0.034f;
                        v[bloom].Add(top);
                        v[bloom].Add(top + p + q);
                        v[bloom].Add(top + p - q);
                    }
                }
            }
            for (int t = 0; t < tones.Length; t++)
            {
                Mesh m = new Mesh { name = "CimObek_" + t, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v[t]);
                m.SetNormals(Enumerable.Repeat(Vector3.up, v[t].Count).ToList());   // zemin gibi ışık alsın
                m.SetTriangles(Enumerable.Range(0, v[t].Count).ToList(), 0);
                m.RecalculateBounds();
                Material mat = ArtGen.Mat("KoyCimYaprak" + t, tones[t], 0.1f);
                SetDoubleSided(mat);
                GameObject go = Plane(parent.transform, "Cim Obekleri " + t, ArtGen.SaveMesh(m, VillageFolder + "CimObek_" + t + ".asset"), Vector3.zero, mat);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
                go.isStatic = true;
            }
        }

        // ---------------- kaya, ağaç, bina ----------------

        // Yamaç: akı kayasının akısız arkası, daha boz taş. Böylece köyün ortasındaki kaya bu yamaçtan kopmuş gibi durur.
        // Önü (akı izleri) kameraya gelmesin diye dönüş −60…60 arasında verilir.
        public static GameObject VillageCliff(GameObject parent, Vector3 pos, float width, float height, float yaw)
        {
            GameObject g = new GameObject("Yamac");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            g.transform.localScale = new Vector3(width / (0.89f * height), 1f, width / (0.89f * height));
            MeshyModel(g.transform, "AkiKayasi", "Govde", height).GetComponentInChildren<MeshRenderer>().sharedMaterial = cliffStone;
            MakeStatic(g);
            return g;
        }

        public static GameObject VillageRock(GameObject parent, int variant, Vector3 pos, float scale, float yaw, bool collide)
        {
            return RockMesh(parent, "Kaya", villageRocks[variant % villageRocks.Length], pos, scale, yaw, exitStone[variant % exitStone.Length], collide);
        }

        public static GameObject Tree(GameObject parent, bool oak, Vector3 pos, float height, float yaw, bool collide)
        {
            GameObject g = new GameObject(oak ? "Mese" : "Cam");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            string model = oak ? "AgacMese" : "AgacCam";
            GameObject body = MeshyModel(g.transform, model, "Govde", height);
            body.transform.localPosition += Vector3.down * height * 0.025f;   // kökteki toprak tabakası zemine gömülsün
            Material mat = ArtGen.Mat("Koy" + model, oak ? new Color(1.25f, 1.15f, 0.95f) : new Color(1.35f, 1.6f, 1.15f), 0.06f);
            mat.SetTexture("_BaseMap", MeshyTexture(model + "_Renk"));
            mat.enableInstancing = true;
            SetDoubleSided(mat);
            body.GetComponentInChildren<MeshRenderer>().sharedMaterial = mat;
            if (collide)
            {
                CapsuleCollider c = g.AddComponent<CapsuleCollider>();
                c.radius = oak ? 0.7f : 0.45f;
                c.height = 4f;
                c.center = new Vector3(0f, 1.5f, 0f);
            }
            MakeStatic(g);
            return g;
        }

        // Dükkân modeli; kökün önü +z. Köyün öbür evleri de bu modeldir, arkası dönük durur.
        public static GameObject House(GameObject parent, string name, Vector3 pos, float yaw, float height, Color tint, string matName)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject body = MeshyModel(g.transform, "Dukkan", "Govde", height);
            Material mat = ArtGen.Mat(matName, tint, 0.1f);
            mat.SetTexture("_BaseMap", MeshyTexture("Dukkan_Renk"));
            SetDoubleSided(mat);
            body.GetComponentInChildren<MeshRenderer>().sharedMaterial = mat;
            MakeStatic(g);
            return g;
        }

        // sıcak ışıklı pencere: çerçeve, iki çıta
        public static void Window(GameObject house, Vector3 pos, float yaw)
        {
            GameObject g = new GameObject("Pencere");
            g.transform.SetParent(house.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material glow = ArtGen.Mat("KoyPencere", new Color(0.8f, 0.45f, 0.18f), 0.3f, 0f, new Color(1.35f, 0.6f, 0.16f));
            Shape(g.transform, PrimitiveType.Cube, "Cam", Vector3.zero, new Vector3(0.8f, 0.95f, 0.06f), glow);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(g.transform, PrimitiveType.Cube, "Cerceve", new Vector3(s * 0.43f, 0f, 0.02f), new Vector3(0.1f, 1.12f, 0.12f), VillageWood(0));
                Shape(g.transform, PrimitiveType.Cube, "Cerceve", new Vector3(0f, s * 0.51f, 0.02f), new Vector3(0.96f, 0.1f, 0.12f), VillageWood(0));
            }
            Shape(g.transform, PrimitiveType.Cube, "Cita", new Vector3(0f, 0f, 0.03f), new Vector3(0.05f, 0.95f, 0.06f), VillageWood(0));
            Shape(g.transform, PrimitiveType.Cube, "Cita", new Vector3(0f, 0.08f, 0.03f), new Vector3(0.8f, 0.05f, 0.06f), VillageWood(0));
            MakeStatic(g);
        }

        // ---------------- demirci ----------------

        // Açık ocak: taş tezgâh, üstünde kor yatağı, arkasında bacaya çıkan davlumbaz. Kökün önü +z, arkası duvara dayanır.
        public static void Forge(GameObject parent, Vector3 pos)
        {
            GameObject g = new GameObject("Ocak");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            Random r = new Random(31);
            // gövde: iki sıra taş, önde kül ağzı
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 4; i++)
                    if (row == 1 || i == 0 || i == 3)
                        StoneBlock(g, "Ocak Tasi", r, new Vector3(-0.6f + i * 0.4f, row * 0.36f, 0.3f), new Vector3(0.42f, 0.38f, 0.36f));
            StoneBlock(g, "Ocak Ici", r, new Vector3(0f, 0f, -0.15f), new Vector3(1.6f, 0.73f, 0.62f));
            Shape(g.transform, PrimitiveType.Cube, "Kul Agzi", new Vector3(0f, 0.2f, 0.2f), new Vector3(0.8f, 0.36f, 0.1f), ArtGen.Mat("UcurumDibi", new Color(0.02f, 0.02f, 0.03f), 0.1f));
            // tezgâhın kenarı
            StoneBlock(g, "Kenar On", r, new Vector3(0f, 0.72f, 0.44f), new Vector3(1.7f, 0.16f, 0.18f));
            foreach (float s in new[] { -1f, 1f })
                StoneBlock(g, "Kenar Yan", r, new Vector3(s * 0.76f, 0.72f, 0f), new Vector3(0.2f, 0.16f, 0.98f));
            // kor yatağı
            Material coal = ArtGen.Mat("KoyKomur", new Color(0.06f, 0.05f, 0.05f), 0.2f);
            Material hot = ArtGen.Mat("KoyKor", new Color(0.6f, 0.14f, 0.03f), 0.2f, 0f, new Color(2.1f, 0.42f, 0.05f));
            Shape(g.transform, PrimitiveType.Cube, "Kor Yatagi", new Vector3(0f, 0.76f, 0.02f), new Vector3(1.34f, 0.05f, 0.76f), hot);
            for (int i = 0; i < 34; i++)
            {
                float x = ((float)r.NextDouble() - 0.5f) * 1.24f, z = ((float)r.NextDouble() - 0.5f) * 0.66f, d = Mathf.Sqrt(x * x * 0.8f + z * z * 2f);
                RockMesh(g, "Komur", villageRocks[r.Next(villageRocks.Length)], new Vector3(x, 0.76f + Mathf.Max(0f, 0.1f - d * 0.16f), z + 0.02f),
                    0.1f + (float)r.NextDouble() * 0.1f, (float)r.NextDouble() * 360f, d < 0.36f && r.NextDouble() < 0.6 ? hot : coal, false);
            }
            // davlumbaz: yukarı daralan taş baca ağzı, duvara yaslı
            GameObject hood = Lathe(g, "Davlumbaz", "Davlumbaz", new[] { 0f, 1.16f, 0.2f, 1.16f, 0.24f, 1.06f, 1f, 0.52f, 1.5f, 0.48f }, 4, exitStone[1]);
            hood.transform.SetParent(Squash(g.transform, new Vector3(1f, 1f, 0.42f), new Vector3(0f, 1.7f, -0.18f)), false);
            hood.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            foreach (float s in new[] { -1f, 1f })
                StoneBlock(g, "Davlumbaz Ayagi", r, new Vector3(s * 0.68f, 0.86f, -0.34f), new Vector3(0.24f, 0.9f, 0.34f));
            // kıskaç ateşte, ucu kızgın demir
            GameObject rod = Shape(g.transform, PrimitiveType.Cube, "Demir Cubuk", new Vector3(0.34f, 0.93f, 0.4f), new Vector3(0.05f, 0.04f, 0.85f), iron);
            rod.transform.localRotation = Quaternion.Euler(8f, -24f, 0f);
            GameObject tip = Shape(g.transform, PrimitiveType.Cube, "Kizgin Uc", new Vector3(0.19f, 0.87f, 0.06f), new Vector3(0.055f, 0.045f, 0.24f), hot);
            tip.transform.localRotation = Quaternion.Euler(8f, -24f, 0f);

            WarmLight(g.transform, "Ocak Isigi", new Vector3(0f, 1.5f, 1.05f), 9f, 7f).color = new Color(1f, 0.46f, 0.16f);
            Material spark = AddMat("KoyKivilcim", FluxTexture("Zerre"), new Color(2.4f, 1.1f, 0.3f, 1f));
            Motes(g.transform, "Kivilcimlar", new Vector3(0f, 0.85f, 0f), new Vector3(1f, 0.5f, 0.05f), spark, 9f, false);
            MakeStatic(g);
        }

        // yere gömülü yassı döşeme taşı
        public static void Slab(GameObject parent, Random r, Vector3 pos)
        {
            StoneBlock(parent, "Doseme", r, pos, new Vector3(1.05f + (float)r.NextDouble() * 0.15f, 0.09f, 0.72f + (float)r.NextDouble() * 0.12f))
                .transform.localRotation = Quaternion.Euler(0f, ((float)r.NextDouble() - 0.5f) * 12f, 0f);
        }

        // dönük çocuğu kendi ekseninde değil parçanın ekseninde ezmek için ara kök
        private static Transform Squash(Transform parent, Vector3 scale, Vector3 pos)
        {
            Transform t = new GameObject("Ezme").transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = scale;
            return t;
        }

        // duvara asılı alet tahtası: çekiçler, kıskaç, eğe, at nalı
        public static void ToolBoard(GameObject parent, Vector3 pos)
        {
            GameObject g = new GameObject("Alet Tahtasi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            Transform t = g.transform;
            for (int i = 0; i < 3; i++)
                Shape(t, PrimitiveType.Cube, "Tahta", new Vector3(0f, -0.26f + i * 0.26f, 0f), new Vector3(1.5f - (i % 2) * 0.06f, 0.24f, 0.05f), VillageWood(i == 1 ? 1 : 0));
            float[] x = { -0.58f, -0.3f, 0.3f };
            for (int i = 0; i < x.Length; i++)
            {
                Shape(t, PrimitiveType.Cylinder, "Sap", new Vector3(x[i], -0.1f, 0.07f), new Vector3(0.045f, 0.24f, 0.045f), VillageWood(2));
                Shape(t, PrimitiveType.Cube, "Cekic Basi", new Vector3(x[i], 0.17f, 0.08f), new Vector3(0.22f - i * 0.03f, 0.1f, 0.1f), iron);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                GameObject arm = Shape(t, PrimitiveType.Cube, "Kiskac", new Vector3(s * 0.035f, 0f, 0.07f), new Vector3(0.028f, 0.62f, 0.03f), iron);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, s * 7f);
                Shape(t, PrimitiveType.Cube, "Nal", new Vector3(0.58f + s * 0.075f, 0.02f, 0.06f), new Vector3(0.04f, 0.2f, 0.03f), iron);
            }
            Shape(t, PrimitiveType.Cube, "Nal", new Vector3(0.58f, 0.12f, 0.06f), new Vector3(0.15f, 0.04f, 0.03f), iron);
            MakeStatic(g);
        }

        // iksir rafı: camları kendi ışığıyla seçilir
        public static void PotionShelf(GameObject parent, Vector3 pos)
        {
            GameObject g = new GameObject("Iksir Rafi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            Color[] liquid = { new Color(0.9f, 0.08f, 0.06f), new Color(0.12f, 0.45f, 1f), new Color(0.15f, 0.75f, 0.25f), new Color(0.65f, 0.25f, 0.9f) };
            for (int row = 0; row < 2; row++)
            {
                Shape(g.transform, PrimitiveType.Cube, "Raf", new Vector3(0f, row * 0.46f, 0.12f), new Vector3(1.15f, 0.05f, 0.28f), VillageWood(1));
                for (int i = 0; i < 4; i++)
                {
                    int k = (i + row * 2) % liquid.Length;
                    Material glass = ArtGen.Mat("KoyIksir" + k, liquid[k] * 0.55f, 0.85f, 0f, liquid[k] * 0.3f);
                    float bx = -0.4f + i * 0.27f, s = 0.15f + ((i * 7 + row * 3) % 3) * 0.02f;
                    Shape(g.transform, PrimitiveType.Sphere, "Sise", new Vector3(bx, row * 0.46f + 0.02f + s * 0.5f, 0.13f), Vector3.one * s, glass);
                    Shape(g.transform, PrimitiveType.Cylinder, "Sise Boynu", new Vector3(bx, row * 0.46f + 0.04f + s, 0.13f), new Vector3(0.05f, 0.04f, 0.05f), glass);
                    Shape(g.transform, PrimitiveType.Cylinder, "Mantar", new Vector3(bx, row * 0.46f + 0.095f + s, 0.13f), new Vector3(0.055f, 0.02f, 0.055f), VillageWood(2));
                }
            }
            foreach (float s in new[] { -1f, 1f })
                Shape(g.transform, PrimitiveType.Cube, "Yan", new Vector3(s * 0.6f, 0.24f, 0.1f), new Vector3(0.06f, 0.66f, 0.24f), VillageWood(0));
            MakeStatic(g);
        }

        // ---------------- küçük eşya ----------------

        public static GameObject Barrel(GameObject parent, Vector3 pos, float scale = 1f, bool open = false)
        {
            GameObject g = new GameObject("Fici");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = Vector3.one * scale;
            float[] ring = { 0f, 0.27f, 0.22f, 0.33f, 0.48f, 0.36f, 0.74f, 0.33f, 0.96f, 0.27f };
            Lathe(g, "Govde", "Fici", ring, 14, VillageWood(1));
            float[] band = { 0.1f, 0.305f, 0.14f, 0.335f, 0.21f, 0.345f, 0.23f, 0.33f };
            Lathe(g, "Cember", "FiciCember", band, 14, iron);
            GameObject top = Lathe(g, "Cember", "FiciCember", band, 14, iron);
            top.transform.localPosition = new Vector3(0f, 0.96f, 0f);
            top.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Shape(g.transform, PrimitiveType.Cylinder, "Kapak", new Vector3(0f, 0.9f, 0f), new Vector3(0.52f, 0.02f, 0.52f), open ? ArtGen.Mat("KoySu", new Color(0.07f, 0.1f, 0.12f), 0.9f) : VillageWood(2));
            CapsuleCollider c = g.AddComponent<CapsuleCollider>();
            c.radius = 0.36f;
            c.height = 1.3f;
            c.center = new Vector3(0f, 0.5f, 0f);
            MakeStatic(g);
            return g;
        }

        // kesiti (y, yarıçap) çiftleri olan dönel gövde, düz gölgeli
        private static GameObject Lathe(GameObject parent, string name, string meshName, float[] profile, int sides, Material mat)
        {
            List<Vector3> v = new List<Vector3>();
            int rows = profile.Length / 2;
            Vector3 P(int r, int s)
            {
                float a = s * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Cos(a) * profile[r * 2 + 1], profile[r * 2], Mathf.Sin(a) * profile[r * 2 + 1]);
            }
            for (int r = 0; r < rows - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = P(r, s), b = P(r, s + 1), c = P(r + 1, s + 1), d = P(r + 1, s);
                    v.AddRange(new[] { a, d, c, a, c, b });
                }
            Mesh m = new Mesh { name = meshName };
            m.SetVertices(v);
            m.SetTriangles(Enumerable.Range(0, v.Count).ToList(), 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = ArtGen.SaveMesh(m, VillageFolder + meshName + ".asset");
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static void Sack(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject g = new GameObject("Cuval");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float[] body = { 0f, 0.24f, 0.1f, 0.31f, 0.3f, 0.3f, 0.48f, 0.2f, 0.54f, 0.09f, 0.6f, 0.07f, 0.68f, 0.13f };
            GameObject s = Lathe(g, "Govde", "Cuval", body, 10, ropeMat);
            s.transform.localScale = new Vector3(1f, 1f, 0.8f);
            SetDoubleSided(ropeMat);
            MakeStatic(g);
        }

        // istif: altta geniş sıra, üste doğru azalır
        public static void LogPile(GameObject parent, Vector3 pos, float yaw, int bottom)
        {
            GameObject g = new GameObject("Odun Istifi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material bark = VillageWood(0), cut = VillageWood(2);
            const float d = 0.26f;
            Random r = new Random(bottom * 7 + 3);
            for (int row = 0; row < bottom; row++)
                for (int i = 0; i < bottom - row; i++)
                {
                    float len = 1.35f + (float)r.NextDouble() * 0.2f, x = (i - (bottom - row - 1) * 0.5f) * d, y = d * 0.5f + row * d * 0.87f;
                    Shape(g.transform, PrimitiveType.Cylinder, "Odun", new Vector3(x, y, 0f), new Vector3(d, len * 0.5f, d), bark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Shape(g.transform, PrimitiveType.Cylinder, "Kesik", new Vector3(x, y, 0f), new Vector3(d * 0.8f, len * 0.5f + 0.006f, d * 0.8f), cut).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            BoxCollider c = g.AddComponent<BoxCollider>();
            c.size = new Vector3(bottom * d, 1.6f, 1.5f);
            c.center = new Vector3(0f, 0.8f, 0f);
            MakeStatic(g);
        }

        // direkte asılı fener; kol +x yönüne uzanır
        public static void LanternPost(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject g = new GameObject("Fener Diregi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material wood = VillageWood(0);
            Shape(g.transform, PrimitiveType.Cube, "Direk", new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 2.7f, 0.14f), wood);
            Shape(g.transform, PrimitiveType.Cube, "Kol", new Vector3(0.3f, 2.4f, 0f), new Vector3(0.8f, 0.1f, 0.1f), wood);
            Shape(g.transform, PrimitiveType.Cube, "Payanda", new Vector3(0.2f, 2.18f, 0f), new Vector3(0.07f, 0.5f, 0.07f), wood).transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            StoneBlock(g, "Dip Tasi", new Random(5), new Vector3(0f, -0.05f, 0f), new Vector3(0.42f, 0.24f, 0.42f));
            Shape(g.transform, PrimitiveType.Cylinder, "Zincir", new Vector3(0.58f, 2.27f, 0f), new Vector3(0.02f, 0.09f, 0.02f), iron);
            Lantern(g.transform, new Vector3(0.58f, 1.83f, 0f), 5.5f, 8f);
            CapsuleCollider c = g.AddComponent<CapsuleCollider>();
            c.radius = 0.16f;
            c.height = 2.6f;
            c.center = new Vector3(0f, 1.2f, 0f);
            MakeStatic(g);
        }

        private static void Lantern(Transform parent, Vector3 pos, float light, float range)
        {
            GameObject g = new GameObject("Fener");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            Shape(g.transform, PrimitiveType.Cube, "Alev", new Vector3(0f, 0.16f, 0f), new Vector3(0.13f, 0.2f, 0.13f), ArtGen.Mat("KoyFener", new Color(1f, 0.6f, 0.25f), 0.2f, 0f, new Color(2.6f, 1.1f, 0.28f)));
            Shape(g.transform, PrimitiveType.Cube, "Taban", new Vector3(0f, 0.03f, 0f), new Vector3(0.23f, 0.05f, 0.23f), iron);
            Shape(g.transform, PrimitiveType.Cube, "Cati", new Vector3(0f, 0.3f, 0f), new Vector3(0.25f, 0.05f, 0.25f), iron);
            Shape(g.transform, PrimitiveType.Cube, "Tepe", new Vector3(0f, 0.35f, 0f), new Vector3(0.13f, 0.07f, 0.13f), iron);
            for (int i = 0; i < 4; i++)
                Shape(g.transform, PrimitiveType.Cube, "Cubuk", new Vector3(i % 2 == 0 ? -0.095f : 0.095f, 0.16f, i < 2 ? -0.095f : 0.095f), new Vector3(0.022f, 0.25f, 0.022f), iron);
            foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;   // kendi ışığını kesmesin
            WarmLight(g.transform, "Fener Isigi", new Vector3(0f, 0.2f, 0f), light, range);
        }

        // iki direk arası iki kuşak; direkler hafif eğri. Çarpışması tek kutu
        public static void Fence(GameObject parent, Vector3 from, Vector3 to, Func<float, float, float> height, int seed)
        {
            GameObject g = new GameObject("Cit");
            g.transform.SetParent(parent.transform, false);
            Random r = new Random(seed);
            float J(float k) { return ((float)r.NextDouble() - 0.5f) * k; }
            float length = (to - from).magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.9f));
            Vector3[] post = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                post[i] = Vector3.Lerp(from, to, i / (float)n) + new Vector3(J(0.16f), 0f, J(0.16f));
                post[i].y = height(post[i].x, post[i].z);
                float h = 1.12f + J(0.16f);
                Shape(g.transform, PrimitiveType.Cylinder, "Direk", post[i] + Vector3.up * (h * 0.5f - 0.1f), new Vector3(0.16f, h * 0.5f, 0.16f), VillageWood(r.Next(2))).transform.localRotation = Quaternion.Euler(J(9f), r.Next(360), J(9f));
            }
            for (int i = 0; i < n; i++)
                foreach (float y in new[] { 0.42f, 0.82f })
                {
                    Vector3 a = post[i] + Vector3.up * (y + J(0.1f)), b = post[i + 1] + Vector3.up * (y + J(0.1f));
                    GameObject rail = Shape(g.transform, PrimitiveType.Cube, "Kusak", (a + b) * 0.5f, new Vector3(0.055f, 0.13f, (b - a).magnitude + 0.28f), VillageWood(1 + r.Next(2)));
                    rail.transform.localRotation = Quaternion.LookRotation(b - a) * Quaternion.Euler(0f, 0f, J(10f));
                }
            GameObject col = ColliderBox(g, "Sinir (cit)", (from + to) * 0.5f + Vector3.up * 1.5f, new Vector3(0.3f, 3f, length + 0.3f));
            col.transform.localRotation = Quaternion.LookRotation(to - from);
            MakeStatic(g);
        }

        // yolun köyden çıktığı kapalı kanat
        public static void FarmGate(GameObject parent, Vector3 pos, float yaw, float width)
        {
            GameObject g = new GameObject("Koy Kapisi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(g.transform, PrimitiveType.Cube, "Direk", new Vector3(s * width * 0.5f, 0.95f, 0f), new Vector3(0.26f, 2.1f, 0.26f), VillageWood(0));
                Shape(g.transform, PrimitiveType.Cube, "Baslik", new Vector3(s * width * 0.5f, 2.04f, 0f), new Vector3(0.36f, 0.1f, 0.36f), VillageWood(1));
                float c = s * width * 0.25f, w = width * 0.5f - 0.2f;
                for (int i = 0; i < 4; i++)
                    Shape(g.transform, PrimitiveType.Cube, "Kusak", new Vector3(c, 0.3f + i * 0.3f, 0f), new Vector3(w, 0.13f, 0.06f), VillageWood(1 + i % 2));
                Shape(g.transform, PrimitiveType.Cube, "Capraz", new Vector3(c, 0.75f, 0.05f), new Vector3(Mathf.Sqrt(w * w + 0.8f), 0.12f, 0.05f), VillageWood(0)).transform.localRotation = Quaternion.Euler(0f, 0f, s * Mathf.Atan2(0.9f, w) * Mathf.Rad2Deg);
                Shape(g.transform, PrimitiveType.Cube, "Kenar", new Vector3(s * 0.08f, 0.75f, 0.01f), new Vector3(0.12f, 1.15f, 0.09f), VillageWood(0));
            }
            ColliderBox(g, "Sinir (kapi)", new Vector3(0f, 1.5f, 0f), new Vector3(width + 0.3f, 3f, 0.3f));
            MakeStatic(g);
        }

        // kuyu: taş bilezik, iki direk, küçük çatı, kova
        public static void Well(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject g = new GameObject("Kuyu");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Random r = new Random(77);
            const float radius = 0.82f;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 11; i++)
                {
                    float a = (i + row * 0.5f) * Mathf.PI * 2f / 11f;
                    GameObject b = StoneBlock(g, "Bilezik", r, new Vector3(Mathf.Cos(a) * radius, row * 0.27f - 0.05f, Mathf.Sin(a) * radius), new Vector3(0.52f, 0.29f, 0.3f));
                    b.transform.localRotation = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f);
                }
            Shape(g.transform, PrimitiveType.Cylinder, "Karanlik", new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 0.02f, 1.5f), ArtGen.Mat("UcurumDibi", new Color(0.02f, 0.02f, 0.03f), 0.1f));
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(g.transform, PrimitiveType.Cube, "Direk", new Vector3(s * 0.9f, 1.2f, 0f), new Vector3(0.13f, 2.3f, 0.13f), VillageWood(0));
                for (int i = 0; i < 5; i++)
                    Shape(g.transform, PrimitiveType.Cube, "Cati Tahtasi", new Vector3(-0.92f + i * 0.46f, 2.42f, s * 0.38f), new Vector3(0.45f, 0.06f, 0.98f), VillageWood(i % 2)).transform.localRotation = Quaternion.Euler(s * 34f, 0f, 0f);
            }
            GameObject drum = Shape(g.transform, PrimitiveType.Cylinder, "Tambur", new Vector3(0f, 1.75f, 0f), new Vector3(0.16f, 0.86f, 0.16f), VillageWood(1));
            drum.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Shape(g.transform, PrimitiveType.Cylinder, "Ip", new Vector3(0f, 1.4f, 0.05f), new Vector3(0.025f, 0.34f, 0.025f), ropeMat);
            Lathe(g, "Kova", "Kova", new[] { 0f, 0.12f, 0.28f, 0.17f }, 10, VillageWood(1)).transform.localPosition = new Vector3(0f, 0.86f, 0.05f);
            CapsuleCollider c = g.AddComponent<CapsuleCollider>();
            c.radius = 1.02f;
            c.height = 4f;
            c.center = new Vector3(0f, 1.2f, 0f);
            MakeStatic(g);
        }

        // iki tekerli yük arabası, oku yerde
        public static void Cart(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject g = new GameObject("Araba");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject bed = new GameObject("Kasa");
            bed.transform.SetParent(g.transform, false);
            bed.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            bed.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            for (int i = 0; i < 4; i++)
                Shape(bed.transform, PrimitiveType.Cube, "Taban", new Vector3(-0.48f + i * 0.32f, 0f, 0f), new Vector3(0.31f, 0.07f, 2.1f), VillageWood(i % 2 + 1));
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 0.2f, 0.45f })
                    Shape(bed.transform, PrimitiveType.Cube, "Yan", new Vector3(s * 0.66f, y, 0f), new Vector3(0.06f, 0.2f, 2.1f), VillageWood(1));
                Shape(bed.transform, PrimitiveType.Cube, "Ok", new Vector3(s * 0.45f, -0.04f, 1.75f), new Vector3(0.08f, 0.08f, 1.7f), VillageWood(0));
                GameObject wheel = new GameObject("Teker");
                wheel.transform.SetParent(g.transform, false);
                wheel.transform.localPosition = new Vector3(s * 0.82f, 0.56f, -0.15f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                wheel.AddComponent<MeshFilter>().sharedMesh = ArtGen.SaveMesh(ArtGen.ChainLink(1.02f, 1.02f, 0.06f, 20, 6), VillageFolder + "Teker.asset");
                wheel.AddComponent<MeshRenderer>().sharedMaterial = VillageWood(0);
                for (int i = 0; i < 4; i++)
                    Shape(wheel.transform, PrimitiveType.Cube, "Ispit", Vector3.zero, new Vector3(0.06f, 1f, 0.05f), VillageWood(1)).transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                Shape(wheel.transform, PrimitiveType.Cube, "Gobek", Vector3.zero, new Vector3(0.18f, 0.18f, 0.16f), iron);
            }
            Sack(bed, new Vector3(-0.25f, 0.03f, -0.5f), 20f);
            Sack(bed, new Vector3(0.3f, 0.03f, -0.2f), 80f);
            BoxCollider c = g.AddComponent<BoxCollider>();
            c.size = new Vector3(1.8f, 2f, 2.4f);
            c.center = new Vector3(0f, 1f, 0f);
            MakeStatic(g);
        }

        // masa: kalın tahtalar, çapraz ayak; üstünde kupalar, ekmek, fener
        public static void VillageTable(GameObject parent, Vector3 pos, Vector2 size, float height)
        {
            GameObject g = new GameObject("Masa");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            for (int i = 0; i < 4; i++)
                Shape(g.transform, PrimitiveType.Cube, "Tahta", new Vector3(0f, height - 0.035f, (i - 1.5f) * size.y / 4f), new Vector3(size.x + (i % 2) * 0.05f, 0.07f, size.y / 4f - 0.012f), VillageWood(1 + (i * 3) % 2));
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float k in new[] { -1f, 1f })
                    Shape(g.transform, PrimitiveType.Cube, "Ayak", new Vector3(s * size.x * 0.36f, height * 0.48f, k * size.y * 0.3f), new Vector3(0.09f, height * 0.96f, 0.09f), VillageWood(0));
                Shape(g.transform, PrimitiveType.Cube, "Baglanti", new Vector3(s * size.x * 0.36f, height - 0.12f, 0f), new Vector3(0.08f, 0.1f, size.y * 0.8f), VillageWood(0));
            }
            foreach (Vector2 at in new[] { new Vector2(-0.52f, -0.12f), new Vector2(0.5f, 0.16f), new Vector2(-0.16f, 0.32f) })
            {
                GameObject mug = Lathe(g, "Kupa", "Kupa", new[] { 0f, 0.055f, 0.15f, 0.06f }, 10, VillageWood(0));
                mug.transform.localPosition = new Vector3(at.x, height, at.y);
                Shape(mug.transform, PrimitiveType.Cylinder, "Icki", new Vector3(0f, 0.125f, 0f), new Vector3(0.105f, 0.005f, 0.105f), ArtGen.Mat("KoyIcki", new Color(0.5f, 0.28f, 0.08f), 0.7f));
                Shape(mug.transform, PrimitiveType.Cube, "Kulp", new Vector3(0.08f, 0.08f, 0f), new Vector3(0.04f, 0.08f, 0.02f), iron);
            }
            Shape(g.transform, PrimitiveType.Cylinder, "Tabak", new Vector3(0.16f, height + 0.01f, -0.22f), new Vector3(0.32f, 0.01f, 0.32f), VillageWood(2));
            Material bread = ArtGen.Mat("KoyEkmek", new Color(0.58f, 0.34f, 0.14f), 0.1f);
            Shape(g.transform, PrimitiveType.Sphere, "Ekmek", new Vector3(0.14f, height + 0.05f, -0.22f), new Vector3(0.22f, 0.12f, 0.15f), bread).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
            Lantern(g.transform, new Vector3(-0.3f, height, -0.08f), 2.2f, 5f);
            BoxCollider c = g.AddComponent<BoxCollider>();
            c.size = new Vector3(size.x, 2f, size.y);
            c.center = new Vector3(0f, 1f, 0f);
            MakeStatic(g);
        }

        public static void Bench(GameObject parent, Vector3 pos, float yaw, float width)
        {
            GameObject g = new GameObject("Bank");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape(g.transform, PrimitiveType.Cube, "Oturak", new Vector3(0f, 0.43f, s * 0.11f), new Vector3(width, 0.07f, 0.2f), VillageWood(1 + (s > 0f ? 1 : 0)));
                Shape(g.transform, PrimitiveType.Cube, "Ayak", new Vector3(s * width * 0.38f, 0.2f, 0f), new Vector3(0.1f, 0.42f, 0.36f), VillageWood(0));
            }
            BoxCollider c = g.AddComponent<BoxCollider>();
            c.size = new Vector3(width, 1f, 0.44f);
            c.center = new Vector3(0f, 0.5f, 0f);
            MakeStatic(g);
        }

        // ---------------- zindan ağzı ----------------

        // Taş çerçeve, aşağı inen basamaklar, dibi karanlık; önü −z'ye bakar. pos: eşiğin ortası
        public static void DungeonMouth(GameObject parent, Vector3 pos, float width)
        {
            GameObject g = new GameObject("Zindan Agzi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            Random r = new Random(451);
            float post = (width + 0.8f) * 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                float y = -0.1f;
                foreach (float h in new[] { 0.95f, 0.8f, 0.95f })
                {
                    StoneBlock(g, "Ayak", r, new Vector3(side * post, y, 0.3f), new Vector3(0.84f + (float)r.NextDouble() * 0.14f, h, 1f + (float)r.NextDouble() * 0.16f));
                    y += h - 0.01f;
                }
                // ayağın dibinde destek taşı
                StoneBlock(g, "Destek", r, new Vector3(side * (post + 0.72f), -0.1f, 0.45f), new Vector3(0.75f, 1.35f + (side > 0f ? 0.3f : 0f), 0.95f));
                StoneBlock(g, "Destek", r, new Vector3(side * (post + 0.1f), -0.1f, -0.42f), new Vector3(0.6f, 0.45f, 0.5f));
            }
            float[] wide = { 0.98f, 0.86f, 0.92f, 0.86f, 0.98f };
            float x = -wide.Sum() * 0.5f;
            for (int i = 0; i < wide.Length; i++)
            {
                bool key = i == 2;
                StoneBlock(g, "Lento", r, new Vector3(x + wide[i] * 0.5f, 2.56f - (key ? 0.12f : 0f), key ? 0.2f : 0.3f), new Vector3(wide[i] + 0.02f, key ? 1.02f : 0.74f, key ? 1.25f : 1.1f));
                x += wide[i];
            }
            // kilit taşında golemlerin yankı oyması, sönük mavi
            Mesh rune = AssetDatabase.LoadAssetAtPath<Mesh>(ArtGen.Folder + "/Golem/YankiOyma.asset");
            if (rune != null)
            {
                GameObject mark = Plane(g.transform, "Yanki Oymasi", rune, new Vector3(0f, 2.96f, -0.45f), ArtGen.Mat("KoyYankiOyma", new Color(0.2f, 0.4f, 0.6f), 0.3f, 0f, SpiritGlow * 1.3f));
                mark.transform.localScale = Vector3.one * 0.26f;
                mark.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            // basamaklar ve kuyunun yanları
            const int steps = 10;
            const float ahead = 1.9f;            // ilk basamak kemerin bu kadar önünde
            const float rise = 0.17f, tread = 0.5f;   // yatık: kameradan basamaklar görünsün
            for (int s = 0; s < steps; s++)
            {
                float top = -(s + 1) * rise, cut = 0.4f + (float)r.NextDouble() * 0.25f, at = 0f;
                foreach (float to in new[] { cut, 1f })
                {
                    StoneBlock(g, "Basamak", r, new Vector3(((at + to) * 0.5f - 0.5f) * width, top - 1.2f, -ahead + (s + 0.5f) * tread), new Vector3((to - at) * width - 0.02f, 1.2f, tread + 0.04f));
                    at = to;
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                for (int row = 0; row < 5; row++)
                    for (int i = 0; i < 3; i++)
                        StoneBlock(g, "Kuyu Tasi", r, new Vector3(side * (width * 0.5f + 0.2f), -3.2f + row * 1.2f, 0.6f + i * 1.02f), new Vector3(0.42f, 1.22f, 1.04f));
                // önde alçak korkuluk
                for (int i = 0; i < 2; i++)
                {
                    StoneBlock(g, "Kuyu Tasi", r, new Vector3(side * (width * 0.5f + 0.2f), -1.5f, -ahead + 0.45f + i * 0.95f), new Vector3(0.42f, 1.5f, 0.97f));
                    StoneBlock(g, "Korkuluk", r, new Vector3(side * (width * 0.5f + 0.2f), -0.02f, -ahead + 0.45f + i * 0.95f), new Vector3(0.5f, 0.36f + i * 0.14f, 0.97f));
                }
            }
            Material dark = ArtGen.Mat("KoyKaranlik", Color.black, 0f);
            Shape(g.transform, PrimitiveType.Cube, "Karanlik", new Vector3(0f, -0.4f, 3.3f), new Vector3(width + 0.8f, 6.2f, 0.1f), dark);
            Shape(g.transform, PrimitiveType.Cube, "Tavan", new Vector3(0f, 2.75f, 2.1f), new Vector3(width + 0.8f, 0.2f, 2.8f), dark);
            // üstünü yamaçtan kayan taşlar örter
            for (int i = 0; i < 9; i++)
                VillageRock(g, i, new Vector3((i % 3 - 1) * 1.35f + (i / 3) * 0.3f, 2.55f, 1.15f + (i / 3) * 1.05f), 1.75f + (i * 5 % 4) * 0.22f, i * 47f, false);
            StoneBlock(g, "Esik", r, new Vector3(0f, -0.42f, -ahead - 0.2f), new Vector3(width + 0.9f, 0.45f, 0.46f));
            Light cold = WarmLight(g.transform, "Dip Isigi", new Vector3(0f, 0.2f, 0.2f), 2.6f, 3.6f, false);
            cold.color = SpiritGlow;
            foreach (float side in new[] { -1f, 1f })
            {
                Torch(g, new Vector3(side * post, 1.35f, -0.24f), 180f);
            }
            ColliderBox(g, "Sinir (zindan)", new Vector3(0f, 1f, 0.55f), new Vector3(width + 4f, 6f, 0.5f));
            foreach (float side in new[] { -1f, 1f })
                ColliderBox(g, "Korkuluk", new Vector3(side * (width * 0.5f + 0.25f), 0f, -ahead * 0.5f), new Vector3(0.5f, 3f, ahead));
            // basamakların ortasından geçen eğim
            float run = steps * tread, slope = Mathf.Atan2(rise, tread);
            Vector3 up = new Vector3(0f, Mathf.Cos(slope), Mathf.Sin(slope));
            GameObject ramp = ColliderBox(g, "Merdiven Egimi", new Vector3(0f, -steps * rise * 0.5f, -ahead + run * 0.5f) - up * 0.5f, new Vector3(width, 1f, run / Mathf.Cos(slope)));
            ramp.transform.localRotation = Quaternion.Euler(slope * Mathf.Rad2Deg, 0f, 0f);

            DungeonDoor door = new GameObject("Zindan Girisi").AddComponent<DungeonDoor>();
            door.transform.SetParent(g.transform, false);
            door.transform.localPosition = new Vector3(0f, 0f, -0.9f);
            ArenaSceneBuilder.SetField(door, "reach", 2.3f);
        }

        // ---------------- duman ve zerre ----------------

        public static void ChimneySmoke(GameObject parent, Vector3 pos)
        {
            GameObject go = new GameObject("Baca Dumani");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 3.2f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = 0.12f;
            ParticleSystem.VelocityOverLifetimeModule wind = ps.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.35f);
            wind.y = new ParticleSystem.MinMaxCurve(0f);
            wind.z = new ParticleSystem.MinMaxCurve(0.1f);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.5f, 0.42f, 0.38f), 0f), new GradientColorKey(new Color(0.62f, 0.56f, 0.56f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.34f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            Material mat = AddMat("KoyDuman", FluxTexture("Zerre"), Color.white);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        // akşam ışığında salınan zerreler
        public static void EveningMotes(GameObject parent, Vector3 center, Vector2 area)
        {
            Material mat = AddMat("KoyZerre", FluxTexture("Zerre"), new Color(1.4f, 0.9f, 0.45f, 0.5f));
            Motes(parent.transform, "Aksam Zerreleri", center, new Vector3(area.x, area.y, 1.5f), mat, 12f, false);
        }
    }
}

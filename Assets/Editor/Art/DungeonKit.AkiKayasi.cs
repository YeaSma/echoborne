using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Akı kayası (Emre, 2026-12-15): köyün meydanındaki kireçtaşı kaya ve arenaya çıkacak lav eşi. Aynı Meshy modeli,
    // iki doku. Akı izlerinin üstünden kayan şeritler modelin yüzeyine ışın atılarak oturtulur.
    public static partial class DungeonKit
    {
        public const string SpiritRockPrefab = "Assets/Prefabs/AkiKayasi.prefab";
        public const string LavaRockPrefab = "Assets/Prefabs/AkiKayasiLav.prefab";
        private const string FluxFolder = ArtGen.Folder + "/Aki/";
        private const string MeshyFolder = "Assets/Art/Meshy/";
        private const float SpiritRockHeight = 4.2f;

        // akı izlerinin orta çizgileri, modelin önden görünüşünde (x sağa, y yukarı; boy 1), yanında yarı genişliği
        private static readonly float[][] FluxPaths =
        {
            new[] { 0.026f, 0.036f, 0.100f, 0.035f, 0.000f, 0.038f, -0.104f, 0.030f },
            new[] { 0.016f, 0.018f, -0.115f, -0.030f, -0.150f, -0.085f, -0.192f, -0.090f, -0.245f, -0.072f, -0.309f, -0.098f, -0.372f, -0.106f, -0.455f },
            new[] { 0.015f, -0.016f, -0.160f, 0.000f, -0.223f, 0.016f, -0.277f, 0.009f, -0.319f, 0.027f, -0.372f, 0.043f, -0.455f },
            new[] { 0.015f, 0.000f, -0.213f, 0.064f, -0.266f, 0.096f, -0.330f, 0.106f, -0.394f, 0.110f, -0.455f },
            new[] { 0.017f, 0.062f, -0.112f, 0.112f, -0.165f, 0.138f, -0.223f, 0.165f, -0.277f, 0.149f, -0.340f, 0.119f, -0.404f, 0.115f, -0.455f },
        };

        private struct FluxLook
        {
            public string Name, Path, Albedo, Glow;
            public Color Emission, Light, Streak, Beam;
            public Color Tint;
            public float LightPower;
        }

        [MenuItem("Echoborne/Akı kayalarını kur")]
        public static void BuildSpiritRocks()
        {
            BuildSpiritRock(new FluxLook
            {
                Name = "AkiKayasi", Path = SpiritRockPrefab, Albedo = "AkiKayasi_Renk", Glow = "AkiKayasi_Isima",
                Tint = new Color(0.8f, 0.78f, 0.74f), Emission = SpiritGlow * 1.5f, Light = SpiritGlow, LightPower = 9f,
                Streak = new Color(0.75f, 0.93f, 1f, 0.55f), Beam = new Color(0.55f, 0.85f, 1f, 0.5f),
            });
            BuildSpiritRock(new FluxLook
            {
                Name = "AkiKayasiLav", Path = LavaRockPrefab, Albedo = "AkiKayasiLav_Renk", Glow = "AkiKayasiLav_Isima",
                Tint = Color.white, Emission = new Color(2.3f, 1.9f, 1.7f), Light = new Color(1f, 0.42f, 0.12f), LightPower = 14f,
                Streak = new Color(1f, 0.72f, 0.3f, 0.5f), Beam = new Color(1f, 0.5f, 0.16f, 0.5f),
            });
            AssetDatabase.SaveAssets();
        }

        private static void BuildSpiritRock(FluxLook look)
        {
            const string model = MeshyFolder + "AkiKayasi.glb";
            GameObject root = new GameObject(look.Name);
            SpiritRock rock = root.AddComponent<SpiritRock>();

            GameObject body = MeshyModel(root.transform, "AkiKayasi", "Kaya", SpiritRockHeight);
            Material stone = ArtGen.Mat(look.Name, look.Tint, 0.12f, 0f, look.Emission);
            stone.SetTexture("_BaseMap", MeshyTexture(look.Albedo));
            stone.SetTexture("_EmissionMap", MeshyTexture(look.Glow));
            SetDoubleSided(stone);
            MeshRenderer shown = body.GetComponentInChildren<MeshRenderer>();
            shown.sharedMaterial = stone;
            MeshCollider hull = shown.gameObject.AddComponent<MeshCollider>();
            hull.sharedMesh = shown.GetComponent<MeshFilter>().sharedMesh;

            // şeritler: çarpışması henüz dışbükey değilken yüzeye ışın atılır
            Physics.SyncTransforms();
            Mesh flow = FluxStreams(hull);
            hull.convex = true;
            GameObject streams = Plane(root.transform, "Aki Seritleri", flow, Vector3.zero,
                AddMat(look.Name + "Serit", FluxTexture("Akinti"), look.Streak));

            Transform halo = new GameObject("Hare").transform;
            halo.SetParent(root.transform, false);
            halo.localPosition = new Vector3(-1.5f, 0f, 2.9f);   // köyde ekranın sağ önü
            Mesh flat = FlatSquare();
            GameObject haloGlow = Plane(halo, "Hare Isigi", flat, new Vector3(0f, 0.03f, 0f), AddMat(look.Name + "Hare", FluxTexture("Hare"), new Color(look.Beam.r, look.Beam.g, look.Beam.b, 0.85f)));
            haloGlow.transform.localScale = new Vector3(2.6f, 1f, 2.6f);

            Material ringMat = AddMat(look.Name + "Halka", FluxTexture("Halka"), new Color(look.Beam.r, look.Beam.g, look.Beam.b, 0.9f));
            Transform[] rings = new Transform[3];
            for (int i = 0; i < rings.Length; i++)
                rings[i] = Plane(root.transform, "Halka " + i, flat, new Vector3(0f, 0.05f + i * 0.01f, 0.6f), ringMat).transform;

            // ışınlar: kayanın arkasından çıkar, önünü kaya örter; kökleri kameraya döner
            Transform rays = new GameObject("Isinlar").transform;
            rays.SetParent(root.transform, false);
            rays.localPosition = new Vector3(0f, SpiritRockHeight * 0.5f, 0f);
            Material beam = AddMat(look.Name + "Isin", FluxTexture("Isin"), new Color(look.Beam.r, look.Beam.g, look.Beam.b, 1f) * 1.5f);
            Mesh upright = UprightSquare();
            System.Random r = new System.Random(77);
            const int count = 15;
            for (int i = 0; i < count; i++)
            {
                Transform ray = new GameObject("Isin " + i).transform;
                ray.SetParent(rays, false);
                float angle = Mathf.Lerp(-104f, 104f, i / (count - 1f)) + (float)(r.NextDouble() - 0.5) * 9f;
                ray.localRotation = Quaternion.Euler(0f, 0f, angle);
                ray.localScale = new Vector3(0.9f + (float)r.NextDouble() * 1.1f, 5.4f + (float)r.NextDouble() * 2.8f, 1f);
                Plane(ray, "Isik", upright, Vector3.zero, beam);
            }

            Light glow = new GameObject("Aki Isigi").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.5f, 2.6f);
            glow.type = LightType.Point;
            glow.color = look.Light;
            glow.intensity = look.LightPower;
            glow.range = 9f;
            glow.shadows = LightShadows.None;

            Material mote = AddMat(look.Name + "Zerre", FluxTexture("Zerre"), new Color(look.Beam.r, look.Beam.g, look.Beam.b, 1f) * 1.6f);
            Motes(root.transform, "Yukselen Zerreler", new Vector3(0f, 0.15f, 1.6f), new Vector3(2.2f, 1.2f, 0.1f), mote, 7f, false);
            ParticleSystem burst = Motes(root.transform, "Parlama Zerreleri", new Vector3(0f, 0.4f, 0.8f), new Vector3(3f, 2.6f, 0.1f), mote, 90f, true);

            ArenaSceneBuilder.SetField(rock, "halo", halo);
            ArenaSceneBuilder.SetField(rock, "stone", shown);
            ArenaSceneBuilder.SetField(rock, "streams", streams.GetComponent<Renderer>());
            ArenaSceneBuilder.SetField(rock, "haloGlow", haloGlow.GetComponent<Renderer>());
            ArenaSceneBuilder.SetField(rock, "rays", rays);
            ArenaSceneBuilder.SetField(rock, "rings", rings);
            ArenaSceneBuilder.SetField(rock, "burst", burst);
            ArenaSceneBuilder.SetField(rock, "glow", glow);

            Directory.CreateDirectory(Path.GetDirectoryName(look.Path));
            PrefabUtility.SaveAsPrefabAsset(root, look.Path);
            Object.DestroyImmediate(root);
            Debug.Log("[OLCUM] " + look.Name + " kuruldu, şerit köşe " + flow.vertexCount + ", doku " + MeshyTexture(look.Albedo).format + " (" + model + ")");
        }

        // ---------------- Meshy modelleri (doku ayrı dosyada: araclar/hazirla.py) ----------------

        // modeli verilen boya getirir, tabanını y = 0'a oturtur
        private static GameObject MeshyModel(Transform parent, string name, string shownName, float height)
        {
            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(Load(MeshyFolder + name + ".glb"), parent);
            body.name = shownName;
            Bounds b = body.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            float k = height / b.size.y;
            body.transform.localScale = Vector3.one * k;
            body.transform.localPosition = new Vector3(0f, -b.min.y * k, 0f);
            return body;
        }

        // renk dokusu sıkıştırılmış ve küçültülmüş düzeyleriyle alınır
        private static Texture2D MeshyTexture(string name)
        {
            string path = MeshyFolder + name + ".png";
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
                throw new InvalidOperationException(path + " yok.");
            if (ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.anisoLevel != 4)
            {
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void SetDoubleSided(Material mat)
        {
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
        }

        // ---------------- akı parçaları ----------------

        private static Mesh FluxStreams(MeshCollider rock)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            const float step = 0.012f;
            foreach (float[] path in FluxPaths)
            {
                float half = path[0], along = path[1] * 7f;
                List<Vector2> line = new List<Vector2>();
                for (int i = 1; i + 3 < path.Length; i += 2)
                {
                    Vector2 a = new Vector2(path[i], path[i + 1]), b = new Vector2(path[i + 2], path[i + 3]);
                    int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / step));
                    for (int k = i == 1 ? 0 : 1; k <= n; k++)
                        line.Add(Vector2.Lerp(a, b, k / (float)n));
                }
                bool open = false;
                for (int i = 0; i < line.Count; i++)
                {
                    Vector2 dir = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                    Vector2 side = new Vector2(-dir.y, dir.x) * half;
                    Vector3 l, r;
                    if (i > 0)
                        along += (line[i] - line[i - 1]).magnitude * 2.6f;
                    if (!OnRock(rock, line[i] + side, out l) || !OnRock(rock, line[i] - side, out r) || (l - r).magnitude > half * SpiritRockHeight * 5f)
                    {
                        open = false;
                        continue;
                    }
                    // uçlarda incelir
                    float ends = Mathf.Min(1f, Mathf.Min(i, line.Count - 1 - i) / 4f);
                    Vector3 mid = (l + r) * 0.5f;
                    v.Add(Vector3.Lerp(mid, l, ends));
                    v.Add(Vector3.Lerp(mid, r, ends));
                    uv.Add(new Vector2(0f, along));
                    uv.Add(new Vector2(1f, along));
                    int c = v.Count;
                    if (open)
                        t.AddRange(new[] { c - 4, c - 3, c - 2, c - 3, c - 1, c - 2 });
                    open = true;
                }
            }
            Mesh m = new Mesh { name = "AkiSeritleri" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, FluxFolder + "AkiSeritleri.asset");
        }

        // önden (+z) görünüşteki noktanın kaya yüzeyindeki yeri; glTFast x'i çevirir
        private static bool OnRock(MeshCollider rock, Vector2 at, out Vector3 point)
        {
            Ray ray = new Ray(new Vector3(-at.x * SpiritRockHeight, (at.y + 0.5f) * SpiritRockHeight, 10f), Vector3.back);
            RaycastHit hit;
            bool ok = rock.Raycast(ray, out hit, 20f);
            point = ok ? hit.point + hit.normal * 0.02f + Vector3.forward * 0.03f : Vector3.zero;
            return ok;
        }

        private static GameObject Plane(Transform parent, string name, Mesh mesh, Vector3 pos, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // kenarı 1 m, ortası kökte, yere yatık
        private static Mesh FlatSquare()
        {
            return Square("YatikKare", new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f));
        }

        // kökten yukarı uzanan dik kare
        private static Mesh UprightSquare()
        {
            return Square("DikKare", new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(0.5f, 0f, 0f));
        }

        private static Mesh Square(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Mesh m = new Mesh { name = name };
            m.vertices = new[] { a, b, c, d };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, FluxFolder + name + ".asset");
        }

        // saydam, toplamalı, ışıktan etkilenmeyen malzeme
        private static Material AddMat(string name, Texture2D tex, Color color)
        {
            string path = "Assets/Art/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // yavaşça yükselen ışık zerreleri; burst: yalnız parlamada bir kez püskürür
        private static ParticleSystem Motes(Transform parent, string name, Vector3 pos, Vector3 area, Material mat, float rate, bool once)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = !once;
            main.prewarm = !once;
            main.playOnAwake = !once;
            main.duration = once ? 0.8f : 4f;
            main.startLifetime = once ? new ParticleSystem.MinMaxCurve(0.9f, 2.2f) : new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            main.startSpeed = once ? new ParticleSystem.MinMaxCurve(1.2f, 4.2f) : new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.5f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        // ışık dokuları: beyaz, biçim alfa kanalında
        private static Texture2D FluxTexture(string name)
        {
            string path = FluxFolder + name + ".png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(FluxFolder);
                const int n = 256;
                Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(FluxShape(name, (x + 0.5f) / n, (y + 0.5f) / n))));
                t.Apply();
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.alphaIsTransparency = true;
                ti.wrapMode = name == "Akinti" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float FluxShape(string name, float u, float v)
        {
            float dx = u * 2f - 1f, dy = v * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
            switch (name)
            {
                case "Akinti":   // boyuna parlak lekeler, v'de periyodik
                {
                    float edge = Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(dx)) * 1.8f), sum = 0f;
                    for (int i = 0; i < 7; i++)
                    {
                        float cx = Mathf.Sin(i * 2.4f) * 0.55f, cy = Mathf.Repeat(i * 0.381f, 1f), len = 0.09f + 0.05f * (i % 3);
                        float w = Mathf.Abs(Mathf.Repeat(v - cy + 0.5f, 1f) - 0.5f) / len;
                        float side = (dx - cx) / 0.26f;
                        sum += Mathf.Exp(-w * w * 1.6f - side * side);
                    }
                    return edge * (0.16f + sum);
                }
                case "Halka":    // ince parlak çizgi, içe doğru uzun soluk
                {
                    float line = Mathf.Exp(-Mathf.Pow((d - 0.9f) / 0.035f, 2f));
                    float inner = d < 0.9f ? Mathf.Pow(d / 0.9f, 5f) * 0.4f : 0f;
                    return d < 1f ? line + inner : 0f;
                }
                case "Hare":     // ortası yumuşak ışık, kenarında iki halka
                {
                    float soft = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f) * 0.75f;
                    float outer = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.03f, 2f)) * 0.8f;
                    float inner = Mathf.Exp(-Mathf.Pow((d - 0.66f) / 0.022f, 2f)) * 0.4f;
                    return d < 1f ? soft + outer + inner : 0f;
                }
                case "Isin":     // kökten uca açılıp sönen ışın
                {
                    float half = Mathf.Lerp(0.3f, 1f, v), side = Mathf.Clamp01(1f - Mathf.Abs(dx) / half);
                    return side * side * Mathf.Clamp01(v * 6f) * Mathf.Pow(1f - v, 1.4f);
                }
                case "Kure":     // ruh ışığı: yumuşak küre, ortası ak
                {
                    float a = Mathf.Clamp01((1f - d) / 0.75f);   // ortası dolu, kenarı yumuşak
                    return d < 1f ? a * a * (3f - 2f * a) * 0.9f + Mathf.Exp(-d * d / 0.05f) * 0.4f : 0f;
                }
                default:         // zerre
                {
                    float a = Mathf.Clamp01(1f - d);
                    return a * a * (3f - 2f * a);
                }
            }
        }
    }
}

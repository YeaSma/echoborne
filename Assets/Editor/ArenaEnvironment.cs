using System;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Aşama 0 arenası: ıslak, karanlık bir taş çukur. Zemin, duvar, meşale, su birikintisi, moloz,
    // paçavra ve golem taş yığınları DungeonKit'ten gelir. Çarpışma görünmez kutularla yapılır;
    // görünüş değişse de oynanış aynı kalır.
    public static class ArenaEnvironment
    {
        private const string VolumePath = "Assets/Settings/ArenaVolume.asset";
        public const float Half = 15f;      // arena 30 x 30 m
        private const float WallOffset = DungeonKit.WallDepth * 0.5f;

        // büyük dekorun kapladığı alanlar (x, z, yarıçap): kırıntılar ve ileride golem doğuşu bunlardan kaçınır
        public static readonly Vector3[] Obstacles =
        {
            new Vector3(-7f, 9.5f, 1.5f), new Vector3(7f, 9.5f, 1.5f),                          // büyük sütunlar
            new Vector3(-12.3f, 1.8f, 1.9f), new Vector3(-12.7f, -0.1f, 1.6f),                   // anıt taşı ve levha
            new Vector3(-13.4f, 4.2f, 2.1f), new Vector3(-10.9f, 3.7f, 1.5f), new Vector3(-13.7f, -1.9f, 1.7f), // sol kaya yığınları
            new Vector3(-11.1f, 0.4f, 1f), new Vector3(-14.1f, 0.9f, 1.2f),
            new Vector3(7.5f, -2.5f, 1.4f), new Vector3(9.7f, -1.75f, 1.4f), new Vector3(12.2f, -2.6f, 1.3f), // yıkık sütun
            new Vector3(12f, 7.5f, 2f), new Vector3(-5.5f, 11.8f, 1.7f), new Vector3(-7.5f, -12f, 1.9f),     // kaya yığınları
            new Vector3(11.8f, 12.3f, 2f), new Vector3(-13.4f, -7.4f, 1.6f), new Vector3(12.8f, -8.8f, 1.4f), new Vector3(-10.5f, 13f, 1f), // sandıklar
            new Vector3(-13.4f, 13.4f, 1.3f), new Vector3(13.4f, 13.4f, 1.3f),                 // mangallı sütunlar
            new Vector3(DungeonKit.KeyChestX, DungeonKit.KeyChestZ, 1.6f),                        // anahtar sandığı
        };

        public static void Build()
        {
            DungeonKit.Prepare();
            GameObject root = new GameObject("Arena");
            Random rng = new Random(7);

            BuildColliders(root);
            DungeonKit.DarkLighting();
            DungeonKit.Floor(root, -Half, Half, -Half, Half, "ArenaZemin");
            BuildWalls(root);
            DungeonKit.Backdrop(root, Half);
            BuildLights(root);
            BuildPuddles(root);
            BuildLandmarks(root);
            BuildRubble(root, rng);
            BuildRags(root);
            DungeonKit.RoomExitDecor(root, Half);   // sağ duvarda parmaklıklı kapı ve merdiven, arkada anahtar sandığı
            DungeonKit.BakeReflections(root, new Vector3(0f, 1.5f, 0f), new Vector3(Half * 2f, 6f, Half * 2f), "ArenaYansima");
            BuildVolume();
            ArrowBounds.Apply("Arena");
        }

        // ---------------- çarpışma ----------------

        private static void BuildColliders(GameObject root)
        {
            GameObject col = new GameObject("Carpisma");
            col.transform.SetParent(root.transform, false);
            Box(col, "Zemin", new Vector3(0f, -0.5f, 0f), new Vector3(Half * 2f + 4f, 1f, Half * 2f + 4f));
            Box(col, "Sinir Arka", new Vector3(0f, 1.5f, Half + 0.5f), new Vector3(Half * 2f + 4f, 3f, 1f));
            Box(col, "Sinir On", new Vector3(0f, 1.5f, -Half - 0.5f), new Vector3(Half * 2f + 4f, 3f, 1f));
            Box(col, "Sinir Sol", new Vector3(-Half - 0.5f, 1.5f, 0f), new Vector3(1f, 3f, Half * 2f + 4f));
            Box(col, "Sinir Sag", new Vector3(Half + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, Half * 2f + 4f));
        }

        // ---------------- duvarlar ----------------

        private static void BuildWalls(GameObject root)
        {
            GameObject walls = new GameObject("Duvarlar");
            walls.transform.SetParent(root.transform, false);
            float o = Half + WallOffset;
            DungeonKit.WallRun(walls, "Duvar Arka", new Vector3(-Half, 0f, o), new Vector3(Half, 0f, o), 1f, 0);
            DungeonKit.WallRun(walls, "Duvar Sol", new Vector3(-o, 0f, -Half), new Vector3(-o, 0f, Half), 1f, 1);
            DungeonKit.WallRun(walls, "Duvar Sag", new Vector3(o, 0f, -Half), new Vector3(o, 0f, Half), 1f, 2);
            // ön taraf alçak: kamera önden baktığı için savaşı kapatmasın
            DungeonKit.WallRun(walls, "Duvar On", new Vector3(-Half, 0f, -o), new Vector3(Half, 0f, -o), 0.3f, 0);
            DungeonKit.Corner(walls, new Vector3(-o, 0f, o), 1f);
            DungeonKit.Corner(walls, new Vector3(o, 0f, o), 1f);
            DungeonKit.Corner(walls, new Vector3(-o, 0f, -o), 0.3f);
            DungeonKit.Corner(walls, new Vector3(o, 0f, -o), 0.3f);
        }

        private static void BuildLights(GameObject root)
        {
            GameObject g = new GameObject("Isiklar");
            g.transform.SetParent(root.transform, false);
            const float h = 1.55f;
            foreach (float x in new[] { -9f, -3f, 3f, 9f })
                DungeonKit.Torch(g, new Vector3(x, h, Half - 0.03f), 180f);
            foreach (float z in new[] { -11f, -3.5f, 4f, 10.5f })
            {
                DungeonKit.Torch(g, new Vector3(-Half + 0.03f, h, z), 90f);
                DungeonKit.Torch(g, new Vector3(Half - 0.03f, h, z), -90f);
            }

            // tavandaki ızgaradan inen soğuk ışık: savaşın döndüğü orta alanı aydınlatır
            GameObject shaft = new GameObject("Tavan Izgarasi Isigi");
            shaft.transform.SetParent(g.transform, false);
            // ışık uzaklığın karesiyle zayıflar: 10 m'de yere ~1 düşsün diye yoğunluk 100 civarı
            shaft.transform.localPosition = new Vector3(0f, 10f, -0.5f);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light s = shaft.AddComponent<Light>();
            s.type = LightType.Spot;
            s.color = new Color(0.62f, 0.72f, 1f);
            s.intensity = 95f;
            s.range = 16f;
            s.spotAngle = 72f;
            s.innerSpotAngle = 30f;
            s.shadows = LightShadows.Soft;
            // arka köşelerde mangallı sütunlar
            DungeonKit.BrazierPillar(g, new Vector3(-Half + 1.6f, 0f, Half - 1.6f), 0f);
            DungeonKit.BrazierPillar(g, new Vector3(Half - 1.6f, 0f, Half - 1.6f), 90f);
        }

        // ---------------- su, taş, paçavra ----------------

        private static readonly Vector4[] Puddles =
        {
            // x, z, boyut, dönüş
            new Vector4(-6f, 4f, 1.2f, 20f), new Vector4(4.3f, -5f, 0.9f, -35f), new Vector4(-10f, -9f, 0.85f, 70f),
            new Vector4(9f, 6f, 1.0f, 10f), new Vector4(-1.5f, 9.5f, 0.7f, 55f), new Vector4(-3f, -11f, 0.6f, -10f),
            new Vector4(11f, -11f, 0.95f, 30f), new Vector4(2.5f, 1.5f, 0.95f, -60f),
        };

        private static void BuildPuddles(GameObject root)
        {
            GameObject g = new GameObject("Su Birikintileri");
            g.transform.SetParent(root.transform, false);
            for (int i = 0; i < Puddles.Length; i++)
                DungeonKit.Puddle(g, i, new Vector3(Puddles[i].x, 0f, Puddles[i].y), Puddles[i].z, Puddles[i].w);
        }

        // Büyük dekor: orta alan savaş için boş kalır, ağırlık kenarlarda ve köşelerde.
        // Golemler sabit yığınlardan değil, rastgele noktalarda taşların toplanmasıyla doğar (golem işinde yazılacak);
        // doğma noktası seçilirken Obstacles listesindeki alanlardan kaçınılır.
        private static void BuildLandmarks(GameObject root)
        {
            GameObject g = new GameObject("Dekor");
            g.transform.SetParent(root.transform, false);

            // arka tarafta tavana uzanan iki büyük sütun
            DungeonKit.Prop(g, "Buyuk Sutun Sol", "SutunBuyuk", new Vector3(-7f, 0f, 9.5f), 0f, 1f, true);
            DungeonKit.Prop(g, "Buyuk Sutun Sag", "SutunBuyuk", new Vector3(7f, 0f, 9.5f), 30f, 1f, true);

            // sol duvar dibinde anıt taşı, önünde yatan levha; çevresinde yığılmış kayalar
            DungeonKit.Monolith(g, new Vector3(-12.3f, 0f, 1.8f), 20f, 0);
            DungeonKit.RockHeap(g, "Kaya Yigini Sol 1", new Vector3(-13.4f, 0f, 4.2f), 1.3f, 64);
            DungeonKit.RockHeap(g, "Kaya Yigini Sol 2", new Vector3(-10.9f, 0f, 3.7f), 0.85f, 65);
            DungeonKit.RockHeap(g, "Kaya Yigini Sol 3", new Vector3(-13.7f, 0f, -1.9f), 1.0f, 66);
            DungeonKit.Rock(g, "Sol Iri 1", 4, new Vector3(-11.1f, 0f, 0.4f), 0.95f, 60f, false, true);
            DungeonKit.Rock(g, "Sol Iri 2", 9, new Vector3(-14.1f, 0f, 0.9f), 1.15f, 210f, true, true);

            // sağ tarafta yıkılmış sütun, parçaları duvara doğru dağılmış
            // glTFast x eksenini çevirir: Forma'da +x'e düşen parçalar 170° dönüşle duvara (+x) doğru uzanır
            DungeonKit.Prop(g, "Yikik Sutun", "SutunYikik", new Vector3(7.5f, 0f, -2.5f), 170f, 1f, true);

            // kaya yığınları
            DungeonKit.RockHeap(g, "Kaya Yigini 1", new Vector3(12f, 0f, 7.5f), 1.25f, 61);
            DungeonKit.RockHeap(g, "Kaya Yigini 2", new Vector3(-5.5f, 0f, 11.8f), 1.0f, 62);
            DungeonKit.RockHeap(g, "Kaya Yigini 3", new Vector3(-7.5f, 0f, -12f), 1.1f, 63);

            // kırık dökük sandıklar, duvar diplerinde öbek öbek
            DungeonKit.Prop(g, "Sandik 1", "Sandik", new Vector3(11.8f, 0f, 12.8f), 15f, 1f, true);
            DungeonKit.Prop(g, "Sandik 2", "Sandik", new Vector3(12.9f, 0f, 11.6f), -20f, 0.85f, true);
            DungeonKit.Prop(g, "Kirik Sandik 1", "SandikKirik", new Vector3(10.6f, 0f, 12.2f), 40f, 1f, true);
            DungeonKit.Prop(g, "Kirik Sandik 2", "SandikKirik", new Vector3(-13.4f, 0f, -8.2f), 100f, 1f, true);
            DungeonKit.Prop(g, "Sandik 3", "Sandik", new Vector3(-13.6f, 0f, -6.6f), 5f, 0.9f, true);
            DungeonKit.Prop(g, "Kirik Sandik 3", "SandikKirik", new Vector3(12.8f, 0f, -8.8f), -30f, 1f, true);
            DungeonKit.Prop(g, "Sandik 4", "Sandik", new Vector3(-10.5f, 0f, 13f), 10f, 1f, true);
        }

        private static void BuildRubble(GameObject root, Random r)
        {
            GameObject g = new GameObject("Moloz");
            g.transform.SetParent(root.transform, false);
            // iri taşlar: ön köşelerde ve yan duvar diplerinde
            DungeonKit.Rock(g, "Iri 1", 3, new Vector3(-Half + 1f, 0f, -Half + 1.1f), 1.3f, 20f, false, true);
            DungeonKit.Rock(g, "Iri 2", 8, new Vector3(-Half + 2.1f, 0f, -Half + 0.8f), 0.9f, 140f, false, true);
            DungeonKit.Rock(g, "Iri 3", 1, new Vector3(Half - 0.9f, 0f, 0.5f), 1.1f, 75f, false, true);
            DungeonKit.Rock(g, "Iri 4", 5, new Vector3(Half - 1.1f, 0f, -Half + 1.2f), 0.85f, 200f, true, true);
            DungeonKit.Rock(g, "Iri 5", 2, new Vector3(-Half + 0.9f, 0f, 6.5f), 1.0f, 300f, false, true);

            int placed = 0, guard = 0;
            while (placed < 110 && guard++ < 2000)
            {
                Vector3 p;
                double pick = r.NextDouble();
                float inset = 0.25f + (float)r.NextDouble() * 1.3f;
                float along = -Half + 0.5f + (float)r.NextDouble() * (Half * 2f - 1f);
                if (pick < 0.22) p = new Vector3(-Half + inset, 0f, along);
                else if (pick < 0.44) p = new Vector3(Half - inset, 0f, along);
                else if (pick < 0.66) p = new Vector3(along, 0f, Half - inset);
                else if (pick < 0.74) p = new Vector3(along, 0f, -Half + inset);
                else p = new Vector3(along, 0f, -Half + 0.5f + (float)r.NextDouble() * (Half * 2f - 1f));
                if (Blocked(p)) continue;
                float size = 0.12f + (float)Math.Pow(r.NextDouble(), 2.2) * 0.38f;
                DungeonKit.Rock(g, "Kirinti " + placed, r.Next(DungeonKit.RockCount), p, size, (float)r.NextDouble() * 360f, r.NextDouble() < 0.3, false);
                placed++;
            }
        }

        // kırıntılar su birikintisi, büyük dekor ve oyuncu/manken alanına düşmesin
        private static bool Blocked(Vector3 p)
        {
            foreach (Vector4 w in Puddles)
                if (Near(p, new Vector3(w.x, 0f, w.y), w.z * 1.5f)) return true;
            foreach (Vector3 o in Obstacles)
                if (Near(p, new Vector3(o.x, 0f, o.y), o.z)) return true;
            if (Near(p, new Vector3(0f, 0f, -6f), 2f)) return true;
            if (Near(p, new Vector3(-2.5f, 0f, 3f), 1.2f) || Near(p, new Vector3(3.5f, 0f, 6f), 1.2f)) return true;
            return false;
        }

        private static bool Near(Vector3 a, Vector3 b, float r) { return (a - b).sqrMagnitude < r * r; }

        private static void BuildRags(GameObject root)
        {
            GameObject g = new GameObject("Pacavralar");
            g.transform.SetParent(root.transform, false);
            DungeonKit.Rag(g, 0, new Vector3(-7.6f, 0f, 2.2f), 25f, 1.6f, false);
            DungeonKit.Rag(g, 1, new Vector3(2.5f, 0f, 13.2f), -40f, 1.4f, false);
            DungeonKit.Rag(g, 2, new Vector3(-13.6f, 0f, -6f), 80f, 1.3f, true);
            DungeonKit.Rag(g, 0, new Vector3(12.8f, 0f, 3.5f), 150f, 1.5f, false);
            DungeonKit.Rag(g, 1, new Vector3(6.5f, 0f, -12.5f), 10f, 1.2f, true);
            DungeonKit.Rag(g, 2, new Vector3(-4.5f, 0f, -8.5f), -70f, 1.3f, false);
        }

        // ---------------- post-process ----------------

        internal static void BuildVolume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            // her kurulumda aynı ayarlar
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(profile.components[i], true);
                profile.components.RemoveAt(i);
            }

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(12f);
            color.saturation.Override(-12f);
            color.colorFilter.Override(new Color(0.92f, 0.93f, 1f));

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject go = new GameObject("Global Volume");
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void Box(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.size = size;
            go.isStatic = true;
        }
    }
}

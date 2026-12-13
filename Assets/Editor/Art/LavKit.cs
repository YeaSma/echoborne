using System;
using System.Collections.Generic;
using System.IO;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Kor/lav mağarasının parçaları (Aşama 0, Oda 2): bazalt zemin ve içindeki kor çatlakları,
    // lav akıntısı ve şelalesi, bazalt sütun öbekleri, mağara kayaları, kıvılcımlar ve
    // boss C'nin dağılmış taşları. Arena 0'ın DungeonKit'inden bağımsızdır: kendi dokularını,
    // meshlerini ve "Lav" önekli malzemelerini üretir, ortak varlıklara yazmaz.
    public static class LavKit
    {
        public const string Folder = ArtGen.Folder + "/Lav";
        private const string FloorAlbedo = Folder + "/Bazalt_Renk.png";
        private const string FloorNormal = Folder + "/Bazalt_Normal.png";
        private const string FloorGlow = Folder + "/Bazalt_Kor.png";
        private const string LavaTex = Folder + "/Lav_Renk.png";
        private const string SparkTex = Folder + "/Kivilcim.png";
        private const string VolumePath = "Assets/Settings/Oda2Volume.asset";
        // zemin dokusu tekrar etmez: tek karo 40 m, sol alt köşesi FloorOrigin'de
        public const float FloorTileMeters = 40f;
        public static readonly Vector2 FloorOrigin = new Vector2(-24f, -20f);
        public static readonly Color FogColor = new Color(0.05f, 0.028f, 0.026f);
        private static readonly Color LavaLightColor = new Color(1f, 0.42f, 0.12f);

        private static Mesh[] rocks, cliffs, columns, blobs;
        private static Material floorMat, rockMat, cliffMat, columnMat, bankMat, lavaMat, cStoneMat, cCoreMat, emberMat, sparkMat;

        // ---------------- hazırlık ----------------

        // dokuları, meshleri ve malzemeleri üretir; her kurulumun başında bir kez.
        // floorHeat(x, z): zeminin o noktasında çatlakların ne kadar yandığı (0–1), odaya göre verilir.
        public static void Prepare(Func<float, float, float> floorHeat)
        {
            Directory.CreateDirectory(Folder);
            FloorTextures(floorHeat);
            LavaTexture();
            SparkTexture();

            rocks = new Mesh[8];
            for (int i = 0; i < rocks.Length; i++)
            {
                Random r = new Random(400 + i);
                Vector3 squash = new Vector3(1f + (float)r.NextDouble() * 0.4f, 0.6f + (float)r.NextDouble() * 0.35f, 1f + (float)r.NextDouble() * 0.3f);
                rocks[i] = ArtGen.SaveMesh(ArtGen.Rock(400 + i, 0.5f, squash, 0.24f, 3 + r.Next(3), 0.35f), Folder + "/Kaya_" + i + ".asset");
            }
            // mağara duvarı kütleleri: dikine, yontma
            cliffs = new Mesh[5];
            for (int i = 0; i < cliffs.Length; i++)
            {
                Random r = new Random(450 + i);
                Vector3 squash = new Vector3(1f + (float)r.NextDouble() * 0.3f, 2f + (float)r.NextDouble() * 0.6f, 0.85f + (float)r.NextDouble() * 0.3f);
                cliffs[i] = ArtGen.SaveMesh(ArtGen.Rock(450 + i, 0.5f, squash, 0.2f, 4 + r.Next(2), 0.4f), Folder + "/Ucurum_" + i + ".asset");
            }
            columns = new Mesh[4];
            for (int i = 0; i < columns.Length; i++)
                columns[i] = ArtGen.SaveMesh(HexPrism(480 + i), Folder + "/BazaltSutun_" + i + ".asset");
            blobs = new Mesh[3];
            for (int i = 0; i < blobs.Length; i++)
                blobs[i] = ArtGen.SaveMesh(ArtGen.Blob(500 + i, 1f, 0.3f), Folder + "/LavGolu_" + i + ".asset");

            floorMat = ArtGen.Mat("LavBazaltZemin", Color.white, 0.3f, 0f, new Color(2.6f, 0.62f, 0.1f));
            floorMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FloorAlbedo));
            floorMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FloorNormal));
            floorMat.SetFloat("_BumpScale", 1f);
            floorMat.EnableKeyword("_NORMALMAP");
            floorMat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FloorGlow));
            EditorUtility.SetDirty(floorMat);

            lavaMat = ArtGen.Mat("LavAkinti", Color.white, 0.55f, 0f, new Color(2.3f, 2.3f, 2.3f));
            Texture2D lavaTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LavaTex);
            lavaMat.SetTexture("_BaseMap", lavaTex);
            lavaMat.SetTexture("_EmissionMap", lavaTex);
            EditorUtility.SetDirty(lavaMat);

            rockMat = ArtGen.Mat("LavKaya", new Color(0.15f, 0.12f, 0.11f), 0.22f);
            cliffMat = ArtGen.Mat("LavUcurum", new Color(0.17f, 0.13f, 0.12f), 0.26f);
            columnMat = ArtGen.Mat("LavBazaltSutun", new Color(0.13f, 0.12f, 0.12f), 0.38f);
            bankMat = ArtGen.Mat("LavKiyi", new Color(0.05f, 0.035f, 0.03f), 0.1f, 0f, new Color(0.35f, 0.07f, 0.01f));
            cStoneMat = ArtGen.Mat("LavCTasi", new Color(0.13f, 0.1f, 0.095f), 0.2f);
            cCoreMat = ArtGen.Mat("LavCCekirdek", new Color(0.5f, 0.14f, 0.03f), 0.4f, 0f, new Color(2.4f, 0.55f, 0.06f));
            emberMat = ArtGen.Mat("LavKorParcasi", new Color(0.4f, 0.1f, 0.02f), 0.3f, 0f, new Color(2.2f, 0.5f, 0.06f));
            sparkMat = ParticleMat("LavKivilcim");
            AssetDatabase.SaveAssets();
        }

        // ---------------- ışık ve atmosfer ----------------

        public static void Lighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.17f, 0.1f, 0.08f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.2f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = FogColor;

            // tavandaki yarıklardan sızan sönük ışık: gölgeler için tek yönlü ışık
            GameObject top = new GameObject("Tavan Isigi");
            Light l = top.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.3f;
            l.color = new Color(1f, 0.72f, 0.58f);
            l.shadows = LightShadows.Soft;
            top.transform.rotation = Quaternion.Euler(62f, -28f, 0f);
        }

        public static void LavaLight(GameObject parent, string name, Vector3 pos, float intensity, float range, bool shadows = false)
        {
            GameObject lg = new GameObject(name);
            lg.transform.SetParent(parent.transform, false);
            lg.transform.localPosition = pos;
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = LavaLightColor;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            // lav meşale gibi titremez, yavaşça dalgalanır
            TorchFlicker f = lg.AddComponent<TorchFlicker>();
            Set(f, "intensityJitter", 0.1f);
            Set(f, "positionJitter", 0f);
            Set(f, "speed", 1.2f);
        }

        public static void Volume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(profile.components[i], true);
                profile.components.RemoveAt(i);
            }

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.35f);
            bloom.scatter.Override(0.7f);

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(14f);
            color.saturation.Override(-4f);
            color.colorFilter.Override(new Color(1f, 0.95f, 0.9f));

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.36f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject go = new GameObject("Global Volume");
            UnityEngine.Rendering.Volume volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---------------- zemin, kıyı, lav ----------------

        // dünya koordinatlı UV: doku FloorOrigin'den başlar, 40 m'de bir kez serilir (tekrar görünmez)
        public static GameObject Floor(GameObject parent, float x0, float x1, float z0, float z1, string meshName)
        {
            Mesh quad = Quad(meshName,
                new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1),
                FloorTileMeters, true, FloorOrigin);
            GameObject floor = Piece(parent, "Zemin", quad, floorMat, true);
            return floor;
        }

        // zeminin lav kanalına inen dik kenarı; `from → to` boyunca, yüzü `normal` yönüne bakar
        public static void Bank(GameObject parent, string name, Vector3 from, Vector3 to, float depth, string meshName)
        {
            Vector3 down = Vector3.down * depth;
            Mesh m = Quad(meshName, from + down, to + down, to, from, 1f, false);
            Piece(parent, name, m, bankMat, false);
        }

        // yatay lav yüzeyi; akış dokuyu kaydırarak verilir
        public static GameObject LavaSurface(GameObject parent, string name, float x0, float x1, float z0, float z1, float y, Vector2 scroll, string meshName)
        {
            Mesh m = Quad(meshName,
                new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), 9f, true);
            GameObject go = Piece(parent, name, m, lavaMat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Flow(go, scroll);
            return go;
        }

        // kayadan dökülen lav şelalesi: üç hafif açılı şerit, aşağı akar
        public static void LavaFall(GameObject parent, Vector3 basePos, float width, float height, float bottomY)
        {
            GameObject g = new GameObject("Lav Selalesi");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = basePos;
            // tepede dar ağızdan çıkar, aşağıda yayılır; şeritler hafif kaydırılmış, farklı hızda akar
            float[] shift = { 0f, -0.35f, 0.4f };
            for (int i = 0; i < 3; i++)
            {
                float wb = width * (1f - i * 0.25f), wt = width * 0.38f * (1f - i * 0.2f);
                float lean = 0.5f + i * 0.25f;           // tabanda öne taşar
                float x = shift[i];
                Vector3 a = new Vector3(x - wb * 0.5f, bottomY, -lean), b = new Vector3(x + wb * 0.5f, bottomY, -lean);
                Vector3 c = new Vector3(x * 0.3f + wt * 0.5f, height, -i * 0.05f), d = new Vector3(x * 0.3f - wt * 0.5f, height, -i * 0.05f);
                Mesh m = Quad("LavSelale_" + i, a, b, c, d, 3f, false);
                GameObject s = Piece(g, "Serit " + i, m, lavaMat, false);
                s.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Flow(s, new Vector2(0.015f * (i - 1), 0.32f + i * 0.1f));
            }
            // ağzı örten kaya: şeridin düz üst kenarı görünmesin
            Cliff(g, "Selale Agzi", 3, new Vector3(0f, height - 0.9f, 0.35f), width * 1.3f, 1.8f, 25f, 0f);
            Cliff(g, "Selale Yan Sol", 1, new Vector3(-width * 0.95f, bottomY, 0.2f), width * 0.9f, height * 0.85f, 70f, 0.5f);
            Cliff(g, "Selale Yan Sag", 4, new Vector3(width * 0.95f, bottomY, 0.3f), width * 0.9f, height * 0.75f, 200f, 0.5f);
            // şelalenin döküldüğü yerde lav birikintisi ve sıçrayan kıvılcım
            Mesh pool = blobs[0];
            GameObject p = Flat(g, "Dokulme Golu", pool, lavaMat, new Vector3(0f, bottomY + 0.02f, -0.9f), 15f, width * 0.95f);
            Flow(p, new Vector2(0.01f, -0.03f));
            LavaLight(g, "Selale Isigi", new Vector3(0f, height * 0.35f, -2f), 30f, 14f, true);
            Embers(g, "Selale Kivilcimlari", new Vector3(0f, bottomY + 0.2f, -1f), new Vector2(width * 1.2f, 1.6f), 18f, 1.4f);
        }

        public static void LavaPool(GameObject parent, string name, Vector3 pos, float size, float yaw, int variant)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            GameObject p = Flat(g, "Lav", blobs[variant % blobs.Length], lavaMat, new Vector3(0f, 0.015f, 0f), yaw, size);
            Flow(p, new Vector2(0.012f, 0.008f));
            // kenarında kabuklaşmış kaya halkası
            Random r = new Random(variant * 13 + 7);
            int n = 7 + r.Next(3);
            for (int i = 0; i < n; i++)
            {
                float a = (float)(i * Math.PI * 2 / n + r.NextDouble() * 0.4);
                float d = size * (0.95f + (float)r.NextDouble() * 0.25f);
                Vector3 q = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d * 0.78f);
                RockWith(g, "Kabuk " + i, rocks[r.Next(rocks.Length)], q, 0.25f + (float)r.NextDouble() * 0.3f, (float)r.NextDouble() * 360f, rockMat, false);
            }
            LavaLight(g, "Gol Isigi", new Vector3(0f, 0.9f, 0f), 3.5f * size, 4f + size * 2f);
        }

        // ---------------- kaya, sütun, mağara duvarı ----------------

        public static GameObject Rock(GameObject parent, string name, int variant, Vector3 pos, float scale, float yaw, bool collide)
        {
            return RockWith(parent, name, rocks[variant % rocks.Length], pos, scale, yaw, rockMat, collide);
        }

        public static int RockCount { get { return rocks.Length; } }

        // mağara duvarı kütlesi: tabanı lavın ya da zeminin altına gömülü dikine kaya
        public static void Cliff(GameObject parent, string name, int variant, Vector3 pos, float width, float height, float yaw, float sink)
        {
            GameObject go = RockWith(parent, name, cliffs[variant % cliffs.Length], pos + Vector3.down * sink, 1f, yaw, cliffMat, false);
            // ham mesh yaklaşık 1,1 m geniş, 2,2 m yüksek
            go.transform.localScale = new Vector3(width / 1.1f, (height + sink) / 2.2f, width / 1.1f * 0.85f);
        }

        // altıgen bazalt sütun öbeği: ortadakiler uzun, kenardakiler kısa
        public static void BasaltCluster(GameObject parent, string name, Vector3 center, float colRadius, float maxHeight, int count, int seed, bool collide)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = center;
            Random r = new Random(seed);
            float step = colRadius * 1.74f;
            List<Vector3> spots = new List<Vector3> { Vector3.zero };
            for (int ring = 1; spots.Count < count && ring < 4; ring++)
            {
                for (int k = 0; k < 6 * ring && spots.Count < count; k++)
                {
                    float a = (float)(k * Math.PI * 2 / (6 * ring) + Math.PI / 6);
                    float d = step * ring;
                    if (r.NextDouble() < 0.18) continue;   // öbek dışa doğru seyrelir
                    spots.Add(new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d));
                }
            }
            for (int i = 0; i < spots.Count; i++)
            {
                float dist = spots[i].magnitude / (step * 2.5f);
                float h = maxHeight * Mathf.Clamp(1f - dist * 0.7f + (float)(r.NextDouble() - 0.5) * 0.35f, 0.18f, 1f);
                float w = colRadius * 2f * (0.92f + (float)r.NextDouble() * 0.14f);
                GameObject c = RockWith(g, "Sutun " + i, columns[r.Next(columns.Length)], spots[i] + Vector3.down * 0.1f, 1f, (float)r.Next(6) * 60f + (float)(r.NextDouble() - 0.5) * 8f, columnMat, collide);
                c.transform.localScale = new Vector3(w, h + 0.1f, w);
            }
            // dibinde kırılmış sütun parçaları
            for (int i = 0; i < 4; i++)
            {
                float a = (float)(r.NextDouble() * Math.PI * 2);
                float d = step * (1.6f + (float)r.NextDouble());
                GameObject c = RockWith(g, "Kirik " + i, columns[r.Next(columns.Length)], new Vector3(Mathf.Cos(a) * d, colRadius * 0.85f, Mathf.Sin(a) * d), 1f, 0f, columnMat, false);
                c.transform.localRotation = Quaternion.Euler(90f + (float)(r.NextDouble() - 0.5) * 20f, (float)r.NextDouble() * 360f, 0f);
                float len = 0.5f + (float)r.NextDouble() * 0.6f;
                c.transform.localScale = new Vector3(colRadius * 1.7f, len, colRadius * 1.7f);
            }
        }

        // ---------------- boss C ve kor ----------------

        // boss C uyanmadan önce: odaya dağılmış koyu taşlardan biri, çatlağından sönük kor görünür
        public static void CStone(GameObject parent, int i, Vector3 pos, float scale, float yaw)
        {
            GameObject g = new GameObject("C Tasi " + i);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            RockWith(g, "Tas", rocks[(i * 3 + 1) % rocks.Length], Vector3.zero, scale * 1.15f, 0f, cStoneMat, true);
            GameObject core = RockWith(g, "Kor Damari", rocks[(i + 5) % rocks.Length], new Vector3(scale * 0.12f, scale * 0.28f, -scale * 0.18f), scale * 0.42f, 40f, cCoreMat, false);
            core.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            RockWith(g, "Kirinti", rocks[(i + 2) % rocks.Length], new Vector3(scale * 0.7f, 0f, scale * 0.35f), scale * 0.3f, 110f, cStoneMat, false);
        }

        // zemine düşmüş küçük kor parçası
        public static void Ember(GameObject parent, int i, Vector3 pos, float scale, float yaw)
        {
            GameObject go = RockWith(parent, "Kor Parcasi " + i, rocks[i % rocks.Length], pos, scale, yaw, emberMat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // yükselen kıvılcımlar: `area` yatay kutu (x genişlik, z derinlik)
        public static void Embers(GameObject parent, string name, Vector3 center, Vector2 area, float rate, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // parçacık kutusunun ileri ekseni yukarı bakar
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.25f), new Color(1f, 0.32f, 0.06f));
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, area.y, 0.2f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.3f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.55f), new GradientColorKey(Color.black, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = sparkMat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            ps.Play();
        }

        // ---------------- dokular ----------------

        // Bazalt levhalar (Voronoi hücreleri), aralarında çatlak. Çatlakların yandığı yeri oda verir
        // (floorHeat); üstüne birkaç gezgin kor damarı eklenir. Doku 40 m'lik tek karo, tekrar etmez.
        private static void FloorTextures(Func<float, float, float> floorHeat, int size = 2048)
        {
            const int cells = 50;            // 40 m'lik karoda ~0,8 m'lik levhalar
            float[] height = new float[size * size];
            Color[] color = new Color[size * size];
            Color[] glow = new Color[size * size];

            for (int py = 0; py < size; py++)
            {
                float v = (py + 0.5f) / size;
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size;
                    // kenarlar düz olmasın diye hafif büküm
                    float wu = u + (PFbm(u, v, 64, 21, 2) - 0.5f) * 0.003f;
                    float wv = v + (PFbm(u, v, 64, 37, 2) - 0.5f) * 0.003f;
                    float f1, f2;
                    int cell;
                    Voronoi(wu, wv, cells, 5, out f1, out f2, out cell);
                    float edge = f2 - f1;            // hücre biriminde çatlağa uzaklık

                    float fine = PFbm(u, v, 256, 7, 3);
                    float coarse = PFbm(u, v, 16, 9, 3);
                    float pit = PNoise(u, v, 400, 13);
                    float cellTone = 0.085f + Hash(cell, 0, 0, 3) * 0.05f;
                    int idx = py * size + px;

                    const float crack = 0.055f, bevel = 0.14f;
                    // kor bölgeleri: odanın verdiği ısı + ince gezgin damarlar; ortadaki savaş alanı sönük kalır
                    float wx = FloorOrigin.x + u * FloorTileMeters, wz = FloorOrigin.y + v * FloorTileMeters;
                    float vein = Mathf.Clamp01((PFbm(u, v, 12, 41, 3) - 0.6f) / 0.1f) * 0.7f;
                    float zone = Mathf.Clamp01(Mathf.Max(floorHeat(wx, wz), vein));
                    zone = zone * zone * (3f - 2f * zone);
                    float hot = Mathf.Clamp01(1f - edge / (crack * 1.7f));

                    if (edge < crack)
                    {
                        float g = 0.025f + fine * 0.02f;
                        color[idx] = new Color(g * 1.6f, g * 0.7f, g * 0.5f, 1f);
                        height[idx] = 0f;
                    }
                    else
                    {
                        float t = Smooth(Mathf.Clamp01((edge - crack) / bevel));
                        float tone = cellTone * (0.8f + 0.4f * fine) * Mathf.Lerp(0.7f, 1f, t) * Mathf.Lerp(0.8f, 1.08f, coarse);
                        float h = 0.55f + 0.45f * t + (fine - 0.5f) * 0.16f;
                        if (pit > 0.83f) { tone *= 0.6f; h -= 0.18f; }        // bazalt gözenekleri
                        // sıcak çatlağın kenarındaki taş kızıla döner
                        float scorch = zone * (1f - t) * 0.5f;
                        color[idx] = new Color(tone * (1.06f + scorch), tone * (0.98f - scorch * 0.3f), tone * (0.94f - scorch * 0.5f), 1f);
                        height[idx] = h;
                    }
                    float glowV = zone * (hot * hot + 0.12f * Mathf.Clamp01(1f - edge / 0.3f)) * (0.75f + 0.5f * fine);
                    glow[idx] = new Color(glowV, glowV, glowV, 1f);
                }
            }

            WritePng(FloorAlbedo, color, size, false);
            WritePng(FloorGlow, glow, size, false);
            WritePng(FloorNormal, NormalFrom(height, size, 3.2f), size, true);
            ImportTexture(FloorAlbedo, false, true);
            ImportTexture(FloorGlow, false, true);
            ImportTexture(FloorNormal, true, false);
        }

        // Lav: kabuk levhalarının arasında akan erimiş kaya. Aynı doku hem renk hem ışıma haritası.
        private static void LavaTexture(int size = 512)
        {
            Color[] color = new Color[size * size];
            for (int py = 0; py < size; py++)
            {
                float v = (py + 0.5f) / size;
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size;
                    // akış çizgileri: gürültüyle bükülmüş koordinat
                    float wu = u + (PFbm(u, v, 4, 51, 3) - 0.5f) * 0.18f;
                    float wv = v + (PFbm(u, v, 4, 53, 3) - 0.5f) * 0.18f;
                    float f1, f2;
                    int cell;
                    Voronoi(wu, wv, 6, 57, out f1, out f2, out cell);
                    float heat = PFbm(wu, wv, 8, 59, 4);
                    float streak = PFbm(wu * 1f, wv, 16, 63, 3);
                    // erimiş kaya: koyu kızıldan sarıya, arada soğuyan koyu damarlar
                    Color liquid = Color.Lerp(new Color(0.62f, 0.1f, 0.015f), new Color(1f, 0.62f, 0.16f), Smooth(Mathf.Clamp01(heat * 1.5f - 0.25f)));
                    liquid *= Mathf.Lerp(0.45f, 1.05f, Smooth(Mathf.Clamp01(streak * 1.6f - 0.3f)));
                    // seyrek kabuk adaları: hücrenin ortasında, boyu ve kenarı düzensiz; kenarı kızgın
                    float island = Hash(cell, 1, 0, 61) < 0.32f ? 0.22f + Hash(cell, 2, 0, 61) * 0.26f : 0f;
                    float ragged = (PFbm(u, v, 24, 67, 3) - 0.5f) * 0.32f;
                    float crust = island > 0f ? Smooth(Mathf.Clamp01((island + ragged - f1) / 0.06f)) : 0f;
                    Color crustCol = new Color(0.06f, 0.035f, 0.03f) * (0.8f + 0.5f * streak);
                    Color c = Color.Lerp(liquid, crustCol, crust);
                    float rim = crust * (1f - crust) * 4f;   // kabuk kenarı
                    c += new Color(0.5f, 0.2f, 0.03f) * rim;
                    color[py * size + px] = c;
                }
            }
            WritePng(LavaTex, color, size, false);
            ImportTexture(LavaTex, false, true);
        }

        // kıvılcım parçacığı için yumuşak yuvarlak nokta
        private static void SparkTexture(int size = 64)
        {
            Color[] c = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    c[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(c);
            tex.Apply();
            File.WriteAllBytes(SparkTex, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            ImportTexture(SparkTex, false, true);
        }

        private static Material ParticleMat(string name)
        {
            string path = "Assets/Art/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) throw new InvalidOperationException("URP parçacık shader'ı bulunamadı.");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            // toplamalı karışım: siyah görünmez, üst üste binen kıvılcım parlar
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SparkTex));
            mat.SetColor("_BaseColor", new Color(2.4f, 1.3f, 0.6f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------- gürültü ----------------

        private static float Hash(int x, int y, int z, int seed)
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

        private static float PNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float sx = Smooth(x - x0), sy = Smooth(y - y0);
            int xa = Mod(x0, period), xb = Mod(x0 + 1, period), ya = Mod(y0, period), yb = Mod(y0 + 1, period);
            float a = Hash(xa, ya, 0, seed), b = Hash(xb, ya, 0, seed), c = Hash(xa, yb, 0, seed), d = Hash(xb, yb, 0, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float PFbm(float u, float v, int period, int seed, int octaves)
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

        // karo kenarında eşleşen Voronoi: en yakın iki öz noktaya uzaklık (hücre biriminde) ve en yakın hücre
        private static void Voronoi(float u, float v, int n, int seed, out float f1, out float f2, out int cell)
        {
            float x = u * n, y = v * n;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            f1 = f2 = float.MaxValue;
            cell = 0;
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    int wx = Mod(gx, n), wy = Mod(gy, n);
                    float px = gx + 0.15f + Hash(wx, wy, 1, seed) * 0.7f;
                    float py = gy + 0.15f + Hash(wx, wy, 2, seed) * 0.7f;
                    float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < f1) { f2 = f1; f1 = d; cell = wy * n + wx; }
                    else if (d < f2) f2 = d;
                }
            }
        }

        private static Color[] NormalFrom(float[] height, int size, float strength)
        {
            Color[] normal = new Color[size * size];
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
            return normal;
        }

        private static void WritePng(string path, Color[] pixels, int size, bool linear)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false, linear);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ImportTexture(string path, bool normalMap, bool srgb)
        {
            AssetDatabase.ImportAsset(path);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (normalMap) ti.textureType = TextureImporterType.NormalMap;
            else ti.sRGBTexture = srgb;
            ti.SaveAndReimport();
        }

        // ---------------- meshler ----------------

        // altıgen bazalt sütunu: 1 m çaplı, 1 m boylu, tepesi hafif eğik kesik
        private static Mesh HexPrism(int seed)
        {
            Random r = new Random(seed);
            Vector3[] bottom = new Vector3[6], top = new Vector3[6];
            float tx = (float)(r.NextDouble() - 0.5) * 0.35f, tz = (float)(r.NextDouble() - 0.5) * 0.35f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                float rad = 0.5f * (0.92f + (float)r.NextDouble() * 0.12f);
                Vector3 p = new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                bottom[i] = p;
                top[i] = new Vector3(p.x, 1f + p.x * tx + p.z * tz, p.z);
            }
            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                int k = (i + 1) % 6;
                v.AddRange(new[] { bottom[i], top[i], bottom[k], top[i], top[k], bottom[k] });
            }
            Vector3 c = new Vector3(0f, 1f, 0f);
            for (int i = 0; i < 6; i++)
                v.AddRange(new[] { c, top[(i + 1) % 6], top[i] });
            Mesh m = new Mesh { name = "BazaltSutun_" + seed };
            int[] t = new int[v.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // a-b-c-d saat yönünün tersine dörtgen (üstten bakınca); uv dünya x/z ya da kenar boyunca
        private static Mesh Quad(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile, bool worldUv, Vector2? uvOrigin = null)
        {
            Vector3[] v = { a, b, c, d };
            Vector2[] uv = new Vector2[4];
            if (worldUv)
            {
                Vector2 o = uvOrigin ?? Vector2.zero;
                for (int i = 0; i < 4; i++) uv[i] = (new Vector2(v[i].x, v[i].z) - o) / tile;
            }
            else
            {
                float w = (b - a).magnitude / tile, h = (d - a).magnitude / tile;
                uv[0] = new Vector2(0f, 0f); uv[1] = new Vector2(w, 0f); uv[2] = new Vector2(w, h); uv[3] = new Vector2(0f, h);
            }
            Mesh m = new Mesh { name = name };
            m.vertices = v;
            m.uv = uv;
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, Folder + "/" + name + ".asset");
        }

        // ---------------- yardımcılar ----------------

        private static GameObject Piece(GameObject parent, string name, Mesh mesh, Material mat, bool shadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }

        private static GameObject Flat(GameObject parent, string name, Mesh mesh, Material mat, Vector3 pos, float yaw, float scale)
        {
            GameObject go = Piece(parent, name, mesh, mat, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(scale, 1f, scale);
            return go;
        }

        private static GameObject RockWith(GameObject parent, string name, Mesh mesh, Vector3 pos, float scale, float yaw, Material mat, bool collide)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collide)
                go.AddComponent<MeshCollider>().convex = true;
            go.isStatic = true;
            return go;
        }

        // akan lav yüzeyi oyunda kayar; statik işareti kaldırılır, yoksa toplu çizimde donar
        private static void Flow(GameObject go, Vector2 scroll)
        {
            go.isStatic = false;
            LavaFlow f = go.AddComponent<LavaFlow>();
            Set(f, "scrollSpeed", scroll);
        }

        // private [SerializeField] alanlara Editor'dan değer yazar
        internal static void Set(UnityEngine.Object target, string field, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
                throw new InvalidOperationException(target.GetType().Name + "." + field + " bulunamadı.");
            switch (value)
            {
                case float f: p.floatValue = f; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                default: throw new ArgumentException("Desteklenmeyen tür: " + value.GetType().Name);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

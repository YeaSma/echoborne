using System;
using System.Collections.Generic;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Islak zindan görünüşünün parçaları: taş zemin, yontma taş duvar, meşale, mangallı sütun,
    // su birikintisi, moloz, paçavra ve golem taş yığını. Sahne kurucuları bunları çağırır.
    public static partial class DungeonKit
    {
        private const string RockFolder = ArtGen.Folder + "/Kaya/";
        private const string BlobFolder = ArtGen.Folder + "/Yama/";
        private const string RagFolder = ArtGen.Folder + "/Pacavra/";
        public const float WallHeight = 3f;
        public const float WallDepth = 0.7f;

        private static Mesh[] rocks;
        private static Mesh[] bigRocks;
        private static Material rockMat, rockWetMat, pileMat;

        // ---------------- hazırlık ----------------

        // dokuları ve meshleri üretir, ortak malzemeleri hazırlar; her kurulumun başında bir kez
        public static void Prepare()
        {
            ArtGen.FloorTextures();
            rocks = new Mesh[10];
            for (int i = 0; i < rocks.Length; i++)
            {
                Random r = new Random(100 + i);
                Vector3 squash = new Vector3(1f + (float)r.NextDouble() * 0.35f, 0.62f + (float)r.NextDouble() * 0.3f, 1f + (float)r.NextDouble() * 0.3f);
                Mesh m = ArtGen.Rock(100 + i, 0.5f, squash, 0.22f, 3 + r.Next(3), 0.35f);
                rocks[i] = ArtGen.SaveMesh(m, RockFolder + "Kaya_" + i + ".asset");
            }
            // dev kayalar: dikine (anıt taşı) ve yassı (levha)
            bigRocks = new Mesh[3];
            bigRocks[0] = ArtGen.SaveMesh(ArtGen.Rock(150, 0.5f, new Vector3(0.95f, 1.75f, 0.8f), 0.2f, 4, 0.4f), RockFolder + "KayaDev_0.asset");
            bigRocks[1] = ArtGen.SaveMesh(ArtGen.Rock(151, 0.5f, new Vector3(1.1f, 1.45f, 0.9f), 0.22f, 5, 0.4f), RockFolder + "KayaDev_1.asset");
            bigRocks[2] = ArtGen.SaveMesh(ArtGen.Rock(152, 0.5f, new Vector3(1.7f, 0.32f, 1.05f), 0.12f, 3, 0.45f), RockFolder + "KayaLevha.asset");
            for (int i = 0; i < 4; i++)
                ArtGen.SaveMesh(ArtGen.Blob(200 + i, 1f, 0.28f), BlobFolder + "Yama_" + i + ".asset");
            for (int i = 0; i < 3; i++)
                ArtGen.SaveMesh(ArtGen.Rag(300 + i, 1f, 0.7f), RagFolder + "Pacavra_" + i + ".asset");

            rockMat = ArtGen.Mat("TasKaya", new Color(0.27f, 0.265f, 0.27f), 0.15f);
            rockWetMat = ArtGen.Mat("TasKayaIslak", new Color(0.19f, 0.19f, 0.2f), 0.6f);
            pileMat = ArtGen.Mat("GolemTasi", new Color(0.2f, 0.2f, 0.215f), 0.2f);
            AssetDatabase.SaveAssets();
        }

        public static int RockCount { get { return rocks.Length; } }

        // ---------------- ışık ----------------

        public static void DarkLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.1f, 0.105f, 0.135f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.02f;
            RenderSettings.fogColor = new Color(0.03f, 0.03f, 0.045f);

            GameObject moon = new GameObject("Ay Isigi");
            Light l = moon.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.35f;
            l.color = new Color(0.55f, 0.65f, 1f);
            l.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
        }

        // su birikintileri yansıtacak bir şey bulsun diye odanın yansıma küpü pişirilir
        public static void BakeReflections(GameObject parent, Vector3 center, Vector3 size, string name)
        {
            GameObject go = new GameObject("Yansima Probu");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = size;
            probe.boxProjection = true;
            probe.resolution = 256;
            string path = ArtGen.Folder + "/" + name + ".exr";
            Lightmapping.BakeReflectionProbe(probe, path);
            probe.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
        }

        // ---------------- zemin ve duvar ----------------

        public static GameObject Floor(GameObject parent, float x0, float x1, float z0, float z1, string meshName)
        {
            Mesh quad = new Mesh { name = meshName };
            Vector3[] v =
            {
                new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1),
            };
            Vector2[] uv = new Vector2[4];
            for (int i = 0; i < 4; i++) uv[i] = new Vector2(v[i].x, v[i].z) / ArtGen.FloorTileMeters;
            quad.vertices = v;
            quad.uv = uv;
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            quad.RecalculateTangents();
            quad.RecalculateBounds();
            quad = ArtGen.SaveMesh(quad, ArtGen.Folder + "/" + meshName + ".asset");

            Material mat = ArtGen.Mat("TasZemin", Color.white, 0.32f);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtGen.FloorAlbedo));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtGen.FloorNormal));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);

            GameObject floor = new GameObject("Zemin");
            floor.transform.SetParent(parent.transform, false);
            floor.AddComponent<MeshFilter>().sharedMesh = quad;
            floor.AddComponent<MeshRenderer>().sharedMaterial = mat;
            floor.isStatic = true;
            return floor;
        }

        // 4 m'lik modüllerden duvar dizisi. from → to boyunca, iç yüzü `inward` yönüne bakar.
        public static void WallRun(GameObject parent, string name, Vector3 from, Vector3 to, float heightScale, int seed)
        {
            GameObject run = new GameObject(name);
            run.transform.SetParent(parent.transform, false);
            Vector3 dir = to - from;
            float length = dir.magnitude;
            dir /= length;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90f;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            float step = length / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = from + dir * (step * (i + 0.5f));
                GameObject w = Wall(run, "Duvar " + (i + 1), 1 + (seed + i) % 3, c, yaw);
                w.transform.localScale = new Vector3(step / 4f, heightScale, 1f);
            }
        }

        public static GameObject Wall(GameObject parent, string name, int variant, Vector3 pos, float yaw)
        {
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Forma/TasDuvar_" + variant + ".glb");
            GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            w.name = name;
            w.transform.SetParent(parent.transform, false);
            w.transform.localPosition = pos;
            w.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Remap(w);
            MakeStatic(w);
            return w;
        }

        // köşe: iki duvarın birleştiği yerde 0,7 m'lik taş sütun
        public static void Corner(GameObject parent, Vector3 pos, float heightScale)
        {
            GameObject w = Wall(parent, "Kose Tasi", 2, pos, 0f);
            w.transform.localScale = new Vector3(0.19f, heightScale * 1.04f, 1.02f);
        }

        // ---------------- ışık kaynakları ----------------

        // yaw: meşalenin duvardan dışarı uzandığı yön (0 = +z)
        public static void Torch(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Forma/Mesale.glb");
            GameObject t = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            t.name = "Mesale";
            t.transform.SetParent(parent.transform, false);
            t.transform.localPosition = pos;
            t.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Remap(t);

            GameObject lg = new GameObject("Mesale Isigi");
            lg.transform.SetParent(t.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.75f, 0.45f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.3f);
            l.intensity = 3.2f;
            l.range = 8f;
            // meşaleler gölge vermez: her nokta ışık 6 gölge haritası açar, 12 meşale gölge atlasını taşırıyordu
            l.shadows = LightShadows.None;
            lg.AddComponent<TorchFlicker>();
        }

        // mangallı taş sütun (Forma): köşelerde odak ışığı
        public static void BrazierPillar(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Forma/ArenaSutun.glb");
            GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            p.name = "Mangal Sutunu";
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            p.transform.localScale = Vector3.one * 0.75f;
            Remap(p);
            MakeStatic(p);
            BoxCollider c = p.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, 2f, 0f);
            c.size = new Vector3(1.8f, 4f, 1.8f);

            GameObject lg = new GameObject("Mangal Isigi");
            lg.transform.SetParent(p.transform, false);
            lg.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.25f);
            l.intensity = 3.6f;
            l.range = 10f;
            l.shadows = LightShadows.Soft;
            lg.AddComponent<TorchFlicker>();
        }

        // ---------------- su, taş, paçavra ----------------

        public static void Puddle(GameObject parent, int i, Vector3 pos, float size, float yaw)
        {
            Material stain = ArtGen.Mat("IslakLeke", new Color(0f, 0f, 0.005f, 0.38f), 0.42f, 0f, null, true);
            Material water = ArtGen.Mat("SuBirikintisi", new Color(0.05f, 0.06f, 0.075f, 0.7f), 0.98f, 0f, null, true);
            Mesh blobA = AssetDatabase.LoadAssetAtPath<Mesh>(BlobFolder + "Yama_" + (i % 4) + ".asset");
            Mesh blobB = AssetDatabase.LoadAssetAtPath<Mesh>(BlobFolder + "Yama_" + ((i + 2) % 4) + ".asset");
            Flat(parent, "Islak Leke " + i, blobB, stain, pos + Vector3.up * 0.006f, yaw + 40f, size * 1.55f, false);
            Flat(parent, "Su " + i, blobA, water, pos + Vector3.up * 0.012f, yaw, size, false);
        }

        public static void Rag(GameObject parent, int variant, Vector3 pos, float yaw, float scale, bool red)
        {
            Material mat = red
                ? ArtGen.Mat("IslakPacavraKizil", new Color(0.26f, 0.08f, 0.07f), 0.5f)
                : ArtGen.Mat("IslakPacavra", new Color(0.21f, 0.17f, 0.13f), 0.5f);
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(RagFolder + "Pacavra_" + (variant % 3) + ".asset");
            Flat(parent, "Pacavra", mesh, mat, pos + Vector3.up * 0.003f, yaw, scale, true);
        }

        public static GameObject Rock(GameObject parent, string name, int variant, Vector3 pos, float scale, float yaw, bool wet, bool collide)
        {
            return RockWith(parent, name, variant, pos, scale, yaw, wet ? rockWetMat : rockMat, collide);
        }

        // ileride golemin toplanacağı yığın: koyu taş öbeği, arada mavi yankı ışığı
        public static void GolemPile(GameObject parent, string name, Vector3 center, int seed)
        {
            GameObject pile = new GameObject(name);
            pile.transform.SetParent(parent.transform, false);
            pile.transform.localPosition = center;
            Random r = new Random(seed);
            Vector3[] spots =
            {
                new Vector3(0f, 0f, 0f), new Vector3(0.55f, 0f, 0.2f), new Vector3(-0.5f, 0f, 0.3f),
                new Vector3(0.15f, 0f, -0.55f), new Vector3(-0.35f, 0f, -0.4f), new Vector3(0.1f, 0.35f, 0.05f),
                new Vector3(0.75f, 0f, -0.35f), new Vector3(-0.8f, 0f, -0.1f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                float size = i == 5 ? 0.55f : 0.65f + (float)r.NextDouble() * 0.45f;
                RockWith(pile, "Golem Tasi " + i, (i + seed) % rocks.Length, spots[i], size, (float)r.NextDouble() * 360f, pileMat, false);
            }

            Material core = ArtGen.Mat("YankiCekirdek", new Color(0.25f, 0.5f, 0.9f), 0.6f, 0f, new Color(0.35f, 0.7f, 1.6f) * 2.2f);
            GameObject shard = RockWith(pile, "Yanki Cekirdegi", 7, new Vector3(0.05f, 0.18f, -0.1f), 0.32f, 30f, core, false);
            shard.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            GameObject lg = new GameObject("Yanki Isigi");
            lg.transform.SetParent(pile.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.4f, 0.65f, 1f);
            l.intensity = 1.3f;
            l.range = 3.4f;
        }

        // ---------------- büyük dekor ----------------

        // Forma GLB dekoru: malzemeler eşlenir, her parçaya dışbükey çarpışma eklenir
        public static GameObject Prop(GameObject parent, string name, string glb, Vector3 pos, float yaw, float scale, bool collide)
        {
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Forma/" + glb + ".glb");
            if (proto == null)
                throw new InvalidOperationException("GLB yok: " + glb);
            GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            p.name = name;
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            p.transform.localScale = Vector3.one * scale;
            Remap(p);
            MakeStatic(p);
            if (collide)
            {
                foreach (MeshFilter mf in p.GetComponentsInChildren<MeshFilter>())
                {
                    // çok ince parçalar (tahta, kıymık) yürümeyi engellemesin
                    Bounds b = mf.sharedMesh.bounds;
                    Vector3 s = Vector3.Scale(b.size, mf.transform.lossyScale);
                    if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) < 0.08f && Mathf.Max(s.x, Mathf.Max(s.y, s.z)) < 1.2f) continue;
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                }
            }
            return p;
        }

        // dikine anıt taşı ve önünde yatan taş levha
        public static void Monolith(GameObject parent, Vector3 pos, float yaw, int variant)
        {
            GameObject g = new GameObject("Dev Kaya");
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            RockMesh(g, "Ant Tasi", bigRocks[variant % 2], Vector3.zero, 2.3f, 15f, rockMat, true);
            RockMesh(g, "Levha", bigRocks[2], new Vector3(0.3f, 0f, -1.9f), 1.6f, -10f, rockWetMat, true);
            RockMesh(g, "Kirinti 1", rocks[3], new Vector3(-1.2f, 0f, -0.6f), 0.35f, 40f, rockMat, false);
            RockMesh(g, "Kirinti 2", rocks[6], new Vector3(1.4f, 0f, 0.4f), 0.28f, 120f, rockMat, false);
        }

        // kaya yığını: iri taşlar altta, birkaçı üstte, kenarlarda ufaklar
        public static void RockHeap(GameObject parent, string name, Vector3 center, float radius, int seed)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = center;
            Random r = new Random(seed);
            int baseCount = 5 + r.Next(3);
            for (int i = 0; i < baseCount; i++)
            {
                float a = (float)(i * Math.PI * 2 / baseCount + r.NextDouble() * 0.6);
                float d = radius * (0.25f + (float)r.NextDouble() * 0.5f);
                Vector3 p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                RockMesh(g, "Taban " + i, rocks[r.Next(rocks.Length)], p, radius * (0.6f + (float)r.NextDouble() * 0.35f), (float)r.NextDouble() * 360f, r.NextDouble() < 0.25 ? rockWetMat : rockMat, true);
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = new Vector3((float)(r.NextDouble() - 0.5) * radius * 0.5f, radius * (0.28f + i * 0.12f), (float)(r.NextDouble() - 0.5) * radius * 0.5f);
                RockMesh(g, "Ust " + i, rocks[r.Next(rocks.Length)], p, radius * (0.5f - i * 0.12f), (float)r.NextDouble() * 360f, rockMat, false);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = (float)(r.NextDouble() * Math.PI * 2);
                float d = radius * (0.95f + (float)r.NextDouble() * 0.6f);
                RockMesh(g, "Kirinti " + i, rocks[r.Next(rocks.Length)], new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), 0.12f + (float)r.NextDouble() * 0.2f, (float)r.NextDouble() * 360f, rockMat, false);
            }
        }

        // ---------------- yardımcılar ----------------

        private static GameObject RockMesh(GameObject parent, string name, Mesh mesh, Vector3 pos, float scale, float yaw, Material mat, bool collide)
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

        private static GameObject RockWith(GameObject parent, string name, int variant, Vector3 pos, float scale, float yaw, Material mat, bool collide)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = rocks[variant];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collide)
                go.AddComponent<MeshCollider>().convex = true;
            go.isStatic = true;
            return go;
        }

        private static GameObject Flat(GameObject parent, string name, Mesh mesh, Material mat, Vector3 pos, float yaw, float scale, bool shadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(scale, 1f, scale);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }

        // Forma GLB'lerindeki malzemeleri adına göre proje malzemeleriyle değiştirir
        // (Forma renkleri glTF'te doğrusal okunup koyulaşıyor; renkler burada belirlenir)
        private static void Remap(GameObject root)
        {
            List<KeyValuePair<string, Material>> map = new List<KeyValuePair<string, Material>>
            {
                Pair("tas_a", ArtGen.Mat("DuvarTasA", new Color(0.22f, 0.22f, 0.24f), 0.14f)),
                Pair("tas_b", ArtGen.Mat("DuvarTasB", new Color(0.17f, 0.17f, 0.19f), 0.14f)),
                Pair("tas_c", ArtGen.Mat("DuvarTasC", new Color(0.25f, 0.245f, 0.25f), 0.14f)),
                Pair("tas_koyu", ArtGen.Mat("DuvarTasB", new Color(0.17f, 0.17f, 0.19f), 0.14f)),
                Pair("tas", ArtGen.Mat("DuvarTasA", new Color(0.22f, 0.22f, 0.24f), 0.14f)),
                Pair("harc", ArtGen.Mat("Harc", new Color(0.05f, 0.05f, 0.055f), 0.05f)),
                Pair("demir", ArtGen.Mat("Demir", new Color(0.1f, 0.1f, 0.11f), 0.45f, 0.7f)),
                Pair("ahsap_koyu", ArtGen.Mat("AhsapKoyu", new Color(0.13f, 0.085f, 0.05f), 0.35f)),
                Pair("ahsap", ArtGen.Mat("Ahsap", new Color(0.26f, 0.17f, 0.1f), 0.3f)),
                Pair("bez", ArtGen.Mat("MesaleBezi", new Color(0.14f, 0.11f, 0.09f), 0.2f)),
                Pair("kor", ArtGen.Mat("Kor", new Color(0.6f, 0.2f, 0.05f), 0.3f, 0f, new Color(2.4f, 0.6f, 0.08f))),
                Pair("alev", ArtGen.Mat("Alev", new Color(1f, 0.55f, 0.15f), 0.2f, 0f, new Color(4f, 1.6f, 0.35f))),
            };
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                bool emissive = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    foreach (KeyValuePair<string, Material> kv in map)
                    {
                        if (!mats[i].name.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase)) continue;
                        mats[i] = kv.Value;
                        emissive |= kv.Key == "alev" || kv.Key == "kor";
                        break;
                    }
                }
                r.sharedMaterials = mats;
                if (emissive)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static KeyValuePair<string, Material> Pair(string k, Material m) { return new KeyValuePair<string, Material>(k, m); }

        private static void MakeStatic(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>())
                t.gameObject.isStatic = true;
        }
    }
}

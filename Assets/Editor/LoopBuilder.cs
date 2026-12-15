using System;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Oyun döngüsünün sahne parçaları (Emre, 2026-12-15): ölen ya da boss'u yenen oyuncu ışıkla köye döner.
    // Oyuncunun gövdesine ruh ışığı, savaş sahnelerinde köye dönüş, köye karşılama, Oda 2'ye boss kayası.
    // Sahneleri baştan kurmaz: kayıtlı sahnelere yalnız kendi parçasını koyar, eskisi varsa kaldırır.
    // Menü: Echoborne > Oyun döngüsünü kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.LoopBuilder.BuildBatch -quit
    public static class LoopBuilder
    {
        public const string Village = "Koy";
        private const string BossRockName = "Boss Kayasi", ArrivalName = "Karsilama";

        // lav nehrinin kıyısında, arka orta: savaş alanının (z ≤ 11) ve doğma noktalarının dışında, boss'un yerinin arkasında
        public static readonly Vector3 BossRockSpot = new Vector3(0f, -0.45f, 13.1f);

        [MenuItem("Echoborne/Oyun döngüsünü kur")]
        public static void Build()
        {
            ArenaSceneBuilder.BuildPlayerModelOnly();   // gövde prefabında ruh ışığı; üç sahnede yeniden giydirir
            foreach (string path in new[] { ArenaSceneBuilder.ScenePath, Oda2SceneBuilder.ScenePath, KoySceneBuilder.ScenePath })
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                DeathGoesHome();
                if (path == Oda2SceneBuilder.ScenePath)
                    BossRockIn();
                if (path == KoySceneBuilder.ScenePath)
                    ArrivalIn();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[LoopBuilder] oyun döngüsü kuruldu");
        }

        public static void BuildBatch()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ölen oyuncu köye döner (yalnız klavye-fare oyuncusu; bot yerinde doğar)
        internal static void DeathGoesHome()
        {
            ArenaSceneBuilder.SetField(Object.FindAnyObjectByType<PlayerController>(), "restartScene", Village);
        }

        // ---------------- köy ----------------

        internal static void ArrivalIn()
        {
            GameObject old = GameObject.Find(ArrivalName);
            if (old != null)
                Object.DestroyImmediate(old);
            SpiritRock rock = Object.FindAnyObjectByType<SpiritRock>();
            GameObject go = new GameObject(ArrivalName);
            Transform view = new GameObject("Kamera Bakisi").transform;
            view.SetParent(go.transform, false);
            // kaya ile harenin arası, hareye yakın: kaya da hare de kadrajda
            Vector3 at = Vector3.Lerp(rock.Halo.position, rock.transform.position, 0.4f);
            view.position = new Vector3(at.x, 0f, at.z);
            VillageArrival arrival = go.AddComponent<VillageArrival>();
            ArenaSceneBuilder.SetField(arrival, "rock", rock);
            ArenaSceneBuilder.SetField(arrival, "view", view);
        }

        // ---------------- Oda 2: boss kayası ----------------

        internal static void BossRockIn()
        {
            GameObject old = GameObject.Find(BossRockName);
            if (old != null)
                Object.DestroyImmediate(old);
            BossAwakening flow = Object.FindAnyObjectByType<BossAwakening>();
            StairGate gate = Object.FindAnyObjectByType<StairGate>();

            GameObject root = new GameObject(BossRockName);
            root.transform.position = BossRockSpot;

            // içteki lav akı kayası: önü odaya ve kameraya
            GameObject inner = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonKit.LavaRockPrefab), root.transform);
            inner.name = "Lav Aki Kayasi";
            inner.transform.localPosition = Vector3.zero;
            inner.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            SpiritRock rock = inner.GetComponent<SpiritRock>();
            // kaya lava gömülü durur, haresi zeminde kalsın
            Transform halo = rock.Halo;
            halo.position = new Vector3(halo.position.x, 0f, halo.position.z);

            Transform[] shell = Shell(root.transform);

            GameObject crackGo = new GameObject("Catlak Isigi");
            crackGo.transform.SetParent(root.transform, false);
            crackGo.transform.localPosition = new Vector3(0f, 2f, -1.9f);
            Light crack = crackGo.AddComponent<Light>();
            crack.type = LightType.Point;
            crack.color = new Color(1f, 0.45f, 0.14f);
            crack.intensity = 45f;
            crack.range = 9f;
            crack.shadows = LightShadows.None;

            ParticleSystem dust = Sparks(root.transform);

            GameObject touch = new GameObject("Dokunma Yeri");
            touch.transform.SetParent(root.transform, false);
            touch.transform.position = halo.position;
            Transform view = new GameObject("Kamera Bakisi").transform;
            view.SetParent(root.transform, false);
            view.position = new Vector3(halo.position.x * 0.3f, 0f, (halo.position.z + BossRockSpot.z) * 0.5f - 0.4f);   // kaya kadrajın ortasında

            BossRock br = touch.AddComponent<BossRock>();
            ArenaSceneBuilder.SetField(br, "boss", flow.Boss);
            ArenaSceneBuilder.SetField(br, "gate", gate);
            ArenaSceneBuilder.SetField(br, "rock", rock);
            ArenaSceneBuilder.SetField(br, "shell", shell);
            ArenaSceneBuilder.SetField(br, "crack", crack);
            ArenaSceneBuilder.SetField(br, "dust", dust);
            ArenaSceneBuilder.SetField(br, "view", view);
            ArenaSceneBuilder.SetField(br, "reach", 2.2f);
            ArrowBounds.BlockBossRock(root);
        }

        // kabuk: içteki kayayı saran dikine bazalt bloklar ve tepede bir kaya; çarpışmaları yok (yürünen alanın dışında)
        private static Transform[] Shell(Transform root)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LavUcurum.mat");
            Material top = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LavKaya.mat");
            // (x, z, genişlik, boy, dönüş, mesh)
            float[,] blocks =
            {
                { -0.78f, -0.72f, 2.1f, 4.1f, 20f, 0 }, { 0.82f, -0.66f, 2.0f, 3.7f, -25f, 1 }, { 0.05f, -1.12f, 1.9f, 2.6f, 4f, 2 },
                { -0.82f, 0.82f, 2.1f, 3.9f, 200f, 3 }, { 0.86f, 0.76f, 2.0f, 4.3f, 160f, 4 },
                { -1.35f, 0.02f, 1.7f, 3.1f, 90f, 1 }, { 1.38f, 0.06f, 1.7f, 3.3f, 270f, 2 },
            };
            int n = blocks.GetLength(0);
            Transform[] parts = new Transform[n + 1];
            GameObject g = new GameObject("Kabuk");
            g.transform.SetParent(root, false);
            for (int i = 0; i < n; i++)
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LavKit.Folder + "/Ucurum_" + (int)blocks[i, 5] + ".asset");
                float w = blocks[i, 2], h = blocks[i, 3];
                parts[i] = Piece(g.transform, "Parca " + i, mesh, mat, new Vector3(blocks[i, 0], 0f, blocks[i, 1]),
                    new Vector3(w / 1.1f, h / 2.2f, w / 1.1f * 0.85f), blocks[i, 4]);
            }
            Mesh cap = AssetDatabase.LoadAssetAtPath<Mesh>(LavKit.Folder + "/Kaya_3.asset");
            parts[n] = Piece(g.transform, "Tepe", cap, top, new Vector3(0.05f, 2.75f, -0.05f), new Vector3(2.3f, 2.6f, 2.1f), 40f);
            return parts;
        }

        private static Transform Piece(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, float yaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        // kırılınca saçılan kor kıvılcımı
        private static ParticleSystem Sparks(Transform root)
        {
            GameObject go = new GameObject("Kirilma Kivilcimi");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 1.8f, -0.4f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.3f), new Color(1f, 0.35f, 0.08f));
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 160) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.2f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(Color.black, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LavKivilcim.mat");
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }
    }
}

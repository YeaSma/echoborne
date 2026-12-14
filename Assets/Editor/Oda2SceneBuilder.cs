using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.EditorTools
{
    // Aşama 0, Oda 2 sahnesini (kor/lav mağarası) baştan kurar. Oyuncu, kamera ve HUD Arena 0'ınkiyle aynı.
    // Menü: Echoborne > Oda 2 sahnesini kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.Oda2SceneBuilder.BuildBatch -quit
    public static class Oda2SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Oda2.unity";

        [MenuItem("Echoborne/Oda 2 sahnesini kur")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // oyuncunun malzemeleri Arena 0'dan; burada yalnız okunur, değiştirilmez
            Material cloth = LoadMat("Oyuncu");
            Material scarf = LoadMat("KizilAtki");
            Material steel = LoadMat("Celik");

            Oda2Environment.Build();
            GameObject player = ArenaSceneBuilder.BuildPlayer(cloth, scarf, steel);
            // Oda 1'den gelen merdivenin başında, odaya bakar
            player.transform.SetPositionAndRotation(Oda2Environment.PlayerSpawn, Quaternion.Euler(0f, 90f, 0f));
            Camera cam = ArenaSceneBuilder.BuildCamera(player.transform);
            cam.backgroundColor = LavKit.FogColor;   // uzak kenarda dikiş kalmasın

            GameObject hud = new GameObject("DebugHud");
            DebugHud hudComp = hud.AddComponent<DebugHud>();
            LavKit.Set(hudComp, "player", player.GetComponent<PlayerController>());
            LavKit.Set(player.GetComponent<KeyboardMouseInput>(), "aimCamera", cam);
            BossAwakening flow = BuildEnemies();
            StairGate gate = Oda2Environment.BuildStairGate();
            ArenaSceneBuilder.SetField(gate, "spawner", flow.GetComponent<GolemSpawner>());
            ArenaSceneBuilder.SetField(gate, "boss", flow.Boss);
            ArenaSceneBuilder.SetField(gate, "hud", hudComp);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Oda2SceneBuilder] Sahne kuruldu: " + ScenePath);
        }

        // Emre, 2026-12-14: "düşman sayıları arttırılmalı, dalga dalga gelebilirler"
        internal static void SetWaves(GolemSpawner spawner)
        {
            ArenaSceneBuilder.SetField(spawner, "waves", new[] { 3, 4, 5, 6 });
            ArenaSceneBuilder.SetField(spawner, "maxAlive", 3);   // B iri ve alanı geniş
        }

        // B mobları odada doğar; boss C dağılmış taşlar hâlinde uyur, yeterince B ölünce dirilir.
        // Sahnede C bütün görünür, taşları oyun başlarken dağılır.
        private static BossAwakening BuildEnemies()
        {
            Golem mob = DungeonKit.BuildStoneGolem(DungeonKit.MobB);
            Golem bossPrefab = DungeonKit.BuildStoneGolem(DungeonKit.BossC);

            GameObject go = new GameObject("Mob Dogurucu");
            GolemSpawner spawner = go.AddComponent<GolemSpawner>();
            ArenaSceneBuilder.SetField(spawner, "prefab", mob);
            SetWaves(spawner);
            ArenaSceneBuilder.SetField(spawner, "rules.Half", Oda2Environment.HalfX);
            ArenaSceneBuilder.SetField(spawner, "rules.HalfDepth", (Oda2Environment.Back - Oda2Environment.Front) * 0.5f);
            ArenaSceneBuilder.SetField(spawner, "rules.CenterZ", (Oda2Environment.Back + Oda2Environment.Front) * 0.5f);
            ArenaSceneBuilder.SetField(spawner, "rules.WallMargin", 3.5f); // B'nin taşları lava dökülmesin
            ArenaSceneBuilder.SetField(spawner, "rules.MinOtherDistance", 4.5f);
            ArenaSceneBuilder.SetField(spawner, "rules.BodyRadius", 1f);

            // B, büyük dekorun ve C'nin yatan taşlarının üstünde doğmaz
            Vector4[] spots = Oda2Environment.CStones.OrderByDescending(c => c.z).ToArray();
            ArenaSceneBuilder.SetField(spawner, "obstacles", Oda2Environment.Obstacles
                .Concat(spots.Select(c => new Vector3(c.x, c.y, c.z * 1.2f))).ToArray());

            GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab.gameObject);
            boss.name = "Boss C";
            boss.transform.SetPositionAndRotation(Oda2Environment.BossSpot, Quaternion.Euler(0f, 180f, 0f));
            Golem golem = boss.GetComponent<Golem>();
            ArenaSceneBuilder.SetField(golem, "startAsleep", true);
            ArenaSceneBuilder.SetField(golem, "scatter", spots.Select(c => new Vector3(c.x, c.y, c.w)).ToArray());

            BossAwakening flow = go.AddComponent<BossAwakening>();
            ArenaSceneBuilder.SetField(flow, "spawner", spawner);
            ArenaSceneBuilder.SetField(flow, "boss", golem);
            return flow;
        }

        // Yalnız A, B ve C'nin prefabları, sahneye dokunmadan: can, dönüş ya da saldırı ayarı değişince bu yeter
        [MenuItem("Echoborne/Düşman prefablarını kur")]
        public static void BuildEnemyPrefabs()
        {
            DungeonKit.BuildStoneGolem(DungeonKit.GolemA);
            DungeonKit.BuildStoneGolem(DungeonKit.MobB);
            DungeonKit.BuildStoneGolem(DungeonKit.BossC);
            AssetDatabase.SaveAssets();
        }

        public static void BuildEnemyPrefabsBatch() { RunBatch(BuildEnemyPrefabs); }

        // batch modda çağrılır: hata olursa Unity 1 koduyla kapanır
        public static void BuildBatch() { RunBatch(Build); }

        private static void RunBatch(Action build)
        {
            try
            {
                build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static Material LoadMat(string name)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/" + name + ".mat");
            if (m == null)
                throw new InvalidOperationException("Malzeme yok: " + name + " (önce Arena sahnesi kurulmalı)");
            return m;
        }

        // Arena listede başta kalır, Oda 2 sona eklenir
        private static void AddToBuild(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes)
                if (s.path == path) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

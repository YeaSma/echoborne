using System;
using System.Collections.Generic;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.EditorTools
{
    // Köy sahnesini baştan kurar. Oyuncu, kamera ve HUD öbür odalarınkiyle aynı.
    // Menü: Echoborne > Köy sahnesini kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.KoySceneBuilder.BuildBatch -quit
    public static class KoySceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Koy.unity";

        // akı kayaları ve köylü prefablarıyla birlikte
        [MenuItem("Echoborne/Köy sahnesini kur")]
        public static void Build()
        {
            DungeonKit.BuildSpiritRocks();
            DungeonKit.BuildVillagers();
            BuildScene();
        }

        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            KoyEnvironment.Build();

            // oyuncu harede, kayanın önünde başlar
            GameObject player = ArenaSceneBuilder.BuildPlayer();
            Vector3 halo = UnityEngine.Object.FindAnyObjectByType<SpiritRock>().Halo.position;
            player.transform.SetPositionAndRotation(halo, Quaternion.Euler(0f, 160f, 0f));
            Camera cam = ArenaSceneBuilder.BuildCamera(player.transform);
            cam.backgroundColor = KoyEnvironment.Haze;

            DebugHud hud = new GameObject("DebugHud").AddComponent<DebugHud>();
            ArenaSceneBuilder.SetField(hud, "player", player.GetComponent<PlayerController>());
            ArenaSceneBuilder.SetField(player.GetComponent<KeyboardMouseInput>(), "aimCamera", cam);
            LoopBuilder.ArrivalIn();   // ölümden ve boss'tan sonra karşılama

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddLast(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[KoySceneBuilder] Sahne kuruldu: " + ScenePath);
        }

        // build listesinin sonuna; listede varsa yeri değişmez
        private static void AddLast(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path))
                return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // batch modda çağrılır: hata olursa Unity 1 koduyla kapanır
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
    }
}

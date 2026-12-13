using System;
using System.Collections.Generic;
using System.IO;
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
            // Oda 1'den gelen tünelin ağzında, odaya bakar
            player.transform.SetPositionAndRotation(Oda2Environment.PlayerSpawn, Quaternion.Euler(0f, 90f, 0f));
            Camera cam = ArenaSceneBuilder.BuildCamera(player.transform);
            cam.backgroundColor = LavKit.FogColor;   // uzak kenarda dikiş kalmasın

            GameObject hud = new GameObject("DebugHud");
            DebugHud hudComp = hud.AddComponent<DebugHud>();
            LavKit.Set(hudComp, "player", player.GetComponent<PlayerController>());
            LavKit.Set(player.GetComponent<KeyboardMouseInput>(), "aimCamera", cam);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Oda2SceneBuilder] Sahne kuruldu: " + ScenePath);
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

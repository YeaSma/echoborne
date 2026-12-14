using System;
using UnityEditor;
using UnityEngine;

namespace Echoborne.EditorTools
{
    // Golem prefablarını (A, B, C ve iki yedek golem) yeniden kurar: beyin bileşeni değişince sahnelere dokunmadan bu yeter.
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.GolemBrainEditor.RebuildGolemsBatch -quit
    public static class GolemBrainEditor
    {
        [MenuItem("Echoborne/Golem prefablarını kur (beyin dahil)")]
        public static void RebuildGolems()
        {
            // eski mavi golem (Golem.prefab) yalnız Arena kurucusunun içinde kurulabiliyor; o sahne kurulurken yenilenir
            DungeonKit.BuildGolemKorPrefab();
            Oda2SceneBuilder.BuildEnemyPrefabs();
            AssetDatabase.SaveAssets();
        }

        public static void RebuildGolemsBatch()
        {
            try
            {
                RebuildGolems();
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

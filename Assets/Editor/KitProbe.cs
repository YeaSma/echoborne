using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Echoborne.EditorTools
{
    // Model parçalarının ölçülerini loglar: modüler kiti doğru ızgarayla yerleştirmek için.
    // Batch: -executeMethod Echoborne.EditorTools.KitProbe.ProbeBatch
    public static class KitProbe
    {
        private static readonly string[] Paths =
        {
            "Assets/Art/KayKit/Dungeon/wall.fbx",
            "Assets/Art/KayKit/Dungeon/wall_corner.fbx",
            "Assets/Art/KayKit/Dungeon/wall_half.fbx",
            "Assets/Art/KayKit/Dungeon/wall_arched.fbx",
            "Assets/Art/KayKit/Dungeon/wall_gated.fbx",
            "Assets/Art/KayKit/Dungeon/wall_doorway.fbx",
            "Assets/Art/KayKit/Dungeon/wall_pillar.fbx",
            "Assets/Art/KayKit/Dungeon/floor_tile_large.fbx",
            "Assets/Art/KayKit/Dungeon/floor_tile_small.fbx",
            "Assets/Art/KayKit/Dungeon/floor_foundation_allsides.fbx",
            "Assets/Art/KayKit/Dungeon/pillar.fbx",
            "Assets/Art/KayKit/Dungeon/pillar_decorated.fbx",
            "Assets/Art/KayKit/Dungeon/torch_mounted.fbx",
            "Assets/Art/KayKit/Dungeon/banner_patternA_red.fbx",
            "Assets/Art/KayKit/Dungeon/rubble_large.fbx",
            "Assets/Art/KayKit/Dungeon/barrel_large.fbx",
            "Assets/Art/Forma/ArenaSutun.glb",
        };

        public static void ProbeBatch()
        {
            try
            {
                AssetDatabase.Refresh();
                StringBuilder sb = new StringBuilder("[KitProbe]\n");
                foreach (string path in Paths)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        sb.AppendLine(path + " : YÜKLENEMEDİ");
                        continue;
                    }
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    Bounds b = new Bounds(go.transform.position, Vector3.zero);
                    bool any = false;
                    int mats = 0;
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                    {
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                        mats += r.sharedMaterials.Length;
                    }
                    sb.AppendLine(string.Format("{0} : min {1} max {2} size {3} renderer-malzeme {4} kok-olcek {5} kok-donus {6}",
                        System.IO.Path.GetFileName(path), V(b.min), V(b.max), V(b.size), mats, V(go.transform.localScale), V(go.transform.eulerAngles)));
                    UnityEngine.Object.DestroyImmediate(go);
                }
                Debug.Log(sb.ToString());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static string V(Vector3 v) { return string.Format("({0:0.###}, {1:0.###}, {2:0.###})", v.x, v.y, v.z); }
    }
}

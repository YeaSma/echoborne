using System;
using System.Collections.Generic;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Ana menü sahnesini baştan kurar: karanlıkta ıslak taş zemin, ortada ruh ışığıyla akı kayası, dibinde kırıklar,
    // arkada sise gömülü dev taşlar. Arayüz koddan gelir (MainMenu). Sahne build listesinde 0. sırada, Arena 1'de.
    // Var olan varlıkları yalnız okur (zemin meshi, kaya meshleri, malzemeler, Arena'nın volume'u); yenisini üretmez.
    // Menü: Echoborne > Ana menüyü kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.MenuSceneBuilder.BuildBatch -quit
    public static class MenuSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/AnaMenu.unity";
        private const string Generated = "Assets/Art/Generated/", Materials = "Assets/Art/Materials/";

        [MenuItem("Echoborne/Ana menüyü kur")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            DungeonKit.DarkLighting();
            Object.FindAnyObjectByType<Light>().intensity = 0.2f;   // ay ışığı kısık: zemin sise gömülsün, kaya öne çıksın
            GameObject root = new GameObject("Menu Dunyasi");

            GameObject floor = new GameObject("Zemin");
            floor.transform.SetParent(root.transform, false);
            floor.AddComponent<MeshFilter>().sharedMesh = Load<Mesh>(Generated + "ArenaZemin.asset");
            floor.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>(Materials + "TasZemin.mat");
            floor.isStatic = true;

            GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(DungeonKit.SpiritRockPrefab), root.transform);
            rock.name = "Aki Kayasi";
            rock.transform.localPosition = Vector3.zero;
            rock.transform.localRotation = Quaternion.Euler(0f, 200f, 0f);   // yüzü kameraya, haresi önünde
            Rubble(root);
            BackStones(root);

            // arkadan soğuk bir ışık: kaya karanlıktan ayrılsın
            Light back = new GameObject("Arka Isik").AddComponent<Light>();
            back.transform.SetParent(root.transform, false);
            back.transform.localPosition = new Vector3(0.4f, 3.4f, 3.2f);
            back.type = LightType.Point;
            back.color = new Color(0.55f, 0.8f, 1f);
            back.intensity = 6f;
            back.range = 9f;
            back.shadows = LightShadows.None;

            Camera cam = BuildCamera();
            Volume volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Load<VolumeProfile>("Assets/Settings/ArenaVolume.asset");

            MainMenu menu = new GameObject("Ana Menu").AddComponent<MainMenu>();
            ArenaSceneBuilder.SetField(menu, "view", cam);
            ArenaSceneBuilder.SetField(menu, "pivot", rock.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            OrderBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuSceneBuilder] Sahne kuruldu: " + ScenePath);
        }

        // build listesi: 0 ana menü, 1 Arena, sonra öbürleri eski sırasıyla (Oda 2, köy)
        public static void OrderBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            EditorBuildSettingsScene arena = scenes.Find(s => s.path == ArenaSceneBuilder.ScenePath);
            scenes.RemoveAll(s => s.path == ScenePath || s.path == ArenaSceneBuilder.ScenePath);
            if (arena != null)
                scenes.Insert(0, arena);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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

        // ---------------- parçalar ----------------

        // kamera soldan bakar: kaya ekranın sağ üçte birinde, sol yan menüye kalır
        private static Camera BuildCamera()
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            go.AddComponent<AudioListener>();
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData urp =
                go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            Vector3 at = new Vector3(-0.6f, 2.3f, -10.5f), look = new Vector3(-2.6f, 1.8f, 0f);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at, Vector3.up));
            return cam;
        }

        // kayanın dibinde kırıklar, önde dağınık taşlar
        private static void Rubble(GameObject root)
        {
            Material stone = Load<Material>(Materials + "TasKaya.mat"), wet = Load<Material>(Materials + "TasKayaIslak.mat");
            GameObject g = new GameObject("Kaya Dibi");
            g.transform.SetParent(root.transform, false);
            Random r = new Random(23);
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(-30f, 210f, i / 11f) * Mathf.Deg2Rad, d = 2f + (float)r.NextDouble() * 0.7f;
                Piece(g, "Kirik " + i, Load<Mesh>(Generated + "Kaya/Kaya_" + (i % 10) + ".asset"), i % 3 == 0 ? wet : stone,
                    new Vector3(Mathf.Cos(a) * d, -0.05f, -Mathf.Sin(a) * d), 0.35f + (float)r.NextDouble() * 0.5f, (float)r.NextDouble() * 360f);
            }
            Vector3[] loose = { new Vector3(-4.6f, 0f, -3.4f), new Vector3(3.9f, 0f, -4.2f), new Vector3(-6.8f, 0f, 1.2f), new Vector3(5.6f, 0f, 1.6f), new Vector3(-2.2f, 0f, -6.2f) };
            for (int i = 0; i < loose.Length; i++)
                Piece(g, "Tas " + i, Load<Mesh>(Generated + "Kaya/Kaya_" + ((i * 3 + 1) % 10) + ".asset"), wet,
                    loose[i] + Vector3.down * 0.08f, 0.5f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 360f);
        }

        // arkada sise gömülü dikine dev taşlar
        private static void BackStones(GameObject root)
        {
            Material stone = Load<Material>(Materials + "TasKaya.mat");
            GameObject g = new GameObject("Dev Taslar");
            g.transform.SetParent(root.transform, false);
            Piece(g, "Dev 0", Load<Mesh>(Generated + "Kaya/KayaDev_0.asset"), stone, new Vector3(-7.5f, -0.2f, 9f), 5.5f, 30f);
            Piece(g, "Dev 1", Load<Mesh>(Generated + "Kaya/KayaDev_1.asset"), stone, new Vector3(6.5f, -0.2f, 10.5f), 6.5f, 200f);
            Piece(g, "Dev 2", Load<Mesh>(Generated + "Kaya/KayaDev_0.asset"), stone, new Vector3(13f, -0.2f, 6f), 4.5f, 120f);
            Piece(g, "Levha", Load<Mesh>(Generated + "Kaya/KayaLevha.asset"), stone, new Vector3(-11f, -0.1f, 3.5f), 4f, 70f);
        }

        private static void Piece(GameObject parent, string name, Mesh mesh, Material mat, Vector3 pos, float scale, float yaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        private static T Load<T>(string path) where T : Object
        {
            T a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
                throw new InvalidOperationException("Varlık yok: " + path);
            return a;
        }
    }
}

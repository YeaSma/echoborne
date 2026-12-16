using System;
using System.IO;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echoborne.EditorTools
{
    // Graybox arena sahnesini baştan kurar. Elle düzenleme yerine bu script yeniden çalıştırılır.
    // Menü: Echoborne > Arena sahnesini kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.ArenaSceneBuilder.BuildBatch -quit
    public static class ArenaSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Arena.unity";
        private const string MaterialFolder = "Assets/Art/Materials";

        [MenuItem("Echoborne/Arena sahnesini kur")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // zemin, duvarlar, dekor, ışık, sis ve post-process
            ArenaEnvironment.Build();
            GameObject player = BuildPlayer();
            BuildGolemSpawner();
            Camera cam = BuildCamera(player.transform);

            GameObject hud = new GameObject("DebugHud");
            DebugHud hudComp = hud.AddComponent<DebugHud>();
            SetField(hudComp, "player", player.GetComponent<PlayerController>());
            WireExit();

            SetField(player.GetComponent<KeyboardMouseInput>(), "aimCamera", cam);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            KeepFirstInBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArenaSceneBuilder] Sahne kuruldu: " + ScenePath);
        }

        // Arena oyunun ilk odasıdır: listede ana menüden hemen sonra (menü yoksa başta); öbür sahneler (Oda 2, köy) korunur
        private static void KeepFirstInBuild(string path)
        {
            System.Collections.Generic.List<EditorBuildSettingsScene> scenes =
                new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            int at = scenes.Count > 0 && scenes[0].path == MenuSceneBuilder.ScenePath ? 1 : 0;
            scenes.Insert(at, new EditorBuildSettingsScene(path, true));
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

        // ---------------- parçalar ----------------

        internal static GameObject BuildPlayer()
        {
            GameObject player = new GameObject("Oyuncu");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0f, -6f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            Damageable dmg = player.AddComponent<Damageable>();
            SetField(dmg, "team", Team.Player);
            SetField(dmg, "maxHealth", 100f);

            player.AddComponent<KeyboardMouseInput>();
            PlayerWeapons weapons = player.AddComponent<PlayerWeapons>();
            player.AddComponent<PlayerController>();

            GameObject swordGo = new GameObject("Yadigar Kilic");
            swordGo.transform.SetParent(player.transform, false);
            SwordWeapon sword = swordGo.AddComponent<SwordWeapon>();
            SetField(sword, "displayName", "Yadigâr kılıç");

            SerializedObject so = new SerializedObject(weapons);
            SerializedProperty list = so.FindProperty("weapons");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = sword;
            so.ApplyModifiedPropertiesWithoutUndo();

            DungeonKit.DressPlayer(player);
            return player;
        }

        // Yalnız oyuncunun görünüşü ve silahları: kayıtlı üç sahnede gövdeyi, kılıcı, yayı ve sandıktaki yayı yeniler, gerisine dokunmaz.
        // Köy de içinde: yay bir kez alındıysa köyde de elde gelir (RunProgress.HasBow).
        [MenuItem("Echoborne/Oyuncu modelini kur")]
        public static void BuildPlayerModelOnly()
        {
            DungeonKit.BuildArrowPrefab();
            DungeonKit.BuildPlayerBodyPrefab();
            foreach (string path in new[] { ScenePath, Oda2SceneBuilder.ScenePath, KoySceneBuilder.ScenePath })
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                DungeonKit.DressPlayer(UnityEngine.Object.FindAnyObjectByType<PlayerController>().gameObject);
                RoomExit exit = UnityEngine.Object.FindAnyObjectByType<RoomExit>();
                if (exit != null)
                    DungeonKit.ChestBow(exit);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        // çıkış doğurucuyu dinler (son dalga), yönergeyi ekrana yazar
        private static void WireExit()
        {
            RoomExit exit = UnityEngine.Object.FindAnyObjectByType<RoomExit>();
            SetField(exit, "spawner", UnityEngine.Object.FindAnyObjectByType<GolemSpawner>());
            SetField(exit, "hud", UnityEngine.Object.FindAnyObjectByType<DebugHud>());
        }

        // Yalnız çıkış: kayıtlı sahnedeki sağ duvarı açar, kapıyı, merdiveni ve sandığı yeniden kurar; gerisine dokunmaz
        [MenuItem("Echoborne/Oda 1 çıkışını kur")]
        public static void BuildExitOnly()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DungeonKit.RoomExitDecor(GameObject.Find("Arena"), ArenaEnvironment.Half);
            SetField(UnityEngine.Object.FindAnyObjectByType<GolemSpawner>(), "obstacles", SpawnObstacles());
            WireExit();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        // Yalnız talim mankenleri: kayıtlı Arena'dan siler, doğma alanındaki yerlerini açar; gerisine dokunmaz.
        // Emre, 2026-12-15: "şu talim mankenleri neden hâlâ duruyor". Bileşen eğitim ve testler için kalır, testler mankeni kendisi kurar.
        [MenuItem("Echoborne/Talim mankenlerini kaldır")]
        public static void RemoveDummiesOnly()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (TrainingDummy d in UnityEngine.Object.FindObjectsByType<TrainingDummy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(d.gameObject);
            SetField(UnityEngine.Object.FindAnyObjectByType<GolemSpawner>(), "obstacles", SpawnObstacles());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void RemoveDummiesBatch()
        {
            try
            {
                RemoveDummiesOnly();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static Vector3[] SpawnObstacles()
        {
            return (Vector3[])ArenaEnvironment.Obstacles.Clone();
        }

        // golem prefabını taştan kurar, doğurucuya verir; büyük dekor doğma alanı dışında
        private static void BuildGolemSpawner()
        {
            DungeonKit.BuildGolemPrefab();    // eski golemler yedek
            DungeonKit.BuildGolemKorPrefab();
            Golem prefab = DungeonKit.BuildStoneGolem(DungeonKit.GolemA);
            GameObject go = new GameObject("Golem Dogurucu");
            GolemSpawner spawner = go.AddComponent<GolemSpawner>();
            SetField(spawner, "prefab", prefab);
            SetWaves(spawner);
            SetField(spawner, "obstacles", SpawnObstacles());
        }

        internal static void SetWaves(GolemSpawner spawner)
        {
            SetField(spawner, "waves", new[] { 3, 4, 5 });
            SetField(spawner, "maxAlive", 4);
        }

        internal static Camera BuildCamera(Transform player)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.045f); // sis rengi: uzak kenarda dikiş kalmasın
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            go.AddComponent<AudioListener>();
            // bloom, renk ayarı ve vinyet için post-process açık
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData urp =
                go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            CameraRig rig = go.AddComponent<CameraRig>();
            SetField(rig, "target", player);
            // sahnede de doğru açıdan görünsün
            go.transform.SetPositionAndRotation(player.position + new Vector3(0f, 10f, -12f), Quaternion.Euler(40f, 0f, 0f));
            return cam;
        }

        // ---------------- yardımcılar ----------------

        internal static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.25f, Color? emission = null)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = MaterialFolder + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    throw new InvalidOperationException("URP Lit shader bulunamadı.");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // private [SerializeField] alanlara Editor'dan değer yazar
        internal static void SetField(UnityEngine.Object target, string field, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
                throw new InvalidOperationException(target.GetType().Name + "." + field + " bulunamadı.");

            switch (value)
            {
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                case Color c: p.colorValue = c; break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                case Renderer[] rs:
                    p.arraySize = rs.Length;
                    for (int k = 0; k < rs.Length; k++)
                        p.GetArrayElementAtIndex(k).objectReferenceValue = rs[k];
                    break;
                case Transform[] ts:
                    p.arraySize = ts.Length;
                    for (int k = 0; k < ts.Length; k++)
                        p.GetArrayElementAtIndex(k).objectReferenceValue = ts[k];
                    break;
                case float[] fs:
                    p.arraySize = fs.Length;
                    for (int k = 0; k < fs.Length; k++)
                        p.GetArrayElementAtIndex(k).floatValue = fs[k];
                    break;
                case int[] ns:
                    p.arraySize = ns.Length;
                    for (int k = 0; k < ns.Length; k++)
                        p.GetArrayElementAtIndex(k).intValue = ns[k];
                    break;
                case Vector3[] vs:
                    p.arraySize = vs.Length;
                    for (int k = 0; k < vs.Length; k++)
                        p.GetArrayElementAtIndex(k).vector3Value = vs[k];
                    break;
                default:
                    throw new ArgumentException("Desteklenmeyen tür: " + value.GetType().Name);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

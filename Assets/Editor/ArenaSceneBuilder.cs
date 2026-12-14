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

            Material cloth = Mat("Oyuncu", new Color(0.28f, 0.33f, 0.30f));
            Material scarf = Mat("KizilAtki", new Color(0.62f, 0.12f, 0.10f));
            Material steel = Mat("Celik", new Color(0.78f, 0.80f, 0.84f), 0.85f, 0.75f);
            Material dummyMat = Mat("Manken", new Color(0.55f, 0.42f, 0.26f));

            // zemin, duvarlar, dekor, ışık, sis ve post-process
            ArenaEnvironment.Build();
            GameObject player = BuildPlayer(cloth, scarf, steel);
            BuildDummy("Manken A", new Vector3(-2.5f, 0f, 3f), dummyMat);
            BuildDummy("Manken B", new Vector3(3.5f, 0f, 6f), dummyMat);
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

        // Arena listede başta olur; listedeki öbür sahneler (Oda 2 gibi) korunur
        private static void KeepFirstInBuild(string path)
        {
            System.Collections.Generic.List<EditorBuildSettingsScene> scenes =
                new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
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

        internal static GameObject BuildPlayer(Material cloth, Material scarf, Material steel)
        {
            GameObject player = new GameObject("Oyuncu");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0f, -6f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            // görünüş: gövde, kapüşon, atkı; yüz yönünü belli eden atkı ucu
            GameObject visual = new GameObject("Gorunus");
            visual.transform.SetParent(player.transform, false);
            Part(visual, PrimitiveType.Capsule, "Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.8f, 0.75f), cloth);
            Part(visual, PrimitiveType.Sphere, "Kapusun", new Vector3(0f, 1.72f, -0.02f), new Vector3(0.62f, 0.58f, 0.66f), cloth);
            Part(visual, PrimitiveType.Cube, "Atki", new Vector3(0f, 1.38f, 0f), new Vector3(0.7f, 0.14f, 0.7f), scarf);
            Part(visual, PrimitiveType.Cube, "Atki Ucu", new Vector3(0.18f, 1.2f, -0.38f), new Vector3(0.16f, 0.4f, 0.06f), scarf);

            Damageable dmg = player.AddComponent<Damageable>();
            SetField(dmg, "team", Team.Player);
            SetField(dmg, "maxHealth", 100f);

            player.AddComponent<KeyboardMouseInput>();
            PlayerWeapons weapons = player.AddComponent<PlayerWeapons>();
            player.AddComponent<PlayerController>();

            // yadigâr kılıç: döndürme ekseni oyuncunun ortasında, bıçak öne doğru
            GameObject swordGo = new GameObject("Yadigar Kilic");
            swordGo.transform.SetParent(player.transform, false);
            SwordWeapon sword = swordGo.AddComponent<SwordWeapon>();

            GameObject swordVisual = new GameObject("Gorunus");
            swordVisual.transform.SetParent(swordGo.transform, false);
            GameObject pivot = new GameObject("Savurma Ekseni");
            pivot.transform.SetParent(swordVisual.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Part(pivot, PrimitiveType.Cube, "Kabza", new Vector3(0.38f, 0f, 0.25f), new Vector3(0.07f, 0.07f, 0.22f), cloth);
            Part(pivot, PrimitiveType.Cube, "Siper", new Vector3(0.38f, 0f, 0.38f), new Vector3(0.28f, 0.05f, 0.05f), steel);
            Part(pivot, PrimitiveType.Cube, "Bicak", new Vector3(0.38f, 0f, 0.95f), new Vector3(0.09f, 0.025f, 1.1f), steel);

            SetField(sword, "displayName", "Yadigâr kılıç");
            SetField(sword, "visual", swordVisual);
            SetField(sword, "swingPivot", pivot.transform);

            SerializedObject so = new SerializedObject(weapons);
            SerializedProperty list = so.FindProperty("weapons");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = sword;
            so.ApplyModifiedPropertiesWithoutUndo();

            // oyuncunun kendi görsellerinin collider'ı yok; çarpışmayı CharacterController yapar
            SetField(dmg, "flashRenderers", visual.GetComponentsInChildren<Renderer>());
            return player;
        }

        private static void BuildDummy(string name, Vector3 position, Material mat)
        {
            GameObject dummy = new GameObject(name);
            dummy.transform.position = position;
            CapsuleCollider col = dummy.AddComponent<CapsuleCollider>();
            col.height = 1.9f;
            col.radius = 0.45f;
            col.center = new Vector3(0f, 0.95f, 0f);

            GameObject wobble = new GameObject("Sallanan");
            wobble.transform.SetParent(dummy.transform, false);
            Part(wobble, PrimitiveType.Cylinder, "Direk", new Vector3(0f, 0.6f, 0f), new Vector3(0.12f, 0.6f, 0.12f), mat);
            Part(wobble, PrimitiveType.Capsule, "Govde", new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.5f, 0.55f), mat);
            Part(wobble, PrimitiveType.Sphere, "Bas", new Vector3(0f, 1.95f, 0f), new Vector3(0.42f, 0.42f, 0.42f), mat);
            Part(wobble, PrimitiveType.Cube, "Kol", new Vector3(0f, 1.45f, 0f), new Vector3(1.3f, 0.12f, 0.12f), mat);

            Damageable dmg = dummy.AddComponent<Damageable>();
            SetField(dmg, "team", Team.Enemy);
            SetField(dmg, "maxHealth", 60f);
            SetField(dmg, "flashRenderers", wobble.GetComponentsInChildren<Renderer>());

            TrainingDummy td = dummy.AddComponent<TrainingDummy>();
            SetField(td, "wobbleRoot", wobble.transform);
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

        private static Vector3[] SpawnObstacles()
        {
            Vector3[] obstacles = new Vector3[ArenaEnvironment.Obstacles.Length + 2];
            ArenaEnvironment.Obstacles.CopyTo(obstacles, 0);
            obstacles[obstacles.Length - 2] = new Vector3(-2.5f, 3f, 1f);  // Manken A
            obstacles[obstacles.Length - 1] = new Vector3(3.5f, 6f, 1f);   // Manken B
            return obstacles;
        }

        // golem prefabını taştan kurar, doğurucuya verir; büyük dekor ve mankenler doğma alanı dışında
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

        // yalnız görsel parça: collider'ı silinir
        private static GameObject Part(GameObject parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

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

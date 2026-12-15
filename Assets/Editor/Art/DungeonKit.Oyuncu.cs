using System;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Oyuncunun gövdesi ve yadigâr kılıç (Meshy). Oyuncu.glb, araclar/birlestir.py ile tek iskelet + bütün klipler olarak
    // üretilir; sağ eldeki KilicYuva ve sol eldeki YayYuva düğümleri silahların yerini, yönünü ve boyunu taşır.
    public static partial class DungeonKit
    {
        public const string PlayerBodyPrefabPath = "Assets/Prefabs/OyuncuGovde.prefab";
        private const string PlayerModel = "Assets/Art/Meshy/Oyuncu.glb";
        private const string SwordModel = "Assets/Art/Meshy/Kilic.glb";
        private const float PlayerHeight = 1.8f;
        private static readonly Color SpiritGlow = new Color(0.55f, 0.85f, 1f);

        // klip zamanları Oyuncu.glb'deki kırpılmış klipler içindir; vuruş 0,13 sn'de geçer (hasar tuşa basınca verilir)
        private static readonly SwingTiming[] PlayerSwings =
        {
            new SwingTiming { ClipStart = 0.17f, ClipStrikeEnd = 0.42f, ClipEnd = 0.60f, Strike = 0.13f, Recover = 0.27f },
            new SwingTiming { ClipStart = 0.30f, ClipStrikeEnd = 0.56f, ClipEnd = 0.76f, Strike = 0.13f, Recover = 0.27f },
            new SwingTiming { ClipStart = 0.17f, ClipStrikeEnd = 0.46f, ClipEnd = 0.80f, Strike = 0.15f, Recover = 0.40f },
        };

        // germe hızlı oynar, ok klibin 0,48'inde çıkar; süre iki atış arasına sığar
        private static readonly SwingTiming BowShot = new SwingTiming { ClipStart = 0.12f, ClipStrikeEnd = 0.48f, ClipEnd = 0.95f, Strike = 0.12f, Recover = 0.33f };

        public static GameObject BuildPlayerBodyPrefab()
        {
            UseLegacyClips(PlayerModel);
            GameObject root = new GameObject("Gorunus");

            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(Load(PlayerModel), root.transform);
            body.name = "Govde";
            SkinnedMeshRenderer skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null)
                throw new InvalidOperationException(PlayerModel + " iskeletli değil.");
            float k = PlayerHeight / skin.sharedMesh.bounds.size.y;   // skin.bounds bol ölçer
            body.transform.localScale = Vector3.one * k;
            body.transform.localPosition = Vector3.zero;
            skin.sharedMaterial = SpiritMat("OyuncuGovde", PlayerModel, 0.15f, 0f, 1.1f);
            // her pozu içine alan sabit kutu: yuvarlanırken kaybolmasın, her karede yeniden ölçülmesin (pahalı)
            skin.updateWhenOffscreen = false;
            skin.localBounds = new Bounds(skin.sharedMesh.bounds.center, Vector3.one * 2.4f);

            // ruh kolunun ışığı: oda karanlık, kamera uzak; omuzları ve çevresini aydınlatır ki oyuncu zeminde kaybolmasın
            GameObject glowGo = new GameObject("Ruh Isigi");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0.2f, 2.5f, 0.2f);
            Light glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.78f, 0.9f, 1f);
            glow.intensity = 5f;
            glow.range = 4.5f;
            glow.shadows = LightShadows.None;

            Transform[] bones = body.GetComponentsInChildren<Transform>(true);
            Func<string, Transform> bone = name => bones.First(t => t.name == name || t.name.EndsWith(":" + name) || t.name.EndsWith("_" + name));

            GameObject sword = InHand(bone("KilicYuva"), "Kilic", SwordModel, SpiritMat("YadigarKilic", SwordModel, 0.45f, 0.35f, 2f));
            GameObject bow = InHand(bone("YayYuva"), "Yay", BowModel, SpiritMat("RuhYayi", BowModel, 0.35f, 0.1f, 2.4f));

            Animation anim = body.GetComponentInChildren<Animation>();
            if (anim == null)
                throw new InvalidOperationException(PlayerModel + " içinde legacy Animation yok.");

            int clips = anim.GetClipCount();

            PlayerBody view = root.AddComponent<PlayerBody>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("anim").objectReferenceValue = anim;
            so.FindProperty("trail").objectReferenceValue = Trail(root, sword);
            so.FindProperty("bow").objectReferenceValue = Strung(bow, bone("RightHandMiddle1"));
            SerializedProperty swings = so.FindProperty("swings");
            swings.arraySize = PlayerSwings.Length;
            for (int i = 0; i < PlayerSwings.Length; i++)
                Write(swings.GetArrayElementAtIndex(i), PlayerSwings[i]);
            Write(so.FindProperty("shot"), BowShot);
            so.ApplyModifiedPropertiesWithoutUndo();
            ArenaSceneBuilder.SetField(view, "spine", new[] { bone("Spine"), bone("Spine1"), bone("Spine2") });
            ArmGlow(root, bone("KilicYuva").parent);   // ruh kolu kılıcı tutan koldur

            Directory.CreateDirectory(Path.GetDirectoryName(PlayerBodyPrefabPath));
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, PlayerBodyPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[OLCUM] oyuncu ölçek " + k + ", klip " + clips);
            return asset;
        }

        private static void Write(SerializedProperty p, SwingTiming t)
        {
            p.FindPropertyRelative("ClipStart").floatValue = t.ClipStart;
            p.FindPropertyRelative("ClipStrikeEnd").floatValue = t.ClipStrikeEnd;
            p.FindPropertyRelative("ClipEnd").floatValue = t.ClipEnd;
            p.FindPropertyRelative("Strike").floatValue = t.Strike;
            p.FindPropertyRelative("Recover").floatValue = t.Recover;
        }

        private static GameObject InHand(Transform socket, string name, string path, Material mat)
        {
            GameObject weapon = (GameObject)PrefabUtility.InstantiatePrefab(Load(path), socket);
            weapon.name = name;
            weapon.transform.localPosition = Vector3.zero;
            weapon.transform.localRotation = Quaternion.identity;
            weapon.transform.localScale = Vector3.one;
            foreach (Renderer r in weapon.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = mat;
            return weapon;
        }

        // sahnedeki oyuncuya gövdeyi giydirir, silahların görüntüsünü eldeki modellere bağlar; eskisi varsa kaldırır
        public static void DressPlayer(GameObject player)
        {
            SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>(true);
            foreach (Transform parent in new[] { player.transform, sword.transform })
            {
                Transform old = parent.Find("Gorunus");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerBodyPrefabPath);
            if (prefab == null)
                prefab = BuildPlayerBodyPrefab();
            GameObject view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform);
            view.name = "Gorunus";
            view.transform.SetAsFirstSibling();

            Transform model = view.GetComponentsInChildren<Transform>(true).First(t => t.name == "Kilic");
            ArenaSceneBuilder.SetField(sword, "visual", model.gameObject);
            ReadyBow(player, view);
            Damageable dmg = player.GetComponent<Damageable>();
            ArenaSceneBuilder.SetField(dmg, "flashRenderers", new Renderer[] { view.GetComponentInChildren<SkinnedMeshRenderer>() });
            ArenaSceneBuilder.SetField(dmg, "flashColor", new Color(3.2f, 1.3f, 1.1f));   // dokulu yüzeyde beyaz görünmez
        }

        private static GameObject Load(string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
                throw new InvalidOperationException(path + " içe aktarılamadı.");
            return model;
        }

        // ruh kolu ve koruma küresi açık mavi ışır (harita araclar/isima.py); saç ve şal tek katlı, o yüzden çift yüzlü
        private static Material SpiritMat(string name, string model, float smoothness, float metallic, float glow)
        {
            Material mat = ArtGen.Mat(name, Color.white, smoothness, metallic, SpiritGlow * glow);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAllAssetsAtPath(model).OfType<Texture2D>().First());
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(model.Replace(".glb", "_Isima.png")));
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // savuruş 0,13 sn sürüyor, iz olmadan yönü okunmuyor
        private static SwordTrail Trail(GameObject root, GameObject sword)
        {
            SwordTrail t = root.AddComponent<SwordTrail>();
            ArenaSceneBuilder.SetField(t, "bladeBase", Point(sword, "Bicak Dibi", new Vector3(0.1f, 0f, 0f)));
            ArenaSceneBuilder.SetField(t, "bladeTip", Point(sword, "Bicak Ucu", new Vector3(-0.49f, 0.06f, 0f)));   // glTFast x'i çevirir: uç -x'te
            ArenaSceneBuilder.SetField(t, "material", TrailMat());
            return t;
        }

        private static Transform Point(GameObject parent, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent.transform, false);
            t.localPosition = at;
            return t;
        }

        private static Material TrailMat()
        {
            const string path = "Assets/Art/Materials/SavurmaIzi.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // saydam, toplamalı
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Kor golemi: Meshy'den gelen taşlar (Assets/Art/Meshy/GolemKor.glb). Her taş ayrı nesnedir ve
    // iskeletin tek bir kemiğine sabittir: yürürken esnemez, doğuşta tek tek toplanır, ölümde dağılır.
    // GLB, araclar/tasla.py ile üretilir; taş adları Tas_NN_Kemik, NN ayaktan başa sıradır.
    public static partial class DungeonKit
    {
        public const string GolemKorPrefabPath = "Assets/Prefabs/GolemKor.prefab";
        private const string GolemKorModel = "Assets/Art/Meshy/GolemKor.glb";
        private const float GolemKorHeight = 2.45f; // sırttaki sivri taşların ucuna kadar (m)

        public static Golem BuildGolemKorPrefab()
        {
            UseLegacyClips(GolemKorModel);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(GolemKorModel);
            if (model == null)
                throw new InvalidOperationException(GolemKorModel + " içe aktarılamadı.");
            Texture2D[] tex = AssetDatabase.LoadAllAssetsAtPath(GolemKorModel).OfType<Texture2D>().ToArray();
            Material mat = ArtGen.Mat("GolemKor", Color.white, 0.16f, 0f, Color.white * 2.2f);
            mat.SetTexture("_BaseMap", tex.First(t => t.name.Contains("Tas")));
            mat.SetTexture("_EmissionMap", tex.First(t => t.name.Contains("Kor")));
            Material ringMat = ArtGen.Mat("GolemUyariKor", new Color(1f, 0.3f, 0.08f, 0.5f), 0.5f, 0f, new Color(1.5f, 0.32f, 0.05f) * 0.9f, true);
            Mesh ring = ArtGen.SaveMesh(Annulus(0.95f, 1.15f, 48), GolemFolder + "UyariHalkasi.asset");

            GameObject root = new GameObject("GolemKor");
            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 2.2f;
            cc.radius = 0.6f;
            cc.center = new Vector3(0f, 1.1f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;
            cc.minMoveDistance = 0f;

            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            body.name = "Govde";
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;

            List<Transform> stones = body.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("Tas_")).OrderBy(t => t.name, StringComparer.Ordinal).ToList();
            MeshRenderer[] rends = stones.Select(t => t.GetComponent<MeshRenderer>()).ToArray();
            Bounds b = rends[0].bounds;
            foreach (MeshRenderer r in rends)
                b.Encapsulate(r.bounds);
            float k = GolemKorHeight / b.size.y;
            body.transform.localScale = Vector3.one * k;
            body.transform.localPosition = new Vector3(0f, -b.min.y * k, 0f);
            foreach (MeshRenderer r in rends)
                r.sharedMaterial = mat;
            float[] half = rends.Select(r => r.bounds.extents.y).ToArray();

            // göğüste kor ışığı
            GameObject coreGo = new GameObject("Kor Isigi");
            coreGo.transform.SetParent(root.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 1.1f, 1f);
            Light l = coreGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.42f, 0.14f);
            l.intensity = 1.1f;
            l.range = 4.5f;
            l.shadows = LightShadows.None;

            GameObject warn = new GameObject("Uyari Halkasi");
            warn.transform.SetParent(root.transform, false);
            warn.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            warn.AddComponent<MeshFilter>().sharedMesh = ring;
            MeshRenderer wr = warn.AddComponent<MeshRenderer>();
            wr.sharedMaterial = ringMat;
            wr.shadowCastingMode = ShadowCastingMode.Off;

            Damageable dmg = root.AddComponent<Damageable>();
            ArenaSceneBuilder.SetField(dmg, "team", Team.Enemy);
            ArenaSceneBuilder.SetField(dmg, "maxHealth", 45f);
            ArenaSceneBuilder.SetField(dmg, "flashRenderers", rends.Cast<Renderer>().ToArray());
            ArenaSceneBuilder.SetField(dmg, "flashColor", new Color(3f, 2.4f, 2f));

            Animation anim = body.GetComponentInChildren<Animation>();
            if (anim == null)
                throw new InvalidOperationException("GLB'de legacy Animation yok.");
            anim.playAutomatically = false;
            Golem golem = root.AddComponent<Golem>();
            ArenaSceneBuilder.SetField(golem, "stones", stones.ToArray());
            ArenaSceneBuilder.SetField(golem, "stoneHalf", half);
            ArenaSceneBuilder.SetField(golem, "emberRenderers", rends.Cast<Renderer>().ToArray());
            ArenaSceneBuilder.SetField(golem, "anim", anim);
            ArenaSceneBuilder.SetField(golem, "core", coreGo.transform);
            ArenaSceneBuilder.SetField(golem, "coreLight", l);
            ArenaSceneBuilder.SetField(golem, "warnRing", warn.transform);
            root.AddComponent<GolemChaseBrain>();

            Directory.CreateDirectory(Path.GetDirectoryName(GolemKorPrefabPath));
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, GolemKorPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("GolemKor: " + stones.Count + " taş, ölçek " + k + ", boyut " + b.size * k);
            return asset.GetComponent<Golem>();
        }

        // glTFast klipleri varsayılan olarak Mecanim kurar; burada Animation bileşeni (legacy) isteniyor
        private static void UseLegacyClips(string path)
        {
            AssetImporter imp = AssetImporter.GetAtPath(path);
            SerializedObject so = new SerializedObject(imp);
            SerializedProperty p = so.FindProperty("importSettings.animationMethod") ?? so.FindProperty("importSettings.<AnimationMethod>k__BackingField");
            if (p == null)
                throw new InvalidOperationException("glTFast animationMethod ayarı bulunamadı.");
            if (p.intValue == 1)
                return;
            p.intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            imp.SaveAndReimport();
        }
    }
}

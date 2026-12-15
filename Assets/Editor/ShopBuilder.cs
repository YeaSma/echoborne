using System;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Demirci diliminin tek varlığı: yerde parlayan kor taşı (Resources/KorParcasi). Sahnelere dokunmaz;
    // dükkân, HUD ve iksirler koddan kurulur.
    // Menü: Echoborne > Kor taşını kur
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.ShopBuilder.BuildBatch -quit
    public static class ShopBuilder
    {
        public const string EmberPath = "Assets/Resources/" + EmberDrops.PrefabName + ".prefab";

        [MenuItem("Echoborne/Kor taşını kur")]
        public static void Build()
        {
            // golemin çatlaklarındaki kor rengi (Kor.mat), biraz daha parlak: yerde, karanlık zeminde seçilsin
            Material glow = ArtGen.Mat("KorParcasi", new Color(0.6f, 0.17f, 0.03f), 0.35f, 0f, new Color(1.5f, 0.3f, 0.03f));
            Material crust = ArtGen.Mat("KorKabuk", new Color(0.09f, 0.07f, 0.06f), 0.15f);

            GameObject root = new GameObject(EmberDrops.PrefabName);
            // kömürleşmiş kabuk, içinden kor görünür: yamuk taşlar, havada takla atan "Tas" altında
            Transform stone = new GameObject("Tas").transform;
            stone.SetParent(root.transform, false);
            stone.localPosition = new Vector3(0f, 0.1f, 0f);
            Shard(stone, "Kabuk", new Vector3(0f, -0.01f, 0f), new Vector3(0.24f, 0.16f, 0.2f), new Vector3(18f, 35f, 12f), crust);
            Shard(stone, "Kor", new Vector3(0.02f, 0.01f, -0.015f), new Vector3(0.21f, 0.18f, 0.21f), new Vector3(-10f, 70f, 40f), glow);
            Shard(stone, "Kirik", new Vector3(-0.1f, -0.04f, 0.08f), new Vector3(0.11f, 0.08f, 0.1f), new Vector3(30f, 10f, -20f), glow);

            // yerdeki yumuşak kor ışığı: düz, toplamalı, ışıktan etkilenmez
            GameObject light = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(light.GetComponent<Collider>());
            light.name = "Isik";
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.transform.localScale = Vector3.one * 1.1f;
            MeshRenderer lr = light.GetComponent<MeshRenderer>();
            lr.sharedMaterial = GlowMaterial();
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;

            System.IO.Directory.CreateDirectory("Assets/Resources");
            PrefabUtility.SaveAsPrefabAsset(root, EmberPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[OLCUM] kor taşı kuruldu: " + EmberPath);
        }

        private const string GlowTexture = "Assets/Art/Generated/KorIsik.png";

        // ortası dolu, kenara sönen yuvarlak; kor turuncusu malzemenin renginden gelir
        private static Material GlowMaterial()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n * 0.5f + 0.5f, y - n * 0.5f + 0.5f).magnitude / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            System.IO.Directory.CreateDirectory("Assets/Art/Generated");
            System.IO.File.WriteAllBytes(GlowTexture, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(GlowTexture);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(GlowTexture);
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();

            string path = "Assets/Art/Materials/KorIsik.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GlowTexture));
            mat.SetColor("_BaseColor", new Color(1f, 0.38f, 0.08f, 0.75f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Shard(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(p.GetComponent<Collider>());   // çarpışmasız: vuruşlara ve golemlere karışmaz
            p.name = name;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = Quaternion.Euler(euler);
            p.transform.localScale = scale;
            MeshRenderer r = p.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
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
    }
}

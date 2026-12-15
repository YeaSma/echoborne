using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Öğreticideki karakter resimleri: oyuncunun kendi modeli boş sahnede poza sokulur, saydam zeminde çekilir.
    // Model ya da klipler değişince menüden yeniden çekilir; arayüz resimlere LessonArt dosyasıyla ulaşır.
    public static class PortraitCapture
    {
        private const string Folder = "Assets/Art/Ui/";
        private const int Width = 800, Height = 580;      // öğretici kartının oranı

        private struct Pose
        {
            public string Name, Clip;
            public float Time, Yaw;        // Yaw: gövdenin kameraya göre dönüşü (180 = kameraya bakar)
            public float SwingFrom;        // izin başladığı klip zamanı; 0 = iz yok
            public float Spin;             // gövde izi çizerken bu kadar döner (derece)
            public bool Bow;
            public Vector3 Focus;
            public float Size;             // karenin yarı yüksekliği (m)
        }

        private static readonly Pose[] Poses =
        {
            new Pose { Name = "Saldiri", Clip = "Kesik1", Time = 0.4f, Yaw = 130f, SwingFrom = 0.27f, Focus = new Vector3(0.3f, 0.98f, 0f), Size = 1.2f },
            new Pose { Name = "Yuvarlanma", Clip = "Yuvarlan", Time = 0.58f, Yaw = 250f, Focus = new Vector3(0.1f, 0.45f, 0f), Size = 0.92f },
            new Pose { Name = "DonenKesik", Clip = "Kesik2", Time = 0.48f, Yaw = 200f, SwingFrom = 0.48f, Spin = 300f, Focus = new Vector3(0f, 0.95f, 0f), Size = 1.3f },
            new Pose { Name = "Kosu", Clip = "Kos", Time = 0.1f, Yaw = 120f, Focus = new Vector3(0.15f, 0.92f, 0f), Size = 1.1f },
            new Pose { Name = "Yay", Clip = "YayAt", Time = 0.45f, Yaw = 115f, Bow = true, Focus = new Vector3(0.15f, 1.12f, 0f), Size = 1.22f },
        };

        [MenuItem("Echoborne/Öğretici resimlerini çek")]
        public static void Capture()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            // her poz boş sahnede çekilir; bitince açık olan sahne(ler) geri açılır
            SceneSetup[] before = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Directory.CreateDirectory(Folder);
                foreach (Pose p in Poses)
                    Save(p.Name, Render(p));
            }
            finally
            {
                Reopen(before);
            }
            AssetDatabase.Refresh();

            string path = "Assets/Resources/" + LessonArt.Path + ".asset";
            LessonArt art = AssetDatabase.LoadAssetAtPath<LessonArt>(path);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<LessonArt>();
                AssetDatabase.CreateAsset(art, path);
            }
            art.Attack = Import("Saldiri");
            art.Roll = Import("Yuvarlanma");
            art.Spin = Import("DonenKesik");
            art.Run = Import("Kosu");
            art.Bow = Import("Yay");
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
        }

        // kaydedilmemiş (adsız) sahne geri açılamaz: o durumda boş sahnede kalınır
        private static void Reopen(SceneSetup[] setup)
        {
            if (setup.Length == 0 || setup.Any(s => string.IsNullOrEmpty(s.path)))
                return;
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        private static void Save(string name, Texture2D image)
        {
            File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }

        private static Texture2D Import(string name)
        {
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + ".png");
        }

        private static Texture2D Render(Pose pose)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.38f);
            Sun(new Vector3(38f, 35f, 0f), new Color(1f, 0.94f, 0.85f), 1.9f);
            Sun(new Vector3(25f, 205f, 0f), new Color(0.5f, 0.75f, 1f), 1.6f);    // arkadan mavi: koyu giysi zeminden ayrılsın

            GameObject man = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonKit.PlayerBodyPrefabPath));
            man.transform.rotation = Quaternion.Euler(0f, pose.Yaw, 0f);
            Transform[] parts = man.GetComponentsInChildren<Transform>(true);
            Func<string, Transform> part = n => parts.First(t => t.name == n);
            Animation anim = man.GetComponentInChildren<Animation>();
            AnimationClip clip = anim.GetClip(pose.Clip);
            part("Kilic").gameObject.SetActive(!pose.Bow);
            part("Yay").gameObject.SetActive(pose.Bow);

            if (pose.SwingFrom > 0f)
            {
                List<Vector3> root = new List<Vector3>(), tip = new List<Vector3>();
                const int steps = 48;
                for (int i = 0; i <= steps; i++)
                {
                    float k = i / (float)steps;
                    clip.SampleAnimation(anim.gameObject, Mathf.Lerp(pose.SwingFrom, pose.Time, k));
                    man.transform.rotation = Quaternion.Euler(0f, pose.Yaw - pose.Spin * (1f - k), 0f);
                    root.Add(part("Bicak Dibi").position);
                    tip.Add(part("Bicak Ucu").position);
                }
                Ribbon(root, tip);
            }
            clip.SampleAnimation(anim.gameObject, pose.Time);
            if (pose.Bow)
                part("Yay").GetComponent<BowView>().Refresh(1f);

            GameObject go = new GameObject("Kamera");
            Camera cam = go.AddComponent<Camera>();
            cam.fieldOfView = 24f;
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            Quaternion look = Quaternion.Euler(12f, 0f, 0f);
            cam.transform.SetPositionAndRotation(pose.Focus - look * Vector3.forward * (pose.Size / Mathf.Tan(12f * Mathf.Deg2Rad)), look);
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            return Cutout(Shoot(cam, Color.black), Shoot(cam, Color.white));
        }

        private static void Sun(Vector3 angles, Color color, float intensity)
        {
            Light l = new GameObject("Isik").AddComponent<Light>();
            l.type = LightType.Directional;
            l.transform.rotation = Quaternion.Euler(angles);
            l.color = color;
            l.intensity = intensity;
        }

        // oyundaki savurma izinin donmuş hâli: uçta parlak, kabzaya ve geriye doğru söner
        private static void Ribbon(List<Vector3> root, List<Vector3> tip)
        {
            List<Vector3> v = new List<Vector3>();
            List<Color> c = new List<Color>();
            List<int> tri = new List<int>();
            for (int i = 0; i < root.Count; i++)
            {
                float k = i / (root.Count - 1f);
                v.Add(root[i]);
                v.Add(tip[i]);
                c.Add(new Color(0.3f, 0.68f, 1f, 0f));
                c.Add(new Color(0.3f, 0.68f, 1f, 0.85f * k * k));
                if (i > 0)
                    tri.AddRange(new[] { 2 * i - 2, 2 * i - 1, 2 * i, 2 * i, 2 * i - 1, 2 * i + 1 });
            }
            Mesh m = new Mesh();
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(tri, 0);
            GameObject go = new GameObject("Iz");
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SavurmaIzi.mat");
        }

        private static Color[] Shoot(Camera cam, Color background)
        {
            cam.backgroundColor = background;
            RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = before;
            Color[] pixels = tex.GetPixels();
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            return pixels;
        }

        // Boru hattı saydamlığı saklamaz; siyah ve beyaz zemindeki iki kareden geri bulunur. Işıyan iz de doğru çıkar.
        private static Texture2D Cutout(Color[] black, Color[] white)
        {
            for (int i = 0; i < black.Length; i++)
            {
                Color b = black[i].linear, w = white[i].linear;
                float a = Mathf.Clamp01(1f - Mathf.Min(w.r - b.r, w.g - b.g, w.b - b.b));
                // toplamalı iz beyazda doyar, rengi en parlak kanal kadar örter
                Color c = a > 0.002f ? new Color(Mathf.Min(1f, b.r / a), Mathf.Min(1f, b.g / a), Mathf.Min(1f, b.b / a)) : Color.black;
                c = c.gamma;
                c.a = a;
                black[i] = c;
            }
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.SetPixels(black);
            tex.Apply();
            return tex;
        }
    }
}

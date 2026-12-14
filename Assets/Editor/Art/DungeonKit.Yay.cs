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
    // Ruh yayı: eldeki yayın ipi ve oku, uçan ok prefabı, oyuncuda kapalı bekleyen silah, sandıktan çıkan yay.
    public static partial class DungeonKit
    {
        private const string BowModel = "Assets/Art/Meshy/Yay.glb";
        private const string ArrowPrefabPath = "Assets/Prefabs/RuhOku.prefab";

        // yay modelinin uçları; glTFast x'i çevirir
        private static readonly Vector3 UpperTip = new Vector3(-0.07f, 0.49f, 0f), LowerTip = new Vector3(-0.07f, -0.49f, 0f);

        private static BowView Strung(GameObject bow, Transform hand)
        {
            GameObject strung = new GameObject("Kiris");
            strung.transform.SetParent(bow.transform, false);
            LineRenderer line = strung.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = TrailMat();
            line.widthMultiplier = 0.02f;
            line.startColor = line.endColor = new Color(0.6f, 0.88f, 1f, 0.95f);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            GameObject arrow = ArrowModel(bow.transform, "Gerili Ok");
            float world = bow.transform.lossyScale.x;
            arrow.transform.localScale = Vector3.one / world;
            arrow.SetActive(false);

            BowView view = bow.AddComponent<BowView>();
            SetAll(view, ("upperTip", Point(bow, "Ust Uc", UpperTip)), ("lowerTip", Point(bow, "Alt Uc", LowerTip)),
                ("hand", hand), ("arrow", arrow.transform), ("line", line));
            bow.SetActive(false);   // yay alınınca açılır
            return view;
        }

        // Yay silahı oyuncuda kapalı durur, listede değildir: alınınca takılır (PlayerWeapons.TakeBow)
        private static void ReadyBow(GameObject player, GameObject view)
        {
            BowWeapon bow = player.GetComponentInChildren<BowWeapon>(true);
            if (bow == null)
            {
                GameObject go = new GameObject("Ruh Yayi");
                go.transform.SetParent(player.transform, false);
                go.SetActive(false);
                bow = go.AddComponent<BowWeapon>();
            }
            SetAll(bow, ("displayName", "Ruh yayı"), ("arrowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(ArrowPrefabPath).GetComponent<SpiritArrow>()),
                ("visual", view.GetComponentsInChildren<Transform>(true).First(t => t.name == "Yay").gameObject));
        }

        // sandığın içindeki yay: yalnız görüntü, RoomExit dışarı uçurur
        public static void ChestBow(RoomExit exit)
        {
            Transform chest = exit.transform.Find("Anahtar Sandigi");
            Transform old = chest.Find("Yay");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            GameObject item = new GameObject("Yay");
            item.transform.SetParent(chest, false);
            item.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            GameObject model = InHand(item.transform, "Model", BowModel, SpiritMat("RuhYayi", BowModel, 0.35f, 0.1f, 2.4f));
            model.transform.localScale = Vector3.one * 1.35f;   // eldekinden iri: uzaktan ve yandan ince kalıyor
            model.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            GameObject line = Shape(model.transform, PrimitiveType.Cube, "Kiris", new Vector3(UpperTip.x, 0f, 0f), new Vector3(0.014f, UpperTip.y * 2f, 0.014f),
                ArtGen.Mat("RuhOku", new Color(0.6f, 0.85f, 1f), 0.3f, 0f, SpiritGlow * 3.2f));
            line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Light glow = SpiritLight(item.transform, 7f, 3.2f);   // sandıktan ruh ışığıyla çıkar
            glow.transform.localPosition = new Vector3(0f, 0f, -0.7f);
            ArenaSceneBuilder.SetField(exit, "bow", item.transform);
        }

        public static void BuildArrowPrefab()
        {
            GameObject root = new GameObject("RuhOku");
            GameObject model = new GameObject("Ok");
            model.transform.SetParent(root.transform, false);
            ArrowModel(model.transform, "Govde").transform.localPosition = new Vector3(0f, 0f, -0.6f);

            TrailRenderer trail = new GameObject("Iz").AddComponent<TrailRenderer>();
            trail.transform.SetParent(root.transform, false);
            trail.sharedMaterial = TrailMat();
            trail.time = 0.13f;
            trail.minVertexDistance = 0.05f;
            trail.widthMultiplier = 0.16f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = new Color(0.45f, 0.78f, 1f, 0.85f);
            trail.endColor = new Color(0.25f, 0.6f, 1f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;

            ParticleSystem burst = Sparks(root.transform, "Sicrama", 0.08f, 0.2f, 0.16f);
            ParticleSystem.MainModule main = burst.main;
            main.loop = false;
            main.duration = 0.3f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.93f, 1f), new Color(0.35f, 0.7f, 1f));
            ParticleSystem.EmissionModule em = burst.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            burst.GetComponent<ParticleSystemRenderer>().sharedMaterial = SpiritSpark();

            SetAll(root.AddComponent<SpiritArrow>(), ("model", model.transform), ("trail", trail), ("burst", burst), ("glow", SpiritLight(root.transform, 6f, 3.5f)));
            PrefabUtility.SaveAsPrefabAsset(root, ArrowPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static Light SpiritLight(Transform parent, float intensity, float range)
        {
            Light l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.type = LightType.Point;
            l.color = SpiritGlow;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        private static GameObject ArrowModel(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ArtGen.SaveMesh(ArrowMesh(), ArtGen.Folder + "/Yay/RuhOku.asset");
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = ArtGen.Mat("RuhOku", new Color(0.6f, 0.85f, 1f), 0.3f, 0f, SpiritGlow * 3.2f);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // Gezi pivotta, ucu +z'de 0,9 m: ince dört köşe gövde, uzun uç, arkada dört kanat. Kamera uzak, ölçüler iri.
        private static Mesh ArrowMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<int> tri = new List<int>();
            Spindle(v, tri, (0f, 0.006f), (0.05f, 0.017f), (0.7f, 0.017f));
            Spindle(v, tri, (0.66f, 0.004f), (0.72f, 0.052f), (0.9f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = Quaternion.Euler(0f, 0f, i * 90f) * Vector3.up;
                Vector3[] fin = { side * 0.012f + Vector3.forward * 0.22f, side * 0.065f + Vector3.forward * 0.06f, side * 0.065f + Vector3.back * 0.04f, side * 0.012f + Vector3.forward * 0.02f };
                foreach (bool back in new[] { false, true })
                {
                    int n = v.Count;
                    v.AddRange(fin);
                    tri.AddRange(back ? new[] { n, n + 2, n + 1, n, n + 3, n + 2 } : new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
            }
            Mesh m = new Mesh { name = "RuhOku" };
            m.SetVertices(v);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // z boyunca dört köşeli iğ; halkalar (z, yarıçap), yüzler düz gölgeli
        private static void Spindle(List<Vector3> v, List<int> tri, params (float z, float r)[] rings)
        {
            for (int k = 0; k + 1 < rings.Length; k++)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = Quaternion.Euler(0f, 0f, i * 90f) * Vector3.right, b = Quaternion.Euler(0f, 0f, (i + 1) * 90f) * Vector3.right;
                    int n = v.Count;
                    v.Add(a * rings[k].r + Vector3.forward * rings[k].z);
                    v.Add(b * rings[k].r + Vector3.forward * rings[k].z);
                    v.Add(b * rings[k + 1].r + Vector3.forward * rings[k + 1].z);
                    v.Add(a * rings[k + 1].r + Vector3.forward * rings[k + 1].z);
                    tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
        }

        // lav kıvılcımının mavisi
        private static Material SpiritSpark()
        {
            const string path = "Assets/Art/Materials/RuhKivilcim.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(LoadMaterial("LavKivilcim"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", new Color(0.9f, 1.4f, 2f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

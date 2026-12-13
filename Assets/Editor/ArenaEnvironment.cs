using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Arenanın görünen kısmı: KayKit Dungeon (CC0) parçaları, Forma ile yapılmış köşe sütunları,
    // ışık, sis ve post-process. Çarpışma görünmez kutularla yapılır, böylece görünüş değişse de oynanış aynı kalır.
    public static class ArenaEnvironment
    {
        private const string Kit = "Assets/Art/KayKit/Dungeon/";
        private const string FormaPillar = "Assets/Art/Forma/ArenaSutun.glb";
        private const string MaterialFolder = "Assets/Art/Materials";
        private const string VolumePath = "Assets/Settings/ArenaVolume.asset";

        // KayKit gerçeğin ~2 katı ölçekte (duvar 4 m); karakterlerle uyuşsun diye yarıya indirilir
        public const float KitScale = 0.5f;
        public const float Half = 15f;      // arena 30 x 30 m
        private const float Grid = 4f * KitScale; // bir duvar/zemin modülü

        private static Material kitMaterial;

        public static void Build()
        {
            GameObject root = new GameObject("Arena");
            kitMaterial = KitMaterial();
            Random rng = new Random(7);

            BuildColliders(root);
            BuildFloor(root, rng);
            BuildBackWall(root, rng);
            BuildSideWalls(root, rng);
            BuildFrontBarrier(root);
            BuildCornerPillars(root);
            BuildProps(root);
            BuildLighting();
            BuildVolume();
        }

        // ---------------- çarpışma ----------------

        private static void BuildColliders(GameObject root)
        {
            GameObject col = new GameObject("Carpisma");
            col.transform.SetParent(root.transform, false);
            Box(col, "Zemin", new Vector3(0f, -0.5f, 0f), new Vector3(Half * 2f + 4f, 1f, Half * 2f + 4f));
            Box(col, "Sinir Arka", new Vector3(0f, 1.5f, Half + 0.5f), new Vector3(Half * 2f + 4f, 3f, 1f));
            Box(col, "Sinir On", new Vector3(0f, 1.5f, -Half - 0.5f), new Vector3(Half * 2f + 4f, 3f, 1f));
            Box(col, "Sinir Sol", new Vector3(-Half - 0.5f, 1.5f, 0f), new Vector3(1f, 3f, Half * 2f + 4f));
            Box(col, "Sinir Sag", new Vector3(Half + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, Half * 2f + 4f));
        }

        // ---------------- zemin ----------------

        private static void BuildFloor(GameObject root, Random rng)
        {
            GameObject floor = Group(root, "Zemin");
            // kayalı taş nadir olsun: sık olunca zeminde leke gibi duruyor
            string[] tiles = { "floor_tile_large", "floor_tile_large", "floor_tile_large", "floor_tile_large",
                               "floor_tile_large", "floor_tile_large", "floor_tile_large", "floor_tile_large",
                               "floor_tile_large", "floor_tile_large", "floor_tile_large", "floor_tile_large_rocks" };
            int n = Mathf.RoundToInt(Half * 2f / Grid);
            for (int ix = 0; ix < n; ix++)
            {
                for (int iz = 0; iz < n; iz++)
                {
                    float x = -Half + Grid * 0.5f + ix * Grid;
                    float z = -Half + Grid * 0.5f + iz * Grid;
                    string name = tiles[rng.Next(tiles.Length)];
                    Place(floor, name, new Vector3(x, 0f, z), 90f * rng.Next(4));
                }
            }
        }

        // ---------------- duvarlar ----------------

        private static void BuildBackWall(GameObject root, Random rng)
        {
            GameObject wall = Group(root, "Duvar Arka");
            float z = Half + 0.25f;
            int n = Mathf.RoundToInt(Half * 2f / Grid);
            for (int i = 0; i < n; i++)
            {
                float x = -Half + Grid * 0.5f + i * Grid;
                string piece;
                if (Mathf.Abs(x) < 0.01f) piece = "wall_gated";               // boss kapısı
                else if (Mathf.Abs(Mathf.Abs(x) - 4f) < 0.01f) piece = "wall_arched";
                else piece = rng.Next(4) == 0 ? "wall_cracked" : "wall";
                // duvarın süslü yüzü arenaya baksın
                Place(wall, piece, new Vector3(x, 0f, z), 180f);
            }

            // meşaleler ve sancaklar arka duvarın iç yüzünde
            float face = Half;
            foreach (float x in new[] { -10f, -6f, 6f, 10f })
                Torch(wall, new Vector3(x, 1.1f, face - 0.02f), 180f);
            foreach (float x in new[] { -12f, -2f, 2f, 12f })
                Place(wall, x < 0f ? "banner_patternA_red" : "banner_patternA_red", new Vector3(x, 0f, face + 0.15f), 180f);
        }

        private static void BuildSideWalls(GameObject root, Random rng)
        {
            GameObject left = Group(root, "Duvar Sol");
            GameObject right = Group(root, "Duvar Sag");
            int n = Mathf.RoundToInt(Half * 2f / Grid);
            for (int i = 0; i < n; i++)
            {
                float z = -Half + Grid * 0.5f + i * Grid;
                string piece = rng.Next(5) == 0 ? "wall_cracked" : "wall";
                Place(left, piece, new Vector3(-Half - 0.25f, 0f, z), 90f);
                Place(right, rng.Next(5) == 0 ? "wall_cracked" : "wall", new Vector3(Half + 0.25f, 0f, z), -90f);
            }
            foreach (float z in new[] { -6f, 4f })
            {
                Torch(left, new Vector3(-Half + 0.02f, 1.1f, z), 90f);
                Torch(right, new Vector3(Half - 0.02f, 1.1f, z), -90f);
            }
        }

        private static void BuildFrontBarrier(GameObject root)
        {
            // ön taraf alçak: kamera önden baktığı için savaşı kapatmasın
            GameObject front = Group(root, "Korkuluk On");
            GameObject proto = Load("barrier");
            float width = proto != null ? MeasureLocal(proto).size.x * KitScale : Grid;
            if (width < 0.5f) width = Grid;
            int n = Mathf.Max(1, Mathf.RoundToInt(Half * 2f / width));
            float step = Half * 2f / n;
            for (int i = 0; i < n; i++)
                Place(front, "barrier", new Vector3(-Half + step * 0.5f + i * step, 0f, -Half - 0.25f), 0f);
        }

        private static void BuildCornerPillars(GameObject root)
        {
            GameObject pillars = Group(root, "Kose Sutunlari");
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>(FormaPillar);
            float c = Half - 1.6f;
            Vector3[] corners = { new Vector3(-c, 0f, c), new Vector3(c, 0f, c), new Vector3(-c, 0f, -c), new Vector3(c, 0f, -c) };
            for (int i = 0; i < corners.Length; i++)
            {
                GameObject p;
                if (proto != null)
                {
                    p = (GameObject)PrefabUtility.InstantiatePrefab(proto);
                    p.transform.localScale = Vector3.one * 0.8f;
                }
                else
                {
                    p = Instance("pillar_decorated");
                    p.transform.localScale = Vector3.one * KitScale;
                }
                p.name = "Sutun " + (i + 1);
                p.transform.SetParent(pillars.transform, true);
                p.transform.position = corners[i];
                p.transform.rotation = Quaternion.Euler(0f, 90f * i, 0f);
                MakeStatic(p);
                Collider(p, new Vector3(1.4f, 4f, 1.4f));

                // mangal ışığı: sütunun tepesinde, sıcak
                Light l = AddLight(p.transform, "Mangal Isigi", new Vector3(0f, 4.4f, 0f), new Color(1f, 0.55f, 0.2f), 11f, 2.6f);
                l.transform.localPosition = new Vector3(0f, 5.3f, 0f);
            }
        }

        private static void BuildProps(GameObject root)
        {
            GameObject props = Group(root, "Dekor");
            // kenarlara yaslı: ortadaki savaş alanı boş kalır
            Prop(props, "barrel_large", new Vector3(-11.5f, 0f, 13.6f), 15f);
            Prop(props, "barrel_small_stack", new Vector3(-10.2f, 0f, 13.8f), -30f);
            Prop(props, "crates_stacked", new Vector3(10.8f, 0f, 13.5f), 10f);
            Prop(props, "box_large", new Vector3(12.2f, 0f, 12.4f), 40f);
            Prop(props, "rubble_large", new Vector3(-13.6f, 0f, -3f), 90f);
            Prop(props, "rubble_half", new Vector3(13.4f, 0f, -9.5f), -90f);
            Prop(props, "barrel_small", new Vector3(13.6f, 0f, 9f), 0f);
            Prop(props, "sword_shield_broken", new Vector3(-6f, 0f, -11f), 35f);
            Prop(props, "sword_shield_broken", new Vector3(7.5f, 0f, 2.5f), -110f);
        }

        // ---------------- ışık ve atmosfer ----------------

        private static void BuildLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.31f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.07f, 0.07f, 0.11f);

            GameObject sun = new GameObject("Ay Isigi");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;
            light.color = new Color(0.62f, 0.7f, 1f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
        }

        private static void BuildVolume()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            // her kurulumda aynı ayarlar
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(profile.components[i], true);
                profile.components.RemoveAt(i);
            }

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(12f);
            color.saturation.Override(-12f);
            color.colorFilter.Override(new Color(0.92f, 0.93f, 1f));

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject go = new GameObject("Global Volume");
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---------------- yardımcılar ----------------

        private static void Torch(GameObject parent, Vector3 pos, float yaw)
        {
            GameObject t = Place(parent, "torch_mounted", pos, yaw);
            if (t == null) return;
            Vector3 flame = t.transform.position + t.transform.rotation * new Vector3(0f, 0.38f, 0.22f);
            Light l = AddLight(t.transform, "Mesale Isigi", Vector3.zero, new Color(1f, 0.58f, 0.25f), 6.5f, 2.2f);
            l.transform.position = flame;
            l.shadows = LightShadows.None;
        }

        private static Light AddLight(Transform parent, string name, Vector3 localPos, Color color, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            return l;
        }

        private static void Prop(GameObject parent, string name, Vector3 pos, float yaw)
        {
            GameObject p = Place(parent, name, pos, yaw);
            if (p == null) return;
            Bounds b = WorldBounds(p);
            BoxCollider c = p.AddComponent<BoxCollider>();
            c.center = p.transform.InverseTransformPoint(b.center);
            Vector3 s = p.transform.lossyScale;
            c.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
            // döndürülmüş nesnede eksenler yer değiştirir; küçük dekor için yaklaşık kutu yeterli
        }

        private static void Collider(GameObject go, Vector3 worldSize)
        {
            BoxCollider c = go.AddComponent<BoxCollider>();
            Vector3 s = go.transform.lossyScale;
            c.size = new Vector3(worldSize.x / s.x, worldSize.y / s.y, worldSize.z / s.z);
            c.center = new Vector3(0f, worldSize.y * 0.5f / s.y, 0f);
        }

        private static GameObject Place(GameObject parent, string name, Vector3 pos, float yaw)
        {
            GameObject go = Instance(name);
            if (go == null) return null;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * KitScale;
            MakeStatic(go);
            return go;
        }

        private static GameObject Instance(string name)
        {
            GameObject proto = Load(name);
            if (proto == null)
            {
                Debug.LogWarning("[ArenaEnvironment] Parça yok: " + name);
                return null;
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = kitMaterial;
                r.sharedMaterials = mats;
            }
            return go;
        }

        private static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Kit + name + ".fbx");
        }

        private static Bounds MeasureLocal(GameObject proto)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(proto);
            Bounds b = WorldBounds(go);
            UnityEngine.Object.DestroyImmediate(go);
            return b;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void MakeStatic(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>())
                t.gameObject.isStatic = true;
        }

        private static GameObject Group(GameObject parent, string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            return g;
        }

        private static void Box(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.size = size;
            go.isStatic = true;
        }

        // KayKit'in tek dokusunu kullanan, biraz koyulaştırılmış ortak malzeme
        private static Material KitMaterial()
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = MaterialFolder + "/KayKitKaranlik.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit shader bulunamadı.");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Kit + "dungeon_texture.png");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.78f, 0.76f, 0.8f));
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

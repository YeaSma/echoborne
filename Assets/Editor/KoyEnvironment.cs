using System;
using System.Collections.Generic;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Köy (Emre, 2026-12-15): zindanın önündeki küçük sınır yerleşimi, akşamüstü. Ortada taş döşeli meydan ve akı kayası,
    // solda demirci, sağda masa, arkada yamaca oyulmuş zindan ağzı. Kamera güneyden +z'ye bakar: yüksek şeyler arkada,
    // ön taraf alçaktır. Sınırlar çit, yamaç ve ağaç sırasıdır; görünmez kutular onların yerindedir.
    public static class KoyEnvironment
    {
        public const float HalfX = 14.5f, Front = -9.5f, Back = 12.4f;
        public static readonly Color Haze = new Color(0.56f, 0.5f, 0.52f);

        public static readonly Vector3 RockSpot = new Vector3(0f, 0f, 3.6f);
        private static readonly Vector3 ShopSpot = new Vector3(-8.6f, 0f, 8.2f);
        private const float ShopYaw = 156f, ShopHeight = 5.7f;
        private static readonly Vector3 TableSpot = new Vector3(8.2f, 0f, 1.6f);
        public static readonly Vector3 DoorSpot = new Vector3(6f, 0f, 12.4f);
        private const float DoorWide = 2.6f, GateZ = -2.4f;

        // yollar: (x, z) noktaları, ilk sayı yarı genişlik
        private static readonly float[][] Paths =
        {
            new[] { 1.15f, -20f, -3.2f, -14.5f, GateZ, -9f, -2.2f, -4f, -0.4f, 0f, 1f },
            new[] { 1.1f, -3f, 1.5f, -6f, 3.6f, -7f, 5f },
            new[] { 1.15f, 1.5f, 2f, 4.2f, 5.6f, 6f, 8.6f, 6f, 10.6f },
            new[] { 0.95f, 2f, 0.8f, 5.5f, 0.2f, 7.8f, 0.2f },
            new[] { 0.8f, 0.3f, -16f, 0.9f, -8f, 0f, 0f },
        };

        public static void Build()
        {
            DungeonKit.PrepareVillage();
            GameObject root = new GameObject("Koy");
            DungeonKit.EveningLight(Haze);
            DungeonKit.VillageGround(root, new Rect(-38f, -22f, 76f, 64f), Height, Mix,
                new Rect(DoorSpot.x - 1.5f, DoorSpot.z - 1.9f, 3f, 5.5f));
            BuildBounds(root);
            BuildRock(root);
            BuildSmithy(root);
            BuildTable(root);
            BuildHillside(root);
            BuildHouses(root);
            BuildTrees(root);
            BuildClutter(root);
            DungeonKit.GrassTufts(root, new Rect(-19f, -13f, 38f, 27f), 15000, GrassDensity, Height);
            DungeonKit.EveningMotes(root, new Vector3(0f, 0.8f, 2f), new Vector2(26f, 16f));
            DungeonKit.EveningVolume();
            ArrowBounds.Apply("Koy");
        }

        // ---------------- zemin ----------------

        // oyun alanı düzdür; çitin ardında arkada ve yanlarda yükselir, önde hafifçe alçalır
        public static float Height(float x, float z)
        {
            float side = Mathf.Max(0f, Mathf.Abs(x) - HalfX - 1f), back = Mathf.Max(0f, z - Back - 1.5f), front = Mathf.Max(0f, Front - 1f - z);
            // zindan ağzının iki yanı yamacın altında kalır, önü düz
            float rise = 2.6f * (1f - Mathf.Exp(-side * 0.11f)) * Mathf.InverseLerp(-16f, 6f, z) + 3.4f * (1f - Mathf.Exp(-back * 0.1f));
            float swell = (Mathf.PerlinNoise(x * 0.11f + 40f, z * 0.11f + 70f) - 0.4f) * Mathf.Clamp01((side + back) * 0.2f) * 1.6f;
            return Mathf.Max(-0.2f, rise + swell) - front * 0.05f;
        }

        private static DungeonKit.GroundMix Mix(float x, float z)
        {
            float dirt = 0f;
            foreach (float[] path in Paths)
                for (int i = 1; i + 3 < path.Length; i += 2)
                    dirt = Mathf.Max(dirt, Fade(ToLine(x, z, path[i], path[i + 1], path[i + 2], path[i + 3]), path[0], 0.9f));
            dirt = Mathf.Max(dirt, Fade(Flat(x, z, ShopFront(2.9f)), 2.7f, 1.2f));
            dirt = Mathf.Max(dirt, Fade(Flat(x, z, TableSpot), 2.5f, 1.1f));
            // meydan: kayanın çevresi döşeli, patikalarda tek tük taş
            float square = Flat(x, z, new Vector3(RockSpot.x + 0.2f, 0f, RockSpot.z - 1.4f));
            dirt = Mathf.Max(dirt, Fade(square, 5.3f, 1.3f));
            float stone = Fade(square, 4.6f, 1.5f);
            float toDoor = ToLine(x, z, 3f, 4.2f, 6f, 10.5f);
            stone = Mathf.Max(stone, Fade(toDoor, 0.75f, 0.6f) * 0.75f);
            stone = Mathf.Max(stone, Fade(Flat(x, z, DoorSpot + Vector3.back * 2.2f), 1.9f, 0.8f));
            return new DungeonKit.GroundMix { Dirt = dirt, Stone = stone };
        }

        private static float GrassDensity(float x, float z)
        {
            DungeonKit.GroundMix m = Mix(x, z);
            if (Flat(x, z, RockSpot) < 2.1f || Flat(x, z, ShopSpot) < 3.2f
                || (Mathf.Abs(x - DoorSpot.x) < 2.6f && z > DoorSpot.z - 2.4f))
                return 0f;
            float patch = Mathf.PerlinNoise(x * 0.35f + 9f, z * 0.35f + 3f);
            float edge = Mathf.Clamp01(1f - Mathf.Min(HalfX - Mathf.Abs(x), z - Front) * 0.35f);   // çit dipleri gür
            return Mathf.Clamp01(1f - Mathf.Max(m.Dirt, m.Stone) * 1.7f) * Mathf.Clamp01(patch * 1.7f - 0.35f + edge * 0.7f);
        }

        private static float Fade(float distance, float half, float soft) { return Mathf.Clamp01(0.5f + (half - distance) / (soft * 2f)); }
        private static float Flat(float x, float z, Vector3 p) { return Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)); }

        private static float ToLine(float x, float z, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
            return Flat(x, z, new Vector3(ax + dx * t, 0f, az + dz * t));
        }

        private static Vector3 OnGround(float x, float z, float sink = 0f) { return new Vector3(x, Height(x, z) - sink, z); }

        // ---------------- sınırlar ----------------

        private static void BuildBounds(GameObject root)
        {
            GameObject g = new GameObject("Sinirlar");
            g.transform.SetParent(root.transform, false);
            // zemin, zindan ağzının basamaklarını açıkta bırakır
            float x0 = -HalfX - 3f, x1 = HalfX + 3f, z0 = -12.5f, z1 = 15.5f, hole = DoorWide * 0.5f, lip = DoorSpot.z - 1.9f;
            Box(g, "Zemin On", new Vector3(0f, -0.5f, (z0 + lip) * 0.5f), new Vector3(x1 - x0, 1f, lip - z0));
            Box(g, "Zemin Sol", new Vector3((x0 + DoorSpot.x - hole) * 0.5f, -0.5f, (lip + z1) * 0.5f), new Vector3(DoorSpot.x - hole - x0, 1f, z1 - lip));
            Box(g, "Zemin Sag", new Vector3((DoorSpot.x + hole + x1) * 0.5f, -0.5f, (lip + z1) * 0.5f), new Vector3(x1 - DoorSpot.x - hole, 1f, z1 - lip));
            // çitler; solda yolun geçtiği kapı
            DungeonKit.Fence(g, new Vector3(-HalfX, 0f, Front), new Vector3(-HalfX, 0f, GateZ - 1.7f), Height, 1);
            DungeonKit.FarmGate(g, new Vector3(-HalfX, 0f, GateZ), 90f, 3f);
            DungeonKit.Fence(g, new Vector3(-HalfX, 0f, GateZ + 1.7f), new Vector3(-HalfX, 0f, 11.4f), Height, 2);
            DungeonKit.Fence(g, new Vector3(HalfX, 0f, Front), new Vector3(HalfX, 0f, 12.2f), Height, 3);
            DungeonKit.Fence(g, new Vector3(-HalfX, 0f, Front), new Vector3(HalfX, 0f, Front), Height, 4);
            // arka: dükkânın ardı ağaçlık, sağı yamaç
            float doorL = DoorSpot.x - hole, doorR = DoorSpot.x + hole;
            Box(g, "Sinir Arka Sol", new Vector3((x0 + doorL) * 0.5f, 1.5f, Back + 0.5f), new Vector3(doorL - x0, 4f, 1f));
            Box(g, "Sinir Arka Sag", new Vector3((doorR + x1) * 0.5f, 1.5f, Back + 0.5f), new Vector3(x1 - doorR, 4f, 1f));
            Box(g, "Sinir Sol Arka", new Vector3(-HalfX - 0.2f, 1.5f, 9.6f), new Vector3(0.6f, 4f, 7f));
            Box(g, "Sinir Sag Arka", new Vector3(HalfX + 0.2f, 1.5f, 10.4f), new Vector3(0.6f, 4f, 5f));
        }

        // ---------------- kaya, demirci, masa ----------------

        private static void BuildRock(GameObject root)
        {
            GameObject rock = Prefab(root, DungeonKit.SpiritRockPrefab, RockSpot, 180f);
            rock.name = "Aki Kayasi";
            // dibinde kireçtaşı kırıkları: kaya yerden çıkmış dursun
            Random r = new Random(19);
            GameObject g = new GameObject("Kaya Dibi");
            g.transform.SetParent(root.transform, false);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-35f, 215f, i / 12f) * Mathf.Deg2Rad, d = 2.15f + (float)r.NextDouble() * 0.6f;
                DungeonKit.VillageRock(g, i, RockSpot + new Vector3(Mathf.Cos(a) * d, -0.06f, Mathf.Sin(a) * d), 0.28f + (float)r.NextDouble() * 0.42f, (float)r.NextDouble() * 360f, false);
            }
        }

        private static Vector3 ShopFront(float ahead) { return ShopSpot + Quaternion.Euler(0f, ShopYaw, 0f) * new Vector3(0f, 0f, ahead); }

        private static void BuildSmithy(GameObject root)
        {
            GameObject shop = DungeonKit.House(root, "Demirci Dukkani", ShopSpot, ShopYaw, ShopHeight, new Color(1.12f, 1.08f, 1.02f), "KoyDukkan");
            // modelin boyu 0,9145 birim: duvarın yüzü z 0,22'de, tabanın üstü y 0,03'te
            float k = ShopHeight / 0.91455f, floor = 0.03f * k, wall = 0.222f * k;
            DungeonKit.Forge(shop, new Vector3(1.22f, floor, wall + 0.48f));
            DungeonKit.ToolBoard(shop, new Vector3(-0.42f, floor + 1.72f, wall + 0.04f));
            DungeonKit.PotionShelf(shop, new Vector3(-1.62f, floor + 1.22f, wall + 0.02f));
            DungeonKit.ChimneySmoke(shop, new Vector3(0.17f * k, 0.93f * k, -0.17f * k));
            // ön döşeme: dükkânın taş tabanı avluya uzanır
            Random r = new Random(37);
            for (int i = 0; i < 9; i++)
                DungeonKit.Slab(shop, r, new Vector3(-2.4f + (i % 5) * 1.15f + (i / 5) * 0.5f, -0.02f, wall + 1.35f + (i / 5) * 0.8f));
            DungeonKit.LogPile(root, OnGround(-12.7f, 5f), 12f, 4);
            DungeonKit.Barrel(root, OnGround(-5.1f, 8f), 1f, true);
            DungeonKit.Sack(root, OnGround(-5.35f, 7f), 30f);

            Box(shop, "Duvar", new Vector3(0f, 1.5f, (wall - 0.46f * k) * 0.5f), new Vector3(0.78f * k, 4f, wall + 0.46f * k));
            Box(shop, "Taban", new Vector3(0f, floor * 0.5f, 0.15f * k), new Vector3(0.9f * k, floor, 0.46f * k));
            Box(shop, "Ocak", new Vector3(1.22f, 1f, wall + 0.48f), new Vector3(1.7f, 2f, 1.1f));
            Box(shop, "Ors", new Vector3(-0.1f, 0.6f, 0.26f * k + 0.1f), new Vector3(0.85f, 1.2f, 0.7f));
            Box(shop, "Fici", new Vector3(-1.4f, 0.6f, 0.26f * k), new Vector3(0.6f, 1.2f, 0.6f));

            Villager(root, DungeonKit.Smith, ShopFront(3.15f) + new Vector3(0.75f, 0f, 0.1f), ShopYaw - 6f);
        }

        private static void BuildTable(GameObject root)
        {
            const float height = 0.73f;
            Vector2 size = new Vector2(1.6f, 1.05f);
            DungeonKit.VillageTable(root, TableSpot, size, height);
            Villager(root, DungeonKit.Veteran, TableSpot + new Vector3(-size.x * 0.5f - 0.56f, 0f, 0.02f), 90f);
            Villager(root, DungeonKit.Hunter, TableSpot + new Vector3(size.x * 0.5f + 0.56f, 0f, 0.05f), -90f);
            Villager(root, DungeonKit.Merchant, TableSpot + new Vector3(0.06f, 0f, size.y * 0.5f + 0.6f), 180f);
            // tüccarın emanetleri
            DungeonKit.Prop(root, "Sandik", "Sandik", OnGround(11.6f, 4.3f), -18f, 0.95f, true);
            DungeonKit.Prop(root, "Sandik", "Sandik", OnGround(12.9f, 3.5f), 20f, 0.8f, true);
            DungeonKit.Barrel(root, OnGround(12.8f, 5f));
            DungeonKit.Barrel(root, OnGround(13.3f, 2.1f), 0.85f);
            DungeonKit.Sack(root, OnGround(11f, 3.3f), 60f);
            DungeonKit.Sack(root, OnGround(11.75f, 2.85f), 10f);
            DungeonKit.LanternPost(root, OnGround(11.1f, -0.9f), 180f);
        }

        private static GameObject Villager(GameObject root, DungeonKit.Villager who, Vector3 pos, float yaw)
        {
            return Prefab(root, DungeonKit.VillagerFolder + who.Model + ".prefab", pos, yaw);
        }

        private static GameObject Prefab(GameObject root, string path, Vector3 pos, float yaw)
        {
            GameObject proto = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (proto == null)
                throw new InvalidOperationException(path + " yok: önce akı kayaları ve köylüler kurulmalı.");
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(proto, root.transform);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        // ---------------- yamaç ve zindan ağzı ----------------

        private static void BuildHillside(GameObject root)
        {
            GameObject g = new GameObject("Yamac");
            g.transform.SetParent(root.transform, false);
            DungeonKit.DungeonMouth(g, DoorSpot, DoorWide);
            // ağzın iki yanı, üstü ve ardı; (x, z, genişlik, yükseklik, dönüş)
            float[,] cliffs =
            {
                { 2.1f, 14.4f, 4.6f, 4.4f, 18f }, { 9.8f, 14.3f, 4.8f, 5f, -25f }, { 6.2f, 20f, 7f, 7.4f, 8f }, { -1.6f, 15.6f, 4.2f, 3.1f, -40f },
                { 13.4f, 14.6f, 5f, 3.9f, 30f }, { 1.6f, 18.6f, 6.4f, 6.6f, -20f }, { 11.4f, 18.4f, 6.8f, 7.4f, 45f }, { 17.2f, 13f, 4.4f, 3.2f, -50f },
                { 16.8f, 18f, 6.6f, 6f, 10f }, { 6.6f, 26f, 9f, 10f, -35f }, { -4.6f, 20.4f, 6f, 5f, 35f }, { 22.6f, 18.5f, 7f, 7f, -15f }, { -13f, 24.5f, 8f, 6f, 20f },
            };
            for (int i = 0; i < cliffs.GetLength(0); i++)
                DungeonKit.VillageCliff(g, new Vector3(cliffs[i, 0], -0.3f + Height(cliffs[i, 0], cliffs[i, 1]) * 0.6f, cliffs[i, 1]), cliffs[i, 2], cliffs[i, 3], cliffs[i, 4]);
            // yamacın dibine dökülen taşlar; ağzın önü açık
            Random r = new Random(53);
            for (float x = -3f; x < HalfX; x += 0.55f + (float)r.NextDouble() * 0.7f)
            {
                if (Mathf.Abs(x - DoorSpot.x) < 2.7f)
                    continue;
                DungeonKit.VillageRock(g, r.Next(6), OnGround(x, 12.1f + (float)r.NextDouble() * 0.9f, 0.08f), 0.3f + (float)r.NextDouble() * 0.75f, (float)r.NextDouble() * 360f, false);
            }
        }

        // ---------------- evler, ağaçlar ----------------

        private static void BuildHouses(GameObject root)
        {
            GameObject a = DungeonKit.House(root, "Ev 1", OnGround(-17.6f, 15.4f, 0.2f), -38f, 6f, new Color(1.1f, 0.94f, 0.82f), "KoyEv1");
            DungeonKit.Window(a, new Vector3(-1f, 1.75f, -0.44f * 6.56f), 180f);
            DungeonKit.Window(a, new Vector3(1f, 1.75f, -0.44f * 6.56f), 180f);
            DungeonKit.ChimneySmoke(a, new Vector3(0.17f * 6.56f, 0.93f * 6.56f, -0.17f * 6.56f));
            GameObject b = DungeonKit.House(root, "Ev 2", OnGround(20f, 5.2f, 0.2f), 62f, 5.8f, new Color(1f, 0.98f, 1.02f), "KoyEv2");
            DungeonKit.Window(b, new Vector3(-0.95f, 1.75f, -0.44f * 6.34f), 180f);
            DungeonKit.Window(b, new Vector3(0.95f, 1.75f, -0.44f * 6.34f), 180f);
        }

        // meşeler (x, z, boy, dönüş). Kamera güneyden 40° bakar: oyuncunun girebildiği yerde kamerayla arasına ağaç
        // girmesin diye (Emre, 2026-12-15) çitin içindeki iki meşe çitin dışına, sol arka köşedeki çam arkaya alındı;
        // sağdaki meşe evin önünde kalsın diye oradaki çam geriye.
        private static readonly float[,] Oaks = { { 18f, -2.4f, 6.6f, 40f }, { -17.6f, 4.4f, 5.6f, 200f }, { -22f, 4f, 7.5f, 90f }, { 21f, -5f, 6.5f, 140f } };

        // çamlar (x, z, boy); dönüşleri sıradan
        private static readonly float[,] Pines =
        {
            { -13.4f, 13.6f, 8.5f }, { -4f, 12.9f, 7.2f },
            { -5.6f, 15f, 9f }, { -9.4f, 16.4f, 10f }, { -12.8f, 18f, 9.5f }, { -2.4f, 17f, 8f },
            { -17f, 8.8f, 8f }, { -18.6f, 0.6f, 7.5f }, { -17.4f, -6.2f, 6.2f }, { -21.5f, -2f, 8.5f }, { -24f, 10f, 10f }, { -22.5f, 19f, 11f },
            { 16.9f, 9.4f, 7.6f }, { 23.8f, -2f, 7f }, { 18.6f, -8f, 6.4f }, { 23.4f, 1f, 8.5f }, { 24f, 10.4f, 10f }, { 20f, 14f, 9f },
            { 7.6f, 19.6f, 7f }, { 14f, 19.4f, 8.5f }, { -9f, 20.6f, 10f }, { -17.5f, 23f, 11f }, { 0.6f, 21.4f, 8.5f }, { 9.4f, 25f, 9f }, { -1f, 27f, 11f },
            { 18f, 26f, 11f }, { -27f, 15f, 11f }, { 28f, 16f, 11f }, { -27f, 3f, 9f }, { 27.5f, -4f, 8f },
        };

        private static void BuildTrees(GameObject root)
        {
            GameObject g = new GameObject("Agaclar");
            g.transform.SetParent(root.transform, false);
            for (int i = 0; i < Oaks.GetLength(0); i++)
                DungeonKit.Tree(g, true, OnGround(Oaks[i, 0], Oaks[i, 1]), Oaks[i, 2], Oaks[i, 3], i < 2);
            for (int i = 0; i < Pines.GetLength(0); i++)
                DungeonKit.Tree(g, false, OnGround(Pines[i, 0], Pines[i, 1]), Pines[i, 2], i * 83f, i < 2);
        }

        // Kurulu köyde ağaçları yukarıdaki yerlere taşır; köy baştan kurulmaz (ortak malzemeler kirlenmesin).
        // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.KoyEnvironment.PlaceTrees -quit
        public static void PlaceTrees()
        {
            Scene scene = EditorSceneManager.OpenScene(KoySceneBuilder.ScenePath, OpenSceneMode.Single);
            Transform g = GameObject.Find("Koy/Agaclar").transform;
            int oaks = Oaks.GetLength(0), pines = Pines.GetLength(0);
            if (g.childCount != oaks + pines)
                throw new InvalidOperationException("Köyde " + g.childCount + " ağaç var, " + (oaks + pines) + " bekleniyordu.");
            for (int i = 0; i < g.childCount; i++)
            {
                Transform t = g.GetChild(i);
                bool oak = i < oaks;
                if (t.name != (oak ? "Mese" : "Cam"))
                    throw new InvalidOperationException(i + ". ağaç " + t.name + ", sıra bozuk.");
                int k = oak ? i : i - oaks;
                float[,] list = oak ? Oaks : Pines;
                t.localPosition = OnGround(list[k, 0], list[k, 1]);
                t.localRotation = Quaternion.Euler(0f, oak ? Oaks[k, 3] : k * 83f, 0f);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[OLCUM] köyün ağaçları yerleştirildi");
        }

        // ---------------- küçük şeyler ----------------

        private static void BuildClutter(GameObject root)
        {
            GameObject g = new GameObject("Esya");
            g.transform.SetParent(root.transform, false);
            DungeonKit.Well(g, new Vector3(-8.6f, 0f, 0.9f), 24f);
            DungeonKit.LanternPost(g, new Vector3(-12.9f, 0f, -0.3f), 0f);
            DungeonKit.LanternPost(g, new Vector3(-3.9f, 0f, 8.3f), 180f);
            DungeonKit.LanternPost(g, new Vector3(8.8f, 0f, -6.8f), 180f);
            DungeonKit.LanternPost(g, new Vector3(2.7f, 0f, 9.6f), 0f);
            DungeonKit.Bench(g, new Vector3(-5.2f, 0f, 3.9f), 62f, 1.7f);
            DungeonKit.Bench(g, new Vector3(6.9f, 0f, -1.6f), 8f, 1.7f);
            DungeonKit.Cart(g, new Vector3(-9.6f, 0f, -6.2f), 118f);
            DungeonKit.Barrel(g, new Vector3(-7.4f, 0f, -7.2f), 0.9f);
            DungeonKit.LogPile(g, new Vector3(13.2f, 0f, -3.6f), 4f, 3);
            DungeonKit.Prop(g, "Sandik", "Sandik", new Vector3(-13.3f, 0f, -6.8f), 14f, 0.85f, true);
            // çayıra serpilmiş taşlar
            Random r = new Random(67);
            int placed = 0;
            for (int guard = 0; placed < 46 && guard < 900; guard++)
            {
                float x = ((float)r.NextDouble() - 0.5f) * 31f, z = Mathf.Lerp(Front - 1.5f, Back, (float)r.NextDouble());
                DungeonKit.GroundMix m = Mix(x, z);
                if (Mathf.Max(m.Dirt, m.Stone) > 0.3f || Flat(x, z, ShopSpot) < 4f || (Mathf.Abs(x) < 10f && r.NextDouble() < 0.5))
                    continue;
                DungeonKit.VillageRock(g, r.Next(6), OnGround(x, z, 0.04f), 0.12f + Mathf.Pow((float)r.NextDouble(), 2f) * 0.5f, (float)r.NextDouble() * 360f, false);
                placed++;
            }
        }

        private static void Box(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }
    }
}

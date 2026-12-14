using System;
using System.Collections.Generic;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Echoborne.EditorTools
{
    // Oda 1'in çıkışı (Emre, 2026-12-14): sağ duvarda taş çerçeveli demir parmaklık, ardında aşağı inen merdiven;
    // arka duvarın önünde anahtar sandığı. Kurulmuş bir odanın üstünde çalışır: sağ duvarı, sınırını ve dış zemini
    // kapı yerinde açar. İki kez çalıştırılırsa önceki çıkışı silip yeniden kurar.
    public static partial class DungeonKit
    {
        public const float DoorZ = 2f;
        public const float KeyChestX = 0f, KeyChestZ = 12.6f;

        private const string ExitName = "Oda Cikisi";
        private const string ExitFolder = ArtGen.Folder + "/Cikis/";
        private const float DoorWidth = 2.8f, PostWidth = 0.7f, SillDepth = 0.85f;
        private const float StepDown = 0.3f, StepRun = 0.42f, ShaftWall = 0.35f, ShaftLength = 8f;
        private const int StepCount = 12;

        private static Mesh[] exitBlocks;
        private static Material[] exitStone;

        public static void RoomExitDecor(GameObject arena, float half)
        {
            Transform old = arena.transform.Find(ExitName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            exitBlocks = new Mesh[6];
            for (int i = 0; i < exitBlocks.Length; i++)
                exitBlocks[i] = ArtGen.SaveMesh(ArtGen.Block(940 + i, 0.14f, 0.018f), ExitFolder + "KapiBlok_" + i + ".asset");
            exitStone = new[]
            {
                ArtGen.Mat("DuvarTasA", new Color(0.22f, 0.22f, 0.24f), 0.14f),
                ArtGen.Mat("DuvarTasB", new Color(0.17f, 0.17f, 0.19f), 0.14f),
                ArtGen.Mat("DuvarTasC", new Color(0.25f, 0.245f, 0.25f), 0.14f),
            };

            GameObject root = new GameObject(ExitName);
            root.transform.SetParent(arena.transform, false);
            OpenWall(arena, half);
            ExitColliders(root, half);
            GameObject gate = DoorFrame(root, half);
            Shaft(root, half);
            Transform lid, key;
            Light glow;
            GameObject chest = KeyChest(root, out lid, out key, out glow);

            RoomExit exit = root.AddComponent<RoomExit>();
            SetAll(exit, ("chest", chest.transform), ("lid", lid), ("key", key), ("chestLight", glow), ("gate", gate.transform),
                ("blocker", root.transform.Find("Carpisma/Kapi").GetComponent<BoxCollider>()), ("leaveX", half + SillDepth + StepRun * 4f));
            ChestBow(exit);
        }

        // ---------------- odada yer açma ----------------

        private static void OpenWall(GameObject arena, float half)
        {
            // duvar iki parça olur, arası çerçeve
            float o = half + WallDepth * 0.5f, gap = DoorWidth * 0.5f + PostWidth;
            Transform walls = arena.transform.Find("Duvarlar");
            foreach (string n in new[] { "Duvar Sag", "Duvar Sag On", "Duvar Sag Arka" })
                Remove(walls, n);
            WallRun(walls.gameObject, "Duvar Sag On", new Vector3(o, 0f, -half), new Vector3(o, 0f, DoorZ - gap), 1f, 2);
            WallRun(walls.gameObject, "Duvar Sag Arka", new Vector3(o, 0f, DoorZ + gap), new Vector3(o, 0f, half), 1f, 0);

            // sınır ve zemin kutularının yenileri çıkışın altında
            Transform col = arena.transform.Find("Carpisma");
            Remove(col, "Zemin");
            Remove(col, "Sinir Sag");

            // dış zeminde merdiven boşluğu
            Transform back = arena.transform.Find("Arka Plan");
            Material ground = ArtGen.Mat("DisZemin", new Color(0.07f, 0.07f, 0.08f), 0.3f);
            foreach (string n in new[] { "Dis Zemin", "Dis Zemin Sag", "Dis Zemin On", "Dis Zemin Arka" })
                Remove(back, n);
            float e = half + 45f, ledge = -(half + WallDepth) - LedgeWidth;
            float x0 = half + SillDepth, x1 = x0 + ShaftLength, z0 = DoorZ - DoorWidth * 0.5f - ShaftWall, z1 = DoorZ + DoorWidth * 0.5f + ShaftWall;
            FlatQuad(back.gameObject, "Dis Zemin", "DisZemin", ground, -e, x0, ledge, e, -0.03f);
            FlatQuad(back.gameObject, "Dis Zemin Sag", "DisZemin_Sag", ground, x1, e, ledge, e, -0.03f);
            FlatQuad(back.gameObject, "Dis Zemin On", "DisZemin_On", ground, x0, x1, ledge, z0, -0.03f);
            FlatQuad(back.gameObject, "Dis Zemin Arka", "DisZemin_Arka", ground, x0, x1, z1, e, -0.03f);

            // merdivenin üstüne ve kameranın önüne düşen kayalar
            Bounds view = new Bounds();
            view.SetMinMax(new Vector3(half + 0.9f, -20f, DoorZ - 5f), new Vector3(x1, 20f, DoorZ + 3f));
            Clear(back.Find("Ucurum Sag"), r => r.bounds.Intersects(view));
            // dayandığı kaya kalkan kristal öbeği havada kalmasın
            foreach (Transform t in back.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Kristal Obegi") && t.position.x > half && Mathf.Abs(t.position.z - DoorZ) < 7.5f).ToArray())
                Object.DestroyImmediate(t.gameObject);

            // kapının önündeki dekor ve meşale
            Bounds path = new Bounds();
            path.SetMinMax(new Vector3(half - 3f, -1f, DoorZ - 1.7f), new Vector3(half + 1f, 5f, DoorZ + 2.2f));
            Clear(arena.transform.Find("Moloz"), r => path.Contains(r.bounds.center));
            Clear(arena.transform.Find("Pacavralar"), r => path.Contains(r.bounds.center));
            Transform lights = arena.transform.Find("Isiklar");
            foreach (Transform t in lights.Cast<Transform>().Where(t => t.name == "Mesale" && t.localPosition.x > half - 0.5f && Mathf.Abs(t.localPosition.z - DoorZ) < 3.4f).ToArray())
                Object.DestroyImmediate(t.gameObject);
            foreach (float side in new[] { -1f, 1f })
                Torch(lights.gameObject, new Vector3(half - 0.03f, 1.55f, DoorZ + side * (gap + 0.55f)), -90f);
        }

        private static void Remove(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null)
                Object.DestroyImmediate(t.gameObject);
        }

        private static void Clear(Transform parent, Predicate<Renderer> hit)
        {
            foreach (Renderer r in parent.GetComponentsInChildren<Renderer>().Where(r => hit(r)).ToArray())
                Object.DestroyImmediate(r.gameObject);
        }

        // ---------------- çarpışma ----------------

        private static void ExitColliders(GameObject root, float half)
        {
            GameObject col = new GameObject("Carpisma");
            col.transform.SetParent(root.transform, false);
            float sill = half + SillDepth, far = half + 2f, inner = DoorWidth * 0.5f, end = sill + ShaftLength;
            ColliderBox(col, "Zemin", new Vector3((sill - far) * 0.5f, -0.5f, 0f), new Vector3(sill + far, 1f, far * 2f));
            ColliderBox(col, "Sinir Sag On", new Vector3(half + 0.5f, 1.5f, (DoorZ - inner - far) * 0.5f), new Vector3(1f, 3f, DoorZ - inner + far));
            ColliderBox(col, "Sinir Sag Arka", new Vector3(half + 0.5f, 1.5f, (DoorZ + inner + far) * 0.5f), new Vector3(1f, 3f, far - DoorZ - inner));
            ColliderBox(col, "Kapi", new Vector3(half + 0.45f, 1.5f, DoorZ), new Vector3(0.5f, 3f, DoorWidth + 0.2f));
            // basamakların ortasından geçen eğim
            float run = StepCount * StepRun, drop = StepCount * StepDown, slope = Mathf.Atan2(drop, run);
            Vector3 up = new Vector3(Mathf.Sin(slope), Mathf.Cos(slope), 0f);
            GameObject ramp = ColliderBox(col, "Merdiven Egimi", new Vector3(sill + run * 0.5f, -drop * 0.5f, DoorZ) - up * 0.5f,
                new Vector3(run / Mathf.Cos(slope), 1f, DoorWidth));
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, -slope * Mathf.Rad2Deg);
            ColliderBox(col, "Merdiven Dibi", new Vector3((sill + run + end) * 0.5f, -drop - 0.5f, DoorZ), new Vector3(end - sill - run + 0.1f, 1f, DoorWidth));
            foreach (float side in new[] { -1f, 1f })
                ColliderBox(col, "Merdiven Yani", new Vector3((sill + end) * 0.5f, -0.5f, DoorZ + side * (inner + 0.3f)), new Vector3(ShaftLength, 8f, 0.6f));
            ColliderBox(col, "Merdiven Sonu", new Vector3(end + 0.3f, -1f, DoorZ), new Vector3(0.6f, 7f, DoorWidth));
        }

        private static GameObject ColliderBox(GameObject parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
            return go;
        }

        // ---------------- kapı ----------------

        // iki taş ayak, üstte kilit taşlı lento, eşik ve demir parmaklık; parmaklığı döndürür
        private static GameObject DoorFrame(GameObject root, float half)
        {
            GameObject g = new GameObject("Kapi Cercevesi");
            g.transform.SetParent(root.transform, false);
            Random r = new Random(951);
            float x = half + 0.35f, post = (DoorWidth + PostWidth) * 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                float y = 0f;
                foreach (float h in new[] { 0.95f, 0.85f, 0.95f, 0.85f })
                {
                    float w = PostWidth + 0.06f + (float)r.NextDouble() * 0.1f;
                    StoneBlock(g, "Ayak", r, new Vector3(x, y, DoorZ + side * post), new Vector3(1.05f + (float)r.NextDouble() * 0.1f, h, w));
                    y += h - 0.01f;
                }
            }
            // lento: ortadaki kilit taşı yüksek
            float[] width = { 0.95f, 0.85f, 0.8f, 0.85f, 0.95f };
            float z = DoorZ - width.Sum() * 0.5f;
            for (int i = 0; i < width.Length; i++)
            {
                float h = i == 2 ? 0.95f : 0.72f;
                StoneBlock(g, "Lento", r, new Vector3(x, 3.55f - (i == 2 ? 0.1f : 0f), z + width[i] * 0.5f), new Vector3(i == 2 ? 1.25f : 1.1f, h, width[i] + 0.02f));
                z += width[i];
            }
            StoneBlock(g, "Esik", r, new Vector3(half + SillDepth * 0.5f, -0.42f, DoorZ), new Vector3(SillDepth + 0.1f, 0.45f, DoorWidth + 0.1f));

            GameObject gate = new GameObject("Parmaklik");
            gate.transform.SetParent(root.transform, false);
            gate.transform.localPosition = new Vector3(x, 0f, DoorZ);
            Material iron = ArtGen.Mat("ParmaklikDemiri", new Color(0.36f, 0.33f, 0.31f), 0.55f, 0.55f);
            Material brass = Brass();
            const int bars = 8;
            for (int i = 0; i < bars; i++)
                Shape(gate.transform, PrimitiveType.Cylinder, "Cubuk", new Vector3(0f, 1.78f, Mathf.Lerp(-1.27f, 1.27f, i / (bars - 1f))), new Vector3(0.1f, 1.76f, 0.1f), iron);
            foreach (float y in new[] { 0.3f, 1.45f, 2.6f })
                Shape(gate.transform, PrimitiveType.Cube, "Kusak", new Vector3(0f, y, 0f), new Vector3(0.14f, 0.13f, DoorWidth - 0.06f), iron);
            Shape(gate.transform, PrimitiveType.Cube, "Kilit", new Vector3(-0.1f, 1.45f, 0f), new Vector3(0.12f, 0.46f, 0.4f), brass);
            Shape(gate.transform, PrimitiveType.Cube, "Anahtar Deligi", new Vector3(-0.165f, 1.42f, 0f), new Vector3(0.02f, 0.18f, 0.06f), ArtGen.Mat("UcurumDibi", new Color(0.02f, 0.02f, 0.03f), 0.1f));
            return gate;
        }

        private static GameObject StoneBlock(GameObject parent, string name, Random r, Vector3 foot, Vector3 size)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent.transform, false);
            b.transform.localPosition = foot;
            b.transform.localRotation = Quaternion.Euler(0f, r.Next(2) * 180f, 0f);
            b.transform.localScale = size;
            b.AddComponent<MeshFilter>().sharedMesh = exitBlocks[r.Next(exitBlocks.Length)];
            b.AddComponent<MeshRenderer>().sharedMaterial = exitStone[r.Next(exitStone.Length)];
            b.isStatic = true;
            return b;
        }

        private static GameObject Shape(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.name = name;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return p;
        }

        private static Material Brass() { return ArtGen.Mat("Pirinc", new Color(0.62f, 0.43f, 0.16f), 0.6f, 0.8f, new Color(0.16f, 0.09f, 0.015f)); }

        // ---------------- merdiven kuyusu ----------------

        private static void Shaft(GameObject root, float half)
        {
            GameObject g = new GameObject("Merdiven");
            g.transform.SetParent(root.transform, false);
            Random r = new Random(963);
            float sill = half + SillDepth, drop = StepCount * StepDown, bottom = -drop - 0.6f;
            for (int s = 0; s < StepCount; s++)
            {
                float top = -(s + 1) * StepDown + StepDown * 0.5f, cut = 0.35f + (float)r.NextDouble() * 0.3f, at = 0f;
                foreach (float to in new[] { cut, 1f })
                {
                    float w = (to - at) * DoorWidth, h = top - bottom - (float)r.NextDouble() * 0.03f;
                    StoneBlock(g, "Basamak " + s, r, new Vector3(sill + (s + 0.5f) * StepRun, bottom, DoorZ + ((at + to) * 0.5f - 0.5f) * DoorWidth), new Vector3(StepRun + 0.05f, h, w - 0.02f));
                    at = to;
                }
            }
            float foot = sill + StepCount * StepRun, end = sill + ShaftLength;
            StoneBlock(g, "Dip", r, new Vector3((foot + end) * 0.5f, bottom, DoorZ), new Vector3(end - foot + 0.1f, 0.6f, DoorWidth));
            // kuyunun iki yanı: sıra sıra taş, üstleri dış zeminin az üstünde
            foreach (float side in new[] { -1f, 1f })
            {
                int row = 0;
                for (float y = bottom; y < 0.2f; y += 0.6f, row++)
                    for (float x = sill - (row % 2) * 0.5f; x < end;)
                    {
                        float w = 1f + (float)r.NextDouble() * 0.5f;
                        float a = Mathf.Max(sill, x), b = Mathf.Min(end, x + w);
                        if (b - a > 0.1f)
                            StoneBlock(g, "Kuyu Tasi", r, new Vector3((a + b) * 0.5f, y, DoorZ + side * (DoorWidth + ShaftWall) * 0.5f), new Vector3(b - a + 0.01f, 0.61f, ShaftWall + (float)r.NextDouble() * 0.05f));
                        x += w;
                    }
            }
            // dipte karanlık geçit
            Shape(g.transform, PrimitiveType.Cube, "Karanlik", new Vector3(end + 0.05f, -drop + 1.6f, DoorZ), new Vector3(0.1f, 4.6f, DoorWidth + ShaftWall * 2f), ArtGen.Mat("UcurumDibi", new Color(0.02f, 0.02f, 0.03f), 0.1f)).isStatic = true;

            // aşağıdan Oda 2'nin kor ışığı vurur; parmaklığın ardındaki, çubukları karanlıktan ayırır
            ShaftLight(g, "Kuyu Koru", new Vector3(foot + 0.6f, -drop + 1.3f, DoorZ), 14f, 8f);
            ShaftLight(g, "Kapi Koru", new Vector3(sill + 0.5f, 1.1f, DoorZ), 5f, 5f);
        }

        private static void ShaftLight(GameObject parent, string name, Vector3 pos, float intensity, float range)
        {
            Light l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent.transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.4f, 0.13f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ---------------- anahtar sandığı ----------------

        private static GameObject KeyChest(GameObject root, out Transform lid, out Transform key, out Light glow)
        {
            const float w = 1.6f, d = 0.95f, h = 0.62f;
            GameObject c = new GameObject("Anahtar Sandigi");
            c.transform.SetParent(root.transform, false);
            c.transform.localPosition = new Vector3(KeyChestX, 0f, KeyChestZ);
            BoxCollider col = c.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(w, 1.1f, d);

            Material wood = ArtGen.Mat("Ahsap", new Color(0.26f, 0.17f, 0.1f), 0.3f);
            Material dark = ArtGen.Mat("AhsapKoyu", new Color(0.13f, 0.085f, 0.05f), 0.35f);
            Material iron = ArtGen.Mat("ParmaklikDemiri", new Color(0.36f, 0.33f, 0.31f), 0.55f, 0.55f);
            Material brass = Brass();

            // gövde: önü arkası tahta sıraları, içi boş
            for (int i = 0; i < 3; i++)
            {
                float y = (i + 0.5f) * h / 3f;
                Material m = i == 1 ? dark : wood;
                foreach (float side in new[] { -1f, 1f })
                {
                    Shape(c.transform, PrimitiveType.Cube, "Tahta", new Vector3(0f, y, side * (d * 0.5f - 0.04f)), new Vector3(w - 0.02f * i, h / 3f - 0.012f, 0.08f), m);
                    Shape(c.transform, PrimitiveType.Cube, "Yan Tahta", new Vector3(side * (w * 0.5f - 0.04f), y, 0f), new Vector3(0.08f, h / 3f - 0.012f, d - 0.16f), m);
                }
            }
            Shape(c.transform, PrimitiveType.Cube, "Taban", new Vector3(0f, 0.06f, 0f), new Vector3(w - 0.1f, 0.06f, d - 0.1f), dark);
            Shape(c.transform, PrimitiveType.Cube, "Ic Isik", new Vector3(0f, 0.3f, 0f), new Vector3(w - 0.2f, 0.02f, d - 0.2f), ArtGen.Mat("SandikIci", new Color(0.9f, 0.55f, 0.15f), 0.2f, 0f, new Color(3.2f, 1.7f, 0.4f)));
            foreach (float x in new[] { -0.55f, 0.55f })
                foreach (float side in new[] { -1f, 1f })
                    Shape(c.transform, PrimitiveType.Cube, "Cember", new Vector3(x, h * 0.5f, side * (d * 0.5f + 0.005f)), new Vector3(0.12f, h + 0.02f, 0.03f), iron);

            // kapak: yarım fıçı, menteşe arkada
            GameObject lidGo = new GameObject("Kapak");
            lidGo.transform.SetParent(c.transform, false);
            lidGo.transform.localPosition = new Vector3(0f, h, d * 0.5f);
            LidPart(lidGo, "Kapak Tahtasi", BarrelLid("SandikKapagi", w, d, 0.4f), wood, 0f);
            Mesh band = BarrelLid("SandikKapakCemberi", 0.12f, d + 0.04f, 0.425f);
            LidPart(lidGo, "Kapak Cemberi", band, iron, -0.55f);
            LidPart(lidGo, "Kapak Cemberi", band, iron, 0.55f);
            Shape(lidGo.transform, PrimitiveType.Cube, "Kilit", new Vector3(0f, -0.04f, -d - 0.03f), new Vector3(0.24f, 0.28f, 0.06f), brass);
            lid = lidGo.transform;

            // anahtar: halka, gövde, iki diş
            GameObject k = new GameObject("Anahtar");
            k.transform.SetParent(c.transform, false);
            k.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            Material gold = ArtGen.Mat("AnahtarPirinci", new Color(0.85f, 0.6f, 0.2f), 0.7f, 0.8f, new Color(1.1f, 0.65f, 0.14f));
            GameObject ring = new GameObject("Halka");
            ring.transform.SetParent(k.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            ring.AddComponent<MeshFilter>().sharedMesh = ArtGen.SaveMesh(ArtGen.ChainLink(0.34f, 0.36f, 0.04f), ExitFolder + "AnahtarHalkasi.asset");
            ring.AddComponent<MeshRenderer>().sharedMaterial = gold;
            Shape(k.transform, PrimitiveType.Cylinder, "Govde", new Vector3(0f, -0.06f, 0f), new Vector3(0.07f, 0.27f, 0.07f), gold);
            Shape(k.transform, PrimitiveType.Cube, "Dis", new Vector3(0.1f, -0.28f, 0f), new Vector3(0.16f, 0.06f, 0.05f), gold);
            Shape(k.transform, PrimitiveType.Cube, "Dis", new Vector3(0.08f, -0.16f, 0f), new Vector3(0.12f, 0.06f, 0.05f), gold);
            key = k.transform;

            glow = new GameObject("Sandik Isigi").AddComponent<Light>();
            glow.transform.SetParent(c.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.5f, -0.7f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.32f);
            glow.intensity = 9f;
            glow.range = 6f;
            glow.shadows = LightShadows.None;
            return c;
        }

        private static void LidPart(GameObject lid, string name, Mesh mesh, Material mat, float x)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(lid.transform, false);
            p.transform.localPosition = new Vector3(x, 0f, 0f);
            p.AddComponent<MeshFilter>().sharedMesh = mesh;
            p.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Yarım fıçı: x boyunca uzanır, menteşesi z = 0'da, öne (−z) doğru depth kadar. Dışbükey, yüzleri düz gölgeli.
        private static Mesh BarrelLid(string name, float width, float depth, float height)
        {
            const int n = 8;
            Vector2[] arc = new Vector2[n + 1];   // (z, y)
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n;
                arc[i] = new Vector2((Mathf.Cos(a) - 1f) * depth * 0.5f, Mathf.Sin(a) * height);
            }
            Vector3 mid = new Vector3(0f, height * 0.4f, -depth * 0.5f);
            List<Vector3> v = new List<Vector3>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - mid) < 0f)
                    (b, c) = (c, b);
                v.Add(a); v.Add(b); v.Add(c);
            }
            Vector3 P(int i, float x) { return new Vector3(x, arc[i].y, arc[i].x); }
            float h = width * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                int j = (i + 1) % (n + 1);       // son parça alttaki düz yüz
                Tri(P(i, -h), P(j, -h), P(j, h));
                Tri(P(i, -h), P(j, h), P(i, h));
                if (i == 0 || i == n) continue;
                Tri(P(0, -h), P(i, -h), P(i + 1, -h));
                Tri(P(0, h), P(i, h), P(i + 1, h));
            }
            Mesh m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(Enumerable.Range(0, v.Count).ToList(), 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return ArtGen.SaveMesh(m, ExitFolder + name + ".asset");
        }
    }
}

using System.Collections.Generic;
using System.IO;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoborne.EditorTools
{
    // Golem prefabı: yontulmuş, kenarları yuvarlak taş bloklardan bir yapı. Taşları içeriden yankı
    // enerjisi tutar: bel, boyun, omuz ve dirsek aralıklarından mavi ışık sızar, bazı taşlarda
    // yankı halkası oyması parlar. İri ön kollar ve yumruklar, omuzlar arasına gömük küçük baş.
    // Taşlar ayaktan başa sıralanır: doğuşta da bu sırayla yerine oturur.
    public static partial class DungeonKit
    {
        public const string GolemPrefabPath = "Assets/Prefabs/Golem.prefab";
        private const string GolemFolder = ArtGen.Folder + "/Golem/";
        private static Mesh[] blocks;
        private static System.Random tilt;   // taşlara hafif eğim: dizilim makine gibi kusursuz durmasın

        public static Golem BuildGolemPrefab()
        {
            blocks = new Mesh[6];
            for (int i = 0; i < blocks.Length; i++)
                blocks[i] = ArtGen.SaveMesh(ArtGen.Block(500 + i, 0.4f, 0.075f), GolemFolder + "Blok_" + i + ".asset");
            tilt = new System.Random(9);
            Mesh rune = ArtGen.SaveMesh(ArtGen.EchoRings(), GolemFolder + "YankiOyma.asset");

            Material stone = ArtGen.Mat("GolemTasi", new Color(0.21f, 0.225f, 0.235f), 0.22f);
            Material stoneDark = ArtGen.Mat("GolemTasiKoyu", new Color(0.15f, 0.165f, 0.175f), 0.3f);
            Material glow = ArtGen.Mat("YankiCekirdek", new Color(0.25f, 0.5f, 0.9f), 0.6f, 0f, new Color(0.35f, 0.7f, 1.6f) * 2.2f);
            Material seamMat = ArtGen.Mat("YankiAralik", new Color(0.15f, 0.4f, 0.95f), 0.5f, 0f, new Color(0.1f, 0.42f, 1.5f) * 1.5f);
            Material runeMat = ArtGen.Mat("YankiOyma", new Color(0.1f, 0.22f, 0.45f), 0.4f, 0f, new Color(0.08f, 0.3f, 1f) * 0.75f);
            Material ringMat = ArtGen.Mat("GolemUyari", new Color(0.15f, 0.4f, 1f, 0.5f), 0.5f, 0f, new Color(0.12f, 0.38f, 1.4f) * 0.9f, true);
            Mesh ring = ArtGen.SaveMesh(Annulus(0.95f, 1.15f, 48), GolemFolder + "UyariHalkasi.asset");

            GameObject root = new GameObject("Golem");
            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 2.2f;
            cc.radius = 0.6f;
            cc.center = new Vector3(0f, 1.1f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;
            // yavaş yürür: yüksek kare hızında kare başı adım 0,001 m'nin altına inip yutuluyordu
            cc.minMoveDistance = 0f;

            GameObject body = new GameObject("Govde");
            body.transform.SetParent(root.transform, false);
            List<Transform> stones = new List<Transform>();
            List<Transform> seams = new List<Transform>();
            List<Transform> marks = new List<Transform>();
            List<Renderer> flash = new List<Renderer>();

            // bacaklar: kısa, kalın, ayrık
            foreach (float s in new[] { -1f, 1f })
            {
                stones.Add(Blk(body, "Ayak", 0, new Vector3(0.42f * s, 0.14f, 0.12f), new Vector3(0.56f, 0.28f, 0.72f), 6f * s, stoneDark, flash));
                stones.Add(Blk(body, "Baldir", 1, new Vector3(0.4f * s, 0.54f, 0f), new Vector3(0.48f, 0.52f, 0.5f), -5f * s, stone, flash));
            }
            // gövde: leğen, bel aralığı (ışık), karın, geniş göğüs, kambur sırt
            stones.Add(Blk(body, "Legen", 2, new Vector3(0f, 0.92f, -0.02f), new Vector3(0.96f, 0.38f, 0.64f), 3f, stone, flash));
            seams.Add(Glow(body, "Bel Isigi", new Vector3(0f, 1.13f, 0.02f), new Vector3(0.9f, 0.1f, 0.6f), seamMat));
            stones.Add(Blk(body, "Karin", 3, new Vector3(0f, 1.38f, 0.04f), new Vector3(1.06f, 0.44f, 0.74f), -4f, stone, flash));
            // göğüs iki bloktan: çekirdek aralarındaki yarıktan görünür
            stones.Add(Blk(body, "Gogus Sol", 4, new Vector3(-0.39f, 1.9f, 0.06f), new Vector3(0.74f, 0.62f, 0.96f), 3f, stone, flash));
            stones.Add(Blk(body, "Gogus Sag", 0, new Vector3(0.39f, 1.88f, 0.06f), new Vector3(0.74f, 0.6f, 0.96f), -4f, stone, flash));
            stones.Add(Blk(body, "Sirt", 5, new Vector3(0f, 2.16f, -0.3f), new Vector3(1.1f, 0.42f, 0.6f), -3f, stoneDark, flash));
            foreach (float s in new[] { -1f, 1f })
            {
                seams.Add(Glow(body, "Omuz Eklemi", new Vector3(0.86f * s, 1.86f, 0.02f), new Vector3(0.16f, 0.36f, 0.42f), seamMat));
                Transform shoulder = Blk(body, "Omuz", 0, new Vector3(0.98f * s, 2.08f, 0f), new Vector3(0.64f, 0.56f, 0.72f), 8f * s, stoneDark, flash);
                stones.Add(shoulder);
                marks.Add(Rune(shoulder, rune, runeMat, Vector3.forward, 0.17f, 0.5f));
            }

            // kollar: omuz ekseninden sarkar; ön kol ve yumruk iri, yumruk dize iner
            Transform[] arms = new Transform[2];
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1f : 1f;
                GameObject pivot = new GameObject(k == 0 ? "Kol Sol" : "Kol Sag");
                pivot.transform.SetParent(body.transform, false);
                pivot.transform.localPosition = new Vector3(1.16f * s, 1.9f, 0.05f);
                arms[k] = pivot.transform;
                stones.Add(Blk(pivot, "Pazu", 1, new Vector3(0.05f * s, -0.36f, 0f), new Vector3(0.44f, 0.46f, 0.46f), 4f, stone, flash));
                seams.Add(Glow(pivot, "Dirsek Isigi", new Vector3(0.06f * s, -0.64f, 0.03f), new Vector3(0.34f, 0.09f, 0.36f), seamMat));
                Transform fore = Blk(pivot, "Onkol", 2, new Vector3(0.09f * s, -1.0f, 0.06f), new Vector3(0.7f, 0.62f, 0.72f), -6f * s, stone, flash);
                stones.Add(fore);
                marks.Add(Rune(fore, rune, runeMat, new Vector3(s, 0f, 0f), 0.19f, 0.5f));
                stones.Add(Blk(pivot, "Yumruk", 3, new Vector3(0.11f * s, -1.53f, 0.1f), new Vector3(0.8f, 0.46f, 0.82f), 5f * s, stoneDark, flash));
            }
            // baş: küçük, omuzların arasına gömük, boyun aralığından ışık
            seams.Add(Glow(body, "Boyun Isigi", new Vector3(0f, 2.22f, 0.26f), new Vector3(0.3f, 0.08f, 0.3f), seamMat));
            Transform head = Blk(body, "Bas", 4, new Vector3(0f, 2.38f, 0.3f), new Vector3(0.4f, 0.32f, 0.4f), 0f, stone, flash);
            stones.Add(head);

            // gözler: taşlarla saçılmaz, golem toplanınca yanar, ölünce söner
            foreach (float s in new[] { -1f, 1f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                eye.name = "Goz";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(body.transform, false);
                eye.transform.localPosition = new Vector3(0.09f * s, 2.4f, 0.51f);
                eye.transform.localRotation = Quaternion.Euler(0f, 0f, -12f * s);
                eye.transform.localScale = new Vector3(0.1f, 0.035f, 0.02f);
                MeshRenderer er = eye.GetComponent<MeshRenderer>();
                er.sharedMaterial = glow;
                er.shadowCastingMode = ShadowCastingMode.Off;
                marks.Add(eye.transform);
            }

            // göğüste yankı çekirdeği: doğuşta yerden ilk o yükselir
            GameObject coreGo = new GameObject("Cekirdek");
            coreGo.transform.SetParent(body.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 1.86f, 0.4f);
            Transform shard = RockWith(coreGo, "Yanki Cekirdegi", 7, new Vector3(0f, -0.13f, 0f), 0.26f, 30f, glow, false).transform;
            shard.gameObject.isStatic = false;
            shard.localScale = new Vector3(0.24f, 0.3f, 0.18f);
            shard.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject lg = new GameObject("Yanki Isigi");
            lg.transform.SetParent(coreGo.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.4f, 0.65f, 1f);
            l.intensity = 2.4f;
            l.range = 4.5f;
            l.shadows = LightShadows.None;

            // doğuş uyarısı: yerde mavi halka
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
            ArenaSceneBuilder.SetField(dmg, "flashRenderers", flash.ToArray());
            ArenaSceneBuilder.SetField(dmg, "flashColor", new Color(0.75f, 0.85f, 1f));

            Golem golem = root.AddComponent<Golem>();
            ArenaSceneBuilder.SetField(golem, "stones", stones.ToArray());
            ArenaSceneBuilder.SetField(golem, "seams", seams.ToArray());
            ArenaSceneBuilder.SetField(golem, "marks", marks.ToArray());
            ArenaSceneBuilder.SetField(golem, "core", coreGo.transform);
            ArenaSceneBuilder.SetField(golem, "coreLight", l);
            ArenaSceneBuilder.SetField(golem, "armLeft", arms[0]);
            ArenaSceneBuilder.SetField(golem, "armRight", arms[1]);
            ArenaSceneBuilder.SetField(golem, "warnRing", warn.transform);
            root.AddComponent<GolemChaseBrain>();

            Directory.CreateDirectory(Path.GetDirectoryName(GolemPrefabPath));
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, GolemPrefabPath);
            Object.DestroyImmediate(root);
            return asset.GetComponent<Golem>();
        }

        // Taş blok: center ortası, dims boyutu (m). Blok meshinin tabanı y = 0'da.
        private static Transform Blk(GameObject parent, string name, int variant, Vector3 center, Vector3 dims, float yaw, Material mat, List<Renderer> flash)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center - new Vector3(0f, dims.y * 0.5f, 0f);
            float rx = mat != null && flash != null ? (float)(tilt.NextDouble() - 0.5) * 8f : 0f;
            float rz = mat != null && flash != null ? (float)(tilt.NextDouble() - 0.5) * 8f : 0f;
            go.transform.localRotation = Quaternion.Euler(rx, yaw, rz);
            go.transform.localScale = dims;
            go.AddComponent<MeshFilter>().sharedMesh = blocks[variant % blocks.Length];
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (flash != null)
                flash.Add(r);
            return go.transform;
        }

        // taşların arasından sızan ışık: aralığın içine gömülü parlak yassı blok
        private static Transform Glow(GameObject parent, string name, Vector3 center, Vector3 dims, Material mat)
        {
            Transform t = Blk(parent, name, 5, center, dims, 0f, mat, null);
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        // Yankı halkası oyması: taşın verilen yüzüne (yerel eksen: ±x ya da +z) yapışık, size m çapında.
        // Taşın çocuğu olur, doğuşta taşla birlikte uçar; taşın eşit olmayan ölçeği geri alınır.
        private static Transform Rune(Transform stone, Mesh mesh, Material mat, Vector3 face, float size, float height01)
        {
            GameObject go = new GameObject("Yanki Oymasi");
            go.transform.SetParent(stone, false);
            Vector3 d = stone.localScale;
            const float lift = 0.035f; // yüzeyden biraz dışarıda, pürüze gömülmesin
            if (Mathf.Abs(face.x) > 0.5f)
            {
                float s = Mathf.Sign(face.x);
                go.transform.localPosition = new Vector3(s * (0.5f + lift / d.x), height01, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 90f * s, 0f);
                // çocuğun x'i taşın z'sine, z'si taşın x'ine denk gelir
                go.transform.localScale = new Vector3(size / d.z, size / d.y, 1f / d.x);
            }
            else
            {
                go.transform.localPosition = new Vector3(0f, height01, 0.5f + lift / d.z);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = new Vector3(size / d.x, size / d.y, 1f / d.z);
            }
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        // düz halka (yerde uyarı)
        private static Mesh Annulus(float inner, float outer, int seg)
        {
            Vector3[] v = new Vector3[seg * 2];
            int[] t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * inner;
                v[i * 2 + 1] = d * outer;
                int n = (i + 1) % seg;
                t[i * 6] = i * 2; t[i * 6 + 1] = n * 2; t[i * 6 + 2] = i * 2 + 1;
                t[i * 6 + 3] = i * 2 + 1; t[i * 6 + 4] = n * 2; t[i * 6 + 5] = n * 2 + 1;
            }
            Mesh m = new Mesh { name = "UyariHalkasi" };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}

using System;
using System.IO;
using System.Linq;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echoborne.EditorTools
{
    // Köylüler (Meshy, Emre 2026-12-15): demirci ayakta, eski asker, avcı ve tüccar masada oturur. GLB'lerde Bekle ve Konus
    // klipleri var. Taburenin boyu her birinin oturuşuna göre ölçüldü, o yüzden prefabın parçasıdır.
    public static partial class DungeonKit
    {
        public const string VillagerFolder = "Assets/Prefabs/Koy/";

        public struct Villager
        {
            public string Model, Speaker, Section;
            public float Height;           // ayaktaki boyu (m)
            public float Seat;             // oturak yüksekliği (m); 0 = ayakta
            public float SeatBack;         // taburenin gövdeye göre geriye kayması (m)
            public float Upright;          // oturuşta öne yığılmanın ne kadarı düzeltilir (0..1)
            public float Reach;            // bu kadar yakından konuşulur
            public float Sink;             // klibin ayak tabanı yerden bu kadar yukarıda: gövde (ve tabure) iner (m)
            public float FootPitch;        // oturuşta ayak ucu bu kadar kalkar, topuk yere iner (derece)
        }

        public static readonly Villager Smith = new Villager { Model = "Demirci", Speaker = "Demirci", Section = "demirci", Height = 1.85f, Reach = 2.6f, Sink = 0.012f };
        public static readonly Villager Veteran = new Villager { Model = "Asker", Speaker = "Eski Asker", Section = "asker", Height = 1.8f, Seat = 0.47f, SeatBack = 0.03f, Upright = 0.3f, Reach = 2.5f, Sink = -0.012f };
        public static readonly Villager Hunter = new Villager { Model = "Avci", Speaker = "Avcı", Section = "avci", Height = 1.7f, Seat = 0.47f, SeatBack = 0.02f, Upright = 0.4f, Reach = 2.5f, Sink = 0.008f, FootPitch = 9f };
        public static readonly Villager Merchant = new Villager { Model = "Tuccar", Speaker = "Tüccar", Section = "tuccar", Height = 1.6f, Seat = 0.3f, SeatBack = 0.08f, Upright = 0.65f, Reach = 2.9f };

        [MenuItem("Echoborne/Köylüleri kur")]
        public static void BuildVillagers()
        {
            foreach (Villager v in new[] { Smith, Veteran, Hunter, Merchant })
                BuildVillager(v);
            foreach (string speaker in DialogueBook.Speakers)
                PortraitImport("Assets/Resources/Dialogue/" + DialogueBook.Portrait(speaker) + ".png");
            AssetDatabase.SaveAssets();
        }

        private static void BuildVillager(Villager who)
        {
            string model = MeshyFolder + who.Model + ".glb";
            UseLegacyClips(model);
            GameObject root = new GameObject(who.Speaker);
            GameObject turner = new GameObject("Gorunus");
            turner.transform.SetParent(root.transform, false);
            turner.transform.localPosition = Vector3.down * who.Sink;

            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(Load(model), turner.transform);
            body.name = "Govde";
            SkinnedMeshRenderer skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null)
                throw new InvalidOperationException(model + " iskeletli değil.");
            float k = who.Height / skin.sharedMesh.bounds.size.y;
            body.transform.localScale = Vector3.one * k;
            Material mat = ArtGen.Mat("Koylu" + who.Model, new Color(1.4f, 1.38f, 1.35f), 0.12f);
            mat.SetTexture("_BaseMap", MeshyTexture(who.Model + "_Renk"));
            SetDoubleSided(mat);
            skin.sharedMaterial = mat;
            skin.updateWhenOffscreen = false;
            skin.localBounds = new Bounds(skin.sharedMesh.bounds.center, Vector3.one * 2f);

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.radius = who.Seat > 0f ? 0.42f : 0.45f;
            col.height = who.Height;
            col.center = new Vector3(0f, who.Height * 0.5f, 0f);

            if (who.Seat > 0f)
                Stool(root.transform, who);

            Transform[] bones = body.GetComponentsInChildren<Transform>(true);
            Func<string, Transform> bone = name => bones.First(t => t.name == name || t.name.EndsWith(":" + name));
            NpcBody npc = root.AddComponent<NpcBody>();
            Animation anim = body.GetComponentInChildren<Animation>();
            if (anim == null || anim.GetClip("Bekle") == null || anim.GetClip("Konus") == null)
                throw new InvalidOperationException(model + " içinde Bekle ve Konus klipleri yok.");
            ArenaSceneBuilder.SetField(npc, "anim", anim);
            ArenaSceneBuilder.SetField(npc, "speaker", who.Speaker);
            ArenaSceneBuilder.SetField(npc, "seated", who.Seat > 0f);
            ArenaSceneBuilder.SetField(npc, "upright", who.Upright);
            ArenaSceneBuilder.SetField(npc, "spine", bone("Spine"));
            ArenaSceneBuilder.SetField(npc, "head", bone("Head"));
            ArenaSceneBuilder.SetField(npc, "turner", turner.transform);
            ArenaSceneBuilder.SetField(npc, "feet", new[] { bone("LeftFoot"), bone("RightFoot") });
            ArenaSceneBuilder.SetField(npc, "footPitch", who.FootPitch);
            NpcTalk talk = root.AddComponent<NpcTalk>();
            ArenaSceneBuilder.SetField(talk, "reach", who.Reach);
            ArenaSceneBuilder.SetField(talk, "section", who.Section);

            Directory.CreateDirectory(VillagerFolder);
            PrefabUtility.SaveAsPrefabAsset(root, VillagerFolder + who.Model + ".prefab");
            Object.DestroyImmediate(root);
            Debug.Log("[OLCUM] " + who.Speaker + " ölçek " + k + ", doku " + MeshyTexture(who.Model + "_Renk").format);
        }

        // kalın tahta oturak, dışa açılan dört ayak
        private static void Stool(Transform parent, Villager who)
        {
            GameObject g = new GameObject("Tabure");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0f, 0f, -who.SeatBack);
            Material wood = VillageWood(1), dark = VillageWood(0);
            float seat = who.Seat - who.Sink;   // gövde inince oturak da iner
            Shape(g.transform, PrimitiveType.Cylinder, "Oturak", new Vector3(0f, seat - 0.035f, 0f), new Vector3(0.5f, 0.035f, 0.46f), wood);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1f : 1f, z = i < 2 ? -1f : 1f, h = seat - 0.05f;
                GameObject leg = Shape(g.transform, PrimitiveType.Cube, "Ayak", new Vector3(x * 0.17f, h * 0.5f, z * 0.15f), new Vector3(0.06f, h + 0.02f, 0.06f), dark);
                leg.transform.localRotation = Quaternion.Euler(-z * 9f, 0f, x * 9f);
            }
        }

        // köyün ahşabı: zindandakinden açık, güneş görmüş. 0 koyu, 1 orta, 2 açık
        internal static Material VillageWood(int tone)
        {
            switch (tone)
            {
                case 0: return ArtGen.Mat("KoyAhsapKoyu", new Color(0.23f, 0.15f, 0.095f), 0.15f);
                case 1: return ArtGen.Mat("KoyAhsap", new Color(0.4f, 0.27f, 0.165f), 0.15f);
                default: return ArtGen.Mat("KoyAhsapAcik", new Color(0.55f, 0.4f, 0.25f), 0.15f);
            }
        }

        private static void PortraitImport(string path)
        {
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;          // kutuda küçük ekranda da düzgün küçülsün
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
    }
}

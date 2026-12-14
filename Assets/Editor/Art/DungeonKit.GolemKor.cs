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
    // Kor golemleri: Meshy'den gelen taşlar (Assets/Art/Meshy/*.glb). Her taş ayrı nesnedir ve
    // iskeletin tek bir kemiğine sabittir: yürürken esnemez, doğuşta tek tek toplanır, ölümde dağılır.
    // GLB'ler araclar/tasla.py (GolemKor) ve tasla_boss.py (A, B), tasla_c2.py (C) ile üretilir; taş adları Tas_NN_Kemik,
    // NN ayaktan başa sıradır. Hepsini aynı kurucu kurar, model başına yalnız aşağıdaki ölçüler değişir.
    public sealed class StoneGolemSpec
    {
        public string Name;          // prefab ve malzeme adı
        public string Model;         // GLB yolu
        public float Height;         // ayaktan en yüksek taşa (m)
        public float CapsuleHeight, CapsuleRadius;
        public float Health = 45f, Damage = 14f;   // B ve C'ninki başlangıç değeri, oynandıkça ayarlanacak
        public string WalkClip = "Yuru";
        public float WalkGround;     // klip 1 hızında basılı ayağın geri gidişi (boy/sn); araclar/yuru_olc.py ölçer. 0: WalkSpeed kullanılır
        public float WalkSpeed = 1.5f;
        public float MoveSpeed = 2.4f;   // m/sn; klip hızı bundan hesaplanır
        public float TurnSpeed = 220f;   // derece/sn; yakın vuruş sürerken dönmez (Emre: yoksa kaçılamaz)
        public float Glow = 2.2f;        // kor dokusunun ışıma çarpanı
        public float GatherTime = 1.5f;  // taşların toplanma süresi
        // vuruş klibi ve anları (sn, klip zamanı): kol tepede, el yere değer, kalkış; ardından oyundaki süreler
        public string SlamClip = "Vur";
        public float SlamTop = 1.4f, SlamImpact = 1.72f, SlamEnd = 1.74f;
        public float SlamWindup = 0.55f, SlamDrop = 0.12f, SlamRecover = 0.45f;
        public float SlamRange = 2.6f, SlamOffset = 1.2f, SlamRadius = 3f;
        public float SlamCooldown = 1.8f;
        public SlamStep[] FollowUps = new SlamStep[0];              // oyuncu dibindeyse peş peşe gelen vuruşlar
        public Action<GameObject, StoneGolemSpec> Attacks;          // yere vurma dışındaki saldırılar (DungeonKit.Saldirilar.cs)
        public Vector3 CoreLight = new Vector3(0f, 0.449f, 0.408f); // kor ışığının yeri (boy). Yürürken el içinden geçerse el bembeyaz patlar

        public string PrefabPath { get { return "Assets/Prefabs/" + Name + ".prefab"; } }
        public bool HasModel { get { return File.Exists(Model); } }
    }

    public static partial class DungeonKit
    {
        public const string GolemKorPrefabPath = "Assets/Prefabs/GolemKor.prefab";
        private const float GolemKorHeight = 2.45f; // sırttaki sivri taşların ucuna kadar (m); ışık ve halka bu boya göre ölçeklenir

        public static readonly StoneGolemSpec GolemKor = new StoneGolemSpec
        {
            Name = "GolemKor", Model = "Assets/Art/Meshy/GolemKor.glb", Height = GolemKorHeight,
            CapsuleHeight = 2.2f, CapsuleRadius = 0.6f,
        };

        // Vuruş: yumruk klipte A'da 0,59, B'de 0,71 boy önde yere değer; halka merkezi GolemKor'daki gibi bunun biraz gerisinde.
        // A'nın alanı boyuyla orantılı (2,3 m boyda 2,8); yanındaki 2,4 m'deki oyuncuya değer (GolemTests bunu bekler).
        public static readonly StoneGolemSpec GolemA = new StoneGolemSpec
        {
            Name = "GolemA", Model = "Assets/Art/Meshy/GolemA.glb", Height = 2.3f,
            CapsuleHeight = 2.07f, CapsuleRadius = 0.58f,
            Health = 90f, TurnSpeed = 360f,
            WalkClip = "YuruHizli", WalkGround = 0.85f,
            SlamRange = 2.5f, SlamOffset = 1.2f, SlamRadius = 2.8f,
            CoreLight = new Vector3(0f, 0.68f, 0.5f),
        };

        public static readonly StoneGolemSpec MobB = new StoneGolemSpec
        {
            Name = "MobB", Model = "Assets/Art/Meshy/MobB.glb", Height = 2.9f,
            CapsuleHeight = 2.6f, CapsuleRadius = 0.75f,
            Health = 200f, Damage = 18f, TurnSpeed = 300f,
            WalkClip = "YuruHizli", WalkGround = 0.91f,
            SlamRange = 3.9f, SlamOffset = 1.8f, SlamRadius = 3.55f,
            Attacks = MobBAttacks,
            CoreLight = new Vector3(0f, 0.68f, 0.5f),
        };

        // Boss. VurTek'te sağ el 1,717 sn'de 0,51 boy (2 m) önde yere değer: alanın merkezi orası.
        // Yürüyüş klibi bu boyda kendi hızında 3,4 m/sn eder, hafif durur; 2,3 m/sn'de klip 0,67 hızla ağır ağır oynar.
        public static readonly StoneGolemSpec BossC = new StoneGolemSpec
        {
            Name = "BossC", Model = "Assets/Art/Meshy/BossC.glb", Height = 3.9f,
            CapsuleHeight = 3.5f, CapsuleRadius = 1f,
            Health = 1200f, Damage = 25f,
            WalkClip = "YuruHizli", WalkGround = 0.882f, MoveSpeed = 2.3f, TurnSpeed = 220f, GatherTime = 3f,
            Glow = 1.35f, // yüzeyinin %17'si kor (A ve B %6): aynı çarpanda ikisini de bastırıyordu
            SlamClip = "VurTek", SlamImpact = 1.717f, SlamEnd = 2.75f,
            SlamWindup = 0.9f, SlamDrop = 0.16f, SlamRecover = 1.2f,
            SlamRange = 4.2f, SlamOffset = 2f, SlamRadius = 4f, SlamCooldown = 6f,
            // Emre: "birinci vuruş tek elle, ikinci (hatta üçüncü) vuruş iki elle". VurCift'te eller 1,13 sn'de 1,5 m önde yere değer
            FollowUps = new[] { BothHands(18f), BothHands(22f) },
            Attacks = BossCAttacks,
            CoreLight = new Vector3(0.2f, 0.7f, 0.7f), // hiçbir saldırıda kol 0,14 boydan fazla yaklaşmaz
        };

        public static Golem BuildGolemKorPrefab() { return BuildStoneGolem(GolemKor); }

        public static Golem BuildStoneGolem(StoneGolemSpec spec)
        {
            UseLegacyClips(spec.Model);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Model);
            if (model == null)
                throw new InvalidOperationException(spec.Model + " içe aktarılamadı.");
            float size = spec.Height / GolemKorHeight;
            Texture2D[] tex = AssetDatabase.LoadAllAssetsAtPath(spec.Model).OfType<Texture2D>().ToArray();
            Material mat = ArtGen.Mat(spec.Name, Color.white, 0.16f, 0f, Color.white * spec.Glow);
            mat.SetTexture("_BaseMap", tex.First(t => t.name.Contains("Tas")));
            mat.SetTexture("_EmissionMap", tex.First(t => t.name.Contains("Kor")));

            GameObject root = new GameObject(spec.Name);
            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = spec.CapsuleHeight;
            cc.radius = spec.CapsuleRadius;
            // denetleyici yerden skinWidth kadar yukarıda durur: kapsül o kadar kaldırılır ki ayaklar havada kalmasın
            cc.center = new Vector3(0f, spec.CapsuleHeight * 0.5f + cc.skinWidth, 0f);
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
            float k = spec.Height / b.size.y;
            body.transform.localScale = Vector3.one * k;
            body.transform.localPosition = new Vector3(0f, -b.min.y * k, 0f);
            foreach (MeshRenderer r in rends)
                r.sharedMaterial = mat;
            float[] half = rends.Select(r => r.bounds.extents.y).ToArray();
            Vector3[] flat = stones.Select(ThinAxis).ToArray();
            Vector3[] hull = stones.SelectMany(HullOf).ToArray();

            // göğüste kor ışığı
            GameObject coreGo = new GameObject("Kor Isigi");
            coreGo.transform.SetParent(root.transform, false);
            coreGo.transform.localPosition = spec.CoreLight * spec.Height;
            Light l = coreGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.42f, 0.14f);
            l.intensity = 1.1f;
            l.range = 4.5f * size;
            l.shadows = LightShadows.None;

            Damageable dmg = root.AddComponent<Damageable>();
            ArenaSceneBuilder.SetField(dmg, "team", Team.Enemy);
            ArenaSceneBuilder.SetField(dmg, "maxHealth", spec.Health);
            ArenaSceneBuilder.SetField(dmg, "flashRenderers", rends.Cast<Renderer>().ToArray());
            ArenaSceneBuilder.SetField(dmg, "flashColor", new Color(3f, 2.4f, 2f));

            Animation anim = body.GetComponentInChildren<Animation>();
            if (anim == null)
                throw new InvalidOperationException("GLB'de legacy Animation yok.");
            if (anim.GetClip(spec.WalkClip) == null)
                throw new InvalidOperationException(spec.Model + " içinde " + spec.WalkClip + " klibi yok.");
            if (anim.GetClip(spec.SlamClip) == null)
                throw new InvalidOperationException(spec.Model + " içinde " + spec.SlamClip + " klibi yok.");
            float walkSpeed = spec.WalkGround > 0f ? spec.MoveSpeed / (spec.WalkGround * spec.Height) : spec.WalkSpeed;
            anim.playAutomatically = false;
            Golem golem = root.AddComponent<Golem>();
            ArenaSceneBuilder.SetField(golem, "stones", stones.ToArray());
            ArenaSceneBuilder.SetField(golem, "stoneHalf", half);
            ArenaSceneBuilder.SetField(golem, "stoneHull", hull);
            ArenaSceneBuilder.SetField(golem, "stoneFlat", flat);
            ArenaSceneBuilder.SetField(golem, "emberRenderers", rends.Cast<Renderer>().ToArray());
            ArenaSceneBuilder.SetField(golem, "anim", anim);
            ArenaSceneBuilder.SetField(golem, "core", coreGo.transform);
            ArenaSceneBuilder.SetField(golem, "coreLight", l);
            ArenaSceneBuilder.SetField(golem, "slamMark", SlamMark(root, spec.Name, spec.SlamRadius));
            ArenaSceneBuilder.SetField(golem, "walkClip", spec.WalkClip);
            ArenaSceneBuilder.SetField(golem, "walkClipSpeed", walkSpeed);
            ArenaSceneBuilder.SetField(golem, "chestHeight", 1.1f * size);
            ArenaSceneBuilder.SetField(golem, "moveSpeed", spec.MoveSpeed);
            ArenaSceneBuilder.SetField(golem, "turnSpeed", spec.TurnSpeed);
            ArenaSceneBuilder.SetField(golem, "gatherTime", spec.GatherTime);
            ArenaSceneBuilder.SetField(golem, "slamClip", spec.SlamClip);
            ArenaSceneBuilder.SetField(golem, "slamClipTop", spec.SlamTop);
            ArenaSceneBuilder.SetField(golem, "slamClipImpact", spec.SlamImpact);
            ArenaSceneBuilder.SetField(golem, "slamClipEnd", spec.SlamEnd);
            ArenaSceneBuilder.SetField(golem, "slamWindup", spec.SlamWindup);
            ArenaSceneBuilder.SetField(golem, "slamDrop", spec.SlamDrop);
            ArenaSceneBuilder.SetField(golem, "slamRecover", spec.SlamRecover);
            ArenaSceneBuilder.SetField(golem, "slamRange", spec.SlamRange);
            ArenaSceneBuilder.SetField(golem, "slamImpactOffset", spec.SlamOffset);
            ArenaSceneBuilder.SetField(golem, "slamRadius", spec.SlamRadius);
            ArenaSceneBuilder.SetField(golem, "slamDamage", spec.Damage);
            ArenaSceneBuilder.SetField(golem, "slamCooldown", spec.SlamCooldown);
            SetFollowUps(golem, root, spec);
            if (spec.Attacks != null)
                spec.Attacks(root, spec);
            root.AddComponent<GolemChaseBrain>();

            Directory.CreateDirectory(Path.GetDirectoryName(spec.PrefabPath));
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log(spec.Name + ": " + stones.Count + " taş, ölçek " + k + ", boyut " + b.size * k + ", " + spec.WalkClip + " hızı " + walkSpeed);
            return asset.GetComponent<Golem>();
        }

        // taşın Golem.HullPoints yöndeki en uç noktaları: yerde dururken alt sınırı bunlardan bulunur
        private static IEnumerable<Vector3> HullOf(Transform stone)
        {
            Vector3[] v = stone.GetComponent<MeshFilter>().sharedMesh.vertices;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        if (x == 0 && y == 0 && z == 0)
                            continue;
                        Vector3 dir = new Vector3(x, y, z).normalized;
                        Vector3 best = v[0];
                        foreach (Vector3 p in v)
                            if (Vector3.Dot(p, dir) > Vector3.Dot(best, dir))
                                best = p;
                        yield return Vector3.Scale(best, stone.lossyScale);
                    }
        }

        private static Vector3 ThinAxis(Transform stone)
        {
            Vector3 e = stone.GetComponent<MeshFilter>().sharedMesh.bounds.extents;
            return e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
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

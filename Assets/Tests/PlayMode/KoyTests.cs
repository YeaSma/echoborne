using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Köy: oyuncu gezer ve çıkamaz, köylüler yaşar ve konuşur, zindan ağzı Arena'ya götürür.
    public class KoyTests
    {
        // KoyEnvironment ile aynı sınırlar
        private const float HalfX = 14.5f, Front = -9.5f, Back = 12.4f;

        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator LoadVillage()
        {
            while (SceneTravel.Busy)
                yield return null;
            yield return SceneManager.LoadSceneAsync("Koy", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "Köyde oyuncu yok.");
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            DialogueBox.ForceInBatch = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            DialogueBox.ForceInBatch = false;
            Time.timeScale = 1f;
            if (DialogueBox.Instance != null)
                Object.Destroy(DialogueBox.Instance.gameObject);
            while (SceneTravel.Busy)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Oyuncu_harede_baslar_ve_gezer()
        {
            Vector3 start = player.transform.position;
            Vector3 halo = Object.FindAnyObjectByType<SpiritRock>().Halo.position;
            Assert.Less(Flat(start, halo), 0.2f, "Oyuncu harede başlamadı.");
            bot.Move = new Vector2(0f, -1f);
            yield return new WaitForSeconds(0.7f);
            bot.Move = Vector2.zero;
            Assert.Greater(start.z - player.transform.position.z, 2.5f, "Oyuncu yürümedi.");
            Assert.Less(Mathf.Abs(player.transform.position.y), 0.15f, "Oyuncu düştü ya da havalandı.");
        }

        [UnityTest]
        public IEnumerator Oyuncu_koyden_cikamaz_ve_dusmez()
        {
            Vector2[] ways = { Vector2.left, Vector2.right, Vector2.up, Vector2.down, new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f) };
            foreach (Vector2 way in ways)
            {
                yield return Teleport(new Vector3(-2f, 0f, -3f));
                bot.Move = way;
                yield return new WaitForSeconds(3.2f);
                bot.Move = Vector2.zero;
                Vector3 p = player.transform.position;
                Assert.That(p.x, Is.InRange(-HalfX, HalfX), way + " yönünde çitten çıktı.");
                Assert.That(p.z, Is.InRange(Front, Back), way + " yönünde köyden çıktı.");
                Assert.That(p.y, Is.InRange(-0.15f, 0.45f), way + " yönünde düştü ya da tırmandı.");
            }
        }

        // kamera güneyden bakar: oyuncunun girebildiği hiçbir yerde kamerayla arasına ağaç girmez
        [UnityTest]
        public IEnumerator Agaclar_oyuncuyu_ortmez()
        {
#if UNITY_EDITOR
            // static batch birleşik mesh verdiği için ağacın kendi modeli geçici çarpışma olur
            Mesh oak = TreeModel("AgacMese"), pine = TreeModel("AgacCam");
            List<MeshCollider> probes = new List<MeshCollider>();
            foreach (Transform tree in GameObject.Find("Koy/Agaclar").transform)
                foreach (MeshFilter mf in tree.GetComponentsInChildren<MeshFilter>())
                {
                    GameObject g = new GameObject("Agac Sondasi");
                    g.layer = 2;   // yürünür yer sınamasına karışmasın
                    g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                    g.transform.localScale = mf.transform.lossyScale;
                    MeshCollider c = g.AddComponent<MeshCollider>();
                    c.sharedMesh = tree.name == "Mese" ? oak : pine;
                    probes.Add(c);
                }
            Physics.SyncTransforms();
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            int walkable = 0;
            HashSet<string> hidden = new HashSet<string>();
            for (float x = -14f; x <= 14f; x += 0.5f)
                for (float z = Front + 0.5f; z <= Back - 0.2f; z += 0.5f)
                {
                    Vector3 p = new Vector3(x, 0f, z);
                    if (Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.6f, 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        continue;   // oyuncu sığmaz
                    walkable++;
                    player.transform.position = p;
                    rig.Target = player.transform;
                    Vector3 eye = rig.transform.position;
                    foreach (float h in new[] { 0.9f, 1.5f })
                    {
                        Vector3 to = p + Vector3.up * h;
                        foreach (MeshCollider c in probes)
                            if (c.Raycast(new Ray(eye, to - eye), out RaycastHit _, Vector3.Distance(eye, to)))
                                hidden.Add(p.ToString("F1"));
                    }
                }
            foreach (MeshCollider c in probes)
                Object.Destroy(c.gameObject);
            cc.enabled = true;
            Assert.Greater(walkable, 1500, "Yürünür yer sayısı şüpheli az.");
            Assert.IsEmpty(hidden, "Ağaç oyuncuyu örtüyor: " + string.Join(" ", hidden.Take(8)));
            yield return null;
#else
            Assert.Ignore("Ağaç modelleri yalnız editörde okunur.");
            yield break;
#endif
        }

#if UNITY_EDITOR
        private static Mesh TreeModel(string name)
        {
            return UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Meshy/" + name + ".glb").OfType<Mesh>().First();
        }
#endif

        [UnityTest]
        public IEnumerator Dort_koylu_klip_oynatir_evreleri_farklidir()
        {
            NpcBody[] all = Object.FindObjectsByType<NpcBody>(FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(DialogueBook.Speakers, all.Select(n => n.Speaker));
            float[] before = all.Select(n => n.IdleTime).ToArray();
            for (int i = 0; i < before.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.Greater(Mathf.Abs(Mathf.Repeat(before[i], 1f) - Mathf.Repeat(before[j], 1f)), 0.00002f, "İki köylü aynı anda kıpırdıyor.");
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsTrue(all[i].Playing, all[i].Speaker + " duruyor.");
                Assert.Greater(all[i].IdleTime, before[i], all[i].Speaker + " kıpırdamıyor.");
                Assert.IsNotNull(all[i].GetComponent<Collider>(), all[i].Speaker + " içinden geçiliyor.");
            }
        }

        // ayak tabanı zemine (y 0) değer: bekleme klibinin altı evresinde her ayağın en alçak noktası yerde,
        // topuğu ve ucu yerden en çok 3 cm yukarıda (avcının topuğu 8 cm havada kalıyordu)
        [UnityTest]
        public IEnumerator Koylulerin_ayaklari_yere_basar()
        {
            NpcBody[] all = Object.FindObjectsByType<NpcBody>(FindObjectsSortMode.None);
            for (int phase = 0; phase < 6; phase++)
            {
                foreach (NpcBody npc in all)
                {
                    AnimationState idle = npc.GetComponentInChildren<Animation>()["Bekle"];
                    idle.normalizedTime = phase / 6f;
                    idle.speed = 0f;
                }
                yield return null;
                yield return null;
                foreach (NpcBody npc in all)
                    foreach (string side in new[] { "Left", "Right" })
                    {
                        List<Vector3> foot = FootVertices(npc, side);
                        Vector3 ahead = npc.transform.forward;
                        float back = foot.Min(v => Vector3.Dot(v, ahead)), front = foot.Max(v => Vector3.Dot(v, ahead)), third = (front - back) * 0.3f;
                        float heel = foot.Where(v => Vector3.Dot(v, ahead) < back + third).Min(v => v.y);
                        float toe = foot.Where(v => Vector3.Dot(v, ahead) > front - third).Min(v => v.y);
                        string who = npc.Speaker + " " + side + ", evre " + phase;
                        Assert.That(foot.Min(v => v.y), Is.InRange(-0.02f, 0.015f), who + ": taban yere değmiyor.");
                        Assert.Less(heel, 0.03f, who + ": topuk havada.");
                        Assert.Less(toe, 0.03f, who + ": ayak ucu havada.");
                    }
            }
        }

        // oyun dururken (teşekkür kartı, duraklatma) avcının düzeltilen ayağı kendi kendine dönmez
        [UnityTest]
        public IEnumerator Oyun_dururken_ayak_donmez()
        {
            yield return new WaitForSeconds(0.5f);
            NpcBody hunter = Object.FindObjectsByType<NpcBody>(FindObjectsSortMode.None).First(n => n.Speaker == "Avcı");
            Transform foot = hunter.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("RightFoot"));
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Quaternion held = foot.localRotation;
            for (int i = 0; i < 30; i++)
                yield return null;
            float drift = Quaternion.Angle(held, foot.localRotation);
            Time.timeScale = 1f;
            Assert.Less(drift, 0.5f, "Oyun dururken ayak döndü.");
        }

        // en çok ağırlığı bu ayağın kemiklerinde olan köşeler, dünyada
        private static List<Vector3> FootVertices(NpcBody npc, string side)
        {
            SkinnedMeshRenderer skin = npc.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform[] bones = skin.bones;
            BoneWeight[] weights = skin.sharedMesh.boneWeights;
            Mesh baked = new Mesh();
            skin.BakeMesh(baked, true);
            Vector3[] verts = baked.vertices;
            Object.Destroy(baked);
            Matrix4x4 world = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            List<Vector3> foot = new List<Vector3>();
            for (int i = 0; i < verts.Length; i++)
            {
                string bone = bones[weights[i].boneIndex0].name;
                if (bone.EndsWith(side + "Foot") || bone.Contains(side + "Toe"))
                    foot.Add(world.MultiplyPoint3x4(verts[i]));
            }
            Assert.Greater(foot.Count, 50, npc.Speaker + " " + side + " ayağı bulunamadı.");
            return foot;
        }

        [UnityTest]
        public IEnumerator Yanina_gidip_E_ile_konusulur()
        {
            DebugHud hud = Object.FindAnyObjectByType<DebugHud>();
            foreach (NpcTalk npc in Object.FindObjectsByType<NpcTalk>(FindObjectsSortMode.None))
            {
                NpcBody body = npc.GetComponent<NpcBody>();
                yield return Teleport(Beside(npc.transform));
                yield return null;
                Assert.AreSame(npc, Interactable.Focused, body.Speaker + " yanında seçilmedi.");
                Assert.AreEqual("E: konuş", hud.Prompt);

                bot.PressInteract();
                yield return null;
                yield return null;
                yield return null;
                Assert.IsTrue(DialogueBox.IsOpen, body.Speaker + " konuşmadı.");
                Assert.AreEqual(body.Speaker, DialogueBox.Speaker);
                Assert.IsTrue(player.Frozen, "Konuşurken oyuncu donmadı.");
                Assert.IsTrue(body.Talking, body.Speaker + " konuşma klibine geçmedi.");
                Assert.IsNull(hud.Prompt, "Konuşurken yönerge ekranda kaldı.");

                while (DialogueBox.IsOpen)
                    DialogueBox.Advance();
                yield return new WaitForSeconds(0.6f);
                Assert.IsFalse(player.Frozen);
                Assert.IsFalse(body.Talking);
            }
        }

        [UnityTest]
        public IEnumerator Zindan_agzi_Arenaya_goturur()
        {
            DungeonDoor door = Object.FindAnyObjectByType<DungeonDoor>();
            yield return Teleport(door.transform.position + new Vector3(0f, 0f, -4.5f));
            Assert.IsNull(Interactable.Focused);
            bot.Move = Vector2.up;   // ağza kadar yürünür: önünde engel yok
            yield return new WaitForSeconds(1.2f);
            bot.Move = Vector2.zero;
            yield return null;
            Assert.AreSame(door, Interactable.Focused, "Zindan ağzına varılamadı.");
            bot.PressInteract();
            for (float t = 0f; t < 15f && SceneManager.GetActiveScene().name != "Arena"; t += Time.unscaledDeltaTime)
                yield return null;
            Assert.AreEqual("Arena", SceneManager.GetActiveScene().name);
        }

        // köylünün çevresinde, oyuncunun sığdığı ve en yakınında onun olduğu nokta
        private static Vector3 Beside(Transform npc)
        {
            NpcTalk me = npc.GetComponent<NpcTalk>();
            Interactable[] all = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None);
            for (float d = 0.95f; d <= me.Reach; d += 0.15f)
                for (int i = 0; i < 24; i++)
                {
                    Vector3 p = npc.position + Quaternion.Euler(0f, npc.eulerAngles.y + i * 15f, 0f) * Vector3.forward * d;
                    p.y = 0f;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.4f, 0.45f))
                        continue;
                    if (all.All(o => o == me || Flat(o.transform.position, p) > Flat(npc.position, p) + 0.1f))
                        return p;
                }
            Assert.Fail(npc.name + " yanına varılamıyor.");
            return Vector3.zero;
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        private IEnumerator Teleport(Vector3 p)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = p + Vector3.up * 0.05f;
            cc.enabled = true;
            yield return null;
        }
    }
}

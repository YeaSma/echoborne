using System.Collections;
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

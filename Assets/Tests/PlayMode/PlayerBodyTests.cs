using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Oyuncunun modeli: kılıç elde mi, hareket ve saldırı doğru klibi oynatıyor mu.
    public class PlayerBodyTests
    {
        private PlayerController player;
        private PlayerBody view;
        private ScriptedPlayerInput bot;

        private IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            view = player.GetComponentInChildren<PlayerBody>();
            Assert.IsNotNull(view, scene + " sahnesindeki oyuncunun gövdesi yok.");
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            foreach (GolemSpawner s in Object.FindObjectsByType<GolemSpawner>(FindObjectsSortMode.None))
                s.AutoRun = false;
        }

        private static Transform Find(Component root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name))
                    return t;
            return null;
        }

        [UnityTest]
        public IEnumerator Iki_sahnede_de_kilic_sag_elde([Values("Arena", "Oda2")] string scene)
        {
            yield return Load(scene);
            SkinnedMeshRenderer skin = view.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(skin);
            Assert.AreEqual(1.8f, skin.sharedMesh.bounds.size.y * skin.transform.lossyScale.y, 0.02f, "Gövde insan boyunda değil.");
            Transform sword = Find(view, "Kilic");
            Assert.IsTrue(sword.IsChildOf(Find(view, "RightHand")), "Kılıç sağ elin altında değil.");
            Assert.IsTrue(sword.gameObject.activeInHierarchy);
            Assert.AreEqual(1.17f, sword.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.x * sword.lossyScale.x, 0.08f, "Kılıcın boyu.");
        }

        [UnityTest]
        public IEnumerator Kombo_uc_ayri_savurus_oynatir_ve_durusa_doner()
        {
            yield return Load("Arena");
            Transform hand = Find(view, "RightHand");
            for (int i = 0; i < 3; i++)
            {
                bot.PressAttack();
                yield return null;
                yield return null;
                Assert.AreEqual(i, view.Swing);
                Assert.AreEqual("Kesik" + (i + 1), view.BaseClip);
                Vector3 from = player.transform.InverseTransformPoint(hand.position);
                yield return new WaitForSeconds(0.14f);
                Assert.Greater(Vector3.Distance(from, player.transform.InverseTransformPoint(hand.position)), 0.3f, "El savrulmadı.");
                yield return new WaitForSeconds(0.2f);
            }
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(-1, view.Swing);
            Assert.AreEqual("Bekle", view.BaseClip);
        }

        [UnityTest]
        public IEnumerator Yururken_vurunca_bacaklar_yurur()
        {
            yield return Load("Arena");
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Kos", view.BaseClip);
            bot.PressAttack();
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(0, view.Swing);
            Assert.AreEqual("Yuru", view.BaseClip, "Vururken yavaşlayan oyuncu yürüme klibine geçmeli.");
        }

        [UnityTest]
        public IEnumerator Atilma_yuvarlanir_sonra_kosar()
        {
            yield return Load("Arena");
            bot.Move = new Vector2(0f, 1f);
            bot.PressDash();
            yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(view.Rolling);
            Assert.AreEqual("Yuvarlan", view.BaseClip);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(view.Rolling);
            Assert.AreEqual("Kos", view.BaseClip);
        }

        [UnityTest]
        public IEnumerator Olunce_duser_dogunca_kalkar()
        {
            yield return Load("Arena");
            player.Health.TakeDamage(1000f, Vector3.zero);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Olum", view.BaseClip);
            yield return new WaitForSeconds(2.2f);
            Assert.IsFalse(player.Health.IsDead);
            Assert.AreEqual("Bekle", view.BaseClip);
        }
    }
}

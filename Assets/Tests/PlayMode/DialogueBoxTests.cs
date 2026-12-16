using System.Collections;
using System.Collections.Generic;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Konuşma kutusu: akar, tamamlanır, ilerler, kapanır; bu sırada oyuncu donar.
    public class DialogueBoxTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            while (SceneTravel.Busy)
                yield return null;
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            Object.FindAnyObjectByType<GolemSpawner>().AutoRun = false;
            DialogueBox.ForceInBatch = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            DialogueBox.ForceInBatch = false;
            if (DialogueBox.Instance != null)
                Object.Destroy(DialogueBox.Instance.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Yazi_tamamlanir_ilerler_kapanir_ve_oyuncu_o_sirada_donar()
        {
            bool done = false;
            IReadOnlyList<DialogueLine> lines = DialogueLibrary.Lines("ilk_olum");
            DialogueBox.Show(lines, () => done = true);
            yield return null;
            Assert.IsTrue(DialogueBox.IsOpen);
            Assert.AreEqual(lines[0].Speaker, DialogueBox.Speaker);
            Assert.Less(DialogueBox.Instance.Shown.Length, lines[0].Text.Length, "Yazı akmadan çıktı.");

            Vector3 at = player.transform.position;
            bot.Move = Vector2.right;
            bot.PressAttack();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, (player.transform.position - at).magnitude, 0.01f, "Konuşurken yürüdü.");

            DialogueBox.Advance();
            Assert.AreEqual(lines[0].Text, DialogueBox.Instance.Shown, "İlk basış yazıyı tamamlamadı.");
            Assert.AreEqual(0, DialogueBox.Instance.Index);
            DialogueBox.Advance();
            Assert.AreEqual(1, DialogueBox.Instance.Index, "İkinci basış ilerletmedi.");

            for (int i = 1; i < lines.Count; i++)
            {
                DialogueBox.Advance();
                DialogueBox.Advance();
            }
            Assert.IsFalse(DialogueBox.IsOpen);
            Assert.IsNull(DialogueBox.Speaker);
            Assert.IsTrue(player.Frozen, "Kapatan basışla aynı karede çözüldü: tıklama silaha geçer.");
            Assert.IsFalse(done);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(done, "Bitiş haberi gelmedi.");
            Assert.IsFalse(player.Frozen);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.transform.position.x - at.x, 0.5f, "Konuşma bitince yürüyemedi.");
        }

        [UnityTest]
        public IEnumerator Onceden_donmus_oyuncu_donuk_kalir_ve_bot_beklemez()
        {
            player.Frozen = true;
            DialogueBox.Show(DialogueLibrary.Lines("olum_a"));
            while (DialogueBox.IsOpen)
                DialogueBox.Advance();
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(player.Frozen, "Ara sahnenin dondurduğu oyuncu çözüldü.");

            DialogueBox.ForceInBatch = false;
            bool done = false;
            DialogueBox.Show(DialogueLibrary.Lines("boss"), () => done = true);
            Assert.IsTrue(done, "Bot konuşmada takılır.");
            Assert.IsFalse(DialogueBox.IsOpen);
        }

        [Test]
        public void Her_konusanin_portresi_yuklenir()
        {
            Assert.IsEmpty(DialogueLibrary.Book.Problems());
            foreach (string speaker in DialogueBook.Speakers)
                Assert.IsNotNull(DialogueLibrary.Portrait(DialogueBook.Portrait(speaker)), speaker);
        }
    }
}

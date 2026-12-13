using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Sol duvardaki merdiven: oyuncu yürüyerek iner, yol kapanır, boss ölünce açılır, yukarı çıkan zindandan ayrılır.
    public class StairGateTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;
        private GolemSpawner spawner;
        private StairGate gate;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            gate = Object.FindAnyObjectByType<StairGate>();
            Assert.IsNotNull(gate, "Sahnede merdiven kapısı yok.");
        }

        private IEnumerator WalkTo(float x, float timeout)
        {
            float dir = Mathf.Sign(x - player.transform.position.x), end = Time.time + timeout;
            bot.Move = new Vector2(dir, 0f);
            while ((x - player.transform.position.x) * dir > 0f && Time.time < end)
                yield return null;
            bot.Move = Vector2.zero;
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Iner_kapanir_boss_olunce_acilir_cikar()
        {
            bool left = false;
            gate.PlayerLeft += () => left = true;
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(PassageState.Entering, gate.State, "Oyuncu merdivendeyken durum değişti.");
            Assert.AreEqual(0, spawner.TotalSpawned, "Oyuncu odaya girmeden B doğdu.");
            Assert.Greater(player.transform.position.y, 3f, "Oyuncu merdivenin başında başlamadı.");

            yield return WalkTo(-11f, 5f);
            Assert.Greater(player.transform.position.x, -11.5f, "Oyuncu merdivenden yürüyerek inemedi.");
            Assert.Less(Mathf.Abs(player.transform.position.y), 0.25f);
            Assert.AreEqual(PassageState.Closed, gate.State);
            spawner.AutoRun = false;

            yield return WalkTo(-25f, 2f);
            Assert.Greater(player.transform.position.x, -14f, "Yol kapalıyken merdivene çıkıldı.");

            // kapalıyken ölen oyuncu odanın içinde doğar
            player.Health.Invulnerable = false;
            player.Health.TakeDamage(9999f, Vector3.zero);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(player.Health.IsDead);
            Assert.Greater(player.transform.position.x, -12f, "Oyuncu kapalı merdivenin ardında doğdu.");

            Golem c = Object.FindAnyObjectByType<BossAwakening>().Boss;
            c.Wake();
            float end = Time.time + 8f;
            while (!c.IsActive && Time.time < end) yield return null;
            c.Health.TakeDamage(99999f, Vector3.zero);
            yield return null;
            yield return null;
            Assert.AreEqual(PassageState.Open, gate.State);
            Assert.IsFalse(left);
            yield return new WaitForSeconds(5f);
            Assert.IsFalse(gate.Blocked, "Boss öldü ama yol açılmadı.");

            player.Health.ResetHealth();
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(-11f, 0.1f, -3f);
            cc.enabled = true;
            yield return WalkTo(-22.5f, 6f);
            yield return null;
            Assert.IsTrue(left, "Merdivenin başına çıkan oyuncu zindandan ayrılmadı; x " + player.transform.position.x);
            Assert.AreEqual(PassageState.Left, gate.State);
        }
    }
}

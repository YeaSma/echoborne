using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Oda 1'in çıkışı: son dalga → sandık → anahtar → parmaklık → merdiven → Oda 2.
    public class RoomExitTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;
        private GolemSpawner spawner;
        private RoomExit exit;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            spawner.AutoRun = false;
            exit = Object.FindAnyObjectByType<RoomExit>();
            Assert.IsNotNull(exit, "Sahnede çıkış yok.");
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(at.x, 0.05f, at.z);
            cc.enabled = true;
        }

        private IEnumerator Interact()
        {
            bot.PressInteract();
            yield return null;
            yield return null;
        }

        private IEnumerator KillAll()
        {
            Time.timeScale = 4f;
            for (int i = 0; i < spawner.WaveTotal; i++)
            {
                Assert.AreEqual(ExitState.Fighting, exit.State, "Sandık son golem ölmeden açıldı.");
                Golem g = spawner.SpawnAt(new Vector3(-5f, 0f, -6f));
                while (!g.IsActive) yield return null;
                g.Health.TakeDamage(9999f, Vector3.zero);
                yield return null;
            }
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Anahtarla_kapi_acilir_merdivenden_oda_ikiye_cani_tasinarak_inilir()
        {
            // savaş sürerken ne sandık ne kapı açılır
            Teleport(exit.ChestSpot + Vector3.back * 1.5f);
            yield return Interact();
            Assert.AreEqual(ExitState.Fighting, exit.State);
            yield return KillAll();
            Assert.AreEqual(ExitState.ChestReady, exit.State);

            // anahtarsız kapı açılmaz, parmaklık geçirmez
            Teleport(exit.GateSpot + Vector3.left * 1.6f);
            yield return Interact();
            Assert.AreEqual(ExitState.ChestReady, exit.State, "Kapı anahtarsız açıldı.");
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(1f);
            Assert.Less(player.transform.position.x, 15f, "Oyuncu kapalı parmaklıktan geçti.");
            bot.Move = Vector2.zero;

            // sandık uzaktan açılmaz, yakından açılır
            yield return Interact();
            Assert.AreEqual(ExitState.ChestReady, exit.State);
            Teleport(exit.ChestSpot + Vector3.back * 1.5f);
            yield return Interact();
            Assert.AreEqual(ExitState.HasKey, exit.State, "Sandık açılmadı.");

            Teleport(exit.GateSpot + Vector3.left * 1.6f);
            yield return Interact();
            Assert.AreEqual(ExitState.GateOpen, exit.State, "Anahtar kapıyı açmadı.");
            yield return new WaitForSeconds(2.2f);
            Assert.IsFalse(exit.Blocked);

            player.Health.TakeDamage(37f, Vector3.zero);
            bot.Move = new Vector2(1f, 0f);
            float end = Time.time + 4f;
            while (exit != null && exit.State != ExitState.Left && Time.time < end)
                yield return null;
            Assert.AreEqual(ExitState.Left, exit.State, "Oyuncu merdivenden inemedi; yeri " + player.transform.position);
            Assert.Less(player.transform.position.y, -0.5f, "Oyuncu basamaklardan inmiyor.");
            while (SceneTravel.Busy)
                yield return null;
            Assert.AreEqual("Oda2", SceneManager.GetActiveScene().name);
            PlayerController next = Object.FindAnyObjectByType<PlayerController>();
            Assert.AreEqual(63f, next.Health.Health.Current, 0.01f, "Can yeni odaya taşınmadı.");
            Assert.IsFalse(next.Frozen);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Dalga_bitince_yirmi_bes_can_gelir_fazlasi_tasmaz()
        {
            HealthModel hp = player.Health.Health;
            player.Health.TakeDamage(60f, Vector3.zero);
            Time.timeScale = 4f;
            for (int i = 0; i < 7; i++)   // 3'üncü ölümde ilk, 7'ncide ikinci dalga biter
            {
                Golem g = spawner.SpawnAt(new Vector3(-5f, 0f, -6f));
                while (!g.IsActive) yield return null;
                g.Health.TakeDamage(9999f, Vector3.zero);
                if (i == 5) player.Health.Heal(30f);
                float want = i < 2 ? 40f : i < 5 ? 65f : i == 5 ? 95f : 100f;
                Assert.AreEqual(want, hp.Current, 0.01f, (i + 1) + ". ölümden sonra can yanlış.");
                yield return null;
            }
        }

        // ilk açılışta yay da çıkar, oyuncuya varınca ikinci yuvaya takılır; yayı olana yalnız anahtar
        [UnityTest, Timeout(120000)]
        public IEnumerator Sandiktan_yay_bir_kez_cikar([Values(false, true)] bool hadBow)
        {
            RunProgress.Current.HasBow = hadBow;
            int taken = 0;
            exit.BowTaken += () => taken++;
            yield return KillAll();
            Teleport(exit.ChestSpot + Vector3.back * 1.5f);
            yield return Interact();
            Assert.AreEqual(0, taken, "Yay sandık açılmadan verildi.");
            bool seen = false;
            float end = Time.time + 3f;
            while (Time.time < end)
            {
                Transform bow = exit.transform.Find("Anahtar Sandigi/Yay");
                seen |= bow.gameObject.activeSelf;
                yield return null;
            }
            Assert.AreEqual(!hadBow, seen, "Yayın sandıktan çıkışı.");
            Assert.AreEqual(hadBow ? 0 : 1, taken);
            Assert.AreEqual(hadBow ? 1 : 2, player.Weapons.Count);
            Assert.IsInstanceOf<SwordWeapon>(player.Weapons.Current, "Yay alınınca elde kılıç kalmalı.");
            Assert.IsTrue(RunProgress.Current.HasBow);
        }

        // Ölen oyuncu ruh ışığıyla köye, akı kayasının haresine döner (Emre, 2026-12-15); zindana yeniden inince dalgalar baştan
        [UnityTest, Timeout(60000)]
        public IEnumerator Olen_oyuncu_isikla_koye_doner()
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            PlayerController p = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsTrue(p.RestartsRun, "Klavyeyle oynayan oyuncu köye dönmeli.");
            Object.FindAnyObjectByType<GolemSpawner>().AutoRun = false;
            p.Health.TakeDamage(9999f, Vector3.zero);
            float end = Time.time + 8f;
            while (SceneManager.GetActiveScene().name != "Koy" && Time.time < end)
                yield return null;
            Assert.AreEqual("Koy", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, RunProgress.Current.Deaths);
            while (SceneTravel.Busy)
                yield return null;
            p = Object.FindAnyObjectByType<PlayerController>();
            Assert.AreEqual(p.Health.Health.Max, p.Health.Health.Current);
            Vector3 halo = Object.FindAnyObjectByType<SpiritRock>().Halo.position;
            Assert.Less(Vector2.Distance(new Vector2(p.transform.position.x, p.transform.position.z), new Vector2(halo.x, halo.z)), 0.3f, "Oyuncu harede değil.");
            Assert.AreEqual(ArrivalReason.Died, Object.FindAnyObjectByType<VillageArrival>().Reason);
        }

        [TearDown]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            RunProgress.Restart();
        }
    }
}

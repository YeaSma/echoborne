using System;
using System.Collections;
using System.Linq;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echoborne.Tests
{
    // Oyun döngüsü uçtan uca: Arena'da ölüm → ruh ışığı → köy → zindan → Arena; Oda 2'de boss → kaya → köy → teşekkür;
    // merdivenden çıkan da köye. Her sahnede yeni oyuncu doğar: bota bağlanır ve klavyeyle oynayan sayılır.
    public class LoopTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator Clean()
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            DialogueBox.ForceInBatch = false;
            ThanksCard.ForceInBatch = false;
            if (DialogueBox.Instance != null)
                Object.Destroy(DialogueBox.Instance.gameObject);
            if (ThanksCard.Current != null)
                Object.Destroy(ThanksCard.Current.gameObject);
            while (SceneTravel.Busy)
                yield return null;
            yield return null;
            RunProgress.Restart();
            Assert.IsFalse(GameFreeze.Active, "Donma asılı kaldı.");
        }

        private IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            Take(true);
        }

        private void Take(bool human)
        {
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.GetComponent<ScriptedPlayerInput>();
            if (bot == null)
                bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            player.RestartsRun = human;
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            if (spawner != null)
                spawner.AutoRun = false;
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(done(), what);
        }

        private IEnumerator Teleport(Vector3 p)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(p.x, p.y + 0.05f, p.z);
            cc.enabled = true;
            yield return null;
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        private static string Scene { get { return SceneManager.GetActiveScene().name; } }

        // köyde: oyuncu görünmez başlar, kaya parlar, hareden belirir; konuşma açılır
        private IEnumerator Arrive(ArrivalReason reason, string section)
        {
            yield return Until(() => Scene == "Koy", 8f, "Köye gidilmedi.");
            yield return null;
            VillageArrival arrival = Object.FindAnyObjectByType<VillageArrival>();
            Assert.IsNotNull(arrival, "Köyde karşılama yok.");
            Assert.AreEqual(reason, arrival.Reason);
            Assert.AreEqual(section, arrival.Section);
            PlayerController p = Object.FindAnyObjectByType<PlayerController>();
            ArmLight arm = p.GetComponentInChildren<ArmLight>();
            SpiritRock rock = Object.FindAnyObjectByType<SpiritRock>();
            Assert.IsTrue(arm.BodyHidden, "Köyde oyuncu ışıktan önce göründü.");
            Assert.IsTrue(p.Frozen);
            Assert.IsTrue(SceneTravel.Busy, "Geçiş karşılamadan önce bitti.");
            Assert.Less(Flat(p.transform.position, rock.Halo.position), 0.3f, "Oyuncu harede değil.");
            Assert.AreEqual("Kamera Bakisi", Object.FindAnyObjectByType<CameraRig>().Target.name, "Kamera kayaya ve hareye bakmıyor.");
            yield return Until(() => rock.Flaring, 2f, "Kaya parlamadı.");
            yield return Until(() => !arm.BodyHidden, 3f, "Oyuncu hareden belirmedi.");
            Assert.IsTrue(arm.Lit, "Oyuncu ışık sönmüşken belirdi.");
            yield return Until(() => !SceneTravel.Busy, 4f, "Geçiş bitmedi.");
            Assert.IsFalse(arm.Lit, "Işık sönmedi.");
            Assert.AreSame(p.transform, Object.FindAnyObjectByType<CameraRig>().Target, "Kamera oyuncuya dönmedi.");
            yield return Until(() => DialogueBox.IsOpen, 1f, "Köylüler konuşmadı.");
            Assert.AreEqual(DialogueLibrary.Lines(section)[0].Speaker, DialogueBox.Speaker);
            Assert.IsTrue(p.Frozen, "Konuşurken oyuncu donmadı.");
            while (DialogueBox.IsOpen)
                DialogueBox.Advance();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Arenada_olen_isikla_koye_gelir_zindandan_yine_arenaya_iner()
        {
            DialogueBox.ForceInBatch = true;
            yield return Load("Arena");
            RunProgress.Current.HasBow = true;
            ArmLight arm = player.GetComponentInChildren<ArmLight>();
            Assert.IsNotNull(arm, "Oyuncuda ruh ışığı yok.");
            player.Health.TakeDamage(9999f, Vector3.zero);
            float diedAt = Time.time;

            // ölüm klibi bitene kadar ışık yok
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(SceneTravel.Busy, "Işık ölüm klibi bitmeden başladı.");
            Assert.IsFalse(arm.Lit);
            yield return Until(() => arm.Lit, 1f, "Ruh kolundan ışık çıkmadı.");
            Assert.That(Time.time - diedAt, Is.InRange(1.6f, 2f));
            Assert.IsTrue(SceneTravel.InLight);
            Assert.Less(arm.Size, arm.CoverSize * 0.3f, "Işık küçük başlamalı.");
            Assert.IsFalse(arm.BodyHidden);
            yield return Until(() => arm == null || arm.BodyHidden, 3f, "Gövde ışıkta kaybolmadı.");
            Assert.GreaterOrEqual(arm.Size, arm.CoverSize * 0.99f, "Gövde ışık örtmeden kayboldu.");
            Assert.AreEqual("Arena", Scene);

            yield return Arrive(ArrivalReason.Died, "ilk_olum");
            Assert.AreEqual(1, RunProgress.Current.Deaths);
            VillageArrival arrival = Object.FindAnyObjectByType<VillageArrival>();
            yield return Until(() => arrival.Done, 2f, "Karşılama oyuncuyu bırakmadı.");
            Take(true);
            Assert.IsFalse(player.Frozen);
            Assert.AreEqual(player.Health.Health.Max, player.Health.Health.Current);
            Assert.AreEqual(2, player.Weapons.Count, "Yay köyde elde değil.");

            // zindana yeniden inilir, dalgalar baştan
            DungeonDoor door = Object.FindAnyObjectByType<DungeonDoor>();
            yield return Teleport(door.transform.position + new Vector3(0f, 0f, -4.5f));
            bot.Move = Vector2.up;
            yield return new WaitForSeconds(1.2f);
            bot.Move = Vector2.zero;
            yield return null;
            Assert.AreSame(door, Interactable.Focused, "Zindan ağzına varılamadı.");
            bot.PressInteract();
            yield return Until(() => Scene == "Arena", 15f, "Zindana inilmedi.");
            while (SceneTravel.Busy)
                yield return null;
            Assert.AreEqual(ExitState.Fighting, Object.FindAnyObjectByType<RoomExit>().State, "Dalgalar baştan başlamadı.");
            Assert.AreEqual(ArrivalReason.None, RunProgress.Current.Arrival);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Boss_olunce_kaya_acilir_dokununca_koye_donulur_tesekkur_cikar()
        {
            DialogueBox.ForceInBatch = true;
            ThanksCard.ForceInBatch = true;
            yield return Load("Oda2");
            BossRock stone = Object.FindAnyObjectByType<BossRock>();
            Assert.IsNotNull(stone, "Oda 2'de boss kayası yok.");
            Assert.AreEqual(RockStage.Waiting, stone.Stage);
            Assert.IsFalse(stone.Rock.gameObject.activeSelf, "Lav kayası savaşta görünüyor.");
            Assert.Greater(stone.transform.position.z, 9f, "Hare savaş alanının ortasında.");
            yield return Teleport(new Vector3(-9f, 0f, -3f));

            Golem c = Object.FindAnyObjectByType<BossAwakening>().Boss;
            c.Wake();
            float end = Time.time + 8f;
            while (!c.IsActive && Time.time < end)
                yield return null;
            c.Health.TakeDamage(99999f, Vector3.zero);

            yield return new WaitForSeconds(1f);
            Assert.AreEqual(RockStage.Waiting, stone.Stage, "Kaya C dağılmadan açıldı.");
            yield return Until(() => stone.Stage == RockStage.Shaking, 2f, "Kaya sarsılmadı.");
            Assert.AreEqual("Kamera Bakisi", Object.FindAnyObjectByType<CameraRig>().Target.name, "Kamera kayaya dönmedi.");
            Assert.IsTrue(player.Frozen, "Kaya açılırken oyuncu yürüyor.");
            Transform[] shell = stone.transform.parent.Find("Kabuk").Cast<Transform>().ToArray();
            Vector3[] before = shell.Select(s => s.position).ToArray();
            yield return Until(() => stone.Stage == RockStage.Revealed, 3f, "Kaya açılmadı.");
            Assert.IsTrue(stone.Rock.gameObject.activeSelf);
            Assert.IsTrue(stone.Rock.Flaring, "Lav kayası parlamadı.");
            Assert.Greater(shell.Count(s => !s.gameObject.activeSelf || (s.position - before[Array.IndexOf(shell, s)]).magnitude > 1f), shell.Length / 2, "Kabuk parçalanmadı.");

            yield return Until(() => !player.Frozen, 4f, "Kamera oyuncuya dönmedi.");
            Assert.AreSame(player.transform, Object.FindAnyObjectByType<CameraRig>().Target);
            yield return Until(() => shell.All(s => !s.gameObject.activeSelf), 3f, "Parçalar gömülmedi.");
            yield return Teleport(stone.transform.position + Vector3.back * 0.6f);
            yield return null;
            Assert.AreSame(stone, Interactable.Focused, "Kayaya dokunulamıyor.");
            Assert.AreEqual("E: kayaya dokun", Object.FindAnyObjectByType<DebugHud>().Prompt);
            bot.PressInteract();
            yield return Until(() => SceneTravel.InLight, 1f, "Dokununca ışık çıkmadı.");
            Assert.AreEqual(1, RunProgress.Current.BossKills);
            Assert.AreEqual(0, RunProgress.Current.Deaths);

            yield return Arrive(ArrivalReason.BossDown, "boss");
            yield return Until(() => ThanksCard.Current != null, 1f, "Teşekkür çıkmadı.");
            Assert.IsTrue(GameFreeze.Active, "Teşekkür açıkken oyun sürüyor.");
            VillageArrival arrival = Object.FindAnyObjectByType<VillageArrival>();
            Assert.IsFalse(arrival.Done);
            ThanksCard.Current.Close();
            yield return Until(() => arrival.Done, 2f, "Teşekkür kapanmadı.");
            Assert.IsFalse(GameFreeze.Active);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Object.FindAnyObjectByType<PlayerController>().Frozen, "Oyun köyde sürmüyor.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Merdivenden_cikan_da_isikla_koye_gelir()
        {
            yield return Load("Oda2");
            StairGate gate = Object.FindAnyObjectByType<StairGate>();
            yield return Teleport(new Vector3(-9f, 0f, -3f));
            yield return null;
            Golem c = Object.FindAnyObjectByType<BossAwakening>().Boss;
            c.Wake();
            float end = Time.time + 8f;
            while (!c.IsActive && Time.time < end)
                yield return null;
            c.Health.TakeDamage(99999f, Vector3.zero);
            yield return Until(() => !gate.Blocked && !player.Frozen, 10f, "Merdiven açılmadı.");
            yield return Teleport(new Vector3(-11f, 0f, -3f));
            bot.Move = new Vector2(-1f, 0f);
            yield return Until(() => SceneTravel.InLight, 8f, "Merdivenin başına çıkan köye dönmedi; x " + player.transform.position.x);
            bot.Move = Vector2.zero;
            Assert.AreEqual(PassageState.Left, gate.State);
            Assert.AreEqual(1, RunProgress.Current.BossKills);
            yield return Until(() => Scene == "Koy", 8f, "Köye gidilmedi.");
            Assert.AreEqual(ArrivalReason.BossDown, Object.FindAnyObjectByType<VillageArrival>().Reason);
        }

        // bot ve eğitim: ölünce yerinde, 2 sn sonra doğar; köye gitmez
        [UnityTest, Timeout(60000)]
        public IEnumerator Bot_olunce_yerinde_dogar()
        {
            yield return Load("Arena");
            Take(false);
            Vector3 spawn = player.transform.position;
            yield return Teleport(spawn + new Vector3(3f, 0f, 2f));
            player.Health.TakeDamage(9999f, Vector3.zero);
            yield return new WaitForSeconds(1.9f);
            Assert.IsTrue(player.Health.IsDead);
            Assert.IsFalse(SceneTravel.Busy, "Bot için ışıkla geçiş başladı.");
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(player.Health.IsDead, "Bot 2 sn'de doğmadı.");
            Assert.Less(Flat(player.transform.position, spawn), 0.3f);
            Assert.AreEqual("Arena", Scene);
            Assert.AreEqual(0, RunProgress.Current.Deaths);
        }
    }
}

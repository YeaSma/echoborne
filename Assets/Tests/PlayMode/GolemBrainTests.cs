using System.Collections;
using System.IO;
using Echoborne.AI;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // DQN beyni gerçek odada: eğitimsiz modda (ε = 1) golemler her aksiyonu dener, deneyim belleğe yazılır, hata çıkmaz.
    // Oyun zamanı kare başına 1/30 sn ilerler: batch modda gerçek zamandan hızlı koşar.
    public class GolemBrainTests
    {
        private PlayerController player;
        private GolemSpawner spawner;
        private BossAwakening flow;
        private string savePath;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            savePath = Path.Combine(Application.temporaryCachePath, "golem-test.bytes");
            GolemBrainHub.Reset(AiMode.Untrained);
            GolemBrainHub.SavePathOverride = savePath;
            player = Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            player.gameObject.AddComponent<TrainerBot>();
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            flow = Object.FindAnyObjectByType<BossAwakening>();
            Teleport(new Vector3(-11f, 0f, -3f));
            Time.captureDeltaTime = 1f / 30f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureDeltaTime = 0f;
            GolemBrainHub.SavePathOverride = null;
            GolemBrainHub.Reset(AiMode.Untrained);
            yield return null;
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = at;
            cc.enabled = true;
        }

        private static IEnumerator RunFor(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        [UnityTest]
        public IEnumerator B_golemleri_her_aksiyonu_dener_deneyim_bellege_yazilir()
        {
            spawner.AutoRun = true;
            spawner.Hold = false;
            yield return RunFor(60f);

            BrainStats s = GolemBrainHub.Stats;
            Debug.Log("B duman: " + s.Describe());
            Assert.Greater(s.Decisions, 200, "Golemler yeterince karar vermedi.");
            for (int a = 0; a < GolemLayout.ActionCount; a++)
                Assert.Greater(s.Chosen[a], 0, "Aksiyon " + a + " hiç seçilmedi.");
            for (int k = 0; k < 3; k++)
                Assert.Greater(s.Casts[k], 0, "B'nin yuvası " + k + " hiç başlamadı.");
            Assert.AreEqual(0, s.Casts[3], "B'nin 4. yuvası yok, başlamamalı.");
            Assert.Greater(s.Wasted[3], 0, "Boş yuva boşa giden aksiyon sayılmalı.");
            Assert.Greater(s.Transitions, 100, "Deneyim belleğe yazılmadı.");
            Assert.Less(GolemBrainHub.Agent.epsilon, 1f, "Keşif azalmadı: öğrenme adımı çalışmıyor.");
        }

        [UnityTest]
        public IEnumerator C_lav_akarken_nisan_kaydirir_kombo_penceresinde_karar_verir()
        {
            spawner.AutoRun = false;
            Golem c = flow.Boss;
            c.Wake();
            Teleport(c.transform.position + new Vector3(0f, 0f, -6f));
            yield return RunFor(90f);

            BrainStats s = GolemBrainHub.Stats;
            Debug.Log("C duman: " + s.Describe() + " · nişan " + s.LeadDecisions + " · kombo " + s.ChainDecisions);
            Assert.IsTrue(c.IsActive || c.Health.IsDead, "Boss savaşa geçmedi.");
            for (int k = 0; k < 4; k++)
                Assert.Greater(s.Casts[k], 0, "C'nin yuvası " + k + " hiç başlamadı.");
            Assert.Greater(s.LeadDecisions, 0, "Göz lavı akarken nişan kararı verilmedi.");
            if (s.HitCasts[0] > 0)
                Assert.Greater(s.ChainDecisions, 0, "Yere vurma değdi ama kombo penceresinde karar verilmedi.");
        }

        [UnityTest]
        public IEnumerator Egitimli_mod_gomulu_modelle_baslar_egitimsiz_mod_rastgele_baslar()
        {
            // cihazda kayıt yokken eğitimli mod gömülü modeli yükler (keşfi düşük), eğitimsiz mod hiçbir modeli okumaz
            GolemBrainHub.SavePathOverride = Path.Combine(Application.temporaryCachePath, "yok", "golem.bytes");
            GolemBrainHub.Reset(AiMode.Trained);
            Assert.IsTrue(GolemBrainHub.HasEmbeddedModel, "Oyuna gömülü model yok (Assets/Resources/AI/golem.bytes).");
            DQNAgent trained = GolemBrainHub.Agent;   // ağ ilk erişimde kurulur ve yüklenir
            Assert.AreEqual("gömülü model", GolemBrainHub.LoadedFrom);
            Assert.Less(trained.epsilon, 0.5f);
            GolemBrainHub.Reset(AiMode.Untrained);
            Assert.AreEqual(1f, GolemBrainHub.Agent.epsilon);
            Assert.AreEqual("yeni (rastgele)", GolemBrainHub.LoadedFrom);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Egitimsiz_mod_kendi_klasorune_yazar_kayit_yuklenebilir()
        {
            spawner.AutoRun = true;
            spawner.Hold = false;
            yield return RunFor(10f);
            GolemBrainHub.SaveNow();
            Assert.IsTrue(File.Exists(savePath), "Beyin kaydedilmedi.");
            var copy = new DQNAgent(GolemObservation.Size, GolemLayout.ActionCount, GolemLayout.Hidden, 0.002f, 0.97f, 1f, 0.05f, 0.9995f, 32, 100, 500);
            Assert.IsTrue(copy.TryLoad(savePath), "Kayıt aynı düzendeki ağa yüklenmedi.");
            StringAssert.Contains(ModelStore.UntrainedFolder,
                ModelStore.WritePath(Application.persistentDataPath, AiMode.Untrained));
        }
    }
}

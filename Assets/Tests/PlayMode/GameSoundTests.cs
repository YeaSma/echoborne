using System.Collections;
using System.Collections.Generic;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Aksiyonlar ses çıkarıyor mu, müzik duruma göre değişiyor mu.
    public class GameSoundTests
    {
        private readonly List<string> played = new List<string>();
        private PlayerController player;
        private ScriptedPlayerInput bot;
        private GolemSpawner spawner;

        private void Log(string clip, float volume, float pitch) { played.Add(clip); }

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            while (SceneTravel.Busy)
                yield return null;
            GameSound.ForceInBatch = true;
            GameSound.Create();
            GameSound.Played += Log;
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            spawner.AutoRun = false;
            played.Clear();
        }

        [UnityTearDown]
        public IEnumerator Silence()
        {
            GameSound.Played -= Log;
            GameSound.ForceInBatch = false;
            if (GameSound.Instance != null)
                Object.Destroy(GameSound.Instance.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Oyuncunun_aksiyonlari_duyulur()
        {
            for (int i = 0; i < 3; i++)
            {
                bot.PressAttack();
                yield return new WaitForSeconds(0.35f);
            }
            CollectionAssert.IsSubsetOf(new[] { "Savur1", "Savur2", "Savur3" }, played);
            bot.PressSkill();
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.Contains(played, "Don");
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(1f);
            int steps = played.FindAll(p => p.StartsWith("Adim")).Count;
            Assert.That(steps, Is.InRange(2, 5), "Bir saniyelik koşuda adım sayısı.");
            bot.PressDash();
            yield return new WaitForSeconds(0.1f);
            CollectionAssert.Contains(played, "Yuvarlan");
            player.Health.Invulnerable = false;
            yield return new WaitForSeconds(0.2f);
            player.Health.TakeDamage(5f, Vector3.zero);
            player.Health.TakeDamage(1000f, Vector3.zero);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(played.Exists(p => p.StartsWith("Darbe")));
            CollectionAssert.Contains(played, "Olum");
        }

        [UnityTest]
        public IEnumerator Golem_toplanir_vurur_dagilir_muzik_savasa_gecer()
        {
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MusicMood.Calm, GameSound.Instance.Mood);
            Golem g = spawner.SpawnAt(new Vector3(-5f, 0f, 4f));
            g.GetComponent<GolemDqnBrain>().enabled = false;
            while (!g.IsActive)
                yield return null;
            CollectionAssert.Contains(played, "GolemToplan");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MusicMood.Battle, GameSound.Instance.Mood);
            Assert.Greater(GameSound.Instance.Mix.Battle, 0f);
            Assert.IsTrue(g.TrySlam());
            yield return new WaitForSeconds(1f);
            CollectionAssert.Contains(played, "GolemVur");
            g.Health.TakeDamage(9999f, Vector3.zero);
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.Contains(played, "GolemDagil");
            Assert.AreEqual(MusicMood.Calm, GameSound.Instance.Mood);
        }

        [UnityTest]
        public IEnumerator Oda_degisince_tek_ses_nesnesi_kalir_muzik_surer()
        {
            GameSound before = GameSound.Instance;
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            GameSound.Create();
            Assert.AreSame(before, GameSound.Instance);
            Assert.AreEqual(1, Object.FindObjectsByType<GameSound>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(MusicMood.Calm, GameSound.Instance.Mood, "Uyuyan boss müziği başlatmamalı.");
        }
    }
}

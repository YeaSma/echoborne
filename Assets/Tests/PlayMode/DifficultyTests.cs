using System;
using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echoborne.Tests
{
    // Zorluk ölçümü: çevresinde dönüp vuran bot dakikada kaç vuruş yiyor. Test değil ölçümdür, birkaç dakika sürer;
    // yalnız ECHO_OLCUM ortam değişkeni varsa koşar ve sonucu günlüğe [OLCUM] satırlarıyla yazar.
    public class DifficultyTests
    {
        private const float Seconds = 120f;

        [TearDown]
        public void ResetTime() { Time.timeScale = 1f; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Cevresinde_donen_bot([Values("B", "C")] string who, [Values(1f, 0.35f)] float speed, [Values(1.3f, 5f)] float gap)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ECHO_OLCUM")))
                Assert.Ignore("Ölçüm istenmedi.");
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            spawner.AutoRun = false;
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.05f, -5f);
            cc.enabled = true;
            Golem golem;
            if (who == "C")
            {
                golem = Object.FindAnyObjectByType<BossAwakening>().Boss;
                golem.Wake();
            }
            else
                golem = spawner.SpawnAt(new Vector3(0f, 0f, 1f));
            while (!golem.IsActive)
                yield return null;

            OrbitBot bot = player.gameObject.AddComponent<OrbitBot>();
            bot.Speed = speed;
            bot.Gap = gap;
            float taken = 0f, dealt = 0f;
            int hits = 0, casts = 0;
            int[] tried = new int[golem.AttackCount], landed = new int[golem.AttackCount];
            golem.AttackClosed += c => { tried[c.Slot]++; if (c.Hits > 0) landed[c.Slot]++; };
            player.Health.Damaged += (d, _) => { taken += d; hits++; };
            golem.Health.Damaged += (d, _) => dealt += d;
            Time.timeScale = 3f;
            bool was = false;
            float start = Time.time, flip = Time.time + 7f;
            while (Time.time - start < Seconds)
            {
                player.Health.ResetHealth();   // ikisi de ölmesin, yalnız sayılsın
                golem.Health.ResetHealth();
                if (golem.IsAttacking && !was) casts++;
                was = golem.IsAttacking;
                if (Time.time > flip) { bot.Clockwise = !bot.Clockwise; flip = Time.time + 7f; }
                yield return null;
            }
            float min = Seconds / 60f;
            string slots = "";
            for (int i = 0; i < tried.Length; i++)
                slots += " " + i + ":" + landed[i] + "/" + tried[i];
            Debug.Log(FormattableString.Invariant($"[OLCUM] {who} hiz={speed} aralik={gap} saldiri/dk={casts / min:F1} vurus/dk={hits / min:F1} yenen/dk={taken / min:F0} verilen/sn={dealt / Seconds:F1} yuvalar{slots}"));
        }
    }
}

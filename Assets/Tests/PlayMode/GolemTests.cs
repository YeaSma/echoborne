using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Golemin doğuşu, savaşı ve ölümü gerçek arena sahnesinde.
    public class GolemTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;
        private GolemSpawner spawner;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            Assert.IsNotNull(spawner, "Sahnede golem doğurucu yok.");
            spawner.AutoRun = false;
        }

        private static IEnumerator WaitUntilActive(Golem g, float timeout = 4f)
        {
            float end = Time.time + timeout;
            while (g != null && !g.IsActive && Time.time < end)
                yield return null;
            Assert.IsNotNull(g);
            Assert.IsTrue(g.IsActive, "Golem süresinde toplanıp savaşa geçmedi.");
        }

        [UnityTest]
        public IEnumerator Toplanirken_hasar_almaz_sonra_savasa_gecer()
        {
            Golem g = spawner.SpawnAt(player.transform.position + new Vector3(0f, 0f, 7f));
            yield return null;
            Assert.AreEqual(GolemPhase.Warning, g.Phase);
            Assert.AreEqual(0f, g.Health.TakeDamage(999f, Vector3.zero), "Doğarken hasar almamalı.");

            yield return WaitUntilActive(g);
            Assert.IsFalse(g.Health.Invulnerable);
            Assert.IsFalse(g.Health.IsDead);
        }

        [UnityTest]
        public IEnumerator Oyuncuya_yurur_ve_yere_vurarak_hasar_verir()
        {
            Damageable hp = player.Health;
            Golem g = spawner.SpawnAt(player.transform.position + new Vector3(0f, 0f, 6f));
            yield return WaitUntilActive(g);

            // motor sınaması: kararı test verir (beyin kapalı); beynin kararları GolemBrainTests'te
            GolemDqnBrain brain = g.GetComponent<GolemDqnBrain>();
            brain.enabled = false;
            float end = Time.time + 8f;
            while (g.SlamHits == 0 && Time.time < end)
            {
                Vector3 to = player.transform.position - g.transform.position;
                to.y = 0f;
                float min, max;
                g.AttackRange(0, out min, out max);
                g.Move(to.magnitude > max * 0.6f ? brain.ApproachWay(player.transform.position) : Vector3.zero);
                g.Face(to);
                if (to.magnitude <= max * 0.6f && Vector3.Angle(g.transform.forward, to) < 20f)
                    g.TryAttack(0);
                yield return null;
            }
            Assert.Greater(g.SlamHits, 0, "Golem 8 saniyede oyuncuya ulaşıp vuramadı.");
            Assert.Less(hp.Health.Current, hp.Health.Max);
        }

        [UnityTest]
        public IEnumerator Vurus_alani_yandakini_vurur_uzaktakini_vurmaz()
        {
            Damageable hp = player.Health;
            Golem g = spawner.SpawnAt(player.transform.position + new Vector3(0f, 0f, 8f));
            g.GetComponent<GolemDqnBrain>().enabled = false;   // uyanmadan: rastgele beyin uyandığı karede vurup testin vuruşunu harcayabiliyordu
            yield return WaitUntilActive(g);
            g.Move(Vector3.zero);
            g.Face(Vector3.zero);

            // oyuncu golemin tam yanında, yumruğun önüne değil yanına düşüyor
            Vector3 side = g.transform.position + g.transform.right * 2.4f;
            Teleport(side);
            Assert.IsTrue(g.TrySlam());
            yield return new WaitForSeconds(1.2f);
            Assert.Less(hp.Health.Current, hp.Health.Max, "Alan vuruşu yandaki oyuncuya değmedi.");

            // alanın dışında (merkezden 3 m'den uzak) hasar yok
            hp.ResetHealth();
            Teleport(g.SlamCenter + g.transform.right * (g.SlamRadius + 0.8f));
            yield return new WaitForSeconds(1.5f); // vuruş bekleme süresi (1,8 sn) dolsun
            Assert.IsTrue(g.TrySlam());
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(hp.Health.Max, hp.Health.Current, "Alanın dışındaki oyuncu vurulmamalı.");
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(at.x, player.transform.position.y, at.z);
            cc.enabled = true;
        }

        [UnityTest]
        public IEnumerator Olunce_taslari_dagilir_ve_silinir()
        {
            Golem g = spawner.SpawnAt(player.transform.position + new Vector3(0f, 0f, 8f));
            yield return WaitUntilActive(g);
            Vector3 center = g.transform.position;
            Renderer[] parts = g.GetComponentsInChildren<Renderer>();

            g.Health.TakeDamage(999f, player.transform.position);
            Assert.AreEqual(GolemPhase.Dying, g.Phase);
            yield return new WaitForSeconds(1f);

            float spread = 0f;
            foreach (Renderer r in parts)
            {
                Vector3 d = r.transform.position - center;
                d.y = 0f;
                spread = Mathf.Max(spread, d.magnitude);
            }
            Assert.Greater(spread, 1.5f, "Taşlar ölünce dağılmadı.");

            yield return new WaitForSeconds(4f);
            Assert.IsTrue(g == null, "Golem dağıldıktan sonra silinmedi.");
            Assert.AreEqual(0, spawner.Alive.Count);
        }

        [UnityTest]
        public IEnumerator Kilic_golemi_oldurur()
        {
            Golem g = spawner.SpawnAt(player.transform.position + new Vector3(0f, 0f, 1.6f));
            yield return WaitUntilActive(g);
            bot.HasAim = true;
            float end = Time.time + 5f;
            while (!g.Health.IsDead && Time.time < end)
            {
                bot.AimPoint = g.transform.position;
                bot.PressAttack();
                yield return new WaitForSeconds(0.32f);
            }
            Assert.IsTrue(g.Health.IsDead, "Kılıç golemi 5 saniyede öldüremedi.");
        }

        [UnityTest]
        public IEnumerator Dogurucu_kurallara_uygun_rastgele_noktalar_secer()
        {
            Vector3 p = player.transform.position;
            for (int i = 0; i < 3; i++)
            {
                Golem g = spawner.SpawnNow();
                Assert.IsNotNull(g, "Uygun doğma noktası bulunamadı.");
                Vector3 at = g.transform.position;
                Assert.GreaterOrEqual(Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(p.x, 0f, p.z)), 6f);
                Assert.LessOrEqual(Mathf.Abs(at.x), 15f - 3.2f + 0.01f);
                Assert.LessOrEqual(Mathf.Abs(at.z), 15f - 3.2f + 0.01f);
            }
            for (int a = 0; a < 3; a++)
                for (int b = a + 1; b < 3; b++)
                    Assert.GreaterOrEqual(Vector3.Distance(spawner.Alive[a].transform.position, spawner.Alive[b].transform.position), 3.5f - 0.01f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Kendi_haline_birakilinca_golemler_dogar()
        {
            spawner.AutoRun = true;
            float end = Time.time + 6f;
            while (spawner.TotalSpawned == 0 && Time.time < end)
                yield return null;
            Assert.Greater(spawner.TotalSpawned, 0, "Doğurucu ilk golemi zamanında çıkarmadı.");
        }
    }
}

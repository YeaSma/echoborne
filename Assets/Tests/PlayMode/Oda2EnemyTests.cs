using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Oda 2'nin akışı: B mobları doğar, boss C odaya dağılmış uyur, hepsi ölünce dirilir.
    public class Oda2EnemyTests
    {
        private PlayerController player;
        private GolemSpawner spawner;
        private BossAwakening flow;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            spawner = Object.FindAnyObjectByType<GolemSpawner>();
            flow = Object.FindAnyObjectByType<BossAwakening>();
            Assert.IsNotNull(flow, "Sahnede boss akışı yok.");
            spawner.AutoRun = false;
            Teleport(new Vector3(-11f, 0f, -3f)); // merdivenden inmiş say
            yield return null;
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = at;
            cc.enabled = true;
        }

        private static IEnumerator WaitUntilActive(Golem g, float timeout)
        {
            float end = Time.time + timeout;
            while (!g.IsActive && Time.time < end)
                yield return null;
            Assert.IsTrue(g.IsActive, g.name + " süresinde toplanıp savaşa geçmedi.");
        }

        private IEnumerator KillMobs(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Golem g = spawner.SpawnAt(new Vector3(6f, 0f, -8f));
                yield return WaitUntilActive(g, 4f);
                g.Health.TakeDamage(9999f, Vector3.zero);
                Assert.IsTrue(g.Health.IsDead);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boss_uyurken_odaya_dagilmis_durur_kamerayi_cekmez_hasar_almaz()
        {
            Golem c = flow.Boss;
            Assert.IsTrue(c.IsAsleep);
            Assert.AreEqual(18, flow.DeathsToWake);
            Assert.AreEqual(0f, c.Health.TakeDamage(999f, Vector3.zero));
            CollectionAssert.DoesNotContain(Damageable.All, c.Health, "Uyuyan boss can listesinde, kamera ona döner.");
            Assert.AreEqual(0, Object.FindAnyObjectByType<CameraRig>().EngagedCount);

            Bounds b = new Bounds(c.transform.position, Vector3.zero);
            foreach (MeshRenderer r in c.GetComponentsInChildren<MeshRenderer>())
            {
                b.Encapsulate(r.bounds);
                Assert.Less(r.bounds.min.y, 0.15f, r.name + " havada duruyor.");
                Assert.Less(r.bounds.max.y, 2f, r.name + " yere yatmamış.");
                Assert.That(r.bounds.center.x, Is.InRange(-14f, 14f), r.name + " oda dışında.");
                Assert.That(r.bounds.center.z, Is.InRange(-14f, 11.5f), r.name + " oda dışında.");
            }
            Assert.Greater(b.size.x, 14f, "Taşlar oda boyunca dağılmamış.");
            Assert.Greater(b.size.z, 14f, "Taşlar oda boyunca dağılmamış.");
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(c.IsAsleep, "Boss kendiliğinden uyandı.");
        }

        // C'nin yatan taşları oyuncuyu durdurmaz: taşların sırasıyla yattığı hat boyunca tam hızla koşar
        [UnityTest]
        public IEnumerator Oyuncu_yatan_taslara_takilmaz()
        {
            ScriptedPlayerInput bot = player.GetComponent<ScriptedPlayerInput>();
            Teleport(new Vector3(-9f, 0f, 7.4f));
            yield return null;
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(2.5f); // 6 m/sn ile 15 m
            bot.Move = Vector2.zero;
            Assert.Greater(player.transform.position.x, 5f, "Oyuncu C'nin taşlarında takıldı.");
            Assert.AreEqual(7.4f, player.transform.position.z, 0.3f, "Oyuncu taşlara çarpıp yana kaydı.");
            Assert.AreEqual(0, flow.Boss.GetComponentsInChildren<Collider>().Length - 1, "Boss'ta gövde kapsülünden başka çarpışma var.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator B_engelin_cevresinden_dolasir([Values(0, 1)] int durum)
        {
            // oyuncu sağ ön köşede, sütun öbeğinin ardında (düz yürüyen B burada kalıyordu); oyuncu lav havuzunun karşısında
            Vector3[] mob = { new Vector3(-10.41f, 0f, 0.47f), new Vector3(10f, 0f, -8.5f) };
            Vector3[] at = { new Vector3(13.2f, 0f, -12.74f), new Vector3(-2f, 0f, -12f) };
            Teleport(at[durum]);
            Golem g = spawner.SpawnAt(mob[durum]);
            foreach (GolemAttack a in g.GetComponents<GolemAttack>())
                a.enabled = false; // yalnız yere vurma: uzaktan top atıp yürümeden vurmuş sayılmasın
            yield return WaitUntilActive(g, 4f);
            // motor sınaması: "yaklaş" yürüyüşü engeli dolaşıyor mu; kararı test verir (beyin kapalı)
            GolemDqnBrain brain = g.GetComponent<GolemDqnBrain>();
            brain.enabled = false;
            float end = Time.time + 16f;
            while (g.SlamHits == 0 && Time.time < end)
            {
                player.Health.ResetHealth();
                Vector3 to = player.transform.position - g.transform.position;
                to.y = 0f;
                float min, max;
                g.AttackRange(0, out min, out max);
                bool near = to.magnitude <= max * 0.6f;
                g.Move(near ? Vector3.zero : brain.ApproachWay(player.transform.position));
                g.Face(to);
                if (near && Vector3.Angle(g.transform.forward, to) < 20f)
                    g.TryAttack(0);
                yield return null;
            }
            Assert.Greater(g.SlamHits, 0, "B 16 saniyede oyuncuya ulaşamadı; kaldığı yer " + g.transform.position);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Son_B_olunce_boss_uyanir_daha_once_uyanmaz()
        {
            Golem c = flow.Boss;
            yield return KillMobs(flow.DeathsToWake - 1);
            Assert.IsTrue(c.IsAsleep, "Boss son B ölmeden uyandı.");
            // oyuncu tam dirileceği yerde dursa da dirilişi bozmaz
            Teleport(c.transform.position);

            yield return KillMobs(1);
            Assert.AreEqual(flow.DeathsToWake, flow.Deaths);
            Assert.IsFalse(c.IsAsleep);
            Vector3 at = c.transform.position;
            yield return WaitUntilActive(c, 6f);
            Assert.Less(Vector3.Distance(at, c.transform.position), 0.5f, "Boss dirilirken yerinden kaydı.");
            Assert.That(player.transform.position.y, Is.InRange(-0.2f, 0.5f), "Oyuncu boss'un altında ya da üstünde kaldı.");
            Assert.IsFalse(c.Health.Invulnerable);
            CollectionAssert.Contains(Damageable.All, c.Health);

            float end = Time.time + 10f;
            while (c.Hits == 0 && Time.time < end)
                yield return null;
            Assert.Greater(c.Hits, 0, "Boss 10 saniyede oyuncuya vuramadı.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Dogurucu_odanin_icinde_yalniz_gereken_kadar_B_cikarir()
        {
            spawner.AutoRun = true;
            Time.timeScale = 8f;
            float end = Time.time + 240f;
            while (flow.Deaths < flow.DeathsToWake && Time.time < end)
            {
                player.Health.ResetHealth();
                for (int i = spawner.Alive.Count - 1; i >= 0; i--)
                {
                    Golem g = spawner.Alive[i];
                    if (g == null || !g.IsActive || g.Health.IsDead)
                        continue;
                    g.Health.TakeDamage(9999f, Vector3.zero);
                }
                yield return null;
                foreach (Golem g in spawner.Alive)
                {
                    if (g == null || g.Phase != GolemPhase.Warning) continue;
                    Assert.That(g.transform.position.x, Is.InRange(-10.6f, 10.6f));
                    Assert.That(g.transform.position.z, Is.InRange(-10.6f, 7.6f));
                    foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
                        Assert.That(r.bounds.center.x, Is.InRange(-14.6f, 14.6f), "B'nin taşı lava düştü.");
                }
                Assert.LessOrEqual(spawner.Alive.Count, spawner.MaxAlive);
            }
            Assert.AreEqual(flow.DeathsToWake, flow.Deaths);
            yield return new WaitForSeconds(15f);
            Assert.AreEqual(flow.DeathsToWake, spawner.TotalSpawned,"Boss uyandıktan sonra B doğmaya devam etti.");
        }

        [TearDown]
        public void ResetTime() { Time.timeScale = 1f; }
    }
}

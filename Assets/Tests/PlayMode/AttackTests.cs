using System.Collections;
using System.Linq;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // B ve C'nin saldırı yuvaları gerçek sahnede. Beyin kapalı: yuvayı test seçer, ileride ağın yapacağı gibi.
    public class AttackTests
    {
        private PlayerController player;
        private Golem golem;

        private IEnumerator Load(bool boss)
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            spawner.AutoRun = false;
            Teleport(new Vector3(0f, 0f, -5f));
            if (boss)
            {
                golem = Object.FindAnyObjectByType<BossAwakening>().Boss;
                golem.Wake();
            }
            else
                golem = spawner.SpawnAt(new Vector3(0f, 0f, 1f));
            golem.GetComponent<GolemChaseBrain>().enabled = false;
            float end = Time.time + 7f;
            while (!golem.IsActive && Time.time < end)
                yield return null;
            Assert.IsTrue(golem.IsActive);
        }

        private void Teleport(Vector3 at)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = new Vector3(at.x, 0.05f, at.z);
            cc.enabled = true;
        }

        private Vector3 Ahead(float forward, float side = 0f)
        {
            return golem.transform.position + golem.transform.forward * forward + golem.transform.right * side;
        }

        private IEnumerator UntilDone(float timeout = 8f)
        {
            float end = Time.time + timeout;
            while ((golem.IsAttacking || Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None).Any(b => !b.Landed)
                || Object.FindAnyObjectByType<LavaStream>() != null) && Time.time < end)
                yield return null;
            Assert.Less(Time.time, end, "Saldırı bitmedi.");
        }

        private float Lost { get { return player.Health.Health.Max - player.Health.Health.Current; } }

        private static Transform[] VisibleMarks()
        {
            return Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Cizgi").Select(r => r.transform.parent).ToArray();
        }

        // ---------------- B ----------------

        [UnityTest]
        public IEnumerator B_savurma_onundekine_deger_arkasindakine_degmez()
        {
            yield return Load(false);
            Teleport(Ahead(2.4f, 1f));
            Assert.IsTrue(golem.TryAttack(1));
            Assert.AreEqual(1, VisibleMarks().Length, "İşaret ilk karede yok.");
            Assert.IsFalse(golem.TryAttack(0), "Bir saldırı sürerken öbürü başladı.");
            yield return UntilDone();
            Assert.AreEqual(14f, Lost, 0.01f);
            Assert.AreEqual(0, VisibleMarks().Length, "İşaret açık kaldı.");
            Assert.IsFalse(golem.TryAttack(1), "Bekleme süresi dolmadan yeniden savurdu.");

            player.Health.ResetHealth();
            yield return new WaitForSeconds(3f);
            Teleport(Ahead(-2f));
            Assert.IsTrue(golem.TryAttack(1));
            yield return UntilDone();
            Assert.AreEqual(0f, Lost, "Savurma arkadakine değdi.");
        }

        [UnityTest]
        public IEnumerator B_sirtindan_cevresine_top_sacar_isaretin_disi_guvenli()
        {
            yield return Load(false);
            Teleport(new Vector3(-12f, 0f, -3f));
            Assert.IsTrue(golem.TryAttack(2));
            LavaBall[] balls = Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None);
            Assert.Greater(balls.Length, 8, "Çevreye yeterince top saçılmadı.");
            Assert.AreEqual(balls.Length, VisibleMarks().Length, "Her topun düşeceği yer baştan işaretli değil.");
            Assert.IsTrue(balls.Any(b => b.transform.position.x > 1.5f) && balls.Any(b => b.transform.position.x < -1.5f), "Toplar çevreye dağılmadı.");
            yield return UntilDone();
            Assert.AreEqual(0f, Lost, "İşaretlerin dışındaki oyuncu vuruldu.");

            yield return new WaitForSeconds(7.5f);
            Assert.IsTrue(golem.TryAttack(2));
            Teleport(Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None).First(b => !b.Landed).transform.position);
            yield return UntilDone();
            Assert.GreaterOrEqual(Lost, 12f, "İşaretin ortasında duran oyuncu vurulmadı.");
        }

        // ---------------- C ----------------

        [UnityTest]
        public IEnumerator C_dibindekine_uc_kez_vurur_uzaklasinca_keser()
        {
            yield return Load(true);
            Teleport(Ahead(3f));
            Assert.IsTrue(golem.TryAttack(0));
            while (golem.IsAttacking)
                yield return null;
            Assert.AreEqual(3, golem.SlamHits, "Kombo üç vuruş değil.");

            player.Health.ResetHealth();
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(golem.TryAttack(0));
            Teleport(Ahead(11f));
            float start = Time.time;
            while (golem.IsAttacking)
                yield return null;
            Assert.AreEqual(3, golem.SlamHits);
            Assert.Less(Time.time - start, 2.6f, "Oyuncu uzaktayken kombo sürdü.");
        }

        [UnityTest]
        public IEnumerator C_huzmesi_seritte_durani_yakar_yana_cikana_degmez()
        {
            yield return Load(true);
            Teleport(Ahead(7f));
            Assert.IsTrue(golem.TryAttack(1));
            Assert.AreEqual(1, VisibleMarks().Length);
            yield return UntilDone();
            Assert.GreaterOrEqual(Lost, 28f, "Hüzme şeritte duranı yakmadı.");
            Assert.Less(Lost, 60f);

            player.Health.ResetHealth();
            yield return new WaitForSeconds(6f);
            Teleport(Ahead(7f));
            Assert.IsTrue(golem.TryAttack(1));
            yield return new WaitForSeconds(0.5f);
            Teleport(Ahead(7f, 1.6f));
            yield return UntilDone();
            Assert.AreEqual(0f, Lost, "Şeritten çıkan oyuncu yandı.");
        }

        [UnityTest]
        public IEnumerator C_avcundaki_lavi_oyuncuya_firlatir_kacan_kurtulur()
        {
            yield return Load(true);
            Teleport(Ahead(8f, 2f));
            Assert.IsTrue(golem.TryAttack(2));
            yield return UntilDone();
            Assert.AreEqual(30f, Lost, 0.01f);

            player.Health.ResetHealth();
            yield return new WaitForSeconds(7.5f);
            Assert.IsTrue(golem.TryAttack(2));
            while (VisibleMarks().Length == 0)
                yield return null;
            Teleport(VisibleMarks()[0].position + Vector3.left * 3.2f);
            yield return UntilDone();
            Assert.AreEqual(0f, Lost, "İşaretin dışına kaçan oyuncu vuruldu.");
        }

        [UnityTest]
        public IEnumerator C_gozunden_sirayla_alti_noktaya_top_atar()
        {
            yield return Load(true);
            Teleport(Ahead(7f));
            Assert.IsTrue(golem.TryAttack(3));
            LavaBall[] balls = Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None);
            Assert.AreEqual(6, balls.Length);
            Assert.AreEqual(6, VisibleMarks().Length);
            int most = 0;
            while (golem.IsAttacking)
            {
                most = Mathf.Max(most, balls.Count(b => b != null && b.Landed));
                if (balls.Any(b => b != null && !b.Landed) && most > 0)
                    break;
                yield return null;
            }
            Assert.Less(most, 6, "Toplar sırayla değil, birlikte düştü.");
            yield return UntilDone();
            Assert.GreaterOrEqual(Lost, 15f, "Yerinde duran oyuncuya hiç top düşmedi.");
        }

        [UnityTest]
        public IEnumerator Saldirirken_olen_boss_geride_isaret_birakmaz([Values(0, 1, 2, 3)] int slot)
        {
            yield return Load(true);
            Teleport(Ahead(8f));
            Assert.IsTrue(golem.TryAttack(slot));
            yield return new WaitForSeconds(0.5f);
            golem.Health.TakeDamage(99999f, Vector3.zero);
            yield return null;
            yield return null;
            Assert.AreEqual(0, VisibleMarks().Length, "Ölen boss'un işareti yerde kaldı.");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0f, Lost, "Ölen boss'un başlamamış saldırısı vurdu.");
        }
    }
}

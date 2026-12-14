using System.Collections;
using System.Collections.Generic;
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
            Assert.Greater(balls.Length, 7,"Çevreye yeterince top saçılmadı.");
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

        // ---------------- bildirilen menzil = gerçek hasar alanı (ağın gözlemi) ----------------

        [UnityTest]
        public IEnumerator Yakin_vurusun_bildirdigi_menzil_gercek_alani([Values("B0", "B1", "C0")] string which)
        {
            yield return Load(which[0] == 'C');
            int slot = which[1] - '0';
            float min, max;
            golem.AttackRange(slot, out min, out max);
            Assert.AreEqual(0f, min);
            Teleport(Ahead(max + 0.2f));
            Assert.IsTrue(golem.TryAttack(slot));
            yield return UntilDone();
            Assert.AreEqual(0f, Lost, "Bildirilen menzilin dışında vurdu.");
            while (golem.AttackCooldown01(slot) > 0f)
                yield return null;
            Teleport(Ahead(max - 0.2f));
            Assert.IsTrue(golem.TryAttack(slot));
            yield return UntilDone();
            Assert.Greater(Lost, 0f, "Bildirilen menzilin içinde vurmadı.");
        }

        // ---------------- saldırı kaydı (beynin ödülü buna bağlanır) ----------------

        [UnityTest]
        public IEnumerator Mermi_kendi_saldirisina_yazilir_kayit_son_mermiyle_kapanir([Values(false, true)] bool dies)
        {
            yield return Load(false);
            List<AttackCast> closed = new List<AttackCast>();
            AttackCast landed = null;
            golem.AttackClosed += closed.Add;
            golem.AttackLanded += (c, dealt) => landed = c;

            Teleport(new Vector3(-12f, 0f, -3f));
            Assert.IsTrue(golem.TryAttack(2));
            AttackCast shower = golem.LastCast;
            Assert.AreEqual(2, shower.Slot);
            Assert.AreSame(golem, shower.By);
            LavaBall[] balls = Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None);
            Assert.IsTrue(balls.All(b => b.Cast == shower), "Mermi onu atan saldırıyı taşımıyor.");
            if (dies) // toplar havadayken ölür: havadakiler yine düşer, isabet yine onun; atılmamışlar iptal olur
            {
                yield return new WaitForSeconds(0.95f);
                golem.Health.TakeDamage(99999f, Vector3.zero);
                yield return null;
                yield return null;
            }
            Teleport(balls.First(b => b != null && !b.Landed).transform.position);
            float end = Time.time + 8f;
            while (!shower.Closed && Time.time < end)
            {
                CollectionAssert.DoesNotContain(closed, shower);
                yield return null;
            }
            Assert.IsTrue(shower.Closed);
            Assert.AreEqual(1, closed.Count, "Kayıt bir kez kapanmalı.");
            Assert.IsTrue(balls.All(b => b == null || b.Landed), "Havada mermi varken kayıt kapandı.");
            Assert.AreSame(shower, landed, "İsabet onu atan saldırıya yazılmadı.");
            Assert.Greater(shower.Hits, 0);
            Assert.AreEqual(Lost, shower.Damage, 0.01f);
        }

        // ---------------- C ----------------

        // Kombonun sürüp sürmeyeceğine beyin karar verir: pencerede TryAttack(0) derse sıradaki vuruş gelir, demezse biter
        [UnityTest]
        public IEnumerator C_kombosunu_yalniz_beyin_isterse_surdurur([Values(1, 2, 3)] int wanted)
        {
            yield return Load(true);
            Teleport(Ahead(3f));
            List<AttackCast> closed = new List<AttackCast>();
            golem.AttackClosed += closed.Add;
            Assert.IsTrue(golem.TryAttack(0));
            Assert.IsFalse(golem.CanChain, "Vurmadan kombo penceresi açıldı.");
            int strikes = 1;
            while (golem.IsAttacking)
            {
                if (golem.CanChain)
                {
                    Assert.AreEqual(0f, golem.AttackCooldown01(0), "Pencere açıkken yuva hazır görünmüyor.");
                    if (strikes < wanted)
                    {
                        AttackCast before = golem.LastCast;
                        Assert.IsTrue(golem.TryAttack(0));
                        Assert.IsTrue(before.Closed, "Önceki vuruşun kaydı kapanmadı.");
                        Assert.AreNotSame(before, golem.LastCast);
                        Assert.IsFalse(golem.TryAttack(0), "Aynı pencerede iki kez sürdürüldü.");
                        strikes++;
                    }
                }
                yield return null;
            }
            Assert.AreEqual(wanted, golem.SlamHits);
            Assert.AreEqual(wanted, closed.Count, "Her vuruş ayrı kayıt olmalı.");
            Assert.IsTrue(closed.All(c => c.Slot == 0 && c.Hits == 1));
            Assert.Greater(golem.AttackCooldown01(0), 0f);
        }

        // Göz lavı oyuncuyu kovalar: duran da sağa sola yürüyen de yanar
        [UnityTest]
        public IEnumerator C_goz_lavi_durani_ve_yuruyeni_yakar([Values(false, true)] bool walks)
        {
            yield return Load(true);
            Teleport(Ahead(7f));
            ScriptedPlayerInput bot = player.GetComponent<ScriptedPlayerInput>();
            Assert.IsTrue(golem.TryAttack(1));
            Assert.AreEqual(1, VisibleMarks().Length, "İşaret ilk karede yok.");
            float start = Time.time;
            while (golem.IsAttacking)
            {
                float side = (int)((Time.time - start) / 1.2f) % 2 == 0 ? 1f : -1f;
                bot.Move = walks ? new Vector2(side, 0f) : Vector2.zero;
                yield return null;
            }
            bot.Move = Vector2.zero;
            Debug.Log("[LAV] " + (walks ? "yürüyen " : "duran ") + Lost);
            Assert.GreaterOrEqual(Lost, walks ? 12f : 36f, "Lav oyuncuya yetişemedi.");
            Assert.Less(Lost, 80f, "Tek saldırı oyuncuyu neredeyse öldürüyor.");
            yield return UntilDone();
            Assert.AreEqual(0, VisibleMarks().Length, "İşaret açık kaldı.");
        }

        [UnityTest]
        public IEnumerator C_goz_lavindan_atilarak_kacilir()
        {
            yield return Load(true);
            Teleport(Ahead(7f));
            ScriptedPlayerInput bot = player.GetComponent<ScriptedPlayerInput>();
            Assert.IsTrue(golem.TryAttack(1));
            float start = Time.time;
            while (golem.IsAttacking)
            {
                // boss'un çevresinde, uzaklığını koruyarak; işaret kilitlenince koşup atılmaya başlar
                Vector3 to = golem.transform.position - player.transform.position;
                to.y = 0f;
                Vector3 way = (Vector3.Cross(Vector3.up, to.normalized) + to.normalized * (to.magnitude - 6.5f)).normalized;
                bool go = Time.time - start > 0.65f;
                bot.Move = go ? new Vector2(way.x, way.z) : Vector2.zero;
                if (go && player.DashCooldown01 <= 0f)
                    bot.PressDash();
                yield return null;
            }
            bot.Move = Vector2.zero;
            Assert.AreEqual(0f, Lost, "Atılarak kaçan oyuncu yandı.");
        }

        [UnityTest]
        public IEnumerator C_goz_lavi_beynin_gosterdigi_yana_kayar()
        {
            yield return Load(true);
            Teleport(Ahead(7f));
            float x = player.transform.position.x;
            golem.Lead(Vector3.right);
            Assert.IsTrue(golem.TryAttack(1));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(x + 2.5f, VisibleMarks()[0].position.x, 0.2f);
            while (golem.IsAttacking)
                yield return null;

            // kaydırma o atışla biter, sonraki doğrudan oyuncuya nişanlanır
            yield return new WaitForSeconds(5.5f);
            Assert.IsTrue(golem.TryAttack(1));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(player.transform.position.x, VisibleMarks()[0].position.x, 0.2f);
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

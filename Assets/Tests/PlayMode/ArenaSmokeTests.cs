using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Arena sahnesi gerçekten çalışıyor mu: oyuncuyu bot girişiyle sürer.
    // Unity'de beklenmeyen bir hata (exception) loglanırsa test kendiliğinden düşer.
    public class ArenaSmokeTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            yield return null;

            player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "Sahnede oyuncu yok.");
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);

            // bu testler oyuncuyu sınar; golemler GolemTests'te ayrıca sınanır
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            Assert.IsNotNull(spawner, "Sahnede golem doğurucu yok.");
            spawner.AutoRun = false;
        }

        [UnityTest]
        public IEnumerator Oyuncu_yurur()
        {
            Vector3 start = player.transform.position;
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.5f);
            bot.Move = Vector2.zero;

            float moved = player.transform.position.x - start.x;
            Assert.Greater(moved, 1.5f, "Oyuncu yarım saniyede sağa yeterince gitmedi.");
            Assert.Less(Mathf.Abs(player.transform.position.y - start.y), 0.2f, "Oyuncu zeminden düştü ya da havalandı.");
        }

        [UnityTest]
        public IEnumerator Kilic_mankene_hasar_verir_ve_kombo_ilerler()
        {
            TrainingDummy dummy = TestDummies.SpawnArenaPair()[0];   // sahnede manken yok, test kurar

            // oyuncuyu mankenin 1,3 m önüne koy, ona nişan aldır
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = dummy.transform.position + new Vector3(0f, 0f, -1.3f);
            cc.enabled = true;
            bot.HasAim = true;
            bot.AimPoint = dummy.transform.position;
            yield return null;

            SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>();
            for (int i = 0; i < 3; i++)
            {
                bot.PressAttack();
                yield return new WaitForSeconds(0.35f);
                Assert.AreEqual(i, sword.LastComboStep, "Kombo adımı beklenen sırada değil.");
            }

            Assert.AreEqual(38f, dummy.TotalDamageTaken, 0.01f, "3 vuruşluk kombo 10 + 10 + 18 hasar vermeli.");
        }

        [UnityTest]
        public IEnumerator Vururken_yavas_yurur_atilma_yavaslamaz()
        {
            bot.Move = new Vector2(1f, 0f);
            yield return null;
            yield return null;
            float full = player.PlanarVelocity.magnitude;
            for (int i = 0; i < 20; i++)
            {
                bot.PressAttack();   // bekleme süresince de basılı
                yield return null;
            }
            Assert.AreEqual(full * 0.35f, player.PlanarVelocity.magnitude, 0.01f, "Vururken yürüyüş yavaşlamadı.");
            bot.PressDash();
            yield return null;
            yield return null;
            Assert.Greater(player.PlanarVelocity.magnitude, full * 2f, "Vuruş atılmayı yavaşlattı.");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(full, player.PlanarVelocity.magnitude, 0.01f, "Vuruş bitince hız geri gelmedi.");
        }

        [UnityTest]
        public IEnumerator Beceri_beklemeye_girer()
        {
            SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>();
            Assert.AreEqual(0f, sword.SkillCooldown01);
            bot.PressSkill();
            yield return null;
            yield return null;
            Assert.Greater(sword.SkillCooldown01, 0.9f, "Beceri kullanılınca bekleme başlamalı.");
            bot.PressSkill();
            yield return null;
            yield return null;
            Assert.Greater(sword.SkillCooldown01, 0.8f);
        }

        [UnityTest]
        public IEnumerator Atilma_hizli_ve_hasarsiz()
        {
            Damageable hp = player.GetComponent<Damageable>();
            Vector3 start = player.transform.position;
            bot.Move = new Vector2(0f, 1f);
            bot.PressDash();
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsDashing, "Atılma başlamadı.");
            Assert.IsTrue(hp.Invulnerable, "Atılırken hasar almamalı.");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(hp.Invulnerable);
            Assert.Greater(player.transform.position.z - start.z, 3f, "Atılma mesafesi kısa.");
        }

        [UnityTest]
        public IEnumerator Kamera_dusmana_gore_cerceveler()
        {
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            Assert.IsNotNull(rig);
            TestDummies.SpawnArenaPair();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(rig.EngagedCount, 0, "Mankenler yakındayken kamera onları hesaba katmalı.");

            Vector3 toPlayer = player.transform.position - rig.transform.position;
            Assert.Greater(Vector3.Dot(rig.transform.forward, toPlayer.normalized), 0.8f, "Kamera oyuncuya bakmıyor.");
        }

        [UnityTest]
        public IEnumerator On_saniye_hatasiz_calisir()
        {
            float end = Time.time + 10f;
            int step = 0;
            while (Time.time < end)
            {
                bot.Move = new Vector2(Mathf.Sin(step * 0.1f), Mathf.Cos(step * 0.07f));
                if (step % 15 == 0) bot.PressAttack();
                if (step % 90 == 0) bot.PressDash();
                if (step % 200 == 0) bot.PressSkill();
                step++;
                yield return null;
            }
            Assert.IsFalse(player.GetComponent<Damageable>().IsDead);
        }
    }
}

using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Oda 2 (kor/lav mağarası) çalışıyor mu: oyuncu yürür, lava ve oda dışına çıkamaz.
    public class Oda2SmokeTests
    {
        // Oda2Environment ile aynı sınırlar: x −14…14, z −14…11 (arkada lav nehri, sağda lav kanalı)
        private const float HalfX = 14f, Front = -14f, Back = 11f;

        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("Oda2", LoadSceneMode.Single);
            yield return null;

            player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "Sahnede oyuncu yok.");
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);

            // bu testler oyuncuyu ve odayı sınar; B ve C, Oda2EnemyTests'te
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            Assert.IsNotNull(spawner, "Sahnede mob doğurucu yok.");
            spawner.AutoRun = false;
            yield return Teleport(new Vector3(-11f, 0f, -3f)); // merdivenden inmiş say
        }

        [UnityTest]
        public IEnumerator Oyuncu_yurur()
        {
            Vector3 start = player.transform.position;
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.5f);
            bot.Move = Vector2.zero;

            Assert.Greater(player.transform.position.x - start.x, 1.5f, "Oyuncu yarım saniyede sağa yeterince gitmedi.");
            Assert.Less(Mathf.Abs(player.transform.position.y - start.y), 0.2f, "Oyuncu zeminden düştü ya da havalandı.");
        }

        [UnityTest]
        public IEnumerator Oyuncu_lav_nehrine_giremez()
        {
            yield return Teleport(new Vector3(0f, 0f, 6f));
            bot.Move = new Vector2(0f, 1f);
            yield return new WaitForSeconds(2f);
            bot.Move = Vector2.zero;
            Assert.Less(player.transform.position.z, Back, "Oyuncu arkadaki lav nehrine girdi.");
            Assert.Greater(player.transform.position.y, -0.1f, "Oyuncu zeminden düştü.");
        }

        [UnityTest]
        public IEnumerator Oyuncu_lav_kanalina_giremez()
        {
            yield return Teleport(new Vector3(8f, 0f, -2f));
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(2f);
            bot.Move = Vector2.zero;
            Assert.Less(player.transform.position.x, HalfX, "Oyuncu sağdaki lav kanalına girdi.");
        }

        [UnityTest]
        public IEnumerator Oyuncu_odadan_cikamaz()
        {
            yield return Teleport(new Vector3(-6f, 0f, -6f));
            bot.Move = new Vector2(-1f, 0f);
            yield return new WaitForSeconds(2f);
            Assert.Greater(player.transform.position.x, -HalfX, "Oyuncu sol duvardan çıktı.");
            bot.Move = new Vector2(0f, -1f);
            yield return new WaitForSeconds(2f);
            bot.Move = Vector2.zero;
            Assert.Greater(player.transform.position.z, Front, "Oyuncu önden çıktı.");
        }

        [UnityTest]
        public IEnumerator Oyuncu_lav_havuzuna_ve_dip_golune_giremez()
        {
            yield return Teleport(new Vector3(4.5f, 0f, -4f));
            bot.Move = new Vector2(0f, -1f);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(player.transform.position.z, -7.6f, "Oyuncu lav havuzuna girdi.");
            yield return Teleport(new Vector3(-9f, 0f, 1f));
            bot.Move = new Vector2(-1f, 0.45f);
            yield return new WaitForSeconds(1.5f);
            bot.Move = Vector2.zero;
            // tam karşıdan gelince engelin ucunda durabilir ya da çevresinden kayabilir: önemli olan göle uzaklığı
            Vector3 lake = GameObject.Find("Sinir (dip golu)").transform.position - player.transform.position;
            lake.y = 0f;
            Assert.Greater(lake.magnitude, 1.5f, "Oyuncu katlı kayanın dibindeki göle girdi.");
        }

        private IEnumerator Teleport(Vector3 p)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = p;
            cc.enabled = true;
            yield return null;
        }
    }
}

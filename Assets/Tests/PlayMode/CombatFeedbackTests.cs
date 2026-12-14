using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Vuruşun ekrandaki karşılığı: can barı, hasar sayısı, sarsıntı.
    public class CombatFeedbackTests
    {
        private PlayerController player;
        private Damageable enemy;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            while (SceneTravel.Busy)
                yield return null;
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            CombatFeedback.Create();
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            player.SetInput(player.gameObject.AddComponent<ScriptedPlayerInput>());
            Object.FindAnyObjectByType<GolemSpawner>().AutoRun = false;
            enemy = Object.FindAnyObjectByType<TrainingDummy>().GetComponent<Damageable>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Remove()
        {
            Object.Destroy(CombatFeedback.Instance.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Vurulan_dusmanin_bari_cikar_dolunca_kalkar()
        {
            Assert.AreEqual(0, CombatFeedback.Instance.BarCount, "Vurulmadan bar çıktı.");
            enemy.TakeDamage(10f, Vector3.zero);
            yield return null;
            Assert.AreEqual(1, CombatFeedback.Instance.BarCount);
            Assert.AreEqual("10", CombatFeedback.Instance.LastNumber);
            enemy.ResetHealth();
            yield return null;
            yield return null;
            Assert.AreEqual(0, CombatFeedback.Instance.BarCount);
        }

        [UnityTest]
        public IEnumerator Olen_dusmanin_bari_soner()
        {
            enemy.TakeDamage(9999f, Vector3.zero);
            yield return null;
            Assert.AreEqual(1, CombatFeedback.Instance.BarCount);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, CombatFeedback.Instance.BarCount);
        }

        [UnityTest]
        public IEnumerator Oyuncu_hasar_alinca_sayi_cikar_kamera_sarsilip_durulur()
        {
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            player.Health.TakeDamage(14f, Vector3.zero);
            Assert.AreEqual("14", CombatFeedback.Instance.LastNumber);
            Assert.AreEqual(0, CombatFeedback.Instance.BarCount, "Oyuncunun üstünde bar olmaz.");
            float most = 0f;
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                yield return null;
                most = Mathf.Max(most, rig.ShakeOffset.magnitude);
            }
            Assert.Greater(most, 0.005f, "Kamera sarsılmadı.");
            Assert.Less(most, 0.35f, "Sarsıntı hafif değil.");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, rig.ShakeOffset.magnitude, 1e-4f);
        }
    }
}

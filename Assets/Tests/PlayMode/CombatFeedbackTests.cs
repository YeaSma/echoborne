using System.Collections;
using System.Collections.Generic;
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
            enemy = TestDummies.SpawnArenaPair()[0].GetComponent<Damageable>();   // sahnede manken yok, test kurar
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
            yield return new WaitForSeconds(0.15f);
            // öldüren vuruşun izi okunsun diye bar hemen sönmez
            Assert.Greater(Part("Can ").GetComponent<CanvasGroup>().alpha, 0.9f, "Ölenin barı hemen söndü.");
            yield return new WaitForSeconds(0.45f);
            Assert.AreEqual(0, CombatFeedback.Instance.BarCount);
        }

        // Kareden görülen kusur (2026-12-15): doğan sayı barın üstüne biniyor, art arda gelenler birbirini örtüyordu
        [UnityTest]
        public IEnumerator Sayilar_barin_ustunden_dogar_art_arda_gelenler_binmez()
        {
            enemy.TakeDamage(10f, Vector3.zero);
            yield return null;
            enemy.TakeDamage(18f, Vector3.zero);
            yield return null;
            enemy.TakeDamage(10f, Vector3.zero);
            yield return new WaitForSeconds(0.12f);   // yer açan sayılar yumuşakça kayar
            RectTransform bar = Part("Can ");
            float barTop = bar.anchoredPosition.y + bar.sizeDelta.y * 0.5f;
            List<RectTransform> shown = new List<RectTransform>();
            foreach (Transform t in bar.parent)
                if (t.name == "Sayi" && t.gameObject.activeSelf)
                    shown.Add((RectTransform)t);
            Assert.AreEqual(3, shown.Count);
            foreach (RectTransform n in shown)
                Assert.GreaterOrEqual(n.anchoredPosition.y, barTop, "Sayı barın üstüne bindi.");
            for (int a = 0; a < shown.Count; a++)
                for (int b = a + 1; b < shown.Count; b++)
                    Assert.GreaterOrEqual(Mathf.Abs(shown[a].anchoredPosition.y - shown[b].anchoredPosition.y), 20f, "Art arda gelen sayılar üst üste bindi.");
        }

        private static RectTransform Part(string prefix)
        {
            foreach (RectTransform r in CombatFeedback.Instance.GetComponentsInChildren<RectTransform>())
                if (r.name.StartsWith(prefix))
                    return r;
            Assert.Fail(prefix + " bulunamadı.");
            return null;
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

        // Kusur (2026-12-16): oyuncu ölürken üstünde kırmızı "100" çıkıyordu; öldüren darbe kalan cana kırpılır,
        // sayı vuruşu değil kalan canı gösteriyordu. Yalnız yenen darbelerin sayısı çıkar, ölüm anında sayı çıkmaz.
        [UnityTest]
        public IEnumerator Oyuncu_olurken_kalan_can_sayi_olarak_cikmaz()
        {
            player.Health.TakeDamage(90f, Vector3.zero);
            yield return null;
            Assert.AreEqual("90", CombatFeedback.Instance.LastNumber);
            int before = ShownNumbers();
            player.Health.TakeDamage(30f, Vector3.zero);   // kalan 10: öldürür
            Assert.IsTrue(player.Health.IsDead);
            yield return null;
            Assert.AreEqual("90", CombatFeedback.Instance.LastNumber, "Ölüm anında yeni sayı çıktı.");
            Assert.AreEqual(before, ShownNumbers(), "Ölüm anında yeni sayı çıktı.");

            // tam candan tek darbeyle ölüm (eski "100" karesi)
            yield return new WaitForSeconds(0.8f);   // eski sayılar söner
            player.Health.ResetHealth();
            Assert.AreEqual(0, ShownNumbers());
            player.Health.TakeDamage(9999f, Vector3.zero);
            yield return null;
            Assert.AreEqual(0, ShownNumbers(), "Tam candan ölümde kalan can (100) sayı olarak çıktı.");
            Assert.AreNotEqual("100", CombatFeedback.Instance.LastNumber);
        }

        private static int ShownNumbers()
        {
            int n = 0;
            foreach (RectTransform r in CombatFeedback.Instance.GetComponentsInChildren<RectTransform>())
                if (r.name == "Sayi")
                    n++;
            return n;
        }
    }
}

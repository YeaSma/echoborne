using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Ruh yayı: ok isabeti, delme, duvar, silah değişince görünüm, yayın odalar arası taşınması.
    public class BowTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;

        private IEnumerator Load(string scene, bool hasBow)
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
            RunProgress.Current.HasBow = hasBow;
            yield return Enter(scene);
        }

        private IEnumerator Enter(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            foreach (GolemSpawner s in Object.FindObjectsByType<GolemSpawner>(FindObjectsSortMode.None))
                s.AutoRun = false;
        }

        [TearDown]
        public void Reset()
        {
            RunProgress.Restart();
            Time.captureDeltaTime = 0f;
        }

        private void Put(Transform who, Vector3 at)
        {
            CharacterController cc = who.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            who.position = at;
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private void Aim(Vector3 at)
        {
            bot.HasAim = true;
            bot.AimPoint = at;
        }

        private IEnumerator Draw()
        {
            bot.PressSwitch();
            yield return null;
            yield return null;
            Assert.IsInstanceOf<BowWeapon>(player.Weapons.Current, "Q yayı ele almadı.");
        }

        private static Transform Find(Component root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        [UnityTest]
        public IEnumerator Ok_nisan_alinan_mankene_germeden_sonra_saplanir()
        {
            yield return Load("Arena", true);
            TrainingDummy target = Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0];
            Put(player.transform, target.transform.position + new Vector3(0f, 0f, -8f));
            Aim(target.transform.position);
            yield return Draw();
            bot.PressAttack();
            yield return null;
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<SpiritArrow>(), "Ok germeden çıktı.");
            Assert.AreEqual(0f, target.TotalDamageTaken);
            yield return new WaitForSeconds(0.13f);
            Assert.IsNotNull(Object.FindAnyObjectByType<SpiritArrow>(), "Ok çıkmadı.");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(9f, target.TotalDamageTaken, 0.01f);
            yield return new WaitForSeconds(0.6f);
            Assert.IsNull(Object.FindAnyObjectByType<SpiritArrow>(), "Saplanan ok silinmedi.");
        }

        [UnityTest]
        public IEnumerator Ok_ilk_dusmanda_durur_delici_ok_ikisini_de_vurur([Values(false, true)] bool pierce)
        {
            yield return Load("Arena", true);
            TrainingDummy[] d = Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None);
            Put(player.transform, new Vector3(0f, 0.05f, -8f));
            Put(d[0].transform, new Vector3(0f, 0f, -4f));
            Put(d[1].transform, new Vector3(0f, 0f, -1f));
            Aim(d[1].transform.position);
            yield return Draw();
            if (pierce) bot.PressSkill(); else bot.PressAttack();
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(pierce ? 24f : 9f, d[0].TotalDamageTaken, 0.01f);
            Assert.AreEqual(pierce ? 24f : 0f, d[1].TotalDamageTaken, 0.01f);
            Assert.AreEqual(pierce, player.Weapons.Current.SkillCooldown01 > 0.8f);
        }

        [UnityTest]
        public IEnumerator Atilma_germeyi_keser_ok_cikmaz_bekleme_geri_gelir([Values(false, true)] bool pierce)
        {
            yield return Load("Arena", true);
            TrainingDummy target = Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0];
            Put(player.transform, target.transform.position + new Vector3(0f, 0f, -8f));
            Aim(target.transform.position);
            yield return Draw();
            BowWeapon bow = (BowWeapon)player.Weapons.Current;
            Time.captureDeltaTime = 1f / 60f;   // kare süresi sabit: germe (0,12 sn) birkaç karede bitmesin
            if (pierce) bot.PressSkill(); else bot.PressAttack();
            yield return null;
            yield return null;
            Assert.IsTrue(bow.Drawing, "Yay gerilmedi.");
            bot.PressDash();
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsDashing);
            Assert.IsFalse(bow.Drawing, "Atılma germeyi kesmedi.");
            bot.PressAttack();   // yuvarlanırken basılan atış germez
            yield return null;
            yield return null;
            Assert.IsFalse(bow.Drawing, "Yuvarlanırken yay gerildi.");
            yield return new WaitForSeconds(0.22f);
            Assert.IsNull(Object.FindAnyObjectByType<SpiritArrow>(), "Atılmaya rağmen ok çıktı.");
            Assert.AreEqual(0f, target.TotalDamageTaken);
            Assert.AreEqual(0f, bow.SkillCooldown01, "Delici okun beklemesi geri verilmedi.");

            // bekleme geri verildi: 0,45 sn dolmadan yeniden atılır
            if (pierce) bot.PressSkill(); else bot.PressAttack();
            yield return null;
            yield return null;
            Assert.IsTrue(bow.Drawing, "Kesilen atışın beklemesi geri verilmedi.");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(pierce ? 24f : 9f, target.TotalDamageTaken, 0.01f);
        }

        [UnityTest]
        public IEnumerator Ok_duvarda_durur_arkasina_gecmez()
        {
            yield return Load("Arena", true);
            TrainingDummy d = Object.FindObjectsByType<TrainingDummy>(FindObjectsSortMode.None)[0];
            Put(player.transform, new Vector3(0f, 0.05f, -8f));
            Put(d.transform, new Vector3(0f, 0f, -2f));
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, -5f), Quaternion.identity);
            wall.transform.localScale = new Vector3(3f, 3f, 0.3f);
            Physics.SyncTransforms();
            Aim(d.transform.position);
            yield return Draw();
            bot.PressSkill();   // delici ok da duvardan geçmez
            yield return new WaitForSeconds(0.14f);
            SpiritArrow arrow = Object.FindAnyObjectByType<SpiritArrow>();
            float end = Time.time + 1f;
            while (arrow.Flying && Time.time < end)
                yield return null;
            Assert.IsFalse(arrow.Flying);
            Assert.AreEqual(-5.15f, arrow.transform.position.z, 0.05f, "Ok duvarın yüzünde durmadı.");
            Assert.AreEqual(0f, d.TotalDamageTaken);
        }

        // (sahne, nereden, yön, geçmeli mi, ok yönündeki ölçü: geçende sınırın yüzü, en çok nereye kadar)
        private static readonly object[][] Bounds =
        {
            new object[] { "Oda2", new Vector3(-3f, 0.05f, 9.5f), Vector3.forward, true, 11f, 18.6f },   // lav nehri
            new object[] { "Oda2", new Vector3(12.5f, 0.05f, 2f), Vector3.right, true, 14f, 19.6f },     // lav kanalı
            new object[] { "Oda2", new Vector3(0f, 0.05f, 9.5f), Vector3.forward, false, 11.45f, 11.5f }, // boss kayası
            new object[] { "Koy", new Vector3(12f, 0.05f, -6.5f), Vector3.right, true, 14.35f, 16.95f },  // çit
            new object[] { "Arena", new Vector3(3f, 0.05f, -12f), Vector3.back, true, 15f, 18.1f },     // alçak ön duvar
            new object[] { "Arena", new Vector3(-12f, 0.05f, 3f), Vector3.left, false, 15f, 15.05f },   // yan duvar
        };

        [UnityTest]
        public IEnumerator Ok_gorunmez_sinirdan_gecer_duvarda_durur([Values(0, 1, 2, 3, 4, 5)] int which)
        {
            object[] c = Bounds[which];
            Vector3 from = (Vector3)c[1], dir = (Vector3)c[2];
            bool passes = (bool)c[3];
            float face = (float)c[4], most = (float)c[5];
            yield return Load((string)c[0], true);
            Put(player.transform, from);
            Aim(from + dir * 10f);
            yield return Draw();
            bot.PressAttack();
            yield return new WaitForSeconds(0.14f);
            SpiritArrow arrow = Object.FindAnyObjectByType<SpiritArrow>();
            Assert.IsNotNull(arrow, "Ok çıkmadı.");
            float along = 0f, end = Time.time + 1.2f;
            while (arrow.Flying && Time.time < end)
            {
                along = Vector3.Dot(arrow.transform.position, dir);
                yield return null;
            }
            along = Vector3.Dot(arrow.transform.position, dir);
            Assert.IsFalse(arrow.Flying, "Ok sönmedi.");
            if (passes)
                Assert.Greater(along, face + 0.5f, c[0] + ": ok görünmez sınırda söndü.");
            else
                Assert.AreEqual(face, along, 0.06f, c[0] + ": ok duvarın yüzünde durmadı.");
            Assert.LessOrEqual(along, most, c[0] + ": ok sınırın ardındaki kayaya girdi.");
        }

        [UnityTest]
        public IEnumerator Q_eldeki_modeli_ve_hareketi_degistirir([Values("Arena", "Oda2")] string scene)
        {
            yield return Load(scene, true);
            PlayerBody view = player.GetComponentInChildren<PlayerBody>();
            GameObject sword = Find(view, "Kilic").gameObject, bow = Find(view, "Yay").gameObject;
            Assert.IsTrue(bow.transform.parent.name.EndsWith("YayYuva"));
            Assert.IsTrue(sword.activeInHierarchy);
            Assert.IsFalse(bow.activeInHierarchy, "Yay elde değilken görünüyor.");
            yield return Draw();
            Assert.IsFalse(sword.activeInHierarchy, "İki silah birden görünüyor.");
            Assert.IsTrue(bow.activeInHierarchy);

            bot.PressAttack();
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shooting);
            Assert.AreEqual("YayAt", view.BaseClip);
            yield return new WaitForSeconds(0.08f);
            BowView strung = bow.GetComponent<BowView>();
            Assert.IsTrue(strung.Drawn, "İp gerilmedi.");
            Assert.Greater(Vector3.Distance(strung.Nock, bow.transform.position), 0.35f, "İp elde değil.");
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(strung.Drawn, "Ok çıktı, ip hâlâ gergin.");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Bekle", view.BaseClip);

            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.2f);
            bot.PressAttack();
            yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shooting);
            Assert.AreEqual("Yuru", view.BaseClip, "Yürürken atınca bacaklar yürümeli.");
            bot.Move = Vector2.zero;

            bot.PressSwitch();
            yield return null;
            yield return null;
            Assert.IsTrue(sword.activeInHierarchy);
            Assert.IsFalse(bow.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Yay_alinmadiysa_yoktur_alindiysa_odalar_arasi_gelir()
        {
            yield return Load("Arena", false);
            Assert.AreEqual(1, player.Weapons.Count);
            bot.PressSwitch();
            yield return null;
            yield return null;
            Assert.IsInstanceOf<SwordWeapon>(player.Weapons.Current);

            RunProgress.Current.HasBow = true;
            yield return Enter("Oda2");
            Assert.AreEqual(2, player.Weapons.Count);
            Assert.IsInstanceOf<SwordWeapon>(player.Weapons.Current);
            yield return Draw();
            yield return Enter("Arena");   // ölünce dönüş de böyle: ilerleme durur, sahne yeniden kurulur
            Assert.AreEqual(2, player.Weapons.Count);
            Assert.IsInstanceOf<BowWeapon>(player.Weapons.Current, "Elindeki silah oda değişince değişti.");
        }
    }
}

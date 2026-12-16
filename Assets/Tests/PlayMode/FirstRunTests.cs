using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Oyunu durdurma, açılış yazısı ve öğretici. Ekranlar batch'te kapalıdır; burada bilerek açılır.
    public class FirstRunTests
    {
        private PlayerController player;
        private ScriptedPlayerInput bot;

        [UnitySetUp]
        public IEnumerator Clean()
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            FirstRun.ForceInBatch = false;
            if (StoryIntro.Current != null) Object.Destroy(StoryIntro.Current.gameObject);
            if (Lesson.Current != null) Object.Destroy(Lesson.Current.gameObject);
            RunProgress.Restart();
            yield return null;
            Assert.IsFalse(GameFreeze.Active, "Donma asılı kaldı.");
            Assert.AreEqual(1f, Time.timeScale, "Zaman asılı kaldı.");
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            player = Object.FindAnyObjectByType<PlayerController>();
            Object.FindAnyObjectByType<GolemSpawner>().AutoRun = false;
        }

        private void UseBot(bool countsAsHuman)
        {
            bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            player.RestartsRun = countsAsHuman;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(done(), what);
        }

        private static IEnumerator RealTime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Donunca_zaman_ve_girdi_durur_birakinca_yurur()
        {
            yield return Load();
            UseBot(false);
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>();
            bot.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.3f);
            object menu = new object(), lesson = new object();
            GameFreeze.Hold(lesson);
            GameFreeze.Hold(menu);
            yield return null;
            Vector3 at = player.transform.position, cam = rig.transform.position;
            float time = Time.time;
            bot.PressAttack();
            bot.PressDash();
            yield return RealTime(0.3f);
            Assert.AreEqual(time, Time.time);
            Assert.AreEqual(at, player.transform.position, "Donmuş oyunda oyuncu yürüdü.");
            Assert.Less(Vector3.Distance(cam, rig.transform.position), 1e-3f, "Donmuş oyunda kamera kaydı.");
            Assert.AreEqual(-1, sword.LastComboStep, "Donmuş oyunda kılıç savruldu.");

            GameFreeze.Release(lesson);
            Assert.AreEqual(0f, Time.timeScale, "Menü açıkken oyun yürüdü.");
            bot.PressAttack();
            bot.PressInteract();
            yield return null;             // basış bu karede görünür
            GameFreeze.Release(menu);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(player.InteractPressed, "Ekranı kapatan basış sandığa geçti.");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(-1, sword.LastComboStep, "Ekranı kapatan basış silaha geçti.");
            Assert.Greater(player.transform.position.x, at.x + 0.5f, "Bırakınca oyuncu yürümedi.");
            Assert.IsFalse(float.IsNaN(rig.transform.position.x + rig.transform.position.y + rig.transform.position.z), "Kamera donmadan bozuk çıktı.");
            Assert.Less(Vector3.Distance(cam, rig.transform.position), 6f);
        }

        [UnityTest]
        public IEnumerator Sahne_degisince_donma_asili_kalmaz()
        {
            yield return Load();
            GameFreeze.Hold(new GameObject("Unutan").transform);   // bırakmadan yok olacak
            Assert.AreEqual(0f, Time.timeScale);
            yield return Load();
            yield return null;
            Assert.IsFalse(GameFreeze.Active);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Acilista_yazi_sonra_iki_sayfa_ogretici_oturumda_bir_kez()
        {
            FirstRun.ForceInBatch = true;
            yield return Load();
            Assert.IsNotNull(StoryIntro.Current, "Açılış yazısı çıkmadı.");
            Assert.AreEqual(0f, Time.timeScale);
            yield return null;
            Assert.AreEqual(1, StoryIntro.Current.LinesShown);
            for (int i = 0; i < StoryIntro.LineCount - 1; i++)
                StoryIntro.Current.Next();
            Assert.AreEqual(StoryIntro.LineCount, StoryIntro.Current.LinesShown);
            Assert.IsFalse(StoryIntro.Current.Closing);
            StoryIntro.Current.Next();     // son satır tamamlanır
            StoryIntro.Current.Next();
            yield return null;
            Assert.IsTrue(StoryIntro.Current.Closing);
            yield return Until(() => Lesson.Current != null, 5f, "Yazıdan sonra öğretici gelmedi.");
            yield return null;
            Assert.IsNull(StoryIntro.Current);
            Assert.AreEqual(0f, Time.timeScale, "Öğretici açıkken oyun yürüyor.");
            Assert.AreEqual(2, Lesson.Current.PageCount);
            Assert.AreEqual(0, Lesson.Current.Page);
            foreach (UnityEngine.UI.RawImage i in Lesson.Current.GetComponentsInChildren<UnityEngine.UI.RawImage>())
                Assert.IsNotNull(i.texture, "Öğretici resmi yok.");
            Lesson.Current.Next();
            Assert.AreEqual(1, Lesson.Current.Page);
            yield return RealTime(0.3f);
            Lesson.Current.Next();
            Assert.AreEqual(1f, Time.timeScale, "Başla oyunu yürütmedi.");
            yield return Until(() => Lesson.Current == null, 2f, "Öğretici kapanmadı.");
            Assert.AreEqual(0f, Object.FindAnyObjectByType<GolemSpawner>().TotalSpawned);

            yield return Load();
            yield return null;
            Assert.IsNull(StoryIntro.Current, "Açılış yazısı ikinci kez çıktı.");
            Assert.IsNull(Lesson.Current);
        }

        [UnityTest]
        public IEnumerator Acilis_yazisi_gecilebilir()
        {
            FirstRun.ForceInBatch = true;
            yield return Load();
            yield return null;
            StoryIntro.Current.Skip();
            yield return Until(() => Lesson.Current != null, 5f, "Geçilen yazıdan sonra öğretici gelmedi.");
        }

        [UnityTest]
        public IEnumerator Bot_oyuncuda_hicbiri_cikmaz()
        {
            FirstRun.ForceInBatch = true;
            yield return Load();
            UseBot(false);
            yield return null;
            yield return null;
            Assert.IsNull(StoryIntro.Current);
            Assert.AreEqual(1f, Time.timeScale);
            yield return TakeBowFromChest();
            Assert.AreEqual(2, player.Weapons.Count);
            Assert.IsNull(Lesson.Current, "Botta yay öğreticisi açıldı.");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Batch_kosuda_kendiliginden_acilmaz()
        {
            yield return Load();
            yield return null;
            Assert.IsTrue(player.RestartsRun);
            Assert.IsNull(StoryIntro.Current);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Yay_eline_varinca_oyun_durur_yay_sayfasi_cikar()
        {
            FirstRun.ForceInBatch = true;
            RunProgress.Current.IntroSeen = true;
            yield return Load();
            UseBot(true);
            yield return TakeBowFromChest();
            Assert.IsNotNull(Lesson.Current, "Yay öğreticisi çıkmadı.");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(1, Lesson.Current.PageCount);
            Assert.IsTrue(RunProgress.Current.BowLessonSeen);
            Assert.AreEqual(2, player.Weapons.Count);
            Lesson.Current.Next();
            Assert.AreEqual(1f, Time.timeScale);
        }

        // dalgaları sayar, sandığı açar, yay eline varana kadar bekler
        private IEnumerator TakeBowFromChest()
        {
            RoomExit exit = Object.FindAnyObjectByType<RoomExit>();
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            Time.timeScale = 4f;
            for (int i = 0; i < spawner.WaveTotal; i++)
            {
                Golem g = spawner.SpawnAt(new Vector3(-5f, 0f, -6f));
                while (!g.IsActive) yield return null;
                g.Health.TakeDamage(9999f, Vector3.zero);
                yield return null;
            }
            Time.timeScale = 1f;
            CharacterController cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = exit.ChestSpot + new Vector3(0f, 0.05f, -1.5f);
            cc.enabled = true;
            bot.PressInteract();
            float end = Time.realtimeSinceStartup + 6f;
            while (player.Weapons.Count < 2 && Time.realtimeSinceStartup < end)
                yield return null;
            yield return null;
        }

        // gerçek fareyle: son sayfayı kapatan tık kılıcı savurmaz, sonraki tık savurur
        [UnityTest]
        public IEnumerator Ogreticiyi_kapatan_tik_silaha_gecmez()
        {
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Mouse mouse = InputSystem.AddDevice<Mouse>("Test Faresi");
            try
            {
                yield return Load();
                yield return null;
                mouse.MakeCurrent();
                SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>();
                Lesson.Open(player, Lesson.Bow, "Devam");
                yield return Click(mouse);
                Assert.IsNotNull(Lesson.Current);
                Assert.IsFalse(Lesson.Current.Closed, "Açılır açılmaz gelen tık sayfayı geçirdi.");
                yield return RealTime(0.45f);
                yield return Click(mouse);
                Assert.IsTrue(Lesson.Current == null || Lesson.Current.Closed, "Tık öğreticiyi kapatmadı.");
                Assert.AreEqual(1f, Time.timeScale);
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(-1, sword.LastComboStep, "Öğreticiyi kapatan tık kılıcı savurdu.");
                yield return Click(mouse);
                Assert.AreEqual(0, sword.LastComboStep, "Sonraki tık saldırmadı.");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        private static IEnumerator Click(Mouse mouse)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            yield return null;
        }
    }
}

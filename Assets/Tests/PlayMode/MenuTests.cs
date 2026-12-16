using System;
using System.Collections;
using System.IO;
using Echoborne.AI;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echoborne.Tests
{
    // Ana menü ve pause menüsü. Girdi sanal klavye ve fareyle verilir. Golem beyninin gerçek kayıtları
    // (persistentDataPath) testten önce yedeklenir, sonra geri konur; ayarların PlayerPrefs kaydı da öyle.
    public class MenuTests
    {
        private PlayerController player;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        private byte[] trainedBefore, untrainedBefore;
        private readonly float[] prefsBefore = new float[3];
        private readonly bool[] prefsHad = new bool[3];
        private static readonly string[] PrefKeys = { GameSettings.EffectKey, GameSettings.MusicKey, GameSettings.ShakeKey };

        private static string TrainedPath { get { return ModelStore.WritePath(Application.persistentDataPath, AiMode.Trained); } }
        private static string UntrainedPath { get { return ModelStore.WritePath(Application.persistentDataPath, AiMode.Untrained); } }
        private static string Scene { get { return SceneManager.GetActiveScene().name; } }

        [UnitySetUp]
        public IEnumerator Clean()
        {
            while (SceneTravel.Busy)
                yield return null;
            RunProgress.Restart();
            // eldeki ağ kaydedilmeden bırakılır: menünün SaveNow'u başka testin ağını gerçek kayda yazmasın
            GolemBrainHub.SavePathOverride = null;
            GolemBrainHub.Learn = true;
            GolemBrainHub.Reset(AiMode.Untrained);
            trainedBefore = File.Exists(TrainedPath) ? File.ReadAllBytes(TrainedPath) : null;
            untrainedBefore = File.Exists(UntrainedPath) ? File.ReadAllBytes(UntrainedPath) : null;
            for (int i = 0; i < PrefKeys.Length; i++)
            {
                prefsHad[i] = PlayerPrefs.HasKey(PrefKeys[i]);
                prefsBefore[i] = PlayerPrefs.GetFloat(PrefKeys[i]);
            }

            InputSettings settings = InputSystem.settings;
            background = settings.backgroundBehavior;
            editorInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test Klavyesi");
            mouse = InputSystem.AddDevice<Mouse>("Test Faresi");
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            PauseMenu.ForceInBatch = false;
            FirstRun.ForceInBatch = false;
            if (PauseMenu.Current != null)
                PauseMenu.Current.Close();
            if (StoryIntro.Current != null) Object.Destroy(StoryIntro.Current.gameObject);
            if (Lesson.Current != null) Object.Destroy(Lesson.Current.gameObject);
            while (SceneTravel.Busy)
                yield return null;
            yield return null;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;

            GolemBrainHub.Reset(AiMode.Untrained);
            Restore(TrainedPath, trainedBefore);
            Restore(UntrainedPath, untrainedBefore);
            for (int i = 0; i < PrefKeys.Length; i++)
            {
                if (prefsHad[i]) PlayerPrefs.SetFloat(PrefKeys[i], prefsBefore[i]);
                else PlayerPrefs.DeleteKey(PrefKeys[i]);
            }
            PlayerPrefs.Save();
            GameOptions.ResetToDefaults();
            RunProgress.Restart();
            Assert.IsFalse(GameFreeze.Active, "Donma asılı kaldı.");
            Assert.AreEqual(1f, Time.timeScale, "Zaman asılı kaldı.");
        }

        private static void Restore(string path, byte[] bytes)
        {
            if (bytes != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, bytes);
            }
            else if (File.Exists(path))
                File.Delete(path);
        }

        private IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            player = Object.FindAnyObjectByType<PlayerController>();
            GolemSpawner spawner = Object.FindAnyObjectByType<GolemSpawner>();
            if (spawner != null)
                spawner.AutoRun = false;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Click(Vector2 at)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            yield return null;
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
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

        private static Vector2 ScreenCenter(RectTransform r)
        {
            return RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
        }

        private IEnumerator Arrived(string scene)
        {
            yield return Until(() => Scene == scene && !SceneTravel.Busy, 10f, scene + " açılmadı.");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameFreeze.Active);
        }

        // ---------------- ana menü ----------------

        [Test]
        public void Build_listesinde_menu_basta_arena_ikinci()
        {
            Assert.AreEqual(0, SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/AnaMenu.unity"));
            Assert.AreEqual(1, SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Arena.unity"));
            Assert.Greater(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Oda2.unity"), 1);
            Assert.Greater(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Koy.unity"), 1);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Menuden_egitimli_baslayinca_golemler_onegitimli_modelle_arena_acilir()
        {
            yield return Load(MainMenu.SceneName);
            Assert.IsNotNull(MainMenu.Current, "Ana menü kurulmadı.");
            Assert.IsNotNull(Object.FindAnyObjectByType<SpiritRock>(), "Menüde akı kayası yok.");
            Assert.IsNotNull(Object.FindAnyObjectByType<AudioListener>(), "Menüde ses dinleyicisi yok.");
            RunProgress.Current.IntroSeen = true;
            RunProgress old = RunProgress.Current;
            yield return RealTime(0.3f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.zero });
            yield return null;
            Vector2 at = ScreenCenter(MainMenu.Current.Canvas.transform.Find("Menu/Egitimli Basla") as RectTransform);
            yield return Click(at);
            Assert.IsTrue(MainMenu.Current == null || MainMenu.Current.Picked, "Tık eğitimli düğmesini seçmedi.");
            yield return Arrived(MainMenu.FirstScene);
            Assert.AreEqual(AiMode.Trained, GolemBrainHub.Mode);
            DQNAgent agent = GolemBrainHub.Agent;
            Assert.AreEqual(GolemBrainHub.FromEmbedded, GolemBrainHub.LoadedFrom, "Eğitimli mod gömülü modelden başlamadı.");
            Assert.AreNotSame(old, RunProgress.Current, "Yeni oyunda ilerleme sıfırlanmadı.");
            Assert.IsFalse(RunProgress.Current.IntroSeen);
            Assert.IsNotNull(agent);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Oyun_acikken_menuden_yeniden_egitimli_baslayinca_ogrendigi_ag_surer()
        {
            // Emre (2026-12-16): oyun açıkken öğrettiği kalır. İlk eğitimli başlangıç gömülü modelden (Clean oyunu yeni
            // açılmış gibi sıfırlar), menüye dönüp yeniden eğitimli seçince aynı ağ sürer.
            yield return Load(MainMenu.SceneName);
            yield return RealTime(0.3f);
            yield return Press(Key.S);
            Assert.AreEqual(MainMenu.Trained, MainMenu.Current.FocusIndex);
            yield return Press(Key.Enter);
            yield return Arrived(MainMenu.FirstScene);
            DQNAgent first = GolemBrainHub.Agent;
            Assert.AreEqual(GolemBrainHub.FromEmbedded, GolemBrainHub.LoadedFrom);

            yield return Load(MainMenu.SceneName);
            yield return RealTime(0.3f);
            yield return Press(Key.S);
            yield return Press(Key.Enter);
            yield return Arrived(MainMenu.FirstScene);
            Assert.AreEqual(AiMode.Trained, GolemBrainHub.Mode);
            Assert.AreSame(first, GolemBrainHub.Agent, "Menüden yeniden eğitimli başlayınca ağ gömülü modele döndü.");
            Assert.AreEqual(GolemBrainHub.FromSession, GolemBrainHub.LoadedFrom);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Egitimsiz_baslangic_rastgele_ag_kurar_egitimli_kaydi_degistirmez()
        {
            // önce eğitimli oynanmış olsun: menüden dönerken o ağ kendi (eğitimli) kaydına yazılır, bu doğrudur
            GolemBrainHub.Reset(AiMode.Trained);
            Assert.IsNotNull(GolemBrainHub.Agent);
            yield return Load(MainMenu.SceneName);
            yield return RealTime(0.3f);
            Assert.AreEqual(MainMenu.Untrained, MainMenu.Current.FocusIndex);
            yield return Press(Key.S);
            Assert.AreEqual(MainMenu.Trained, MainMenu.Current.FocusIndex, "S odağı indirmedi.");
            yield return Press(Key.UpArrow);
            Assert.AreEqual(MainMenu.Untrained, MainMenu.Current.FocusIndex, "Yukarı ok odağı çıkarmadı.");
            yield return Press(Key.Enter);
            Assert.IsTrue(MainMenu.Current == null || MainMenu.Current.Picked, "Enter seçmedi.");
            Assert.IsTrue(File.Exists(TrainedPath), "Eğitimli ağ menüden çıkarken kaydedilmedi.");
            byte[] trained = File.ReadAllBytes(TrainedPath);

            yield return Arrived(MainMenu.FirstScene);
            Assert.AreEqual(AiMode.Untrained, GolemBrainHub.Mode);
            Assert.AreEqual(ModelStore.UntrainedEpsilon, GolemBrainHub.Agent.epsilon, "Eğitimsiz ağ rastgele başlamadı.");
            Assert.AreEqual("yeni (rastgele)", GolemBrainHub.LoadedFrom);

            // oynuyormuş gibi öğrenir ve kaydeder
            System.Random r = new System.Random(5);
            float[] s = new float[GolemObservation.Size], s2 = new float[GolemObservation.Size];
            for (int i = 0; i < 80; i++)
            {
                for (int k = 0; k < s.Length; k++) { s[k] = (float)r.NextDouble(); s2[k] = (float)r.NextDouble(); }
                bool random;
                int a = GolemBrainHub.Act(s, out random);
                GolemBrainHub.Experience.Remember(s, a, (float)r.NextDouble() - 0.5f, s2, false);
                GolemBrainHub.AfterDecision();
            }
            GolemBrainHub.SaveNow();
            Assert.IsTrue(File.Exists(UntrainedPath), "Eğitimsiz ağ kendi klasörüne yazmadı.");
            CollectionAssert.AreEqual(trained, File.ReadAllBytes(TrainedPath), "Eğitimsiz oyun eğitimli kaydı değiştirdi.");
        }

        // ---------------- pause ----------------

        [UnityTest, Timeout(60000)]
        public IEnumerator Esc_pause_acar_zaman_durur_Esc_kapatir()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Arena");
            Assert.IsNotNull(PauseMenu.Current, "Pause kurulmadı.");
            yield return Press(Key.Escape);
            Assert.IsTrue(PauseMenu.Current.IsOpen, "Esc pause açmadı.");
            Assert.AreEqual(0f, Time.timeScale);
            float time = Time.time;
            Vector3 at = player.transform.position;
            yield return RealTime(0.3f);
            Assert.AreEqual(time, Time.time, "Pause açıkken zaman aktı.");
            Assert.AreEqual(at, player.transform.position);
            yield return Press(Key.Escape);
            Assert.IsFalse(PauseMenu.Current.IsOpen, "Esc pause kapatmadı.");
            Assert.AreEqual(1f, Time.timeScale);
            yield return RealTime(0.3f);
            Assert.IsFalse(PauseMenu.Current.Canvas.gameObject.activeSelf, "Kapanan pause ekranda kaldı.");
        }

        // gerçek fareyle: Devam'a tık oyunu yürütür ama kılıcı savurmaz; sonraki tık savurur
        [UnityTest, Timeout(60000)]
        public IEnumerator Pausu_kapatan_tik_saldiri_olmaz()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Arena");
            SwordWeapon sword = player.GetComponentInChildren<SwordWeapon>();
            Assert.IsTrue(PauseMenu.Current.Open());
            yield return RealTime(0.3f);
            Vector2 resume = ScreenCenter(PauseMenu.Current.Canvas.transform.Find("Durdu/Kart/Devam") as RectTransform);
            yield return Click(resume);
            Assert.IsFalse(PauseMenu.Current.IsOpen, "Devam'a tık pause'u kapatmadı.");
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(-1, sword.LastComboStep, "Pause'u kapatan tık kılıcı savurdu.");
            yield return Click(resume);
            Assert.AreEqual(0, sword.LastComboStep, "Sonraki tık saldırmadı.");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Yeniden_basla_zindanin_basina_doner_ilerleme_korunur()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Oda2");
            RunProgress.Current.IntroSeen = true;
            RunProgress.Current.HasBow = true;
            RunProgress progress = RunProgress.Current;
            Assert.IsTrue(PauseMenu.Current.Open());
            yield return Press(Key.DownArrow);
            Assert.AreEqual(PauseMenu.Restart, PauseMenu.Current.FocusIndex);
            yield return Press(Key.Enter);
            yield return Arrived("Arena");
            Assert.AreSame(progress, RunProgress.Current, "İlerleme sıfırlandı.");
            Assert.IsTrue(RunProgress.Current.HasBow);
            Assert.AreEqual(0, RunProgress.Current.Deaths, "Yeniden başlamak ölüm sayıldı.");
            PlayerController p = Object.FindAnyObjectByType<PlayerController>();
            Assert.AreEqual(p.Health.Health.Max, p.Health.Health.Current, "Can dolmadı.");
            Assert.IsNotNull(PauseMenu.Current, "Arena'da pause yeniden kurulmadı.");
            Assert.IsFalse(PauseMenu.Current.IsOpen);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Ana_menu_dugmesi_koyden_menuye_doner()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Koy");
            Assert.IsNotNull(PauseMenu.Current, "Köyde pause kurulmadı.");
            Assert.IsTrue(PauseMenu.Current.Open());
            PauseMenu.Current.Activate(PauseMenu.ToMenu);
            yield return Arrived(MainMenu.SceneName);
            Assert.IsNotNull(MainMenu.Current);
            Assert.IsNull(PauseMenu.Current, "Menüde pause kaldı.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Ayarlar_ses_ve_kameraya_gecer_kalici_kalir()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Arena");
            Assert.IsTrue(PauseMenu.Current.Open());
            float effect = GameOptions.Current.Effect, music = GameOptions.Current.Music;
            for (int i = 0; i < 3; i++)
                yield return Press(Key.S);
            Assert.AreEqual(PauseMenu.Effect, PauseMenu.Current.FocusIndex);
            yield return Press(Key.RightArrow);
            float effectNow = GameSettings.Nudge(effect, 1);
            Assert.AreEqual(effectNow, GameSound.EffectVolume, 1e-4f, "Efekt sesi değişmedi.");
            yield return Press(Key.S);
            yield return Press(Key.A);
            float musicNow = GameSettings.Nudge(music, -1);
            Assert.AreEqual(musicNow, GameSound.MusicVolume, 1e-4f, "Müzik sesi değişmedi.");
            yield return Press(Key.DownArrow);
            Assert.AreEqual(PauseMenu.Shake, PauseMenu.Current.FocusIndex);
            yield return Press(Key.Enter);
            Assert.AreEqual(0f, CameraRig.ShakeScale, "Sarsıntı kapanmadı.");
            yield return Press(Key.Escape);
            Assert.IsFalse(PauseMenu.Current.IsOpen);

            Assert.AreEqual(effectNow, PlayerPrefs.GetFloat(GameSettings.EffectKey), 1e-4f);
            Assert.AreEqual(musicNow, PlayerPrefs.GetFloat(GameSettings.MusicKey), 1e-4f);
            Assert.AreEqual(0f, PlayerPrefs.GetFloat(GameSettings.ShakeKey));
            GameOptions.ResetToDefaults();
            Assert.AreEqual(1f, CameraRig.ShakeScale);
            GameOptions.Load();   // oyun yeniden açılmış gibi
            Assert.AreEqual(effectNow, GameSound.EffectVolume, 1e-4f, "Efekt ayarı kalıcı değil.");
            Assert.AreEqual(musicNow, GameSound.MusicVolume, 1e-4f, "Müzik ayarı kalıcı değil.");
            Assert.AreEqual(0f, CameraRig.ShakeScale, "Sarsıntı ayarı kalıcı değil.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Acilis_yazisinda_ve_ogreticide_Esc_pause_acmaz()
        {
            PauseMenu.ForceInBatch = true;
            FirstRun.ForceInBatch = true;
            yield return Load("Arena");
            Assert.IsNotNull(StoryIntro.Current, "Açılış yazısı çıkmadı.");
            yield return Press(Key.Escape);
            Assert.IsFalse(PauseMenu.Current.IsOpen, "Açılış yazısında Esc pause açtı.");
            yield return Until(() => Lesson.Current != null, 5f, "Geçilen yazıdan sonra öğretici gelmedi.");
            yield return Press(Key.Escape);
            Assert.IsFalse(PauseMenu.Current.IsOpen, "Öğreticide Esc pause açtı.");
            Lesson.Current.Next();
            yield return RealTime(0.3f);
            Lesson.Current.Next();
            yield return Until(() => Lesson.Current == null, 2f, "Öğretici kapanmadı.");
            yield return Press(Key.Escape);
            Assert.IsTrue(PauseMenu.Current.IsOpen, "Ekranlar bitince Esc pause açmadı.");
        }

        [UnityTest]
        public IEnumerator Bot_oyuncuda_pause_yok()
        {
            PauseMenu.ForceInBatch = true;
            yield return Load("Arena");
            ScriptedPlayerInput bot = player.gameObject.AddComponent<ScriptedPlayerInput>();
            player.SetInput(bot);
            yield return null;
            yield return null;
            Assert.IsNull(PauseMenu.Current, "Bot oyuncuda pause kaldı.");
            yield return Press(Key.Escape);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameFreeze.Active);
        }

        [UnityTest]
        public IEnumerator Batch_kosuda_pause_kurulmaz()
        {
            yield return Load("Arena");
            Assert.IsTrue(player.RestartsRun);
            Assert.IsNull(PauseMenu.Current);
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.Gameplay
{
    // İlk açılışın sırası (Emre, 2026-12-15): siyah ekranda yazı, oyun durmuşken öğretici, sandıktan yay alınınca yayın
    // öğreticisi. Her biri oturumda bir kez. Yalnız klavye-fare oyuncusunda; batch koşuda ve botta hiçbiri çıkmaz.
    public static class FirstRun
    {
        private const string FirstScene = "Arena";

        public static bool ForceInBatch { get; set; }      // test ve video çekimi için

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (Application.isBatchMode && !ForceInBatch)
                return;
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;
            RoomExit exit = Object.FindAnyObjectByType<RoomExit>();
            if (exit != null)
                exit.BowTaken += () => BowLesson(player);
            if (scene.name == FirstScene && player.RestartsRun && !RunProgress.Current.IntroSeen)
                StoryIntro.Show(player);
        }

        private static void BowLesson(PlayerController player)
        {
            if (!player.RestartsRun || RunProgress.Current.BowLessonSeen)
                return;
            RunProgress.Current.BowLessonSeen = true;
            Lesson.Open(player, Lesson.Bow, "Devam");
        }
    }
}

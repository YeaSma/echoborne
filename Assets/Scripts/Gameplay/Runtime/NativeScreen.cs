using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyun yerel çözünürlükte tam ekran (pencereli tam ekran) açılır; kayıtlı eski pencere hâli yok sayılır.
    // Yalnız açılışta bir kez: oyun içinde Alt+Enter ile pencereye geçmek çalışmaya devam eder.
    public static class NativeScreen
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void Boot()
        {
            if (!ScreenStart.ForcesNative(Application.isBatchMode, Application.isEditor, System.Environment.GetCommandLineArgs()))
                return;
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (w <= 0 || h <= 0)
                return;
            Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            Debug.Log("Ekran: " + w + "x" + h + " tam ekran (pencereli)");
        }
    }
}

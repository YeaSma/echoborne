using System;

namespace Echoborne.Gameplay
{
    // Açılış ekranı (Emre, 2026-12-16): Unity son pencere hâlini kayıt defterinde (Screenmanager *) saklar; bir kez
    // 720p pencerede kalan oyun hep öyle açılıyordu. Oyun her açılışta yerel çözünürlükte tam ekrana döner, yalnız
    // komut satırında ekran isteyen (çekim, deneme) ve batch/editör koşusu dokunulmadan kalır.
    public static class ScreenStart
    {
        // Unity'nin oyuncu komut satırında ekranı belirleyen bayrakları
        private static readonly string[] ScreenFlags =
        {
            "-screen-width", "-screen-height", "-screen-fullscreen", "-popupwindow", "-window-mode"
        };

        public static bool AsksForScreen(string[] args)
        {
            if (args == null)
                return false;
            foreach (string a in args)
            {
                if (a == null)
                    continue;
                foreach (string f in ScreenFlags)
                    if (string.Equals(a.Trim(), f, StringComparison.OrdinalIgnoreCase))
                        return true;
            }
            return false;
        }

        public static bool ForcesNative(bool batch, bool editor, string[] args)
        {
            return !batch && !editor && !AsksForScreen(args);
        }
    }
}

using UnityEngine;

namespace Echoborne.Gameplay
{
    // Pause menüsündeki ayarlar: PlayerPrefs'te kalır, oyun açılınca yüklenip sese ve kameraya verilir.
    // Grafiksiz koşuda (test, eğitim) açılışta yüklenmez: elle oynanmış bir kayıt testlerin ses düzeyini değiştirmesin.
    public static class GameOptions
    {
        public static readonly GameSettings Current = new GameSettings();
        public static bool ForceInBatch { get; set; }      // testler için

        private static readonly PrefsStore prefs = new PrefsStore();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!Application.isBatchMode || ForceInBatch)
                Load();
        }

        public static void Load()
        {
            Current.Load(prefs);
            Apply();
        }

        public static void SetEffect(float v) { Current.Effect = v; Changed(); }
        public static void SetMusic(float v) { Current.Music = v; Changed(); }
        public static void SetShake(bool on) { Current.Shake = on; Changed(); }

        // diske yazar (menü kapanınca)
        public static void Flush() { PlayerPrefs.Save(); }

        private static void Changed()
        {
            Apply();
            Current.Save(prefs);
        }

        private static void Apply()
        {
            GameSound.EffectVolume = Current.Effect;
            GameSound.MusicVolume = Current.Music;
            CameraRig.ShakeScale = Current.ShakeScale;
        }

        // testler için: kayda dokunmadan varsayılanlara döner
        public static void ResetToDefaults()
        {
            Current.Reset();
            Apply();
        }

        private sealed class PrefsStore : ISettingsStore
        {
            public bool Has(string key) { return PlayerPrefs.HasKey(key); }
            public float Get(string key) { return PlayerPrefs.GetFloat(key); }
            public void Set(string key, float value) { PlayerPrefs.SetFloat(key, value); }
        }
    }
}

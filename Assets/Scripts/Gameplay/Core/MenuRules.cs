using System;

namespace Echoborne.Gameplay
{
    // Menüdeki seçili satır. Klavye ve gamepad bir aşağı bir yukarı gezer, uçtan öbür uca sarar; fare üstüne gelince odak oraya geçer.
    public class MenuFocus
    {
        public int Count { get; }
        public int Index { get; private set; }

        public MenuFocus(int count, int start = 0)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            Count = count;
            Index = Math.Max(0, Math.Min(count - 1, start));
        }

        public void Move(int step)
        {
            Index = ((Index + step) % Count + Count) % Count;
        }

        // odak değiştiyse true
        public bool Hover(int index)
        {
            if (index < 0 || index >= Count || index == Index)
                return false;
            Index = index;
            return true;
        }
    }

    // Ayarların kalıcı yeri (oyunda PlayerPrefs, testte sözlük)
    public interface ISettingsStore
    {
        bool Has(string key);
        float Get(string key);
        void Set(string key, float value);
    }

    // Pause menüsünün ayarları: efekt ve müzik sesi (0..1), ekran sarsıntısı açık/kapalı.
    // Kayıttan bozuk ya da sınır dışı bir değer gelirse sınıra çekilir; hiç yoksa varsayılan kalır.
    public class GameSettings
    {
        public const float DefaultEffect = 0.65f, DefaultMusic = 0.4f, Step = 0.1f;
        public const string EffectKey = "ayar.efekt", MusicKey = "ayar.muzik", ShakeKey = "ayar.sarsinti";

        private float effect = DefaultEffect, music = DefaultMusic;

        public float Effect { get { return effect; } set { effect = Clamp01(value, DefaultEffect); } }
        public float Music { get { return music; } set { music = Clamp01(value, DefaultMusic); } }
        public bool Shake { get; set; } = true;
        public float ShakeScale { get { return Shake ? 1f : 0f; } }

        // klavyeyle bir adım: değer 0,05'lik ızgaraya oturur ki %65'ten başlayan da tam sayılara insin
        public static float Nudge(float value, int direction)
        {
            float v = value + Math.Sign(direction) * Step;
            v = (float)Math.Round(v / 0.05f) * 0.05f;
            return Math.Max(0f, Math.Min(1f, v));
        }

        public void Reset()
        {
            effect = DefaultEffect;
            music = DefaultMusic;
            Shake = true;
        }

        public void Load(ISettingsStore store)
        {
            Reset();
            if (store.Has(EffectKey)) Effect = store.Get(EffectKey);
            if (store.Has(MusicKey)) Music = store.Get(MusicKey);
            if (store.Has(ShakeKey)) Shake = store.Get(ShakeKey) >= 0.5f;
        }

        public void Save(ISettingsStore store)
        {
            store.Set(EffectKey, effect);
            store.Set(MusicKey, music);
            store.Set(ShakeKey, Shake ? 1f : 0f);
        }

        private static float Clamp01(float v, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v))
                return fallback;
            return Math.Max(0f, Math.Min(1f, v));
        }
    }

    // Esc'nin pause açabildiği an: başka bir ekran (açılış yazısı, öğretici, teşekkür, diyalog), sahne geçişi,
    // köydeki karşılama ya da ölüm ışığı sürerken açmaz. Yalnız klavye-fare oyuncusunda.
    public struct PauseBlockers
    {
        public bool Human;          // klavye-fare oyuncusu
        public bool OtherFreeze;    // başka biri oyunu durdurmuş (ya da tam bu karede bırakmış)
        public bool OtherScreen;    // açılış yazısı, öğretici, teşekkür kartı
        public bool Dialogue;
        public bool Travel;         // sahne geçişi (ışıkla dönüş de)
        public bool Arrival;        // köydeki karşılama
        public bool Dead;           // ölüm klibi ve ruh ışığı
        public bool PlayerHeld;     // oyuncu donuk: diyalog, geçiş, boss kayası
    }

    public static class PauseGate
    {
        public static bool CanOpen(PauseBlockers b)
        {
            return b.Human && !b.OtherFreeze && !b.OtherScreen && !b.Dialogue && !b.Travel && !b.Arrival && !b.Dead && !b.PlayerHeld;
        }
    }
}

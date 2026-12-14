using System;

namespace Echoborne.Gameplay
{
    // Aynı sesin üst üste yığılmasını önler: B bir saniyede on iki lav topu düşürür, hepsi çalarsa patırtı olur.
    public class SoundGate
    {
        private readonly float interval;
        private readonly float[] ends;      // çalan kopyaların bitiş anları
        private float last = float.NegativeInfinity;

        // interval: iki kopya arası en az süre (sn), voices: aynı anda en çok kopya
        public SoundGate(float interval, int voices)
        {
            if (voices < 1) throw new ArgumentOutOfRangeException(nameof(voices));
            this.interval = interval;
            ends = new float[voices];
            for (int i = 0; i < voices; i++)
                ends[i] = float.NegativeInfinity;
        }

        public bool TryPlay(float now, float length)
        {
            if (now - last < interval)
                return false;
            for (int i = 0; i < ends.Length; i++)
            {
                if (ends[i] > now)
                    continue;
                ends[i] = now + length;
                last = now;
                return true;
            }
            return false;
        }
    }

    public enum MusicMood { Calm, Battle, Boss }

    // Müzik aynı uzunlukta üç katmandır, hep birlikte çalar; duruma göre kısılıp açılır, böylece geçişte ritim kopmaz.
    public struct MusicMix
    {
        public float Ambient, Battle, Boss;

        public static MusicMix For(MusicMood mood, bool playerDead)
        {
            if (playerDead)
                return new MusicMix { Ambient = 0.35f };
            switch (mood)
            {
                case MusicMood.Battle: return new MusicMix { Ambient = 0.55f, Battle = 0.8f };
                case MusicMood.Boss: return new MusicMix { Ambient = 0.25f, Battle = 0.8f, Boss = 0.85f };
                default: return new MusicMix { Ambient = 0.9f };
            }
        }

        // savaşa hızlı girilir, sakinliğe yavaş dönülür (iki dalga arasında müzik sönüp yanmasın)
        public static float Approach(float value, float target, float dt)
        {
            float step = dt / (target > value ? 1.2f : 4f);
            return value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
        }
    }

    // Döngülü yürüyüş klibinde ayağın yere bastığı anlar
    public static class StepPhase
    {
        // klip önceki kareden bu kareye `phase` anından geçti mi (0..1; sona gelince başa sarar, geri de oynayabilir)
        public static bool Crossed(float before, float after, float phase)
        {
            float a = before - phase, b = after - phase;
            return Math.Floor(a) != Math.Floor(b);
        }
    }
}

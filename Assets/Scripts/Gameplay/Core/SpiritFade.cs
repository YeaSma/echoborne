using System;

namespace Echoborne.Gameplay
{
    // Ruh ışığının bir anı
    public struct LightPose
    {
        public float Size;        // ışığın çapı; 1 = gövdeyi örter
        public float Alpha;       // ışığın gücü 0..1
        public float BodyGlow;    // gövdenin ışığa dönüşü 0..1
        public bool BodyShown;
        public float Screen;      // ekranın ruh renginde aydınlığı 0..1
        public float Lift;        // ışığın yerinden yüksekliği (m)
        public float Ring;        // yerde genişleyen tek halkanın ilerleyişi; 0 = yok, 1 = bitti
    }

    // Ruh ışığı (Emre, 2026-12-15). Gidiş: ölüm klibi bitince ya da kayaya dokununca sağ koldan ışık büyür, gövdeyi örter,
    // gövde içinde kaybolur, ışık yukarı çekilir; ekran karanlığa değil ruh renginde aydınlığa geçer.
    // Geliş (köyde): aydınlık açılır, kaya parlar, hareye yukarıdan ışık iner, büyür, oyuncu içinden çıkar, ışık söner.
    public static class SpiritFade
    {
        // gidiş
        public const float Grow = 0.95f, Hold = 0.3f, Pull = 0.6f, ScreenFrom = 1.45f, ScreenTime = 0.65f;
        public const float LeaveTime = ScreenFrom + ScreenTime;
        public const float Covered = Grow;                         // gövde bu anda kaybolur
        public const float StartSize = 0.12f, CoverSize = 1.05f, PullLift = 1.1f;
        public const float RingTime = 1.3f;

        // geliş
        public const float Clear = 0.9f;                           // ekranın aydınlığı bu sürede açılır
        public const float FlareAt = 0.2f, FlareTime = 2.6f;       // kayanın parlaması
        public const float Descend = 1.25f, DescendTime = 0.6f;    // parlama yatışırken harede ışık iner ve büyür
        public const float Appear = Descend + DescendTime;         // oyuncu bu anda belirir
        public const float Fade = Appear + 0.3f, FadeTime = 0.7f;  // ışık söner
        public const float ArriveTime = Fade + FadeTime + 0.15f;   // sonra konuşma

        public static LightPose Leave(float t)
        {
            LightPose p = new LightPose { BodyShown = t < Covered };
            if (t < Grow)
            {
                float k = Clamp01(t / Grow);
                p.Size = StartSize + (CoverSize - StartSize) * Smooth(k);
                p.Alpha = Math.Min(1f, 0.35f + k * 1.3f);
                p.BodyGlow = Smooth((k - 0.25f) / 0.75f);
            }
            else if (t < Grow + Hold)
            {
                p.Size = CoverSize;
                p.Alpha = 1f;
                p.BodyGlow = 1f;
            }
            else
            {
                float k = Smooth((t - Grow - Hold) / Pull);
                p.Size = CoverSize + (0.08f - CoverSize) * k;
                p.Alpha = 1f - 0.25f * k;
                p.BodyGlow = 1f;
                p.Lift = PullLift * k;
            }
            p.Screen = Smooth((t - ScreenFrom) / ScreenTime);
            p.Ring = RingAt(t);
            return p;
        }

        public static LightPose Arrive(float t)
        {
            LightPose p = new LightPose { BodyShown = t >= Appear, Screen = 1f - Smooth(t / Clear), Ring = RingAt(t - Descend) };
            if (t < Descend)
                return p;
            if (t < Appear)
            {
                float k = Smooth((t - Descend) / DescendTime);
                p.Size = 0.08f + (CoverSize - 0.08f) * k;
                p.Alpha = 0.5f + 0.5f * k;
                p.Lift = PullLift * (1f - k);
                p.BodyGlow = 1f;
                return p;
            }
            float f = Smooth((t - Fade) / FadeTime);
            p.Size = CoverSize * (1f - 0.35f * f);
            p.Alpha = 1f - f;
            p.BodyGlow = 1f - Smooth((t - Fade) / (FadeTime + 0.15f));
            return p;
        }

        private static float RingAt(float t) { return t > 0f && t < RingTime ? t / RingTime : 0f; }

        private static float Clamp01(float x) { return Math.Max(0f, Math.Min(1f, x)); }

        private static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }

    // Köye neden gelindiyse karşılama ona göre
    public static class ArrivalScript
    {
        // deaths: bu gelişe kadar toplam ölüm (Died() saydıktan sonra); gelinmediyse null
        public static string Dialogue(ArrivalReason reason, int deaths)
        {
            switch (reason)
            {
                case ArrivalReason.Died: return DialogueTurns.Death(deaths - 1);
                case ArrivalReason.BossDown: return "boss";
                default: return null;
            }
        }

        // teşekkür yazısı ilk boss'tan sonra bir kez
        public static bool Thanks(ArrivalReason reason, int bossKills) { return reason == ArrivalReason.BossDown && bossKills == 1; }
    }
}

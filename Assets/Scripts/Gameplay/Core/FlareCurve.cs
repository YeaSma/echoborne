using System;

namespace Echoborne.Gameplay
{
    // Akı kayasının parlaması: hızla yükselir, bir an tam parlak kalır, ağır ağır yatışır. 0 = durgun, 1 = en parlak.
    public static class FlareCurve
    {
        public const float Rise = 0.16f, Hold = 0.45f;   // sürenin payı

        public static float Level(float time, float duration)
        {
            if (duration <= 0f || time <= 0f || time >= duration)
                return 0f;
            float t = time / duration;
            if (t < Rise)
                return Smooth(t / Rise);
            return t < Hold ? 1f : 1f - Smooth((t - Hold) / (1f - Hold));
        }

        private static float Smooth(float x)
        {
            x = Math.Max(0f, Math.Min(1f, x));
            return x * x * (3f - 2f * x);
        }
    }
}

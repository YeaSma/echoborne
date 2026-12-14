using System;

namespace Echoborne.Gameplay
{
    // Oyuncu gövdesinin animasyon hesabı. Yalnız görüntüdür: hasar, menzil ve süreler silahta ve PlayerController'dadır,
    // golemlerin modeli o değerlerle eğitildi; animasyon onlara uyar, onlar animasyona değil.

    // Bir savuruşun klip zamanı: kılıç önce hızla geçer, sonra yavaşça toparlanır.
    [Serializable]
    public struct SwingTiming
    {
        public float ClipStart, ClipStrikeEnd, ClipEnd;   // klip zamanı (sn)
        public float Strike, Recover;                     // oyun zamanı (sn)

        public float Duration { get { return Strike + Recover; } }

        public float ClipTime(float elapsed)
        {
            if (elapsed <= 0f)
                return ClipStart;
            if (elapsed < Strike)
                return ClipStart + (ClipStrikeEnd - ClipStart) * (elapsed / Strike);
            if (elapsed >= Duration)
                return ClipEnd;
            return ClipStrikeEnd + (ClipEnd - ClipStrikeEnd) * ((elapsed - Strike) / Recover);
        }
    }

    // Oyuncu hep nişana bakar ama her yöne yürür. Bacaklar yürüdüğü yöne döner, geriye giderken koşu tersten oynar.
    public struct LegHeading
    {
        public float Yaw;        // bacakların nişandan sapması (derece, sağ +)
        public bool Backward;

        private const float ToBackward = 110f, ToForward = 80f;   // sınırda titremesin

        // moveAngle: yürüme yönünün nişana göre açısı (-180..180)
        public static LegHeading From(float moveAngle, bool wasBackward)
        {
            float a = Wrap(moveAngle);
            bool back = Math.Abs(a) > (wasBackward ? ToForward : ToBackward);
            return new LegHeading { Backward = back, Yaw = back ? Wrap(a + 180f) : a };
        }

        public static float Wrap(float degrees)
        {
            float a = degrees % 360f;
            if (a > 180f) a -= 360f;
            if (a <= -180f) a += 360f;
            return a;
        }
    }
}

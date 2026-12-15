using System;

namespace Echoborne.Gameplay
{
    public enum RockStage { Waiting, Shaking, Revealed }

    // Oda 2'deki büyük kayanın açılışı (Emre, 2026-12-15): boss C dağıldıktan sonra kaya sarsılır, çatlakları yanar,
    // parçalanır; içinden lav akı kayası yükselip parlar. Zaman boss'un ölümünden sayılır.
    public static class RockBreak
    {
        public const float Delay = 1.5f;                 // C'nin dağılışı görülsün
        public const float ShakeTime = 1.2f;
        public const float BurstAt = Delay + ShakeTime;  // parçalar uçar
        public const float RiseTime = 1.1f;              // içteki kaya yükselir
        public const float FlareAt = BurstAt + 0.15f, FlareTime = 2.8f;
        public const float TouchAt = BurstAt + 0.6f;     // dokunulabilir
        public const float LookFrom = Delay - 0.3f, LookUntil = BurstAt + 2.2f;   // kamera kayaya bakar

        public static RockStage Stage(float t)
        {
            return t < Delay ? RockStage.Waiting : t < TouchAt ? RockStage.Shaking : RockStage.Revealed;
        }

        // sarsıntının genliği 0..1: kırılmaya doğru artar, kırılınca biter
        public static float Tremble(float t)
        {
            if (t < Delay || t >= BurstAt)
                return 0f;
            float k = (t - Delay) / ShakeTime;
            return 0.25f + 0.75f * k * k;
        }

        // çatlaklardan sızan ışık 0..1: sarsıntının ortasından yanar, kırılınca parlayıp söner
        public static float Crack(float t)
        {
            if (t < Delay + ShakeTime * 0.3f)
                return 0f;
            if (t < BurstAt)
                return Smooth((t - Delay - ShakeTime * 0.3f) / (ShakeTime * 0.7f));
            return 1f - Smooth((t - BurstAt) / 0.8f);
        }

        // çatlaklar açılırken parçaların dışa kayışı 0..1
        public static float Open(float t) { return t < BurstAt ? Crack(t) : 1f; }

        // içteki kayanın yükselişi 0 (gömülü) .. 1 (yerinde)
        public static float Rise(float t) { return Smooth((t - BurstAt + 0.1f) / RiseTime); }

        public static bool Looking(float t) { return t >= LookFrom && t < LookUntil; }

        private static float Smooth(float x)
        {
            x = Math.Max(0f, Math.Min(1f, x));
            return x * x * (3f - 2f * x);
        }
    }
}

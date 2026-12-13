using System;

namespace Echoborne.Gameplay
{
    // Can hesabı. Unity bileşeni (Damageable) bunu sarar.
    public class HealthModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead { get { return Current <= 0f; } }
        public float Normalized { get { return Max > 0f ? Current / Max : 0f; } }

        public HealthModel(float max)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max));
            Max = max;
            Current = max;
        }

        // gerçekten düşülen hasarı döndürür; ölüye ya da 0/negatif hasara 0
        public float TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
                return 0f;
            float dealt = Math.Min(amount, Current);
            Current -= dealt;
            return dealt;
        }

        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return 0f;
            float healed = Math.Min(amount, Max - Current);
            Current += healed;
            return healed;
        }

        public void Reset() { Current = Max; }

        // geliştirme ile can artınca oran korunmaz, eksik kalan kadar can aynı kalır
        public void SetMax(float max)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max));
            float missing = Max - Current;
            Max = max;
            Current = Math.Max(1f, max - missing);
        }
    }
}

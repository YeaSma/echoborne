using System;

namespace Echoborne.Gameplay
{
    // Yayın tetiği: basınca hemen değil, germe bitince atar. Zaman dışarıdan verilir.
    public class PendingShot
    {
        private float releaseAt = float.PositiveInfinity;

        public bool Waiting { get { return !float.IsPositiveInfinity(releaseAt); } }

        public void Start(float now, float delay) { releaseAt = now + Math.Max(0f, delay); }
        public void Cancel() { releaseAt = float.PositiveInfinity; }

        // süre dolunca bir kez true döner
        public bool TryRelease(float now)
        {
            if (now < releaseAt)
                return false;
            Cancel();
            return true;
        }
    }

    // Okun yolu: sabit hız, sınırlı menzil. Son adım menzilin ucunda biter.
    public class ArrowFlight
    {
        public float Speed { get; }
        public float Range { get; private set; }
        public float Travelled { get; private set; }
        public bool Spent { get { return Travelled >= Range; } }

        public ArrowFlight(float speed, float range)
        {
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (range <= 0f) throw new ArgumentOutOfRangeException(nameof(range));
            Speed = speed;
            Range = range;
        }

        // yol bu uzunlukta biter (görünmez sınırın ardındaki kayada söner); kısaltır, uzatmaz
        public void Cap(float range)
        {
            Range = Math.Max(Travelled, Math.Min(Range, range));
        }

        // bu adımda gidilecek yol (m)
        public float Step(float dt)
        {
            float step = Math.Min(Range - Travelled, Speed * Math.Max(0f, dt));
            Travelled += step;
            if (Range - Travelled < 1e-4f)
                Travelled = Range;
            return step;
        }
    }
}

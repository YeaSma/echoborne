using System;

namespace Echoborne.Gameplay
{
    // Bekleme süresi. Zaman dışarıdan verilir (Unity'de Time.time), böylece test edilebilir.
    public class Cooldown
    {
        public float Duration { get; set; }
        private float readyAt = float.NegativeInfinity;

        public Cooldown(float duration)
        {
            if (duration < 0f)
                throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
        }

        public bool IsReady(float now) { return now >= readyAt; }

        public float Remaining(float now) { return Math.Max(0f, readyAt - now); }

        // 0 = hazır, 1 = yeni kullanıldı. Yapay zekânın durum vektörüne bu girer.
        public float Normalized(float now)
        {
            if (Duration <= 0f) return 0f;
            return Math.Min(1f, Remaining(now) / Duration);
        }

        // hazırsa başlatır ve true döner; değilse dokunmaz
        public bool TryTrigger(float now)
        {
            if (!IsReady(now))
                return false;
            readyAt = now + Duration;
            return true;
        }

        public void Reset() { readyAt = float.NegativeInfinity; }
    }
}

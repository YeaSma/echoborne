using System;

namespace Echoborne.Gameplay
{
    // Kamera sarsıntısı: darbeler birikir, kendiliğinden söner. Kayma birikimin karesiyle büyür, küçük darbe az hissedilir.
    public class ShakeModel
    {
        private readonly float decay;

        public float Trauma { get; private set; }
        public float Strength { get { return Trauma * Trauma; } }

        public ShakeModel(float decayPerSecond)
        {
            if (decayPerSecond <= 0f) throw new ArgumentOutOfRangeException(nameof(decayPerSecond));
            decay = decayPerSecond;
        }

        public void Add(float trauma) { Trauma = Math.Max(0f, Math.Min(1f, Trauma + trauma)); }
        public void Tick(float dt) { Trauma = Math.Max(0f, Trauma - decay * dt); }
        public void Clear() { Trauma = 0f; }
    }

    // Can barı: dolu kısım hemen düşer, arkasındaki açık iz bir an bekleyip ona yetişir; ne kadar gittiği böyle okunur.
    public struct HealthBarModel
    {
        public const float HoldTime = 0.35f, CatchUp = 1.6f;   // sn; saniyede bar boyu

        private float holdLeft;
        private bool started;

        public float Fill { get; private set; }
        public float Trail { get; private set; }

        public void Tick(float health01, float dt)
        {
            health01 = Math.Max(0f, Math.Min(1f, health01));
            if (!started || health01 > Fill)
            {
                started = true;          // ilk kare ya da can doldu: iz geride kalmaz
                Trail = health01;
                holdLeft = 0f;
            }
            else if (health01 < Fill)
                holdLeft = HoldTime;
            Fill = health01;
            if (holdLeft > 0f)
                holdLeft -= dt;
            else
                Trail = Math.Max(Fill, Trail - CatchUp * dt);
        }
    }

    public static class HitRules
    {
        // ekranda yazan sayı: küsurat yukarı yuvarlanır, hiçbir isabet 0 görünmez
        public static int Shown(float amount) { return Math.Max(1, (int)Math.Ceiling(amount - 0.001f)); }

        // öldüren darbe kalan cana kırpılır: oyuncuda sayı vuruşu değil kalan canı gösterirdi, çıkmaz.
        // düşmanda kalır (öldüren vuruşun izi okunsun)
        public static bool ShowsNumber(bool player, bool killed) { return !(player && killed); }

        // ağır vuruş daha büyük yazılır (1..1,6)
        public static float Scale(float amount) { return 1f + 0.6f * Math.Max(0f, Math.Min(1f, (amount - 10f) / 20f)); }

        // oyuncunun yediği darbe canına göre sarsar, verdiği darbe yalnız ağırsa
        public static float TakenTrauma(float amount, float max) { return 0.3f + 0.5f * Math.Min(1f, amount / Math.Max(1f, max) * 3f); }
        public static float DealtTrauma(float amount) { return amount >= 18f ? 0.28f : 0.14f; }

        // bar, canı çok olanda uzun; boss da ekranı kaplamaz (piksel, 1080p)
        public static float BarWidth(float maxHealth) { return 46f + 4.2f * (float)Math.Sqrt(Math.Max(0f, maxHealth)); }
    }
}

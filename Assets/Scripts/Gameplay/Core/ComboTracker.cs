using System;

namespace Echoborne.Gameplay
{
    // Vuruş kombosu: pencere içinde gelen her saldırı bir sonraki adıma geçer,
    // pencere kaçarsa ya da son adım vurulduysa baştan başlar.
    public class ComboTracker
    {
        public int Steps { get; }
        public float Window { get; set; }

        private int lastStep = -1;
        private float lastTime = float.NegativeInfinity;

        public ComboTracker(int steps, float window)
        {
            if (steps < 1) throw new ArgumentOutOfRangeException(nameof(steps));
            Steps = steps;
            Window = window;
        }

        // saldırı anında çağrılır, bu vuruşun adımını (0 tabanlı) döndürür
        public int Advance(float now)
        {
            bool continues = lastStep >= 0 && lastStep < Steps - 1 && now - lastTime <= Window;
            lastStep = continues ? lastStep + 1 : 0;
            lastTime = now;
            return lastStep;
        }

        public bool IsFinisher(int step) { return step == Steps - 1; }

        public void Reset()
        {
            lastStep = -1;
            lastTime = float.NegativeInfinity;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Echoborne.Gameplay
{
    // Lav toplarının düşeceği yerler. Oda dışına (isOpen false) top atılmaz.
    public static class BurstPattern
    {
        // çevreye: halka halka. Her halkada aralar eşit, halkalar birbirine göre kayık; aralardan kaçılır.
        public static void Rings(Random rng, Vector2 center, IReadOnlyList<float> radii, IReadOnlyList<int> counts, float jitter,
            Func<Vector2, bool> isOpen, List<Vector2> result)
        {
            result.Clear();
            double turn = rng.NextDouble() * Math.PI * 2.0;
            for (int r = 0; r < radii.Count; r++)
            {
                double step = Math.PI * 2.0 / Math.Max(1, counts[r]);
                for (int i = 0; i < counts[r]; i++)
                {
                    double a = turn + step * (i + r * 0.5);
                    Vector2 p = center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * radii[r] + Jitter(rng, jitter);
                    if (isOpen == null || isOpen(p))
                        result.Add(p);
                }
            }
        }

        // hedefe: ilk top hedefin olduğu yere, öbürleri çevresine; birbirine gap'ten yakın düşmezler.
        public static void Around(Random rng, Vector2 target, int count, float spread, float gap, Func<Vector2, bool> isOpen, List<Vector2> result)
        {
            result.Clear();
            result.Add(target);
            for (int tries = 0; result.Count < count && tries < count * 30; tries++)
            {
                double a = rng.NextDouble() * Math.PI * 2.0;
                Vector2 p = target + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (spread * (float)Math.Sqrt(rng.NextDouble()));
                if (isOpen != null && !isOpen(p))
                    continue;
                bool near = false;
                foreach (Vector2 q in result)
                    near |= Vector2.DistanceSquared(p, q) < gap * gap;
                if (!near)
                    result.Add(p);
            }
        }

        private static Vector2 Jitter(Random rng, float amount)
        {
            return new Vector2((float)(rng.NextDouble() * 2.0 - 1.0), (float)(rng.NextDouble() * 2.0 - 1.0)) * amount;
        }
    }
}

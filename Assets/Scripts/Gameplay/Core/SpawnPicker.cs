using System;
using System.Collections.Generic;
using System.Numerics;

namespace Echoborne.Gameplay
{
    // Golem doğma noktası kuralları. Zemin düzleminde (x, z) çalışır.
    [Serializable]
    public struct SpawnRules
    {
        public float Half;               // arena yarı genişliği (x; merkez 0)
        public float HalfDepth;          // yarı derinlik (z); 0 ise kare: Half
        public float CenterZ;            // alanın z merkezi
        public float WallMargin;         // duvardan en az bu kadar içeride (taş çemberi duvara taşmasın)
        public float MinPlayerDistance;  // oyuncunun dibinde doğmasın
        public float MinOtherDistance;   // başka golemle iç içe doğmasın
        public float BodyRadius;         // engel alanına bu kadar pay bırakılır
        public int Attempts;

        // golemin doğabileceği alanın merkezden uzanımı (duvar payı düşülmüş)
        public float ExtentX { get { return Half - WallMargin; } }
        public float ExtentZ { get { return (HalfDepth > 0f ? HalfDepth : Half) - WallMargin; } }

        public static SpawnRules Default
        {
            get
            {
                return new SpawnRules
                {
                    Half = 15f,
                    WallMargin = 3.2f,
                    MinPlayerDistance = 6f,
                    MinOtherDistance = 3.5f,
                    BodyRadius = 0.8f,
                    Attempts = 64
                };
            }
        }
    }

    public static class SpawnPicker
    {
        // obstacles: (x, z, yarıçap). Uygun nokta bulunamazsa false.
        public static bool TryPick(Random rng, SpawnRules rules, Vector2 player,
            IReadOnlyList<Vector3> obstacles, IReadOnlyList<Vector2> occupied, out Vector2 point)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            for (int i = 0; i < Math.Max(1, rules.Attempts); i++)
            {
                Vector2 p = new Vector2(
                    (float)(rng.NextDouble() * 2.0 - 1.0) * rules.ExtentX,
                    rules.CenterZ + (float)(rng.NextDouble() * 2.0 - 1.0) * rules.ExtentZ);
                if (IsValid(p, rules, player, obstacles, occupied))
                {
                    point = p;
                    return true;
                }
            }
            point = Vector2.Zero;
            return false;
        }

        public static bool IsValid(Vector2 p, SpawnRules rules, Vector2 player,
            IReadOnlyList<Vector3> obstacles, IReadOnlyList<Vector2> occupied)
        {
            if (Math.Abs(p.X) > rules.ExtentX || Math.Abs(p.Y - rules.CenterZ) > rules.ExtentZ)
                return false;
            if (Vector2.DistanceSquared(p, player) < rules.MinPlayerDistance * rules.MinPlayerDistance)
                return false;
            if (obstacles != null)
            {
                for (int i = 0; i < obstacles.Count; i++)
                {
                    float r = obstacles[i].Z + rules.BodyRadius;
                    if (Vector2.DistanceSquared(p, new Vector2(obstacles[i].X, obstacles[i].Y)) < r * r)
                        return false;
                }
            }
            if (occupied != null)
            {
                float d2 = rules.MinOtherDistance * rules.MinOtherDistance;
                for (int i = 0; i < occupied.Count; i++)
                    if (Vector2.DistanceSquared(p, occupied[i]) < d2)
                        return false;
            }
            return true;
        }
    }

    // Ne zaman yeni golem doğacak: en çok MaxAlive canlı; arenada yer açılınca (biri ölünce)
    // yenisi hemen değil, Interval kadar nefes payından sonra gelir.
    public class SpawnSchedule
    {
        public int MaxAlive { get; }
        public float Interval { get; }
        private float nextAt;

        public SpawnSchedule(int maxAlive, float interval, float firstDelay, float now)
        {
            if (maxAlive < 1) throw new ArgumentOutOfRangeException(nameof(maxAlive));
            if (interval < 0f) throw new ArgumentOutOfRangeException(nameof(interval));
            MaxAlive = maxAlive;
            Interval = interval;
            nextAt = now + Math.Max(0f, firstDelay);
        }

        // doğma zamanı geldiyse true döner ve bir sonrakini kurar
        public bool Tick(float now, int alive)
        {
            if (alive >= MaxAlive)
            {
                nextAt = Math.Max(nextAt, now + Interval);
                return false;
            }
            if (now < nextAt)
                return false;
            nextAt = now + Interval;
            return true;
        }
    }

    // Doğuşta taşların yerden kalkıp gövdedeki yuvalarına uçtuğu yay.
    public static class GatherPath
    {
        // t 0..1: başta yavaş kalkar, ortada hızlanır, yuvaya yumuşak oturur. Tepe yüksekliği `arc`.
        public static Vector3 Evaluate(Vector3 start, Vector3 end, float arc, float t)
        {
            t = Clamp01(t);
            float e = t * t * (3f - 2f * t);
            Vector3 p = Vector3.Lerp(start, end, e);
            p.Y += arc * 4f * e * (1f - e);
            return p;
        }

        // Taşlar sırayla kalkar: index'e göre gecikmeli, her taşın kendi 0..1 ilerlemesi.
        // stagger 0 = hepsi birlikte, 1 = biri bitince öteki başlar.
        public static float StoneProgress(float elapsed, float duration, int index, int count, float stagger)
        {
            if (duration <= 0f || count <= 0) return 1f;
            stagger = Clamp01(stagger);
            float each = duration / (1f + stagger * (count - 1));
            float delay = index * each * stagger;
            return Clamp01((elapsed - delay) / each);
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}

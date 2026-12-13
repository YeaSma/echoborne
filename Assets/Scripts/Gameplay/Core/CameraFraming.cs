using System;
using System.Collections.Generic;
using System.Numerics;

namespace Echoborne.Gameplay
{
    // Kameranın neye bakacağı ve ne kadar uzakta duracağı. Zemin düzleminde (x, z) çalışır.
    //  - Yakında düşman yoksa odak oyuncu, uzaklık en kısa.
    //  - Yakında düşman varsa odak oyuncu ile yakın düşmanların ortalaması arasında,
    //    uzaklık oyuncu ile en uzak yakın düşman arasındaki açıklığa göre büyür.
    [Serializable]
    public struct CameraFramingSettings
    {
        public float EngageRadius;   // bu yarıçaptaki düşmanlar hesaba girer
        public float FocusWeight;    // 0 = hep oyuncu, 1 = düşmanların ortası
        public float MinDistance;
        public float MaxDistance;
        public float DistancePerSpread; // açıklık başına eklenen uzaklık

        public static CameraFramingSettings Default
        {
            get
            {
                return new CameraFramingSettings
                {
                    EngageRadius = 18f,
                    FocusWeight = 0.45f,
                    MinDistance = 14f,
                    MaxDistance = 22f,
                    DistancePerSpread = 0.6f
                };
            }
        }
    }

    public struct CameraFrame
    {
        public Vector2 Focus;
        public float Distance;
        public int EngagedCount;
    }

    public static class CameraFraming
    {
        public static CameraFrame Compute(Vector2 player, IReadOnlyList<Vector2> enemies, CameraFramingSettings s)
        {
            Vector2 sum = Vector2.Zero;
            int count = 0;
            float spread = 0f;
            float r2 = s.EngageRadius * s.EngageRadius;

            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    float d2 = Vector2.DistanceSquared(player, enemies[i]);
                    if (d2 > r2) continue;
                    sum += enemies[i];
                    count++;
                    spread = Math.Max(spread, (float)Math.Sqrt(d2));
                }
            }

            CameraFrame frame = new CameraFrame { Focus = player, Distance = s.MinDistance, EngagedCount = count };
            if (count == 0)
                return frame;

            Vector2 enemyCenter = sum / count;
            frame.Focus = Vector2.Lerp(player, enemyCenter, Clamp01(s.FocusWeight));
            frame.Distance = Clamp(s.MinDistance + spread * s.DistancePerSpread, s.MinDistance, s.MaxDistance);
            return frame;
        }

        private static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        private static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
    }
}

using System;

namespace Echoborne.AI
{
    // Golemin bir karar anında gördükleri: Unity'den bağımsız ham ölçüler (metre, m/sn, 0..1).
    // Hepsi golemin kendi gözünden; kit etiketi yok (Emre, 2026-12-14: bilgi menzil üzerinden A'dan B'ye geçsin).
    public struct GolemSenses
    {
        public float PlayerRight, PlayerForward;   // oyuncunun golemin eksenindeki yeri (m)
        public float ClosingSpeed;                 // oyuncu yaklaşıyorsa artı (m/sn)
        public float SideSpeed;                    // oyuncu golemin gözünden sağa kayıyorsa artı (m/sn)
        public float OwnHealth, PlayerHealth;      // 0..1
        public float[] SlotMin, SlotMax;           // yuvanın gerçek hasar aralığı (m); yuva yoksa NaN
        public float[] SlotDistance;               // yuvanın ölçüldüğü uzaklık (yere vurmada çemberin merkezinden); null ya da NaN ise oyuncuya uzaklık
        public float[] SlotCooldown;               // 0 = hazır, 1 = yeni kullanıldı
        public int SlotsUsed;                      // golemin dolu yuva sayısı (1..4)
        public bool Busy, CanChain, Leading;       // saldırının içinde; kombo penceresi; kovalayan lav akıyor
        public bool PlayerDashing, PlayerSwinging;
        public float PlayerDashCooldown;           // 0 = atılabilir
        public float FreeToward, FreeAway, FreeLeft, FreeRight;   // o yönde yürünebilir uzaklık (m)
        public int Weapon;                         // 0 kılıç, 1 yay, 2 başka/yok
    }

    public static class GolemObservation
    {
        public const int Size = 30;

        public const float Reach = 15f;        // konum ve uzaklık ölçeği (m)
        public const float Speed = 6f;         // oyuncunun koşu hızı (m/sn)
        public const float MarginScale = 5f;   // menzil payı ölçeği (m)
        public const float MarginFar = 2f;     // boş yuvanın ve çok uzak saldırının payı (ölçekli)
        public const float FreeScale = 5f;

        // Yuvanın menzil payı: aralığın içindeyse en yakın kenara uzaklık eksi, dışındaysa artı; ölçekli ve kırpılmış.
        // İç sınırı olmayan saldırıda (min 0) yalnız dış kenar sayılır: dipteki oyuncu "kenarda" görünmesin.
        public static float Margin(float distance, float min, float max)
        {
            if (float.IsNaN(min) || float.IsNaN(max))
                return MarginFar;
            float m;
            if (distance < min) m = min - distance;
            else if (distance > max) m = distance - max;
            else m = min <= 0f ? -(max - distance) : -Math.Min(distance - min, max - distance);
            return Clamp(m / MarginScale, -1f, MarginFar);
        }

        // yuvanın ölçüldüğü uzaklık
        public static float SlotRange(in GolemSenses s, int k, float distance)
        {
            return s.SlotDistance != null && k < s.SlotDistance.Length && !float.IsNaN(s.SlotDistance[k]) ? s.SlotDistance[k] : distance;
        }

        // aralığın dışında kalan uzaklık (m); içindeyse 0
        public static float Outside(float distance, float min, float max)
        {
            return distance < min ? min - distance : (distance > max ? distance - max : 0f);
        }

        public static float Distance(in GolemSenses s)
        {
            return (float)Math.Sqrt(s.PlayerRight * s.PlayerRight + s.PlayerForward * s.PlayerForward);
        }

        // Her çağrı yeni dizi döndürür: deneyim belleği diziyi kopyalamadan tutar.
        public static float[] Build(in GolemSenses s)
        {
            float[] o = new float[Size];
            float distance = Distance(s);
            int i = 0;
            o[i++] = Clamp(s.PlayerRight / Reach, -1.5f, 1.5f);
            o[i++] = Clamp(s.PlayerForward / Reach, -1.5f, 1.5f);
            o[i++] = Clamp(distance / Reach, 0f, 1.5f);
            o[i++] = Clamp(s.ClosingSpeed / Speed, -2f, 2f);
            o[i++] = Clamp(s.SideSpeed / Speed, -2f, 2f);
            // oyuncuya bakış: ön ve yan bileşen (yakın vuruşta golem dönmez)
            o[i++] = distance > 0.001f ? s.PlayerForward / distance : 1f;
            o[i++] = distance > 0.001f ? s.PlayerRight / distance : 0f;
            o[i++] = Clamp01(s.OwnHealth);
            o[i++] = Clamp01(s.PlayerHealth);
            for (int k = 0; k < GolemLayout.SlotCount; k++)
            {
                bool has = k < s.SlotsUsed && s.SlotMin != null && k < s.SlotMin.Length;
                o[i++] = has ? Margin(SlotRange(s, k, distance), s.SlotMin[k], s.SlotMax[k]) : MarginFar;
            }
            for (int k = 0; k < GolemLayout.SlotCount; k++)
            {
                bool has = k < s.SlotsUsed && s.SlotCooldown != null && k < s.SlotCooldown.Length;
                o[i++] = has ? Clamp01(s.SlotCooldown[k]) : 0f;   // boş yuva hazır görünür; cezayı menzil payı taşır
            }
            o[i++] = s.Busy ? 1f : 0f;
            o[i++] = s.CanChain ? 1f : 0f;
            o[i++] = s.Leading ? 1f : 0f;
            o[i++] = s.PlayerDashing ? 1f : 0f;
            o[i++] = s.PlayerSwinging ? 1f : 0f;
            o[i++] = Clamp01(s.PlayerDashCooldown);
            o[i++] = Clamp01(s.FreeToward / FreeScale);
            o[i++] = Clamp01(s.FreeAway / FreeScale);
            o[i++] = Clamp01(s.FreeLeft / FreeScale);
            o[i++] = Clamp01(s.FreeRight / FreeScale);
            for (int k = 0; k < GolemLayout.WeaponCount; k++)
                o[i++] = k == Math.Max(0, Math.Min(GolemLayout.WeaponCount - 1, s.Weapon)) ? 1f : 0f;
            if (i != Size)
                throw new InvalidOperationException("Gözlem boyutu " + i + ", beklenen " + Size + ".");
            return o;
        }

        private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        private static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
    }
}

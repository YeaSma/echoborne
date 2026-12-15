using System;
using System.Collections.Generic;

namespace Echoborne.Gameplay
{
    // Kor parçası: ölen golemin bıraktığı para. Golemin türü can tavanından okunur (A 90, B 200, boss C 1200).
    // Emre, 2026-12-15: "2 run atıp fullenebiliyorsun, düşen kor sayısını azaltırız". Eski 3/6/40 ile tam run 184 kor (2 run);
    // 1/2/15 ile 63 kor, iki silahın bütün kademeleri (240) 4 tam run sürer, ölüm ya da iksir alımıyla 5.
    public static class EmberRules
    {
        public const int SmallDrop = 1, MidDrop = 2, BossDrop = 15;
        public const float MidHealth = 150f, BossHealth = 1000f;
        public const int MaxPieces = 10;                 // yerde en çok bu kadar taş; büyük düşüş iri taşlara bölünür
        public const float Magnet = 3f, Reach = 0.55f;   // çekilmeye başladığı ve toplandığı uzaklık (m)
        public const float PullStart = 4f, PullGain = 16f;   // çekilme hızı: başta, her saniye eklenen

        public static int DropFor(float maxHealth)
        {
            if (maxHealth >= BossHealth) return BossDrop;
            if (maxHealth >= MidHealth) return MidDrop;
            return SmallDrop;
        }

        // bir run'ın koru: Oda 1'in A golemleri, Oda 2'nin B golemleri ve boss
        public static int RunTotal(int small, int mid, int bosses)
        {
            return small * SmallDrop + mid * MidDrop + bosses * BossDrop;
        }

        // toplamı taşlara böler: her taş en az 1, en çok MaxPieces taş, toplam korunur
        public static int[] Split(int total)
        {
            if (total <= 0)
                return new int[0];
            int n = Math.Min(total, MaxPieces);
            int[] pieces = new int[n];
            for (int i = 0; i < n; i++)
                pieces[i] = total / n + (i < total % n ? 1 : 0);
            return pieces;
        }

        // mıknatıs: uzaktayken durur, yaklaşınca giderek hızlanarak oyuncuya akar
        public static bool Pulls(float distance) { return distance <= Magnet; }
        public static float PullSpeed(float pulledFor) { return PullStart + PullGain * Math.Max(0f, pulledFor); }
    }

    public enum Potion { Rage, Wind, Stone }

    // Taşınan iksirler ve etkileri (Emre: Öfke hasar, Rüzgâr hız, Taş Deri savunma). Zaman dışarıdan verilir.
    public class PotionBelt
    {
        public const int Kinds = 3, MaxCarry = 3;
        public const float Duration = 45f;               // [E] 2026-12-15: 40 sn – 1 dk arası
        public const float RageDamage = 1.35f, WindMove = 1.3f, WindDash = 0.8f, StoneTaken = 0.6f;

        private readonly int[] counts = new int[Kinds];
        private readonly float[] until = { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };

        public int Count(Potion p) { return counts[(int)p]; }
        public bool Full(Potion p) { return counts[(int)p] >= MaxCarry; }

        public bool Add(Potion p)
        {
            if (Full(p))
                return false;
            counts[(int)p]++;
            return true;
        }

        // içer: adet düşer, etki başlar; etkinken içilirse süre baştan başlar (birikmez)
        public bool Drink(Potion p, float now)
        {
            if (counts[(int)p] <= 0)
                return false;
            counts[(int)p]--;
            until[(int)p] = now + Duration;
            return true;
        }

        public bool Active(Potion p, float now) { return now < until[(int)p]; }
        public float Remaining(Potion p, float now) { return Math.Max(0f, until[(int)p] - now); }
        public float Remaining01(Potion p, float now) { return Remaining(p, now) / Duration; }

        // ölünce etkiler biter, şişeler kalır
        public void EndEffects()
        {
            for (int i = 0; i < Kinds; i++)
                until[i] = float.NegativeInfinity;
        }

        public float DamageScale(float now) { return Active(Potion.Rage, now) ? RageDamage : 1f; }
        public float MoveScale(float now) { return Active(Potion.Wind, now) ? WindMove : 1f; }
        public float DashCooldownScale(float now) { return Active(Potion.Wind, now) ? WindDash : 1f; }
        public float TakenScale(float now) { return Active(Potion.Stone, now) ? StoneTaken : 1f; }
    }

    public enum Gear { Sword, Bow }

    public enum Deal { Ok, Poor, Top, Locked, Full }

    // Demirci: silah kademeleri ve iksir satışı. Kor RunProgress'te, oturum boyunca kalır.
    public static class Smithy
    {
        public const int MaxLevel = 3, PotionPrice = 12;
        public const Potion Gift = Potion.Stone;          // ilk köy ziyaretinde bedava

        private static readonly int[] Prices = { 15, 35, 70 };
        private static readonly float[] SwordBonus = { 0f, 0.2f, 0.4f, 0.65f };
        private static readonly float[] BowBonus = { 0f, 0.25f, 0.5f, 0.8f };

        // sıradaki kademenin fiyatı; en üstteyse 0
        public static int UpgradePrice(int level) { return level >= 0 && level < MaxLevel ? Prices[level] : 0; }

        // iki silahın bütün kademeleri: "tümünü doldurmak"
        public static int FullGearCost()
        {
            int n = 0;
            for (int i = 0; i < MaxLevel; i++)
                n += Prices[i];
            return 2 * n;
        }

        // her run'da perRun kor gelirse tümünü doldurmak kaç run sürer (ölünce kor kaybolmaz)
        public static int RunsToFill(int perRun) { return perRun > 0 ? (FullGearCost() + perRun - 1) / perRun : int.MaxValue; }

        public static float Bonus(Gear g, int level)
        {
            level = Math.Max(0, Math.Min(MaxLevel, level));
            return g == Gear.Sword ? SwordBonus[level] : BowBonus[level];
        }

        public static float DamageScale(Gear g, int level) { return 1f + Bonus(g, level); }

        public static Deal CanUpgrade(RunProgress run, Gear g)
        {
            if (g == Gear.Bow && !run.HasBow) return Deal.Locked;
            int level = run.Level(g);
            if (level >= MaxLevel) return Deal.Top;
            return run.Embers >= UpgradePrice(level) ? Deal.Ok : Deal.Poor;
        }

        public static Deal Upgrade(RunProgress run, Gear g)
        {
            Deal d = CanUpgrade(run, g);
            if (d != Deal.Ok)
                return d;
            run.Spend(UpgradePrice(run.Level(g)));
            run.LevelUp(g);
            return Deal.Ok;
        }

        public static Deal CanBuy(RunProgress run, Potion p)
        {
            if (run.Belt.Full(p)) return Deal.Full;
            return run.Embers >= PotionPrice ? Deal.Ok : Deal.Poor;
        }

        public static Deal Buy(RunProgress run, Potion p)
        {
            Deal d = CanBuy(run, p);
            if (d != Deal.Ok)
                return d;
            run.Spend(PotionPrice);
            run.Belt.Add(p);
            return Deal.Ok;
        }

        // ilk iksir bir kez bedava; verildiyse false
        public static bool TakeGift(RunProgress run)
        {
            if (run.GiftGiven)
                return false;
            run.GiftGiven = true;
            run.Belt.Add(Gift);
            return true;
        }

        public static string PercentText(float bonus) { return "+%" + (int)Math.Round(bonus * 100f); }

        // dükkân satırı: "Kademe 1 → 2: hasar +%20 → +%40"; ilk kademede şimdiki değer yazılmaz, en üstte tek değer
        public static string LevelText(Gear g, int level)
        {
            level = Math.Max(0, Math.Min(MaxLevel, level));
            if (level >= MaxLevel)
                return "Kademe " + level + ": hasar " + PercentText(Bonus(g, level)) + " · en üst";
            string next = PercentText(Bonus(g, level + 1));
            return "Kademe " + level + " → " + (level + 1) + ": hasar " + (level > 0 ? PercentText(Bonus(g, level)) + " → " + next : next);
        }

        // fiyat düğmesi: yetiyorsa fiyat, yetmiyorsa eksik miktar ("12 kor daha")
        public static string PriceText(int price, int embers)
        {
            return embers >= price ? price + " kor" : (price - Math.Max(0, embers)) + " kor daha";
        }
    }

    // Oyuncu arayüzünün hesapları
    public static class HudMath
    {
        // bekleme dairesi: 0 = yeni kullanıldı (boş), 1 = hazır (dolu); saat yönünde dolar
        public static float Fill(float cooldown01) { return 1f - Math.Max(0f, Math.Min(1f, cooldown01)); }

        public static string HealthText(float current, float max)
        {
            return (int)Math.Ceiling(Math.Max(0f, current)) + " / " + (int)Math.Ceiling(max);
        }

        public static readonly IReadOnlyList<string> PotionKeys = new[] { "1", "2", "3" };
    }
}

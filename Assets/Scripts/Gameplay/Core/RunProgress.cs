using System;

namespace Echoborne.Gameplay
{
    public enum ArrivalReason { None, Died, BossDown }

    // Oyun açık kaldıkça odalar ve köy arasında taşınan ilerleme. Diske yazılmaz: oyun kapanınca baştan başlar.
    public class RunProgress
    {
        public static RunProgress Current { get; private set; } = new RunProgress();
        public static void Restart() { Current = new RunProgress(); }

        public bool HasBow { get; set; }              // sandıktan bir kez alınır, ölünce kaybolmaz
        public bool BowInHand { get; set; }           // oda değişince elde kalan silah
        public bool IntroSeen { get; set; }           // açılış yazısı ve ilk öğretici
        public bool BowLessonSeen { get; set; }
        public int Deaths { get; private set; }
        public int BossKills { get; private set; }
        public ArrivalReason Arrival { get; private set; }   // köye neden gelindi; köy okuyunca biter

        // demirci: kor ölünce kaybolmaz; silah kademeleri ve taşınan iksirler de kalır, yalnız iksir etkisi biter
        public int Embers { get; private set; }
        public int SwordLevel { get; private set; }
        public int BowLevel { get; private set; }
        public PotionBelt Belt { get; } = new PotionBelt();
        public bool GiftGiven { get; set; }           // ilk iksir bedava, bir kez
        public bool PotionHintSeen { get; set; }      // "1 2 3: iksir iç" bir kez

        public void AddEmbers(int n) { if (n > 0) Embers += n; }
        public void Spend(int n) { Embers = Math.Max(0, Embers - n); }
        public int Level(Gear g) { return g == Gear.Sword ? SwordLevel : BowLevel; }

        public void LevelUp(Gear g)
        {
            if (g == Gear.Sword) SwordLevel = Math.Min(Smithy.MaxLevel, SwordLevel + 1);
            else BowLevel = Math.Min(Smithy.MaxLevel, BowLevel + 1);
        }

        public void Died() { Deaths++; Arrival = ArrivalReason.Died; Belt.EndEffects(); }
        public void BossDown() { BossKills++; Arrival = ArrivalReason.BossDown; }

        // köydeki karşılama bir kez oynar
        public ArrivalReason TakeArrival()
        {
            ArrivalReason a = Arrival;
            Arrival = ArrivalReason.None;
            return a;
        }
    }
}

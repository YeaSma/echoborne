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

        public void Died() { Deaths++; Arrival = ArrivalReason.Died; }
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

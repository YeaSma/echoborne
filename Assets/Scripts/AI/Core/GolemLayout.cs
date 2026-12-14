namespace Echoborne.AI
{
    // Golem beyninin dondurulmuş düzeni: A, B ve C aynı ağı kullanır (Oda 1'de A yakın dövüşü öğrenir, B ve C bunun üstüne
    // kurar). Bu sayılar değişirse kayıtlı model TryLoad'da reddedilir: eğitimden sonra değiştirmeyin.
    public static class GolemLayout
    {
        public const int SlotCount = 4;          // A 1, B 3, C 4 yuva kullanır; boş yuva "hiç yetişmeyen saldırı" görünür
        public const int MoveCount = 5;
        public const int ActionCount = MoveCount + SlotCount;   // 9
        public const int WeaponCount = 3;        // oyuncunun silahı: kılıç, yay, başka/yok

        // aksiyonlar; hareketler oyuncuya göredir (dünya yönü değil)
        public const int Stay = 0;
        public const int Approach = 1;
        public const int Retreat = 2;
        public const int CircleLeft = 3;
        public const int CircleRight = 4;
        public const int FirstSlot = MoveCount;  // 5..8: yuva 0..3

        public static readonly int[] Hidden = { 64, 64 };

        public static bool IsAttack(int action) { return action >= FirstSlot; }
        public static int SlotOf(int action) { return action - FirstSlot; }
        public static int ActionOf(int slot) { return FirstSlot + slot; }
    }
}

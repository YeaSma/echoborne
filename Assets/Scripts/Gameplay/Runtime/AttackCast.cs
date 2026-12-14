namespace Echoborne.Gameplay
{
    // Tek bir saldırının kaydı: kim, hangi yuvadan, kaçıncı. O saldırıdan çıkan her mermi ve yanan lav bunu taşır;
    // isabet, golem çoktan başka işe geçmiş ya da ölmüş olsa bile onu doğuran kararın hanesine yazılır.
    // Hareket bitip son mermi de düşünce kapanır (Closed, Golem.AttackClosed). Beyin ya kapanmasını bekler
    // ya da isabeti geldiği anda (Golem.AttackLanded) eski geçişe ekler.
    public sealed class AttackCast
    {
        public readonly Golem By;
        public readonly int Slot;
        public readonly int Number;      // golemin kaçıncı saldırısı, 1'den başlar

        private int live;                // havadaki mermiler, yanan lavlar
        private bool moving = true;      // golem hâlâ hareketin içinde

        public int Hits { get; private set; }
        public float Damage { get; private set; }
        public bool Closed { get; private set; }

        internal AttackCast(Golem by, int slot, int number)
        {
            By = by;
            Slot = slot;
            Number = number;
        }

        internal void AddHit(float dealt)
        {
            Hits++;
            Damage += dealt;
            By.OnLanded(this, dealt);
        }

        internal void Hold() { live++; }

        internal void Release()
        {
            live--;
            TryClose();
        }

        internal void EndMove()
        {
            moving = false;
            TryClose();
        }

        private void TryClose()
        {
            if (Closed || moving || live > 0)
                return;
            Closed = true;
            By.OnClosed(this);
        }
    }
}

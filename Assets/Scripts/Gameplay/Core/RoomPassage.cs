namespace Echoborne.Gameplay
{
    public enum PassageState { Entering, Closed, Open, Left }

    // Oda 2'nin merdiveni: oyuncu girince kapanır, boss ölünce yeniden açılır, yukarı çıkan zindandan ayrılır.
    public class RoomPassage
    {
        public PassageState State { get; private set; }

        // durum değiştiyse true
        public bool Tick(bool playerInRoom, bool bossDead, bool playerAtTop)
        {
            PassageState next = State;
            switch (State)
            {
                case PassageState.Entering: if (playerInRoom) next = PassageState.Closed; break;
                case PassageState.Closed: if (bossDead) next = PassageState.Open; break;
                case PassageState.Open: if (playerAtTop) next = PassageState.Left; break;
            }
            if (next == State)
                return false;
            State = next;
            return true;
        }
    }
}

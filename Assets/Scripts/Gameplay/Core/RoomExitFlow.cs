namespace Echoborne.Gameplay
{
    public enum ExitState { Fighting, ChestReady, HasKey, GateOpen, Left }

    // Oda 1'in çıkışı: bütün dalgalar ölünce sandık açılabilir, içinden anahtar çıkar, anahtar parmaklığı açar,
    // merdivenden inen oyuncu odadan ayrılır. Adımlar atlanamaz.
    public class RoomExitFlow
    {
        public ExitState State { get; private set; }

        public bool Cleared() { return Step(ExitState.Fighting, ExitState.ChestReady); }
        public bool TakeKey() { return Step(ExitState.ChestReady, ExitState.HasKey); }
        public bool OpenGate() { return Step(ExitState.HasKey, ExitState.GateOpen); }
        public bool Leave() { return Step(ExitState.GateOpen, ExitState.Left); }

        private bool Step(ExitState from, ExitState to)
        {
            if (State != from)
                return false;
            State = to;
            return true;
        }
    }
}

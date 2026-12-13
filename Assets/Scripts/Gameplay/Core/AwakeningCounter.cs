using System;

namespace Echoborne.Gameplay
{
    // Boss'un uyanma ölçütü: Required kadar mob ölünce bir kez "uyan" der.
    public class AwakeningCounter
    {
        public int Required { get; }
        public int Count { get; private set; }
        public bool Reached { get { return Count >= Required; } }

        public AwakeningCounter(int required)
        {
            if (required < 1) throw new ArgumentOutOfRangeException(nameof(required));
            Required = required;
        }

        // bir mob öldü; yalnız sayı tam dolduğu anda true döner
        public bool Add()
        {
            Count++;
            return Count == Required;
        }
    }
}

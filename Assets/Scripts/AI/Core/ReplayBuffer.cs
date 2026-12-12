using System;
using System.Collections.Generic;

namespace Echoborne.AI
{
    public struct Experience
    {
        public float[] state;
        public int action;
        public float reward;
        public float[] nextState;
        public bool done;
    }

    // Deneyim belleği: dolunca en eski deneyimin üstüne yazar.
    public class ReplayBuffer
    {
        private readonly Experience[] buffer;
        private readonly Random rng;
        private int count;
        private int position;

        public ReplayBuffer(int capacity, Random rng)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));
            buffer = new Experience[capacity];
            this.rng = rng ?? new Random();
        }

        public int Count { get { return count; } }
        public int Capacity { get { return buffer.Length; } }

        public void Push(float[] state, int action, float reward, float[] nextState, bool done)
        {
            buffer[position] = new Experience
            {
                state = state,
                action = action,
                reward = reward,
                nextState = nextState,
                done = done
            };
            position = (position + 1) % buffer.Length;
            if (count < buffer.Length)
                count++;
        }

        // iadeli rastgele örnekleme
        public void Sample(int batchSize, List<Experience> into)
        {
            into.Clear();
            int n = Math.Min(batchSize, count);
            for (int i = 0; i < n; i++)
                into.Add(buffer[rng.Next(count)]);
        }

        public void Clear()
        {
            count = 0;
            position = 0;
        }
    }
}

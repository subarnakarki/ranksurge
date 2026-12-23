using System;

namespace Ranksurge.Core
{
    /// <summary>The last frame times, and their typical and slow values, for the hidden performance readout. Allocates only once.</summary>
    public sealed class FrameStats
    {
        readonly float[] _ring, _sorted;
        int _next;
        public int Count { get; private set; }

        public FrameStats(int size) { _ring = new float[size]; _sorted = new float[size]; }

        public void Add(float ms)
        {
            _ring[_next] = ms;
            _next = (_next + 1) % _ring.Length;
            if (Count < _ring.Length) Count++;
        }

        public void Clear() { _next = 0; Count = 0; }

        /// <summary>The typical frame, and the times that the slowest 5% and slowest 1% of frames reach or pass.</summary>
        public (float typical, float slow5, float slow1) Read()
        {
            if (Count == 0) return (0, 0, 0);
            Array.Copy(_ring, _sorted, Count);
            Array.Sort(_sorted, 0, Count);
            return (At(0.5f), At(0.95f), At(0.99f));
        }

        float At(float share) => _sorted[Math.Min(Count - 1, (int)(Count * share))];
    }
}

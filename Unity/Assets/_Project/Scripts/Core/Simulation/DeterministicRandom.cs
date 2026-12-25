using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Random numbers that are the same on every computer for the same seed (xorshift64* algorithm).
    /// Used instead of System.Random, whose state cannot be saved and whose algorithm may differ
    /// between .NET versions. All randomness in the simulation must come from here.
    /// </summary>
    public sealed class DeterministicRandom
    {
        // Mixed into the seed, so that small seeds such as 0, 1, 2 do not start from almost empty bits.
        private const ulong SeedMask = 0x9E3779B97F4A7C15UL;

        // The multiplier that belongs to the xorshift64* algorithm.
        private const ulong Multiplier = 0x2545F4914F6CDD1DUL;

        /// <summary>Everything needed to continue the sequence later. Never 0.</summary>
        public ulong State { get; private set; }

        public DeterministicRandom(ulong seed)
        {
            State = seed ^ SeedMask;
            if (State == 0)
                State = 1; // from state 0 the algorithm would return only zeros
        }

        /// <summary>A whole number from min (included) to maxExclusive (not included).</summary>
        public int NextInt(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Must be greater than min.");

            // long, because the distance between two ints may not fit in an int.
            var range = (ulong)((long)maxExclusive - min);

            // The high 32 bits are the most random. Multiplying by range and dropping 32 bits
            // scales them from 0..2^32 down to 0..range.
            var high = NextRaw() >> 32;
            return (int)(min + (long)((high * range) >> 32));
        }

        private ulong NextRaw()
        {
            var x = State;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            State = x;
            return unchecked(x * Multiplier); // overflow is part of the algorithm
        }
    }
}

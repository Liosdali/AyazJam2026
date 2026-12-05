using System;
using System.Collections.Generic;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Deterministic pseudo-random generator (mulberry32 port). Every random decision in a run
    /// goes through one instance seeded from <see cref="RunRules.seed"/>; UnityEngine.Random is never used.
    /// </summary>
    public sealed class SeededRandom
    {
        private uint _state;

        /// <summary>Creates a generator from a 32-bit seed. The same seed always yields the same sequence.</summary>
        public SeededRandom(int seed)
        {
            _state = unchecked((uint)seed);
        }

        /// <summary>Current internal state; can be stored and restored with <see cref="SetState"/>.</summary>
        public uint State => _state;

        /// <summary>Restores a state captured from <see cref="State"/>.</summary>
        public void SetState(uint state) => _state = state;

        /// <summary>Returns the next raw 32-bit value.</summary>
        public uint NextUInt()
        {
            unchecked
            {
                _state += 0x6D2B79F5u;
                uint t = _state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return t ^ (t >> 14);
            }
        }

        /// <summary>Returns a value in [0, 1).</summary>
        public double Next01() => NextUInt() / 4294967296.0;

        /// <summary>Returns true with the given probability (0..1).</summary>
        public bool Chance(double probability) => Next01() < probability;

        /// <summary>Returns an integer in [minInclusive, maxExclusive). Returns minInclusive when the range is empty.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            long span = (long)maxExclusive - minInclusive;
            return (int)(minInclusive + (long)(Next01() * span));
        }

        /// <summary>Returns a float in [min, max).</summary>
        public float Range(float min, float max) => (float)(min + (max - min) * Next01());

        /// <summary>
        /// Picks an index with probability proportional to its weight. Non-positive weights are never picked.
        /// Returns -1 when the list is empty or no weight is positive.
        /// </summary>
        public int WeightedIndex(IReadOnlyList<float> weights)
        {
            if (weights == null) throw new ArgumentNullException(nameof(weights));
            double total = 0;
            for (int i = 0; i < weights.Count; i++)
                if (weights[i] > 0f) total += weights[i];
            if (total <= 0) return -1;

            double r = Next01() * total;
            int lastPositive = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                lastPositive = i;
                r -= weights[i];
                if (r < 0) return i;
            }
            return lastPositive; // floating point fallback
        }
    }
}

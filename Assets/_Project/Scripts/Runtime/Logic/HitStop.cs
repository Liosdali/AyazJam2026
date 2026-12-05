using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// A3 hit-stop counter (design/gdd/dynamic-flow.md §3.4, §4 hitStopTotal = min(cap, Σ)). Gameplay dt is 0 while frozen;
    /// when the freeze ends mid-frame the leftover real time is handed back to gameplay (engine notes REQUIRED 1), so total
    /// simulated time does not depend on frame rate.
    /// </summary>
    public sealed class HitStop
    {
        readonly PlayerTuning _t;

        /// <summary>Cap read from hitStopCap.</summary>
        public HitStop(PlayerTuning t) { _t = t; }

        /// <summary>Seconds of freeze left.</summary>
        public float Remaining { get; private set; }
        /// <summary>True while gameplay is frozen.</summary>
        public bool Frozen => Remaining > 0f;
        float Cap => Mathf.Max(0f, _t.hitStopCap);

        /// <summary>Adds freeze time; the sum is capped at hitStopCap.</summary>
        public void Add(float seconds)
        {
            if (seconds <= 0f) return;
            Remaining = Mathf.Min(Cap, Remaining + seconds);
        }

        /// <summary>Consumes real dt and returns the gameplay dt: 0 while frozen, the leftover on the frame the freeze ends.</summary>
        public float Advance(float dtReal)
        {
            if (dtReal <= 0f) return 0f;
            float before = Remaining;
            if (before <= 0f) return dtReal;
            Remaining = Mathf.Max(0f, before - dtReal);
            return Mathf.Max(0f, dtReal - before);
        }

        /// <summary>Unfreezes (Torun died, phase left gameplay).</summary>
        public void Clear() => Remaining = 0f;
    }
}

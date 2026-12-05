namespace IstenmeyenMiras
{
    /// <summary>Actions that share the single input-buffer slot (design/gdd/dynamic-flow.md §3.3; jump keeps its own buffer).</summary>
    public enum BufferedAction { None, Melee, Roll }

    /// <summary>
    /// A2 single-slot Melee/Roll buffer (design/gdd/dynamic-flow.md §3.3, §5 "en son basılan kazanır"). Ticked with REAL dt,
    /// so presses survive hit-stop. Per frame: Tick first, then Press (engine notes 9), so the window is not shortened.
    /// </summary>
    public sealed class ActionBuffer
    {
        /// <summary>Action waiting to fire.</summary>
        public BufferedAction Pending { get; private set; }
        /// <summary>Seconds left in the window.</summary>
        public float Remaining { get; private set; }

        /// <summary>Stores a press; the last press wins and replaces the older one. A window of 0 is usable this frame only.</summary>
        public void Press(BufferedAction a, float window)
        {
            Pending = a;
            Remaining = window > 0f ? window : 0f;
        }

        /// <summary>Counts the window down by real dt; empties the slot when it runs out.</summary>
        public void Tick(float dtReal)
        {
            if (Pending == BufferedAction.None) return;
            Remaining -= dtReal;
            if (Remaining <= 0f) Clear();
        }

        /// <summary>Consumes the pending action if it matches. Fires exactly once.</summary>
        public bool TryConsume(BufferedAction a)
        {
            if (a == BufferedAction.None || Pending != a) return false;
            Clear();
            return true;
        }

        /// <summary>Empties the slot (taking damage, leaving gameplay).</summary>
        public void Clear() { Pending = BufferedAction.None; Remaining = 0f; }
    }
}

namespace IstenmeyenMiras
{
    /// <summary>Torun's movement state (design/gdd/dynamic-flow.md §3.2; replaces the old _pulling bool).</summary>
    public enum PlayerMotion { Normal, Rolling, Pulling, Dead }

    /// <summary>
    /// Explicit transition table for <see cref="PlayerMotion"/>:
    /// Normal → Rolling | Pulling | Dead.  Rolling → Normal | Dead (never Pulling: no tongue during a roll).
    /// Pulling → Normal | Rolling (roll cancels the pull) | Dead.  Dead is terminal. Self-transitions are not allowed.
    /// </summary>
    public static class PlayerMotionRules
    {
        //                      to: Normal Rolling Pulling Dead
        static readonly bool[,] Table =
        {
            /* Normal  */ { false, true,  true,  true },
            /* Rolling */ { true,  false, false, true },
            /* Pulling */ { true,  true,  false, true },
            /* Dead    */ { false, false, false, false },
        };

        /// <summary>True if the table allows <paramref name="from"/> → <paramref name="to"/>.</summary>
        public static bool Allowed(PlayerMotion from, PlayerMotion to) => Table[(int)from, (int)to];
    }
}

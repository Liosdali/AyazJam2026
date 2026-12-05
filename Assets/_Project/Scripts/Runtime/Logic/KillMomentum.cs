using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// A4 kill momentum (design/gdd/dynamic-flow.md §3.5): a small-enemy kill gives mana directly (not an orb, so orb
    /// magnet/repel heirlooms are unaffected) and shortens the roll cooldown.
    /// </summary>
    public static class KillMomentum
    {
        /// <summary><c>min(manaMax, mana + refund)</c>.</summary>
        public static float ManaAfterKill(float mana, float manaMax, float refund) => Mathf.Min(manaMax, mana + Mathf.Max(0f, refund));

        /// <summary>Applies killRollCdRefund to the roll cooldown (floors handled by <see cref="RollState.Refund"/>).</summary>
        public static void ApplyKill(RollState roll, PlayerTuning t) { roll?.Refund(t.killRollCdRefund); }
    }
}

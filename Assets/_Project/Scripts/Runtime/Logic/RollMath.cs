using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Roll formulas (design/gdd/dynamic-flow.md §4). Pure functions; divisors are guarded because <c>[Range]</c> does not
    /// clamp values at runtime (engine notes REQUIRED 8).
    /// </summary>
    public static class RollMath
    {
        /// <summary>Smallest divisor used for durations and speed ratios (technical guard, not a gameplay value).</summary>
        public const float Epsilon = 1e-4f;

        /// <summary><c>distMult = clamp(S / S0, rollDistFloor, 1)</c>. A floor above 1 is treated as 1.</summary>
        /// <param name="spdMult">S / S0: final speed over base speed (heirlooms, temporary effects, Adalet floor applied).</param>
        /// <param name="floor">rollDistFloor.</param>
        public static float DistMult(float spdMult, float floor)
        {
            float f = Mathf.Clamp(floor, 0f, 1f);
            return Mathf.Clamp(spdMult, f, 1f);
        }

        /// <summary><c>rollSpeed = rollDistance · distMult / rollDuration</c> in px/s (64 / 0.22 ≈ 291 by default).</summary>
        public static float RollSpeed(float distance, float duration, float distMult) =>
            distance * distMult / Mathf.Max(Epsilon, duration);

        /// <summary>Half-open i-frame window: <c>start ≤ t &lt; start + dur</c>.</summary>
        public static bool IsIFrame(float t, float start, float dur) => t >= start && t < start + dur;
    }
}

using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Why a roll ended (design/gdd/dynamic-flow.md §3.2, §5).</summary>
    public enum RollEndReason { Timeout, Wall, JumpCancel, Hurt, Death }

    /// <summary>Outcome of an incoming hit against Torun's protections (design/gdd/dynamic-flow.md §3.2, §5).</summary>
    public enum HurtResolution { Hit, BlockedByInvuln, BlockedByRoll }

    /// <summary>
    /// Pure hit rules for the roll (design/gdd/dynamic-flow.md §3.2): DOT ignores both protections; post-hit invulnerability
    /// is checked first so a perfect dodge is only granted when the roll i-frame alone blocked the hit (§5).
    /// </summary>
    public static class RollHurtRules
    {
        /// <summary>True when the roll i-frame blocks this hit (DOT is never blocked).</summary>
        public static bool Blocks(bool dot, bool iFrame) => !dot && iFrame;

        /// <summary>Resolves a hit: DOT → Hit; invuln &gt; 0 → BlockedByInvuln; i-frame → BlockedByRoll; else Hit.</summary>
        public static HurtResolution Resolve(float invuln, bool iFrame, bool dot)
        {
            if (dot) return HurtResolution.Hit;
            if (invuln > 0f) return HurtResolution.BlockedByInvuln;
            return Blocks(dot, iFrame) ? HurtResolution.BlockedByRoll : HurtResolution.Hit;
        }
    }

    /// <summary>
    /// A1 Sıyrılma timeline (design/gdd/dynamic-flow.md §3.2, §4): elapsed time, i-frame, cooldown (starts when the roll ENDS,
    /// total never below rollCdMin), one air roll per airborne stretch, and the global perfect-dodge internal cooldown.
    /// Ticked with gameplay dt (frozen during hit-stop). No randomness.
    /// </summary>
    public sealed class RollState
    {
        readonly PlayerTuning _t;
        float _cdElapsed, _pendingRefund, _icd;

        /// <summary>Creates the state from tuning (dependency injection).</summary>
        public RollState(PlayerTuning t) { _t = t; Reset(); }

        /// <summary>True between a successful start and End.</summary>
        public bool IsRolling { get; private set; }
        /// <summary>Seconds since the roll started.</summary>
        public float Elapsed { get; private set; }
        /// <summary>-1 or +1.</summary>
        public float Direction { get; private set; } = 1f;
        /// <summary>Horizontal speed in px/s, fixed at start.</summary>
        public float Speed { get; private set; }
        /// <summary>Started airborne: vertical velocity is held at 0 for the roll.</summary>
        public bool StartedInAir { get; private set; }
        /// <summary>Remaining cooldown in seconds.</summary>
        public float CooldownRemaining { get; private set; }
        /// <summary>The single air roll is still available.</summary>
        public bool AirRollAvailable { get; private set; }
        /// <summary>Reason of the last End.</summary>
        public RollEndReason LastEndReason { get; private set; }
        /// <summary>Remaining perfect-dodge internal cooldown.</summary>
        public float PerfectDodgeCooldown => Mathf.Max(0f, _icd);

        /// <summary>Roll length with the divisor guard.</summary>
        public float Duration => Mathf.Max(RollMath.Epsilon, _t.rollDuration);
        /// <summary>Inside the half-open i-frame window.</summary>
        public bool IFrameActive => IsRolling && RollMath.IsIFrame(Elapsed, _t.rollIFrameStart, _t.rollIFrameDur);
        /// <summary>A buffered jump may cancel the roll (design §3.3).</summary>
        public bool CanJumpCancel => IsRolling && Elapsed >= _t.rollJumpCancelFrom;

        /// <summary>Not rolling, cooldown over, and grounded or the air roll is unused.</summary>
        public bool CanStart(bool grounded) => !IsRolling && CooldownRemaining <= 0f && (grounded || AirRollAvailable);

        /// <summary>Starts a roll. Spends the air roll when airborne. Speed = RollMath.RollSpeed(rollDistance, rollDuration, DistMult).</summary>
        /// <param name="dir">Sign gives the direction; 0 counts as +1.</param>
        /// <param name="grounded">Body is on the ground (or in coyote time).</param>
        /// <param name="spdMult">S / S0 (final speed over speedBase).</param>
        public bool TryStart(float dir, bool grounded, float spdMult)
        {
            if (!CanStart(grounded)) return false;
            if (!grounded) AirRollAvailable = false;
            StartedInAir = !grounded;
            Direction = dir < 0f ? -1f : 1f;
            Speed = RollMath.RollSpeed(_t.rollDistance, _t.rollDuration, RollMath.DistMult(spdMult, _t.rollDistFloor));
            Elapsed = 0f; _pendingRefund = 0f;
            IsRolling = true;
            return true;
        }

        /// <summary>Advances the roll, the cooldown and the perfect-dodge ICD by gameplay dt. Ends with Timeout at Duration.</summary>
        public void Tick(float dtGame)
        {
            if (dtGame <= 0f) return;
            _icd -= dtGame;
            if (IsRolling)
            {
                Elapsed += dtGame;
                if (Elapsed >= Duration) End(RollEndReason.Timeout);
            }
            else if (CooldownRemaining > 0f)
            {
                _cdElapsed += dtGame;
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - dtGame);
            }
        }

        /// <summary>Ends the roll; the full cooldown (minus refunds earned during the roll, never below rollCdMin) starts now.</summary>
        public void End(RollEndReason reason)
        {
            if (!IsRolling) return;
            IsRolling = false; LastEndReason = reason;
            float full = Mathf.Max(0f, _t.rollCooldown);
            CooldownRemaining = Mathf.Max(MinTotal, full - _pendingRefund);
            _cdElapsed = 0f; _pendingRefund = 0f;
        }

        /// <summary>Restores the air roll (touching ground or a wall).</summary>
        public void ResetAirRoll() => AirRollAvailable = true;

        /// <summary>
        /// Shortens the cooldown (kill, perfect dodge). While rolling the refund is banked and applied at End. The total
        /// cooldown never drops below rollCdMin and the counter never below 0 (design §4 rollCdEff).
        /// </summary>
        public void Refund(float seconds)
        {
            if (seconds <= 0f) return;
            if (IsRolling) { _pendingRefund += seconds; return; }
            if (CooldownRemaining <= 0f) return;
            float minRemain = Mathf.Max(0f, MinTotal - _cdElapsed);
            CooldownRemaining = Mathf.Max(minRemain, CooldownRemaining - seconds);
        }

        /// <summary>True (and starts perfectDodgeICD) when the global ICD has expired.</summary>
        public bool TryConsumePerfectDodge()
        {
            if (_icd > 0f) return false;
            _icd = Mathf.Max(0f, _t.perfectDodgeICD);
            return true;
        }

        /// <summary>Back to idle with no cooldown and the air roll available.</summary>
        public void Reset()
        {
            IsRolling = false; Elapsed = 0f; Speed = 0f; StartedInAir = false;
            CooldownRemaining = 0f; _cdElapsed = 0f; _pendingRefund = 0f; _icd = 0f;
            AirRollAvailable = true; LastEndReason = RollEndReason.Timeout;
        }

        // A rollCdMin above rollCooldown must not lengthen the cooldown.
        float MinTotal => Mathf.Clamp(_t.rollCdMin, 0f, Mathf.Max(0f, _t.rollCooldown));
    }
}

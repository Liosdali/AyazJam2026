using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Torun's effective stats after heirlooms, genDecay and the fairness floors.</summary>
    public readonly struct PlayerStats
    {
        /// <summary>Final hp multiplier (≥ statFloor).</summary>
        public readonly float HpMult;
        /// <summary>Final damage multiplier (≥ statFloor).</summary>
        public readonly float DmgMult;
        /// <summary>Final speed multiplier (≥ statFloor).</summary>
        public readonly float SpdMult;
        /// <summary>Gravity multiplier.</summary>
        public readonly float GravMult;
        /// <summary>Jump efficiency = max(jump / grav, jumpFloor).</summary>
        public readonly float JumpEff;
        public readonly float MaxHp;
        public readonly float Speed;
        public readonly float Gravity;
        /// <summary>Initial jump velocity (px/s) = sqrt(2 · gravity · grav · jumpHeight · jumpEff).</summary>
        public readonly float JumpVelocity;
        public readonly float ManaMax;
        public readonly float ManaRegen;
        public readonly float HpRegen;
        public readonly float MeleeCooldown;
        public readonly float AccelGround;

        /// <summary>Creates a stats value.</summary>
        public PlayerStats(float hpMult, float dmgMult, float spdMult, float gravMult, float jumpEff, float maxHp, float speed,
            float gravity, float jumpVelocity, float manaMax, float manaRegen, float hpRegen, float meleeCooldown, float accelGround)
        {
            HpMult = hpMult; DmgMult = dmgMult; SpdMult = spdMult; GravMult = gravMult; JumpEff = jumpEff;
            MaxHp = maxHp; Speed = speed; Gravity = gravity; JumpVelocity = jumpVelocity; ManaMax = manaMax;
            ManaRegen = manaRegen; HpRegen = hpRegen; MeleeCooldown = meleeCooldown; AccelGround = accelGround;
        }
    }

    /// <summary>
    /// Combines base tuning with heirloom and temporary multipliers exactly like the prototype's computeStats (design §3, §4.4):
    /// multipliers multiply, genDecay hits hp/dmg/spd, then statFloor and jumpFloor are applied last.
    /// </summary>
    public static class StatCalculator
    {
        /// <summary>Product of all heirloom modifiers and the optional temporary multipliers, before decay and floors.</summary>
        public static HeirloomModifiers CombineModifiers(IReadOnlyList<HeirloomDefinition> heirlooms, IReadOnlyList<HeirloomModifiers> temporary = null)
        {
            var m = HeirloomModifiers.Identity;
            if (heirlooms != null)
                for (int i = 0; i < heirlooms.Count; i++)
                    if (heirlooms[i] != null) m = m * heirlooms[i].modifiers;
            if (temporary != null)
                for (int i = 0; i < temporary.Count; i++)
                    m = m * temporary[i];
            return m;
        }

        /// <summary>Computes final stats.</summary>
        /// <param name="tuning">Base player tuning.</param>
        /// <param name="rules">Supplies genDecay, statFloor, jumpFloor.</param>
        /// <param name="heirlooms">Owned heirlooms.</param>
        /// <param name="deaths">Deaths so far (genDecay exponent).</param>
        /// <param name="temporary">Temporary effects (rat micro effect, sticky floor); they pass through the same floors.</param>
        public static PlayerStats Compute(PlayerTuning tuning, RunRules rules, IReadOnlyList<HeirloomDefinition> heirlooms, int deaths,
            IReadOnlyList<HeirloomModifiers> temporary = null)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            var m = CombineModifiers(heirlooms, temporary);
            float d = Mathf.Pow(1f - rules.genDecay, Mathf.Max(0, deaths));
            float hp = Mathf.Max(m.hp * d, rules.statFloor);
            float dmg = Mathf.Max(m.dmg * d, rules.statFloor);
            float spd = Mathf.Max(m.spd * d, rules.statFloor);
            float grav = m.grav;
            float jumpEff = Mathf.Max(grav > 0f ? m.jump / grav : rules.jumpFloor, rules.jumpFloor);
            float gravity = tuning.gravity * grav;
            float jumpV = Mathf.Sqrt(2f * gravity * tuning.jumpHeight * jumpEff);

            return new PlayerStats(hp, dmg, spd, grav, jumpEff,
                maxHp: tuning.hpBase * hp,
                speed: tuning.speedBase * spd,
                gravity: gravity,
                jumpVelocity: jumpV,
                manaMax: tuning.manaMax * m.mana,
                manaRegen: tuning.manaRegen * m.regen,
                hpRegen: tuning.hpRegen * m.regen,
                meleeCooldown: tuning.meleeCooldown * m.meleeCooldown,
                accelGround: tuning.accelGround * m.accelGround);
        }
    }
}

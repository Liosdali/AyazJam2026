using System.Collections.Generic;

namespace IstenmeyenMiras
{
    /// <summary>Pure rule queries over the owned heirloom list, used by orbs and combat.</summary>
    public static class HeirloomRules
    {
        /// <summary>True if any owned heirloom has the flag.</summary>
        public static bool Any(IReadOnlyList<HeirloomDefinition> owned, HeirloomBehaviour flag)
        {
            if (owned == null) return false;
            for (int i = 0; i < owned.Count; i++)
                if (owned[i] != null && owned[i].Has(flag)) return true;
            return false;
        }

        /// <summary>False while Dedenin İnadı (NoHealPickup) is owned.</summary>
        public static bool CanPickupHealOrb(IReadOnlyList<HeirloomDefinition> owned) => !Any(owned, HeirloomBehaviour.NoHealPickup);

        /// <summary>
        /// Outgoing damage multiplier from conditional heirlooms. LowHpRage applies its multiplier while
        /// hp / maxHp is strictly below its threshold (Dedenin İnadı: ×1.6 under 10%).
        /// </summary>
        public static float OutgoingDamageMultiplier(IReadOnlyList<HeirloomDefinition> owned, float hp, float maxHp)
        {
            float mult = 1f;
            if (owned == null || maxHp <= 0f) return mult;
            float ratio = hp / maxHp;
            for (int i = 0; i < owned.Count; i++)
            {
                var h = owned[i];
                if (h == null || !h.Has(HeirloomBehaviour.LowHpRage)) continue;
                if (ratio < h.parameters.lowHpThreshold) mult *= h.parameters.lowHpDamageMult;
            }
            return mult;
        }
    }
}

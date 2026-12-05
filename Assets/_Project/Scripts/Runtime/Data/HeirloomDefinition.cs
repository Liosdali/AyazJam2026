using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Behaviour switches an heirloom turns on. Gameplay code reads these; numbers live in <see cref="HeirloomParams"/>.</summary>
    [Flags]
    public enum HeirloomBehaviour
    {
        None = 0,
        /// <summary>Poison damage 0, melee bonus inside poison (Sirkeli Kan).</summary>
        PoisonImmune = 1 << 0,
        /// <summary>Bolt replaced by tongue (Yapışkan Dil).</summary>
        TongueBolt = 1 << 1,
        /// <summary>Standing still charges a seal for the next melee (Bürokratik Sabır).</summary>
        StillCharge = 1 << 2,
        /// <summary>Bolt becomes a flame cone that burns sticky floor and vinegar (Mide Yanması).</summary>
        FlameCone = 1 << 3,
        /// <summary>Damage bonus below the low-hp threshold (Dedenin İnadı).</summary>
        LowHpRage = 1 << 4,
        /// <summary>Heal orbs cannot be picked up (Dedenin İnadı).</summary>
        NoHealPickup = 1 << 5,
        /// <summary>Light radius ×2, early telegraphs, enemy hp bars (Parlayan Gözler).</summary>
        WideLight = 1 << 6,
        /// <summary>Smaller hitbox, hunch passages, overhead damage reduction (Kambur).</summary>
        Hunch = 1 << 7,
        /// <summary>Orbs are pulled in and drop more often (Altın Mıknatısı).</summary>
        OrbMagnet = 1 << 8,
        /// <summary>Speed and melee rate up (Titreme).</summary>
        Tremor = 1 << 9,
        /// <summary>Orbs drift away from Torun (Sirkeli Kan debuff).</summary>
        OrbRepel = 1 << 10,
        /// <summary>Delay when starting to move (Bürokratik Sabır debuff).</summary>
        StartDelay = 1 << 11,
        /// <summary>Involuntary hiccup flame every N s (Mide Yanması debuff).</summary>
        Hiccup = 1 << 12,
        /// <summary>Enemy sight ×1.5, rats never idle (Parlayan Gözler debuff).</summary>
        EnemiesAlert = 1 << 13,
        /// <summary>Enemy projectiles home towards Torun (Altın Mıknatısı debuff).</summary>
        HomingEnemyProjectiles = 1 << 14,
        /// <summary>Aim deviation and idle hops (Titreme debuff).</summary>
        AimJitter = 1 << 15,
        /// <summary>Involuntary hop after standing idle (Titreme debuff).</summary>
        IdleHop = 1 << 16,
    }

    /// <summary>
    /// Multiplicative stat modifiers of one heirloom. 1 = unchanged. Combined by <see cref="StatCalculator"/>,
    /// fairness floors are applied last.
    /// </summary>
    [Serializable]
    public struct HeirloomModifiers
    {
        public float hp;
        public float dmg;
        public float spd;
        public float jump;
        public float grav;
        public float mana;
        public float regen;
        public float meleeCooldown;
        public float accelGround;

        /// <summary>All multipliers 1.</summary>
        public static HeirloomModifiers Identity => new HeirloomModifiers
        {
            hp = 1f, dmg = 1f, spd = 1f, jump = 1f, grav = 1f, mana = 1f, regen = 1f, meleeCooldown = 1f, accelGround = 1f,
        };

        /// <summary>Component-wise product of two modifier sets.</summary>
        public static HeirloomModifiers operator *(HeirloomModifiers a, HeirloomModifiers b) => new HeirloomModifiers
        {
            hp = a.hp * b.hp,
            dmg = a.dmg * b.dmg,
            spd = a.spd * b.spd,
            jump = a.jump * b.jump,
            grav = a.grav * b.grav,
            mana = a.mana * b.mana,
            regen = a.regen * b.regen,
            meleeCooldown = a.meleeCooldown * b.meleeCooldown,
            accelGround = a.accelGround * b.accelGround,
        };
    }

    /// <summary>
    /// Numeric parameters of heirloom behaviours (design §5). Each value belongs to one heirloom and is
    /// only read when that heirloom's flag is set, so the defaults are the design numbers.
    /// </summary>
    [Serializable]
    public class HeirloomParams
    {
        [Header("Sirkeli Kan")]
        [Tooltip("Zehir içindeyken Ters C hasar bonusu")] public float poisonZoneMeleeBonus = 0.30f;
        [Tooltip("Kürelerin uzaklaşma hızı (px/s)")] public float orbRepelSpeed = 30f;

        [Header("Yapışkan Dil")]
        public float tongueRange = 112f;
        public float tongueManaCost = 10f;
        public float tonguePullSpeed = 300f;
        public float tongueDamage = 4f;
        public float tongueCooldown = 0.5f;

        [Header("Bürokratik Sabır")]
        public float stillChargeTime = 1.0f;
        public float stillChargeDamageMult = 2.5f;
        public float stillChargeArmorMult = 2f;
        public float startDelay = 0.15f;

        [Header("Mide Yanması")]
        public float flameConeRange = 48f;
        [Tooltip("Yarım açı (derece), ±")] public float flameConeHalfAngle = 25f;
        public float flameConeDuration = 0.3f;
        public float flameConeDamage = 18f;
        public float hiccupInterval = 8f;
        public float hiccupDuration = 0.2f;
        public float hiccupManaCost = 10f;
        [Tooltip("Dil + Alev kombinasyonunda Q alev konisinin mana bedeli")] public float comboFlameManaCost = 25f;

        [Header("Dedenin İnadı")]
        [Tooltip("Can oranı bu değerin altındayken bonus")] public float lowHpThreshold = 0.10f;
        public float lowHpDamageMult = 1.6f;

        [Header("Parlayan Gözler")]
        public float lightRadiusMult = 2f;
        [Tooltip("Şişe gölgesi bu kadar erken (s)")] public float telegraphEarly = 0.4f;
        public float enemySightMult = 1.5f;

        [Header("Kambur")]
        public Vector2 hunchHitbox = new Vector2(10f, 10f);
        [Tooltip("Kambur geçidi yüksekliği (px)")] public float hunchPassageHeight = 12f;
        public float overheadDamageMult = 0.3f;

        [Header("Altın Mıknatısı")]
        public float magnetRadius = 96f;
        public float magnetSpeed = 180f;
        public float orbDropChance = 0.45f;
        [Tooltip("Düşman mermisi dönüş hızı (°/s)")] public float projectileHoming = 25f;

        [Header("Titreme")]
        [Tooltip("Nişan sapması ± derece")] public float aimJitterDeg = 12f;
        public float idleHopDelay = 1.5f;
        public float idleHopHeight = 24f;
    }

    /// <summary>A "Zoraki Aile Yadigarı": buff + debuff + visual mark, granted by the wheel (design §5).</summary>
    [CreateAssetMenu(fileName = "Heirloom", menuName = "İstenmeyen Miras/Heirloom")]
    public class HeirloomDefinition : ScriptableObject
    {
        [Tooltip("Sabit kimlik, ör. dedenin_inadi")] public string id = "";
        public string displayName = "";
        [TextArea] public string buffText = "";
        [TextArea] public string debuffText = "";
        [Tooltip("≤ 90 karakter")] [TextArea] public string tooltip = "";
        [Tooltip("Bu sebeplerle ölünce çarkta ağırlığı artar")] public DeathCause[] linkedCauses = Array.Empty<DeathCause>();
        public HeirloomModifiers modifiers = HeirloomModifiers.Identity;
        public HeirloomBehaviour behaviourFlags = HeirloomBehaviour.None;
        [Tooltip("Davranış sayıları; yalnız ilgili bayrak açıksa okunur")] public HeirloomParams parameters = new HeirloomParams();
        [Tooltip("Dede'nin Ocak'taki repliği")] public DialogueLine dedeBark = new DialogueLine(Speaker.Dede, "");
        [Tooltip("Tekrar verilmez")] public bool unique = true;

        [Header("Görsel")]
        public Sprite iconSprite;
        public Sprite markOverlaySprite;
        public AnimationClip markOverlayClip;
        public Sprite cardArt;

        /// <summary>True when dying by <paramref name="cause"/> makes this heirloom a linked (heavier) wheel slice.</summary>
        public bool IsLinkedTo(DeathCause cause)
        {
            if (linkedCauses == null) return false;
            for (int i = 0; i < linkedCauses.Length; i++)
                if (linkedCauses[i] == cause) return true;
            return false;
        }

        /// <summary>True when every flag in <paramref name="flag"/> is set.</summary>
        public bool Has(HeirloomBehaviour flag) => (behaviourFlags & flag) == flag && flag != HeirloomBehaviour.None;
    }
}

using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Torun's movement and combat tuning (design §3). Distances in px (16 px = 1 unit), times in seconds.</summary>
    [CreateAssetMenu(fileName = "PlayerTuning", menuName = "İstenmeyen Miras/Player Tuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Can")]
        [Range(20, 300)] public float hpBase = 100f;
        [Tooltip("Can yenilenmesi /s")] [Range(0, 10)] public float hpRegen = 1.5f;
        [Tooltip("Hasar sonrası dokunulmazlık (s)")] [Range(0.1f, 2f)] public float invuln = 0.8f;

        [Header("Hareket (px/s, px/s²)")]
        [Range(60, 260)] public float speedBase = 140f;
        [Range(400, 4000)] public float accelGround = 1800f;
        [Range(200, 4000)] public float accelAir = 1100f;
        [Range(400, 2500)] public float gravity = 1100f;
        [Tooltip("Düşüş yerçekimi çarpanı")] [Range(1, 3)] public float fallGravMult = 1.6f;
        [Range(200, 900)] public float maxFall = 520f;

        [Header("Zıplama")]
        [Tooltip("Tam basılı zıplama yüksekliği (px)")] [Range(30, 120)] public float jumpHeight = 66f;
        [Tooltip("Tuş bırakılınca dikey hız çarpanı")] [Range(0.1f, 1f)] public float jumpCut = 0.45f;
        [Range(0, 0.3f)] public float coyote = 0.10f;
        [Range(0, 0.3f)] public float jumpBuffer = 0.12f;
        [Range(0, 300)] public float wallSlide = 70f;
        [Tooltip("Wall jump dikey hızı = bu × jumpV")] public float wallJumpUp = 0.95f;
        public float wallJumpPush = 170f;
        public float wallJumpLock = 0.16f;

        [Header("Ters C (yakın dövüş)")]
        public float meleeDmg = 22f;
        public float meleeRange = 34f;
        [Tooltip("Yarım açı (derece), ±")] public float meleeArc = 75f;
        public float meleeCooldown = 0.34f;
        public float meleeKnock = 230f;

        [Header("Büyü mermisi")]
        public float boltDmg = 12f;
        public float boltSpeed = 320f;
        public float boltCooldown = 0.28f;

        [Header("Mana")]
        public float manaMax = 100f;
        public float manaCost = 25f;
        [Tooltip("/s")] public float manaRegen = 15f;

        [Header("Diğer")]
        [Tooltip("Hitbox (px)")] public Vector2 hitboxSize = new Vector2(10f, 14f);
        [Tooltip("Küre toplama yarıçapı (px)")] public float orbPickupRadius = 10f;

        // ---- Dinamik Akış Tier 1 (design/gdd/dynamic-flow.md §3.2-3.5, §7) ----

        [Header("Sıyrılma (roll, A1)")]
        [Tooltip("Roll mesafesi (px), hız çarpanı 1'de")] [Range(48, 90)] public float rollDistance = 64f;
        [Tooltip("Roll süresi (s)")] [Range(0.15f, 0.30f)] public float rollDuration = 0.22f;
        [Tooltip("i-frame başlangıcı, roll başından (s)")] [Range(0f, 0.06f)] public float rollIFrameStart = 0.02f;
        [Tooltip("i-frame süresi (s)")] [Range(0.08f, 0.20f)] public float rollIFrameDur = 0.16f;
        [Tooltip("Bekleme (s); roll BİTİNCE başlar")] [Range(0.35f, 1f)] public float rollCooldown = 0.55f;
        [Tooltip("İadelerle inilebilecek en kısa toplam bekleme (s)")] [Range(0.15f, 0.4f)] public float rollCdMin = 0.25f;
        [Tooltip("Mesafe hız çarpanı tabanı: yavaşlatan yadigar roll'u öldürmez")] [Range(0.5f, 1f)] public float rollDistFloor = 0.7f;
        [Tooltip("Roll bitişinde yatay hız = roll hızı × bu")] [Range(0f, 1f)] public float rollExitSpeedMult = 0.6f;
        [Tooltip("Mükemmel sıyrılma mana ödülü")] [Range(0f, 30f)] public float perfectDodgeMana = 15f;
        [Tooltip("Mükemmel sıyrılma bekleme iadesi (s)")] [Range(0f, 0.5f)] public float perfectDodgeCdRefund = 0.30f;
        [Tooltip("Mükemmel sıyrılma iç beklemesi, küresel (s)")] [Range(0.3f, 1f)] public float perfectDodgeICD = 0.6f;
        [Tooltip("Mükemmel sıyrılma hit-stop'u (s)")] [Range(0f, 0.08f)] public float hitStopPerfectDodge = 0.04f;

        [Header("Tampon (A2)")]
        [Tooltip("Ters C tamponu, gerçek zaman (s)")] [Range(0f, 0.2f)] public float meleeBuffer = 0.12f;
        [Tooltip("Roll tamponu, gerçek zaman (s)")] [Range(0f, 0.2f)] public float rollBuffer = 0.12f;
        [Tooltip("Ters C'den sonra roll'un en erken başlayabileceği an (s)")] [Range(0.04f, 0.15f)] public float meleeCancelFrom = 0.08f;
        [Tooltip("Roll başından sonra tamponlu zıplamanın roll'u kesebileceği an (s)")] [Range(0.04f, 0.15f)] public float rollJumpCancelFrom = 0.10f;
        [Tooltip("Tampon/hit-stop/sarsıntı için tek karede sayılan en büyük gerçek süre (s)")] [Range(0.02f, 0.25f)] public float maxRealDelta = 0.1f;

        [Header("Hit-stop (A3, s)")]
        [Tooltip("Ters C isabeti (küçük düşman)")] [Range(0f, 0.08f)] public float hitStopMelee = 0.04f;
        [Tooltip("Yüklü vuruş / bitirici")] [Range(0f, 0.12f)] public float hitStopHeavy = 0.07f;
        [Tooltip("Boss isabeti")] [Range(0f, 0.08f)] public float hitStopBoss = 0.05f;
        [Tooltip("Küçük düşman ölümü (eklenir, üst sınıra tabi)")] [Range(0f, 0.05f)] public float hitStopKill = 0.03f;
        [Tooltip("Torun hasar alır")] [Range(0f, 0.1f)] public float hitStopHurt = 0.06f;
        [Tooltip("Toplam hit-stop üst sınırı")] [Range(0.06f, 0.2f)] public float hitStopCap = 0.12f;

        [Header("Sarsıntı (A3, px / s)")]
        [Range(0f, 4f)] public float shakeMeleePx = 1f;
        [Range(0f, 0.3f)] public float shakeMeleeDur = 0.06f;
        [Range(0f, 4f)] public float shakeHeavyPx = 2f;
        [Range(0f, 0.3f)] public float shakeHeavyDur = 0.10f;
        [Range(0f, 4f)] public float shakeBossPx = 1f;
        [Range(0f, 0.3f)] public float shakeBossDur = 0.06f;
        [Range(0f, 4f)] public float shakeKillPx = 1f;
        [Tooltip("GDD'de süre yok; tasarımcı onaylı 0.06")] [Range(0f, 0.3f)] public float shakeKillDur = 0.06f;
        [Range(0f, 4f)] public float shakeHurtPx = 2f;
        [Range(0f, 0.3f)] public float shakeHurtDur = 0.12f;
        [Range(0f, 4f)] public float shakeSlamPx = 3f;
        [Range(0f, 0.3f)] public float shakeSlamDur = 0.20f;
        [Tooltip("Desen adımı (s): her adımda sabit tablodaki bir sonraki yön")] [Range(0.016f, 0.1f)] public float shakeStep = 0.033f;

        [Header("Öldürme ivmesi (A4)")]
        [Tooltip("Küçük düşman öldürünce doğrudan mana")] [Range(0f, 15f)] public float killManaRefund = 8f;
        [Tooltip("Boss zırhı kırılınca doğrudan mana")] [Range(0f, 40f)] public float armorBreakMana = 25f;
        [Tooltip("Öldürme başına roll bekleme iadesi (s)")] [Range(0f, 0.4f)] public float killRollCdRefund = 0.25f;

        [Header("Görsel")]
        [Tooltip("Roll klibi yoksa yer tutucu dikey basıklık")] [Range(0.4f, 1f)] public float rollPlaceholderSquash = 0.7f;
        public AnimationClip rollClip;

        [Header("Efektler (Art/Sprites/Fx)")]
        public AnimationClip meleeFxClip;
        public AnimationClip tongueFxClip;
        [Tooltip("Dil klibinin en uzun karesinin boyu (px); dil bu boya göre esnetilir")] public float tongueFxLengthPx;
        public Sprite boltSprite;
        public AnimationClip boltHitFxClip;
        public AnimationClip healFxClip;
        public AnimationClip idleClip;
        public AnimationClip runClip;
        public AnimationClip jumpClip;
        public AnimationClip fallClip;
        public AnimationClip wallSlideClip;
        public AnimationClip meleeClip;
        public AnimationClip castClip;
        public AnimationClip hurtClip;
        public AnimationClip deathClip;
        public Sprite skeletonSprite;
    }
}

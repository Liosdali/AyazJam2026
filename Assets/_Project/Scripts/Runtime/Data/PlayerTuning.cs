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

        [Header("Görsel")]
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

using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Timing for one state of an enemy state machine (design §7.2).</summary>
    [Serializable]
    public class StateTiming
    {
        public string name = "";
        [Tooltip("Süre (s); aralık için min/max kullan")] public float duration = 0f;
        public float durationMax = 0f;
        [Tooltip("Hız (px/s)")] public float speed = 0f;
        [Tooltip("Menzil / mesafe (px)")] public float range = 0f;
    }

    /// <summary>What an enemy leaves behind when it dies.</summary>
    [Serializable]
    public class OnDeathEffect
    {
        [Tooltip("Ölünce doğan düşman (ör. jam_blob)")] public EnemyDefinition spawnEnemy;
        public int spawnCount = 0;
        [Tooltip("Doğan düşmanların yana fırlama hızı (px/s)")] public float spawnLaunchSpeed = 0f;
        public HazardDefinition hazard;
        [Tooltip("Tehlike boyutu (px)")] public float hazardSize = 0f;
        [Tooltip("Tehlike ömrü (s)")] public float hazardLifetime = 0f;
        [Tooltip("RunRules küre şanslarıyla küre düşürür")] public bool dropsOrbs = true;
    }

    /// <summary>Which enemy behaviour class runs a definition (Gameplay/Enemies.cs). Auto picks by id.</summary>
    public enum EnemyBehaviour { Auto, Bomber, Dasher, Hopper, Follower, Flyer, Walker, Shooter }

    /// <summary>A small enemy (design §7.2). All values are read from this asset; nothing is hard-coded in behaviour code.</summary>
    [CreateAssetMenu(fileName = "Enemy", menuName = "İstenmeyen Miras/Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        public string id = "";
        public string displayName = "";
        public float hp = 10f;
        [Tooltip("Boyut (px)")] public Vector2 size = new Vector2(16f, 16f);
        public float patrolSpeed = 0f;
        public float chaseSpeed = 0f;
        [Tooltip("Yatay görüş (px)")] public float sightX = 0f;
        [Tooltip("Dikey görüş (px)")] public float sightY = 0f;
        public float damage = 0f;
        [Tooltip("x / y (px/s), y negatif = yukarı")] public Vector2 knockback = Vector2.zero;
        public DeathCause deathCause = DeathCause.Crush;
        public StateTiming[] states = Array.Empty<StateTiming>();
        public OnDeathEffect onDeath = new OnDeathEffect();
        public MicroEffectDefinition[] microEffects = Array.Empty<MicroEffectDefinition>();

        [Header("Görsel")]
        public AnimationClip idleClip;
        public AnimationClip moveClip;
        public AnimationClip windupClip;
        public AnimationClip attackClip;
        public AnimationClip hurtClip;
        public AnimationClip deathClip;
        public Sprite telegraphSprite;
        [Tooltip("Saldırı efekti: atıcının mermi çarpması, atılganın atılış anı.")] public AnimationClip attackFxClip;
        [Tooltip("Ölüm efekti (ölümde bir kez oynar).")] public AnimationClip deathFxClip;
        [Tooltip("Atıcının mermisi (yoksa yer tutucu top).")] public Sprite projectileSprite;
        [Tooltip("Çizim ölçeği (1 = sanat dosyasının boyu). Çarpışma kutusu size ile ayrı ayarlanır.")]
        [Range(0.2f, 2f)] public float visualScale = 1f;
        [Tooltip("Sprite renk çarpanı (aynı sanatı paylaşan düşmanları ayırır).")]
        public Color tint = Color.white;
        [Tooltip("Davranış. Auto = id'ye göre (Kiler düşmanları).")]
        public EnemyBehaviour behaviour = EnemyBehaviour.Auto;

        /// <summary>Returns the state timing with the given name, or null.</summary>
        public StateTiming GetState(string stateName)
        {
            if (states == null) return null;
            foreach (var s in states)
                if (s != null && s.name == stateName) return s;
            return null;
        }
    }
}

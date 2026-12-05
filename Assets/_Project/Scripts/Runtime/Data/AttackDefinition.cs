using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>How a boss performs an attack: arcing projectiles, a jump slam with ground waves, a cone, or closing side walls.</summary>
    public enum AttackPattern { Auto, Throw, Slam, Spray, Vapour }

    /// <summary>One boss attack (design §7.4).</summary>
    [CreateAssetMenu(fileName = "Attack", menuName = "İstenmeyen Miras/Attack")]
    public class AttackDefinition : ScriptableObject
    {
        public string id = "";
        [Tooltip("Boss'un bu saldırıyı nasıl yaptığı. Auto = id'ye göre (Büyük Fermente).")]
        public AttackPattern pattern = AttackPattern.Auto;
        [Tooltip("Hangi fazlarda kullanılır (1, 2)")] public int[] phases = { 1 };
        [Tooltip("Telegraf süresi (s)")] public float telegraph = 0f;
        [Tooltip("Telegrafın son kısmında hedef kilitlenir (s)")] public float telegraphLock = 0f;
        public float damage = 0f;
        public float cooldown = 0f;
        [Tooltip("Yarıçap (px)")] public float radius = 0f;
        [Tooltip("Koni yarım açısı (derece), ±")] public float coneAngle = 0f;
        [Tooltip("Menzil (px)")] public float range = 0f;
        public int projectileCount = 0;
        [Tooltip("Dağılım (px)")] public float spread = 0f;
        public float projectileSpeed = 0f;
        public HazardDefinition hazardSpawn;
        public float hazardSize = 0f;
        public float hazardLifetime = 0f;
        [Tooltip("İkincil etki hasarı (ör. zemin dalgası)")] public float secondaryDamage = 0f;
        public float secondarySpeed = 0f;
        public float secondaryHeight = 0f;
        public DeathCause deathCause = DeathCause.Crush;

        [Header("Görsel")]
        public Sprite telegraphSprite;
        public AnimationClip attackClip;
        public Sprite projectileSprite;
        public AnimationClip vfxClip;

        /// <summary>True when this attack is usable in the given phase.</summary>
        public bool UsableInPhase(int phase) => phases != null && Array.IndexOf(phases, phase) >= 0;
    }
}

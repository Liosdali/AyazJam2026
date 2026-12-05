using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>A floor boss: enemy fields plus armor, phases and attacks (design §7.4).</summary>
    [CreateAssetMenu(fileName = "Boss", menuName = "İstenmeyen Miras/Boss")]
    public class BossDefinition : EnemyDefinition
    {
        [Header("Zırh")]
        public float armor = 180f;
        [Tooltip("Zırh varken hp'ye geçen hasar oranı")] public float armorDamageTaken = 0.2f;
        [Tooltip("Mermi zırha bu çarpanla")] public float armorBoltMult = 0.5f;
        public float staggerDuration = 2.0f;

        [Header("Fazlar")]
        [Tooltip("hp oranı bu değere inince faz 2")] public float phaseThreshold = 0.5f;
        public float phase2CooldownMult = 0.8f;
        public float transitionInvuln = 1.5f;
        [Tooltip("Ölümden sonra silikleşip kaybolma süresi (s)")] public float defeatFadeSeconds = 1.2f;
        public int transitionHealOrbs = 2;
        public int transitionManaOrbs = 2;
        public AttackDefinition[] attacks = Array.Empty<AttackDefinition>();

        [Header("Boss görsel")]
        public AnimationClip armoredClip;
        public AnimationClip brokenClip;
        public AnimationClip lidOpenClip;
        public AnimationClip defeatClip;
        [Tooltip("Zırh kırılınca bir kez oynar.")] public AnimationClip armorBreakFxClip;
    }
}

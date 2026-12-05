using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>An environmental hazard: puddle, sticky floor, bottle shelf, poison cloud (design §7.3). Multipliers of 1 = no effect.</summary>
    [CreateAssetMenu(fileName = "Hazard", menuName = "İstenmeyen Miras/Hazard")]
    public class HazardDefinition : ScriptableObject
    {
        public string id = "";
        [Tooltip("Vuruş başına hasar (0 = hasar yok)")] public float damage = 0f;
        [Tooltip("Hasar aralığı (s); 0 = tek seferlik")] public float tickInterval = 0f;
        [Tooltip("Yarıçap (px)")] public float radius = 0f;
        [Tooltip("Dikdörtgen alan (px)")] public Vector2 size = Vector2.zero;
        [Tooltip("Ömür (s); 0 = kalıcı")] public float lifetime = 0f;

        [Header("Zemin etkisi (tabanlara tabi)")]
        public float accelMult = 1f;
        public float decelMult = 1f;
        public float speedCapMult = 1f;
        public float speedMult = 1f;
        public float jumpMult = 1f;
        [Tooltip("Üstünde durana uygulanan sürükleme hızı (px/s); yönü zonun yönü (bant)")] public float pushSpeed = 0f;

        [Header("Tetik")]
        [Tooltip("Oyuncu bu yatay mesafedeyken çalışır (px)")] public float triggerRange = 0f;
        public float intervalMin = 0f;
        public float intervalMax = 0f;
        [Tooltip("Telegraf süresi (s)")] public float telegraph = 0f;
        [Tooltip("Çarpmadan sonra bırakılan tehlike (ör. zehir bulutu)")] public HazardDefinition spawnsOnImpact;
        public DeathCause deathCause = DeathCause.Crush;

        [Header("Görsel")]
        public Sprite sprite;
        public Sprite telegraphSprite;
        public AnimationClip activeClip;
    }
}

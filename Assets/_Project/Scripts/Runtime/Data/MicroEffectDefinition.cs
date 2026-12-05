using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>A short status effect applied by İksirli Fare bites (design §7.2). Passes through the fairness floors.</summary>
    [CreateAssetMenu(fileName = "MicroEffect", menuName = "İstenmeyen Miras/Micro Effect")]
    public class MicroEffectDefinition : ScriptableObject
    {
        public string id = "";
        public float duration = 3f;
        public float speedMult = 1f;
        public float scale = 1f;
        public float damageMult = 1f;
        [Tooltip("Hitbox (px); 0 = değişmez")] public Vector2 hitboxSize = Vector2.zero;

        [Header("Görsel")]
        public Sprite iconSprite;
        public Color tintColor = Color.white;
    }
}

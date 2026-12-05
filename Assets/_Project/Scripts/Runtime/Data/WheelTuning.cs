using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Vasiyet Ruleti tuning (design §4.2).</summary>
    [CreateAssetMenu(fileName = "WheelTuning", menuName = "İstenmeyen Miras/Wheel Tuning")]
    public class WheelTuning : ScriptableObject
    {
        [Tooltip("En fazla dilim; gerçek sayı min(bu, sahip olunmayan)")] public int sliceCount = 6;
        [Tooltip("Ölüm sebebine bağlı yadigarın ağırlığı")] public float linkedWeight = 3f;
        public float unlinkedWeight = 1f;
        [Tooltip("Dönme süresi (s), ease-out")] public float spinDuration = 3.6f;
        [Tooltip("Tam tur sayısı")] public int turns = 4;
        [Tooltip("İğne sapması, dilim cinsinden ±")] [Range(0f, 0.49f)] public float jitter = 0.3f;
        [Tooltip("Tıklayınca kalan süre (s); sonuç değişmez")] public float fastForwardDuration = 0.5f;
        [Tooltip("Çark durduktan sonra karta geçmeden bekleme (s) (dynamic-flow §3.11)")] public float settleDuration = 0.7f;

        [Header("Görsel / ses")]
        public Sprite wheelSprite;
        public Sprite pointerSprite;
        public Color[] sliceColors = new Color[0];
        public AudioClip tickClip;
    }
}

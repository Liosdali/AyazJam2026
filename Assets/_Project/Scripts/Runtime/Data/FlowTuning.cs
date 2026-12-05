using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Death-flow pacing and feel accessibility values (design/gdd/dynamic-flow.md §3.11, §7).</summary>
    [CreateAssetMenu(menuName = "İstenmeyen Miras/Flow Tuning", fileName = "FlowTuning")]
    public sealed class FlowTuning : ScriptableObject
    {
        [Header("Ölüm akışı (B1)")]
        [Tooltip("Daktilo hızı, karakter/sn. 0 = anında.")]
        [Range(0f, 200f)] public float revealCharsPerSecond = 60f;
        [Tooltip("Basılı tutunca / görülmüş satırda daktilo hız çarpanı.")]
        [Range(1f, 5f)] public float deathTextSpeedMult = 3f;
        [Tooltip("Görülmüş balonları atlamak için basılı tutma süresi (s).")]
        [Range(0.3f, 1f)] public float holdToSkip = 0.5f;
        [Tooltip("İlk çarktan sonraki çarkların dönüş süresi çarpanı (sonuç aynı).")]
        [Range(0.2f, 1f)] public float wheelSpinMult = 0.4f;
        [Tooltip("UI için tek karede sayılan en büyük süre (odak kaybı sonrası dev kareyi keser).")]
        [Range(0.02f, 0.25f)] public float maxUiDelta = 0.1f;

        [Header("Erişilebilirlik")]
        [Tooltip("Ekran sarsıntısı çarpanı. 0 = sarsıntı yok.")]
        [Range(0f, 1f)] public float screenShakeScale = 1f;
    }
}

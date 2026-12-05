using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>The witch's notes shown on the death screen and the wheel card (design §4.3, §10).</summary>
    [CreateAssetMenu(fileName = "WitchNotes", menuName = "İstenmeyen Miras/Witch Notes")]
    public class WitchNotes : ScriptableObject
    {
        [Tooltip("İlk ölüm")] public DialogueLine firstDeath = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Kat notları, index 0 = Kat 1 (Kiler).")]
        public DialogueLine[] floorNotes = new DialogueLine[5];
        [Tooltip("Yeni miras eklendiğinde (çark kartında her zaman).")]
        public DialogueLine newHeirloom = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Dede göndermesi (seeded %25).")]
        public DialogueLine dedeRef = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Son hakka kalınca (stones == 1).")]
        public DialogueLine lastStone = new DialogueLine(Speaker.Cadi, "");
        [Tooltip("Son ölüm (stones == 0, Game Over).")]
        public DialogueLine gameOver = new DialogueLine(Speaker.Cadi, "");

        [Header("Görsel")]
        public Sprite noteBackgroundSprite;
        public Sprite sealSprite;

        /// <summary>Returns the note for a 1-based floor index, or null when missing.</summary>
        public DialogueLine GetFloorNote(int floorIndex)
        {
            int i = floorIndex - 1;
            if (floorNotes == null || i < 0 || i >= floorNotes.Length) return null;
            return floorNotes[i];
        }
    }
}

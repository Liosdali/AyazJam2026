using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Holds the run-wide dialogue sets that do not belong to one floor (design §10 DialogueSet list).
    /// Floor death dialogues live on <see cref="FloorDefinition.dedeDialogue"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueLibrary", menuName = "İstenmeyen Miras/Dialogue Library")]
    public class DialogueLibrary : ScriptableObject
    {
        public DialogueSet opening;
        [Tooltip("Son hakka: stones == 1 iken Ocak'ta oynar.")]
        public DialogueSet lastStone;
        [Tooltip("3 veya daha fazla miras: run'da bir kez.")]
        public DialogueSet stackLine;
        public DialogueSet closing;
    }
}

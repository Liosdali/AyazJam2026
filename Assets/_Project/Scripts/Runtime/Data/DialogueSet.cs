using System;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Who speaks a dialogue line.</summary>
    public enum Speaker
    {
        Dede = 0,
        Torun = 1,
        [InspectorName("Cadı")] Cadi = 2,
        [InspectorName("Anlatıcı")] Anlatici = 3,
    }

    /// <summary>One line of dialogue or a witch note. Text over 120 characters is split into bubbles by <see cref="BubbleSplitter"/>.</summary>
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Konuşan karakter.")]
        public Speaker speaker = Speaker.Dede;
        [Tooltip("Metin (story.md'den aynen). 120 karakteri aşarsa iki balona bölünür.")]
        [TextArea(2, 5)] public string text = "";
        [Tooltip("Sahne yönergesi (oynanmaz, yönlendirme notu).")]
        public string stageDirection = "";
        [Tooltip("İşaretliyse ilk görüşte de atlanabilir. Varsayılan kapalı = hikaye satırı: ilk kez yalnız hızlandırılır (dynamic-flow §3.11).")]
        public bool skippableUnseen = false;

        [Header("Görsel")]
        public Sprite portraitSprite;
        public Sprite panelArt;

        /// <summary>Creates an empty line.</summary>
        public DialogueLine() { }

        /// <summary>Creates a line with a speaker and text.</summary>
        public DialogueLine(Speaker speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }

        /// <summary>True when the line has no text.</summary>
        public bool IsEmpty => string.IsNullOrEmpty(text);
    }

    /// <summary>An ordered set of dialogue lines (opening, floor death dialogue, last stone, stack line, closing).</summary>
    [CreateAssetMenu(fileName = "DialogueSet", menuName = "İstenmeyen Miras/Dialogue Set")]
    public class DialogueSet : ScriptableObject
    {
        public string id = "";
        public DialogueLine[] lines = Array.Empty<DialogueLine>();
    }
}

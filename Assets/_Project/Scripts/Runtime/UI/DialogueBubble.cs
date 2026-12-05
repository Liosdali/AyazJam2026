using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>One bubble to show: a speaker line already split to ≤120 characters.</summary>
    public struct Bubble
    {
        public DialogueLine Line;
        public string Text;
        public bool FirstOfLine;
    }

    /// <summary>Parchment speech bubble: portrait slot, speaker name, italic stage direction, text, hint.</summary>
    public sealed class DialogueBubble
    {
        public readonly RectTransform Root;
        private readonly Text _speaker, _body, _hint;
        private readonly Image _portrait;
        private readonly RectTransform _portraitRt;

        /// <summary>Builds a bubble anchored at the bottom of <paramref name="parent"/>.</summary>
        public DialogueBubble(Transform parent, float bottom = 24f, float height = 170f)
        {
            Root = UIKit.Rect(parent, "DialogueBubble", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            Root.pivot = new Vector2(0.5f, 0f); Root.sizeDelta = new Vector2(980f, height); Root.anchoredPosition = new Vector2(0f, bottom);
            UIKit.Parchment(Root);

            _portraitRt = UIKit.Rect(Root, "Portrait", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            _portraitRt.sizeDelta = new Vector2(120f, 120f); _portraitRt.anchoredPosition = new Vector2(80f, 0f);
            _portrait = UIKit.Img(_portraitRt, Color.white);
            _portrait.preserveAspect = true;

            var nameRt = UIKit.Rect(Root, "Speaker", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(160f, -44f), new Vector2(-24f, -8f));
            _speaker = UIKit.Label(nameRt, "", 26, UIColors.Seal, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bodyRt = UIKit.Rect(Root, "Body", Vector2.zero, Vector2.one, new Vector2(160f, 30f), new Vector2(-24f, -48f));
            _body = UIKit.Label(bodyRt, "", 23, UIColors.Ink, TextAnchor.UpperLeft);
            _body.verticalOverflow = VerticalWrapMode.Truncate; _body.lineSpacing = 1.05f;
            _body.supportRichText = true; // the transparent-tail reveal relies on it
            var hintRt = UIKit.Rect(Root, "Hint", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 6f), new Vector2(-24f, 30f));
            _hint = UIKit.Label(hintRt, UIStrings.HintNext, 15, UIColors.InkSoft, TextAnchor.MiddleRight, FontStyle.Italic);
        }

        private DialogueLine _line;
        private string _bodyRich = "";
        private bool _withStage;
        private int _shownVisible = -1;

        /// <summary>Visible (non-tag) characters of the current body, for <see cref="TextReveal"/>. The stage direction is not typed.</summary>
        public int VisibleLength { get; private set; }

        /// <summary>Shows a bubble fully revealed; call <see cref="Reveal"/> afterwards for the typewriter.</summary>
        public void Set(Bubble b, string hint = null)
        {
            var line = b.Line;
            bool narrator = line == null || line.speaker == Speaker.Anlatici;
            _speaker.text = narrator ? "" : UIStrings.SpeakerName(line.speaker);
            _line = line;
            _bodyRich = narrator ? "<i>" + b.Text + "</i>" : b.Text;
            _withStage = b.FirstOfLine;
            VisibleLength = RichReveal.VisibleLength(_bodyRich);
            _shownVisible = -1;
            Reveal(VisibleLength);
            _hint.text = hint ?? UIStrings.HintNext;

            Sprite portrait = line != null ? line.portraitSprite : null;
            _portraitRt.gameObject.SetActive(!narrator);
            if (!narrator)
            {
                _portrait.sprite = portrait != null ? portrait : UIKit.RoundSprite;
                _portrait.color = portrait != null ? Color.white : PortraitColor(line.speaker);
            }
        }

        /// <summary>
        /// Shows the first <paramref name="visible"/> body characters. The full text is always laid out and the tail is
        /// transparent, so words never jump lines (design/gdd/dynamic-flow.md §3.11, engine notes REQUIRED 5).
        /// </summary>
        public void Reveal(int visible)
        {
            if (visible > VisibleLength) visible = VisibleLength;
            if (visible == _shownVisible) return;
            _shownVisible = visible;
            string body = RichReveal.Apply(_bodyRich, visible);
            _body.text = _withStage ? UIKit.WithStage(_line, body) : body;
        }

        private static Color PortraitColor(Speaker s) => s switch
        {
            Speaker.Dede => new Color(0.6f, 0.42f, 0.25f),
            Speaker.Torun => new Color(0.35f, 0.55f, 0.75f),
            Speaker.Cadi => UIColors.Witch,
            _ => Color.gray,
        };

        /// <summary>Splits lines into bubbles with <see cref="BubbleSplitter"/> (words unchanged).</summary>
        public static List<Bubble> Split(IEnumerable<DialogueLine> lines)
        {
            var list = new List<Bubble>();
            if (lines == null) return list;
            foreach (var line in lines)
            {
                if (line == null || line.IsEmpty) continue;
                var parts = BubbleSplitter.Split(line.text);
                for (int i = 0; i < parts.Count; i++)
                    list.Add(new Bubble { Line = line, Text = parts[i], FirstOfLine = i == 0 });
            }
            return list;
        }
    }
}

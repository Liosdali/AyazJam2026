using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Opening scene as text panels (design §9). Plays every line of the opening set except the last one,
    /// which Dede says at the hearth (<see cref="HubOverlay"/>). E / click = next bubble, Esc = skip all.
    /// </summary>
    public sealed class OpeningScreen : UIScreen
    {
        private readonly Image _art;
        private readonly DialogueBubble _bubble;
        private readonly Text _narration;
        private readonly RectTransform _narrationBox;
        private List<Bubble> _bubbles = new List<Bubble>();
        private int _index;

        public OpeningScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "OpeningScreen");
            UIKit.Img(Root, UIColors.Night, null, true);
            var artRt = UIKit.Rect(Root, "PanelArt", Vector2.zero, Vector2.one, new Vector2(0f, 200f), Vector2.zero);
            _art = UIKit.Img(artRt, Color.white);
            _art.preserveAspect = true;

            _narrationBox = UIKit.Box(Root, "Narration", new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900f, 220f));
            UIKit.Img(_narrationBox, new Color(0f, 0f, 0f, 0.55f));
            _narration = UIKit.Text(_narrationBox, "Text", "", 26, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Italic, 24f);

            _bubble = new DialogueBubble(Root);
        }

        /// <summary>Opening lines minus the hearth line.</summary>
        public static List<DialogueLine> SceneLines(GameSession s)
        {
            var list = new List<DialogueLine>();
            var set = s.Db.dialogue != null ? s.Db.dialogue.opening : null;
            if (set == null || set.lines == null) return list;
            for (int i = 0; i < set.lines.Length - 1; i++) list.Add(set.lines[i]);
            return list;
        }

        /// <summary>The opening's last line, played at the hearth on the first hub visit.</summary>
        public static DialogueLine HearthLine(GameSession s)
        {
            var set = s.Db.dialogue != null ? s.Db.dialogue.opening : null;
            if (set == null || set.lines == null || set.lines.Length == 0) return null;
            return set.lines[set.lines.Length - 1];
        }

        public override void Show()
        {
            base.Show();
            _bubbles = DialogueBubble.Split(SceneLines(Session));
            _index = 0;
            if (_bubbles.Count == 0) { Session.RequestOpeningDone(); return; }
            Present();
        }

        private void Present()
        {
            var b = _bubbles[_index];
            Sprite art = b.Line != null ? b.Line.panelArt : null;
            // Keep the last panel art until a line brings a new one.
            if (art != null) { _art.sprite = art; _art.color = Color.white; }
            else if (_index == 0) _art.color = Color.clear;

            bool narrator = b.Line == null || b.Line.speaker == Speaker.Anlatici;
            _narrationBox.gameObject.SetActive(narrator);
            _bubble.Root.gameObject.SetActive(!narrator);
            if (narrator) _narration.text = b.Text + "\n\n<size=15>" + UIStrings.HintNext + "</size>";
            else _bubble.Set(b);
        }

        public override void Tick(float dt)
        {
            if (UIInput.SkipPressed()) { Session.RequestOpeningDone(); return; }
            if (UIInput.ConfirmPressed() || UIInput.ClickPressed()) Confirm();
        }

        public override void Confirm()
        {
            _index++;
            if (_index >= _bubbles.Count) Session.RequestOpeningDone();
            else Present();
        }
    }
}

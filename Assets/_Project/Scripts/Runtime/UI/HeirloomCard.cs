using UnityEngine;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>Heirloom card: header, art/icon, name, buff, debuff, tooltip, optional witch note.</summary>
    public sealed class HeirloomCard
    {
        public readonly RectTransform Root;
        private readonly Text _header, _name, _buff, _debuff, _tooltip, _note, _hint;
        private readonly RectTransform _iconSlot, _noteBox;

        public HeirloomCard(Transform parent)
        {
            Root = UIKit.Box(parent, "HeirloomCard", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(640f, 600f));
            UIKit.Parchment(Root);
            _header = Line("Header", 1f, -50f, -12f, 20, UIColors.InkSoft, FontStyle.Italic);
            _iconSlot = UIKit.Box(Root, "Icon", new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(96f, 96f));
            _name = Line("Name", 1f, -205f, -160f, 34, UIColors.Seal, FontStyle.Bold);
            _buff = Block("Buff", -215f, -290f, 20, UIColors.Buff);
            _debuff = Block("Debuff", -295f, -370f, 20, UIColors.DebuffC);
            _tooltip = Block("Tooltip", -375f, -425f, 19, UIColors.InkSoft);
            _tooltip.fontStyle = FontStyle.Italic;

            _noteBox = UIKit.Rect(Root, "WitchNote", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(30f, 50f), new Vector2(-30f, 160f));
            UIKit.Img(_noteBox, new Color(0.99f, 0.95f, 0.85f));
            var seal = UIKit.Box(_noteBox, "Seal", new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(56f, 56f));
            UIKit.Img(seal, UIColors.Seal, UIKit.RoundSprite);
            UIKit.Text(seal, "C", "C", 30, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            var nrt = UIKit.Rect(_noteBox, "Text", Vector2.zero, Vector2.one, new Vector2(80f, 6f), new Vector2(-10f, -6f));
            _note = UIKit.Label(nrt, "", 19, UIColors.Seal, TextAnchor.MiddleLeft, FontStyle.Italic);

            var hrt = UIKit.Rect(Root, "Hint", Vector2.zero, new Vector2(1f, 0f), new Vector2(20f, 10f), new Vector2(-20f, 42f));
            _hint = UIKit.Label(hrt, UIStrings.HintContinue, 18, UIColors.InkSoft, TextAnchor.MiddleRight, FontStyle.Italic);
        }

        private Text Line(string name, float anchorY, float yMin, float yMax, int size, Color c, FontStyle style)
        {
            var rt = UIKit.Rect(Root, name, new Vector2(0f, anchorY), new Vector2(1f, anchorY), new Vector2(30f, yMin), new Vector2(-30f, yMax));
            return UIKit.Label(rt, "", size, c, TextAnchor.MiddleCenter, style);
        }

        private Text Block(string name, float yMax, float yMin, int size, Color c)
        {
            var rt = UIKit.Rect(Root, name, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, yMin), new Vector2(-40f, yMax));
            return UIKit.Label(rt, "", size, c, TextAnchor.MiddleLeft);
        }

        /// <summary>Fills the card. <paramref name="witchNote"/> may be null (no note box).</summary>
        public void Set(HeirloomDefinition h, string header, DialogueLine witchNote, string hint)
        {
            _header.text = header;
            for (int i = _iconSlot.childCount - 1; i >= 0; i--) Object.Destroy(_iconSlot.GetChild(i).gameObject);
            var box = UIKit.Box(_iconSlot, "Img", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            if (h != null && h.cardArt != null) UIKit.Img(box, Color.white, h.cardArt).preserveAspect = true;
            else UIKit.HeirloomIcon(box, h);

            _name.text = h != null ? h.displayName : "";
            _buff.text = h != null ? "<b>" + UIStrings.Buff + "</b>" + h.buffText : "";
            _debuff.text = h != null ? "<b>" + UIStrings.Debuff + "</b>" + h.debuffText : "";
            _tooltip.text = h != null ? h.tooltip : "";
            bool hasNote = witchNote != null && !witchNote.IsEmpty;
            _noteBox.gameObject.SetActive(hasNote);
            if (hasNote) _note.text = witchNote.text;
            _hint.text = hint;
        }
    }
}

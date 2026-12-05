using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>Game over: Torun as a skeleton with a broom, the witch's last note, Yeniden başla / Başlık (design §9).</summary>
    public sealed class GameOverScreen : UIScreen
    {
        private readonly Text _note;
        private readonly Image _skeleton;
        private readonly Button _restart;

        public GameOverScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "GameOverScreen");
            UIKit.Img(Root, new Color(0.07f, 0.05f, 0.09f, 0.96f), null, true);
            var title = UIKit.Rect(Root, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -100f), new Vector2(0f, -30f));
            UIKit.Label(title, UIStrings.GameOverTitle, 46, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);

            var sk = UIKit.Box(Root, "Skeleton", new Vector2(0.28f, 0.5f), new Vector2(0f, 10f), new Vector2(240f, 320f));
            _skeleton = UIKit.Img(sk, Color.white);
            _skeleton.preserveAspect = true;

            var card = UIKit.Box(Root, "Note", new Vector2(0.65f, 0.5f), new Vector2(0f, 30f), new Vector2(560f, 280f));
            UIKit.Parchment(card, new Color(0.99f, 0.95f, 0.85f));
            card.localEulerAngles = new Vector3(0f, 0f, 1.5f);
            var seal = UIKit.Box(card, "Seal", new Vector2(1f, 0f), new Vector2(-56f, 56f), new Vector2(80f, 80f));
            UIKit.Img(seal, UIColors.Seal, UIKit.RoundSprite);
            UIKit.Text(seal, "Mark", "C", 44, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            _note = UIKit.Text(card, "Text", "", 28, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Italic, 36f);

            _restart = UIKit.Button(Root, "Restart", UIStrings.Restart, new Vector2(0.5f, 0f), new Vector2(-170f, 90f), new Vector2(300f, 64f),
                () => Session.RequestRestart());
            UIKit.Button(Root, "Title", UIStrings.ToTitle, new Vector2(0.5f, 0f), new Vector2(170f, 90f), new Vector2(300f, 64f),
                () => Session.RequestTitle());
        }

        public override void Show()
        {
            base.Show();
            var pt = Session.Db.playerTuning;
            Sprite custom = pt != null ? pt.skeletonSprite : null;
            _skeleton.sprite = custom != null ? custom : UIKit.Skeleton;
            var line = Session.LastDeath != null ? Session.LastDeath.WitchNote.Line : null;
            if (line == null || line.IsEmpty) line = Session.Db.witchNotes != null ? Session.Db.witchNotes.gameOver : null;
            _note.text = line != null ? line.text : "";
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_restart.gameObject);
        }
    }

    /// <summary>Slice end (design §7.5): "devamı gelecek", attempt count, stones and owned heirlooms, back to title.</summary>
    public sealed class SliceEndScreen : UIScreen
    {
        private readonly Text _body;
        private readonly RectTransform _icons;
        private readonly Button _back;

        public SliceEndScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "SliceEndScreen");
            UIKit.Img(Root, UIColors.Night, null, true);
            var card = UIKit.Box(Root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(900f, 520f));
            UIKit.Parchment(card);
            var title = UIKit.Rect(card, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(30f, -110f), new Vector2(-30f, -20f));
            UIKit.Label(title, UIStrings.SliceEndTitle, 34, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold);
            var body = UIKit.Rect(card, "Body", Vector2.zero, Vector2.one, new Vector2(50f, 150f), new Vector2(-50f, -120f));
            _body = UIKit.Label(body, "", 22, UIColors.Ink, TextAnchor.UpperCenter);
            _icons = UIKit.Rect(card, "Icons", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(40f, 60f), new Vector2(-40f, 130f));
            var h = _icons.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter; h.spacing = 12f; h.childControlWidth = false; h.childControlHeight = false;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            _back = UIKit.Button(Root, "Back", UIStrings.BackToTitle, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 64f),
                () => Session.RequestTitle());
        }

        public override void Show()
        {
            base.Show();
            var run = Session.Run;
            var rules = Session.Db.runRules;
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(UIStrings.SliceEndAttempt, run.Attempt));
            sb.AppendLine(string.Format(UIStrings.SliceEndStones, run.StonesLeft, rules != null ? rules.maxStones : 5));
            sb.AppendLine();
            sb.AppendLine("<b>" + UIStrings.SliceEndHeirlooms + "</b>");
            foreach (var hd in run.OwnedHeirlooms) if (hd != null) sb.AppendLine(hd.displayName);
            _body.text = sb.ToString();

            for (int i = _icons.childCount - 1; i >= 0; i--) Object.Destroy(_icons.GetChild(i).gameObject);
            foreach (var hd in run.OwnedHeirlooms)
            {
                var rt = UIKit.Box(_icons, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
                UIKit.HeirloomIcon(rt, hd);
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_back.gameObject);
        }
    }
}

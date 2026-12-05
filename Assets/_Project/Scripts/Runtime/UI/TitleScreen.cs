using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>Title: game name, Başla, Çıkış (design §9). Seed is not shown.</summary>
    public sealed class TitleScreen : UIScreen
    {
        private readonly Button _start;

        public TitleScreen(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "TitleScreen");
            UIKit.Img(Root, UIColors.Night, null, true);

            // Crooked tower silhouette on the field, purely decorative.
            var tower = UIKit.Box(Root, "Tower", new Vector2(0.88f, 0f), new Vector2(0f, 250f), new Vector2(150f, 500f));
            UIKit.Img(tower, new Color(0.17f, 0.12f, 0.22f));
            tower.localEulerAngles = new Vector3(0f, 0f, 4f);
            var field = UIKit.Rect(Root, "Field", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 90f));
            UIKit.Img(field, new Color(0.22f, 0.3f, 0.14f));

            // Jam badge (seal portrait) left of the board, "AYAZJAM" under it.
            var badgeArt = session.Db != null ? session.Db.titleBadgeSprite : null;
            if (badgeArt != null)
            {
                var badge = UIKit.Box(Root, "JamBadge", new Vector2(0.125f, 0.5f), new Vector2(0f, 40f), new Vector2(200f, 200f));
                UIKit.Img(badge, Color.white, badgeArt).preserveAspect = true;
                var cap = UIKit.Box(Root, "JamName", new Vector2(0.125f, 0.5f), new Vector2(0f, -90f), new Vector2(240f, 50f));
                var ct = UIKit.Label(cap, UIStrings.JamName, 36, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
                var co = ct.gameObject.AddComponent<Outline>(); co.effectColor = new Color(0.18f, 0.1f, 0.05f); co.effectDistance = new Vector2(2f, -2f);
            }

            // Centred wood board (user's UI art); parchment fallback when the art is missing.
            bool wood = UIKit.WoodPanelSprite != null;
            var card = UIKit.Box(Root, "TitleCard", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(640f, 480f));
            UIKit.WoodPanel(card);
            var title = UIKit.Rect(card, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -150f), new Vector2(-40f, -45f));
            var t = UIKit.Label(title, UIStrings.GameTitle, 64, wood ? UIColors.Parchment : UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold);
            var to = t.gameObject.AddComponent<Outline>(); to.effectColor = wood ? new Color(0.18f, 0.1f, 0.05f) : new Color(0f, 0f, 0f, 0.35f); to.effectDistance = new Vector2(3f, -3f);
            var sub = UIKit.Rect(card, "Subtitle", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -195f), new Vector2(-40f, -150f));
            var st = UIKit.Label(sub, UIStrings.GameSubtitle, 24, wood ? UIColors.ParchmentDark : UIColors.InkSoft, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (wood) { var so = st.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0.18f, 0.1f, 0.05f); }

            _start = UIKit.WoodButton(card, "Start", UIStrings.Start, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(300f, 80f), () => Session.RequestStart());
            UIKit.WoodButton(card, "Quit", UIStrings.Quit, new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(300f, 80f), Application.Quit);
        }

        public override void Show()
        {
            base.Show();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_start.gameObject);
        }

        public override void Confirm() => Session.RequestStart();
    }
}

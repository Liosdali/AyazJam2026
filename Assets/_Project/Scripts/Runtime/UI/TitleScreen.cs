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
            var tower = UIKit.Box(Root, "Tower", new Vector2(0.78f, 0f), new Vector2(0f, 250f), new Vector2(150f, 500f));
            UIKit.Img(tower, new Color(0.17f, 0.12f, 0.22f));
            tower.localEulerAngles = new Vector3(0f, 0f, 4f);
            var field = UIKit.Rect(Root, "Field", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 90f));
            UIKit.Img(field, new Color(0.22f, 0.3f, 0.14f));

            var card = UIKit.Box(Root, "TitleCard", new Vector2(0.38f, 0.5f), new Vector2(0f, 40f), new Vector2(620f, 470f));
            UIKit.Parchment(card);
            var title = UIKit.Rect(card, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -140f), new Vector2(-20f, -30f));
            var t = UIKit.Label(title, UIStrings.GameTitle, 64, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.35f);
            var sub = UIKit.Rect(card, "Subtitle", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -180f), new Vector2(-20f, -135f));
            UIKit.Label(sub, UIStrings.GameSubtitle, 24, UIColors.InkSoft, TextAnchor.MiddleCenter, FontStyle.Italic);

            _start = UIKit.Button(card, "Start", UIStrings.Start, new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(280f, 64f), () => Session.RequestStart());
            UIKit.Button(card, "Quit", UIStrings.Quit, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(280f, 64f), Application.Quit);
        }

        public override void Show()
        {
            base.Show();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_start.gameObject);
        }

        public override void Confirm() => Session.RequestStart();
    }
}

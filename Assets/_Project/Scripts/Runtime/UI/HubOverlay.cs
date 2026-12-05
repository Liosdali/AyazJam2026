using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Hearth overlay (design §4.3, §6, §9). First visit of a run: the opening's last Dede line, the starting
    /// heirloom card, then its Dede bark. After a death: <see cref="DeathOutcome.Dede"/> lines. Non-modal: the
    /// bubble sits at the bottom so Torun can keep walking. E = next, Esc = skip remaining bubbles.
    /// The "E: Kuleye gir" hint is shown by the HUD; the door itself and RequestEnterTower belong to gameplay.
    /// </summary>
    public sealed class HubOverlay : UIScreen
    {
        private struct Step { public bool IsCard; public Bubble Bubble; public HeirloomDefinition Heirloom; }

        private readonly DialogueBubble _bubble;
        private readonly HeirloomCard _card;
        private readonly RectTransform _cardBackdrop;
        private readonly Queue<Step> _steps = new Queue<Step>();
        private DeathOutcome _handledDeath;
        private RunState _introRun;

        /// <summary>True while a bubble or card is on screen.</summary>
        public bool Busy => _steps.Count > 0;

        public HubOverlay(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "HubOverlay");
            _bubble = new DialogueBubble(Root, 20f, 160f);
            _cardBackdrop = UIKit.Fill(Root, "CardBackdrop");
            UIKit.Img(_cardBackdrop, UIColors.Backdrop, null, true);
            _card = new HeirloomCard(_cardBackdrop);
        }

        public override void Show()
        {
            base.Show();
            _steps.Clear();
            var death = Session.LastDeath;
            if (death != null && death != _handledDeath)
            {
                _handledDeath = death;
                if (death.Dede != null) Enqueue(DialogueBubble.Split(death.Dede.Lines));
            }
            else if (Session.Run != _introRun)
            {
                _introRun = Session.Run;
                var hearth = OpeningScreen.HearthLine(Session);
                if (hearth != null) Enqueue(DialogueBubble.Split(new[] { hearth }));
                var starting = Session.Db.runRules != null ? Session.Db.runRules.startingHeirlooms : null;
                if (starting != null)
                    foreach (var h in starting)
                    {
                        if (h == null) continue;
                        _steps.Enqueue(new Step { IsCard = true, Heirloom = h });
                        if (h.dedeBark != null) Enqueue(DialogueBubble.Split(new[] { h.dedeBark }));
                    }
            }
            Present();
        }

        private void Enqueue(List<Bubble> bubbles) { foreach (var b in bubbles) _steps.Enqueue(new Step { Bubble = b }); }

        private void Present()
        {
            bool any = _steps.Count > 0;
            bool card = any && _steps.Peek().IsCard;
            _bubble.Root.gameObject.SetActive(any && !card);
            _cardBackdrop.gameObject.SetActive(card);
            if (!any) return;
            var s = _steps.Peek();
            if (card) _card.Set(s.Heirloom, UIStrings.StartingHeirloomTitle, null, UIStrings.HintAccept);
            else _bubble.Set(s.Bubble);
        }

        public override void Tick(float dt)
        {
            if (!Busy) return;
            if (UIInput.SkipPressed())
            {
                // Esc skips bubbles but never the starting-heirloom card (it must be accepted once).
                while (_steps.Count > 0 && !_steps.Peek().IsCard) _steps.Dequeue();
                Present();
                return;
            }
            if (UIInput.ConfirmPressed()) Confirm();
        }

        public override void Confirm()
        {
            if (_steps.Count > 0) _steps.Dequeue();
            Present();
        }
    }
}

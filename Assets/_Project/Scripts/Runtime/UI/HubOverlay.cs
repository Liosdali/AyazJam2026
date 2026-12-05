using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// Hearth overlay (design §4.3, §6, §9). First visit of a run: the opening's last Dede line, the starting
    /// heirloom card, then its Dede bark. After a death: <see cref="DeathOutcome.Dede"/> lines. Non-modal: the
    /// bubble sits at the bottom so Torun can keep walking.
    /// Death-flow pacing (design/gdd/dynamic-flow.md §3.11): bubbles type at <see cref="FlowTuning.revealCharsPerSecond"/>
    /// (seen lines and held E/LMB/North × <see cref="FlowTuning.deathTextSpeedMult"/>). First-time story lines can only
    /// be revealed, never skipped. Seen (or <see cref="DialogueLine.skippableUnseen"/>) bubbles skip with Esc or by
    /// holding E/LMB/North for <see cref="FlowTuning.holdToSkip"/>; on those, a short E/LMB tap advances on release.
    /// The starting-heirloom card is unchanged: never skipped, accepted with E/Enter/Space.
    /// The "E: Kuleye gir" hint is shown by the HUD; the door itself and RequestEnterTower belong to gameplay.
    /// </summary>
    public sealed class HubOverlay : UIScreen
    {
        private struct Step { public bool IsCard; public Bubble Bubble; public HeirloomDefinition Heirloom; public bool Seen; public bool Skippable; }

        private readonly DialogueBubble _bubble;
        private readonly HeirloomCard _card;
        private readonly RectTransform _cardBackdrop;
        private readonly Queue<Step> _steps = new Queue<Step>();
        private readonly TextReveal _reveal = new TextReveal();
        private readonly HoldGate _hold;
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
            _hold = new HoldGate(session.Flow.holdToSkip);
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

        /// <summary>Seen state is taken when queued, so every bubble of a long line shares its line's status.</summary>
        private void Enqueue(List<Bubble> bubbles)
        {
            foreach (var b in bubbles)
            {
                bool seen = Session.Seen.IsSeen(b.Line);
                _steps.Enqueue(new Step { Bubble = b, Seen = seen, Skippable = LineGate.Skippable(seen, LineGate.IsStory(b.Line)) });
            }
        }

        private void Present()
        {
            bool any = _steps.Count > 0;
            bool card = any && _steps.Peek().IsCard;
            _bubble.Root.gameObject.SetActive(any && !card);
            _cardBackdrop.gameObject.SetActive(card);
            _hold.Reset(); // a key still held from the previous step must be released first (engine notes REQUIRED 4)
            if (!any) return;
            var s = _steps.Peek();
            if (card) { _card.Set(s.Heirloom, UIStrings.StartingHeirloomTitle, null, UIStrings.HintAccept); return; }

            _bubble.Set(s.Bubble);
            var flow = Session.Flow;
            _reveal.Start(_bubble.VisibleLength, WheelPacing.RevealCps(flow.revealCharsPerSecond, s.Seen, flow.deathTextSpeedMult));
            _bubble.Reveal(_reveal.Visible);
            Session.Seen.MarkSeen(s.Bubble.Line); // marked when it starts showing (sketch §1.8)
        }

        public override void Tick(float dt)
        {
            if (!Busy) return;
            var flow = Session.Flow;
            dt = WheelPacing.ClampUiDelta(dt, flow.maxUiDelta);
            var s = _steps.Peek();
            if (s.IsCard)
            {
                if (UIInput.ConfirmPressed()) Confirm();
                return;
            }

            bool held = UIInput.ConfirmHeld();
            bool holdFired = _hold.Tick(held, dt);
            // Skippable bubbles act on E/LMB release (a tap) so a hold can still become a skip; story bubbles act on press.
            bool confirm = UIInput.AdvancePressed() || (s.Skippable ? _hold.Tapped : UIInput.HoldKeyPressed());
            var cmd = BubbleAdvance.Decide(_reveal.Complete, s.Skippable, confirm, UIInput.SkipPressed(), holdFired);
            switch (cmd)
            {
                case BubbleCommand.RevealAll:
                    _reveal.CompleteNow();
                    break;
                case BubbleCommand.Advance:
                    Confirm();
                    return;
                case BubbleCommand.SkipSeen:
                    // Passes consecutive skippable bubbles; stops at the first unseen story bubble or the card.
                    while (_steps.Count > 0 && !_steps.Peek().IsCard && _steps.Peek().Skippable) _steps.Dequeue();
                    Present();
                    return;
                default:
                    _reveal.Tick(dt, held ? flow.deathTextSpeedMult : 1f);
                    break;
            }
            _bubble.Reveal(_reveal.Visible);
        }

        public override void Confirm()
        {
            if (_steps.Count > 0) _steps.Dequeue();
            Present();
        }
    }
}

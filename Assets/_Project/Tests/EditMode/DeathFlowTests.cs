using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>B1 death-flow pacing, pure logic (design/gdd/dynamic-flow.md §3.11, AC 13; sketch §5).</summary>
    public class DeathFlowTests
    {
        private TestData _data;
        private FlowTuning _flow;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _flow = _data.Create<FlowTuning>();
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        // ---- LineGate

        [Test]
        public void Skippable_SeenOrNotStory()
        {
            Assert.IsFalse(LineGate.Skippable(false, true), "unseen story line");
            Assert.IsTrue(LineGate.Skippable(true, true), "seen story line");
            Assert.IsTrue(LineGate.Skippable(false, false), "unseen non-story line");
            Assert.IsTrue(LineGate.Skippable(true, false), "seen non-story line");
        }

        [Test]
        public void IsStory_DefaultLine_IsStory_FlaggedLine_IsNot()
        {
            var story = new DialogueLine(Speaker.Dede, "a");
            var extra = new DialogueLine(Speaker.Dede, "b") { skippableUnseen = true };
            Assert.IsTrue(LineGate.IsStory(story));
            Assert.IsFalse(LineGate.IsStory(extra));
            Assert.IsFalse(LineGate.IsStory(null));
        }

        // ---- BubbleAdvance

        [Test]
        public void StoryUnseen_SkipDoesNotAdvance_OnlyReveals()
        {
            Assert.AreEqual(BubbleCommand.RevealAll, BubbleAdvance.Decide(false, false, false, true, false), "Esc mid-reveal");
            Assert.AreEqual(BubbleCommand.RevealAll, BubbleAdvance.Decide(false, false, false, false, true), "hold mid-reveal");
            Assert.AreEqual(BubbleCommand.None, BubbleAdvance.Decide(true, false, false, true, false), "Esc after reveal");
            Assert.AreEqual(BubbleCommand.None, BubbleAdvance.Decide(true, false, false, false, true), "hold after reveal");
        }

        [Test]
        public void StoryUnseen_Confirm_RevealsThenAdvances()
        {
            Assert.AreEqual(BubbleCommand.RevealAll, BubbleAdvance.Decide(false, false, true, false, false));
            Assert.AreEqual(BubbleCommand.Advance, BubbleAdvance.Decide(true, false, true, false, false));
        }

        [Test]
        public void SeenLine_SkipAdvances()
        {
            Assert.AreEqual(BubbleCommand.SkipSeen, BubbleAdvance.Decide(true, true, false, true, false), "Esc");
            Assert.AreEqual(BubbleCommand.SkipSeen, BubbleAdvance.Decide(false, true, false, true, false), "Esc mid-reveal: one key");
            Assert.AreEqual(BubbleCommand.SkipSeen, BubbleAdvance.Decide(false, true, false, false, true), "hold");
        }

        [Test]
        public void NoInput_IsNone()
        {
            Assert.AreEqual(BubbleCommand.None, BubbleAdvance.Decide(false, true, false, false, false));
            Assert.AreEqual(BubbleCommand.None, BubbleAdvance.Decide(true, false, false, false, false));
        }

        // ---- SeenLog + GameSession

        [Test]
        public void MarkSeen_AtStart_PersistsAcrossNewRun()
        {
            var config = _data.Config();
            var floor = config.Floors[0];
            var db = _data.Create<GameDatabase>();
            db.runRules = config.Rules; db.wheelTuning = config.Wheel; db.witchNotes = config.WitchNotes;
            db.dialogue = config.Dialogue; db.floors = new[] { floor }; db.playerTuning = _data.Create<PlayerTuning>();
            db.flowTuning = _flow;
            var session = new GameSession(db);
            var line = floor.dedeDialogue.lines[0];
            var seen = session.Seen;

            seen.MarkSeen(line);
            seen.MarkWheelShown();
            session.RequestRestart();

            Assert.AreSame(seen, session.Seen);
            Assert.IsTrue(session.Seen.IsSeen(line));
            Assert.AreEqual(1, session.Seen.WheelSpinsShown);
            Assert.IsFalse(session.Seen.IsSeen(new DialogueLine(line.speaker, line.text)), "keyed by reference");
            Assert.AreSame(_flow, session.Flow);
        }

        // ---- HoldGate

        [Test]
        public void Hold_FiresOnceAfterHoldSeconds()
        {
            float hold = _flow.holdToSkip, step = hold / 4f;
            var gate = new HoldGate(hold);
            gate.Tick(false, step); // released once: armed

            int fired = 0;
            for (int i = 0; i < 3; i++) if (gate.Tick(true, step)) fired++;
            Assert.AreEqual(0, fired, "before hold time");
            Assert.IsTrue(gate.Tick(true, step + 0.001f), "at hold time");
            for (int i = 0; i < 10; i++) Assert.IsFalse(gate.Tick(true, step), "never twice in one hold");
            Assert.IsFalse(gate.Tapped);
        }

        [Test]
        public void Hold_KeyHeldFromPreviousBubble_DoesNotSkip()
        {
            float hold = _flow.holdToSkip;
            var gate = new HoldGate(hold);
            gate.Tick(false, 0.01f);
            gate.Tick(true, hold / 2f);

            gate.Reset(); // a new bubble appears while the key is still down
            for (int i = 0; i < 10; i++) Assert.IsFalse(gate.Tick(true, hold), "held over from the previous bubble");

            gate.Tick(false, 0.01f);
            Assert.IsFalse(gate.Tapped, "the old press releasing is not a tap");
            gate.Tick(true, hold / 2f);
            Assert.IsTrue(gate.Tick(true, hold / 2f + 0.001f), "a fresh press counts");
        }

        [Test]
        public void Hold_ShortPress_IsTap()
        {
            float hold = _flow.holdToSkip;
            var gate = new HoldGate(hold);
            gate.Tick(false, 0.01f);
            gate.Tick(true, hold / 3f);
            gate.Tick(false, 0.01f);
            Assert.IsTrue(gate.Tapped);
            gate.Tick(false, 0.01f);
            Assert.IsFalse(gate.Tapped, "only on the release tick");
        }

        // ---- TextReveal

        [Test]
        public void TextReveal_CpsZero_IsInstant()
        {
            var r = new TextReveal();
            r.Start(40, 0f);
            Assert.IsTrue(r.Complete);
            Assert.AreEqual(40, r.Visible);
        }

        [Test]
        public void TextReveal_TypesAtCps_AndSpeedMultFaster()
        {
            float cps = _flow.revealCharsPerSecond;
            var r = new TextReveal();
            r.Start(1000, cps);
            r.Tick(0.5f);
            Assert.AreEqual((int)(cps * 0.5f), r.Visible);

            var fast = new TextReveal();
            fast.Start(1000, cps);
            fast.Tick(0.5f, _flow.deathTextSpeedMult);
            Assert.AreEqual((int)(cps * 0.5f * _flow.deathTextSpeedMult), fast.Visible);
        }

        [Test]
        public void TextReveal_CompleteNow_ShowsAll()
        {
            var r = new TextReveal();
            r.Start(25, _flow.revealCharsPerSecond);
            Assert.IsFalse(r.Complete);
            r.CompleteNow();
            Assert.IsTrue(r.Complete);
            Assert.AreEqual(25, r.Visible);
        }

        // ---- WheelPacing

        [Test]
        public void WheelPacing_FirstFull_LaterScaled()
        {
            float baseDur = _data.Create<WheelTuning>().spinDuration, mult = _flow.wheelSpinMult;
            Assert.AreEqual(baseDur, WheelPacing.SpinDuration(baseDur, 0, mult), 1e-5f);
            Assert.AreEqual(baseDur * mult, WheelPacing.SpinDuration(baseDur, 1, mult), 1e-5f);
            Assert.AreEqual(baseDur * mult, WheelPacing.SpinDuration(baseDur, 5, mult), 1e-5f);
        }

        [Test]
        public void WheelPacing_LaterSpin_EndsAtSameRotation()
        {
            var tuning = _data.Create<WheelTuning>();
            var pool = _data.Heirlooms();
            var r = WheelSpinner.Spin(pool, null, DeathCause.Bite, tuning, new SeededRandom(7));
            float later = WheelPacing.SpinDuration(tuning.spinDuration, 1, _flow.wheelSpinMult);
            Assert.AreEqual(r.TotalRotation, r.RotationAt(tuning.spinDuration, tuning.spinDuration), 1e-3f);
            Assert.AreEqual(r.TotalRotation, r.RotationAt(later, later), 1e-3f);
        }

        [Test]
        public void RevealCps_SeenIsFaster()
        {
            float cps = _flow.revealCharsPerSecond;
            Assert.AreEqual(cps, WheelPacing.RevealCps(cps, false, _flow.deathTextSpeedMult), 1e-5f);
            Assert.AreEqual(cps * _flow.deathTextSpeedMult, WheelPacing.RevealCps(cps, true, _flow.deathTextSpeedMult), 1e-5f);
        }

        [Test]
        public void ClampUiDelta_CapsSpikeAndNegative()
        {
            float max = _flow.maxUiDelta;
            Assert.AreEqual(max, WheelPacing.ClampUiDelta(2f, max), 1e-6f);
            Assert.AreEqual(0f, WheelPacing.ClampUiDelta(-1f, max), 1e-6f);
            Assert.AreEqual(max / 2f, WheelPacing.ClampUiDelta(max / 2f, max), 1e-6f);
        }

        // ---- RichReveal (engine notes REQUIRED 5)

        [Test]
        public void RichReveal_VisibleLength_IgnoresTags()
        {
            Assert.AreEqual(5, RichReveal.VisibleLength("<i>hello</i>"));
            Assert.AreEqual(7, RichReveal.VisibleLength("a<size=20>bc</size>d<x>"), "unknown <x> counts as three characters");
        }

        [Test]
        public void RichReveal_HidesTail_KeepsFullTextAndNesting()
        {
            const string rich = "<i>ab</i>cd";
            string partial = RichReveal.Apply(rich, 1);
            Assert.AreEqual("<i>a" + RichReveal.HideOpen + "b" + RichReveal.HideClose + "</i>" + RichReveal.HideOpen + "cd" + RichReveal.HideClose, partial);
            Assert.AreEqual(RichReveal.VisibleLength(rich), RichReveal.VisibleLength(partial), "same laid-out characters");
            Assert.AreEqual(rich, RichReveal.Apply(rich, RichReveal.VisibleLength(rich)), "fully revealed is untouched");
        }
    }
}

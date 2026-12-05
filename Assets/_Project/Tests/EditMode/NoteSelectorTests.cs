using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    public class NoteSelectorTests
    {
        private TestData _data;
        private WitchNotes _notes;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _notes = _data.Config().WitchNotes;
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void StonesZero_BeatsEverything()
        {
            var c = NoteSelector.Select(0, 1, 1, _notes, 1f, new SeededRandom(1));
            Assert.AreEqual(WitchNoteKind.GameOver, c.Kind);
        }

        [Test]
        public void StonesOne_BeatsFirstDeathAndDedeRef()
        {
            var c = NoteSelector.Select(1, 1, 1, _notes, 1f, new SeededRandom(1));
            Assert.AreEqual(WitchNoteKind.LastStone, c.Kind);
            Assert.AreEqual("note:last", c.Line.text);
        }

        [Test]
        public void FirstDeath_BeatsDedeRef()
        {
            var c = NoteSelector.Select(4, 1, 1, _notes, 1f, new SeededRandom(1));
            Assert.AreEqual(WitchNoteKind.FirstDeath, c.Kind);
        }

        [Test]
        public void DedeRefChanceOne_GivesDedeRef()
        {
            var c = NoteSelector.Select(3, 2, 1, _notes, 1f, new SeededRandom(1));
            Assert.AreEqual(WitchNoteKind.DedeRef, c.Kind);
        }

        [Test]
        public void DedeRefChanceZero_GivesFloorNote()
        {
            var c = NoteSelector.Select(3, 2, 1, _notes, 0f, new SeededRandom(1));
            Assert.AreEqual(WitchNoteKind.Floor, c.Kind);
            Assert.AreEqual("note:floor1", c.Line.text);
        }

        [Test]
        public void FloorOverride_IsUsedWhenNotEmpty()
        {
            var over = new DialogueLine(Speaker.Cadi, "override");
            var c = NoteSelector.Select(3, 2, 1, _notes, 0f, new SeededRandom(1), over);
            Assert.AreEqual("override", c.Line.text);
        }

        [Test]
        public void DedeRef_IsAboutTwentyFivePercent()
        {
            var rng = new SeededRandom(31);
            int hits = 0;
            const int n = 10000;
            for (int i = 0; i < n; i++)
                if (NoteSelector.Select(3, 2, 1, _notes, 0.25f, rng).Kind == WitchNoteKind.DedeRef) hits++;
            Assert.AreEqual(0.25, hits / (double)n, 0.02);
        }

        [Test]
        public void RunSequence_FollowsPriority()
        {
            // deaths 1..5: first, (dede|floor), (dede|floor), last stone, game over
            var run = new RunState(_data.Config(seed: 8));
            Assert.AreEqual(WitchNoteKind.FirstDeath, run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero).WitchNote.Kind);
            var k2 = run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero).WitchNote.Kind;
            Assert.That(k2 == WitchNoteKind.DedeRef || k2 == WitchNoteKind.Floor);
            var k3 = run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero).WitchNote.Kind;
            Assert.That(k3 == WitchNoteKind.DedeRef || k3 == WitchNoteKind.Floor);
            Assert.AreEqual(WitchNoteKind.LastStone, run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero).WitchNote.Kind);
            Assert.AreEqual(WitchNoteKind.GameOver, run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero).WitchNote.Kind);
        }
    }
}

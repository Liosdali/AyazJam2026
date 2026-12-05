using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    public class DedeLineSelectorTests
    {
        private TestData _data;
        private DialogueSet _last, _floor, _stack;
        private HeirloomDefinition _heirloom;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _last = _data.Set("last", "dede:last1", "dede:last2");
            _floor = _data.Set("floor", "dede:floor1");
            _stack = _data.Set("stack", "dede:stack");
            _heirloom = _data.Heirlooms()[0];
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void LastStone_ReplacesFloorDialogue()
        {
            var s = DedeLineSelector.Select(1, true, _heirloom, 1, false, 3, _last, _floor, _stack);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.LastStone, DedeBlockKind.HeirloomBark }, s.Blocks);
            Assert.AreEqual("dede:last1", s.Lines[0].text);
        }

        [Test]
        public void FirstDeathOnFloor_PlaysFloorThenBark()
        {
            var s = DedeLineSelector.Select(4, true, _heirloom, 1, false, 3, _last, _floor, _stack);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.FloorDialogue, DedeBlockKind.HeirloomBark }, s.Blocks);
            Assert.AreEqual(_heirloom.dedeBark.text, s.Lines[1].text);
        }

        [Test]
        public void LaterDeathOnFloor_PlaysOnlyBark()
        {
            var s = DedeLineSelector.Select(3, false, _heirloom, 2, false, 3, _last, _floor, _stack);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.HeirloomBark }, s.Blocks);
        }

        [Test]
        public void StackLine_ComesLastWhenThresholdReached()
        {
            var s = DedeLineSelector.Select(2, false, _heirloom, 3, false, 3, _last, _floor, _stack);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.HeirloomBark, DedeBlockKind.StackLine }, s.Blocks);
            Assert.IsTrue(s.PlayedStackLine);
        }

        [Test]
        public void StackLine_NotRepeatedWhenAlreadyPlayed()
        {
            var s = DedeLineSelector.Select(1, false, _heirloom, 4, true, 3, _last, _floor, _stack);
            CollectionAssert.DoesNotContain(s.Blocks, DedeBlockKind.StackLine);
        }

        [Test]
        public void RunSequence_StackLinePlaysExactlyOnce_AndLastStoneOnFourthDeath()
        {
            var run = new RunState(_data.Config(seed: 21));
            var blocks = new List<List<DedeBlockKind>>();
            for (int i = 0; i < 4; i++)
                blocks.Add(run.ResolveDeath(DeathCause.Poison, 1, Vector2.zero).Dede.Blocks);

            CollectionAssert.AreEqual(new[] { DedeBlockKind.FloorDialogue, DedeBlockKind.HeirloomBark }, blocks[0]);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.HeirloomBark }, blocks[1]);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.HeirloomBark, DedeBlockKind.StackLine }, blocks[2]);
            CollectionAssert.AreEqual(new[] { DedeBlockKind.LastStone, DedeBlockKind.HeirloomBark }, blocks[3]);
            Assert.IsTrue(run.StackLinePlayed);
        }
    }
}

using System;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    public class RunStateTests
    {
        private TestData _data;

        [SetUp]
        public void SetUp() => _data = new TestData();

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void NewRun_StartsWithFiveStonesAndStartingHeirloom()
        {
            var run = new RunState(_data.Config());
            Assert.AreEqual(5, run.StonesLeft);
            Assert.AreEqual(1, run.Attempt);
            Assert.AreEqual(1, run.OwnedHeirlooms.Count);
            Assert.AreEqual("dedenin_inadi", run.OwnedHeirlooms[0].id);
        }

        [Test]
        public void FifthDeath_IsGameOverWithLastDeathNote()
        {
            var run = new RunState(_data.Config());
            DeathOutcome last = null;
            for (int i = 0; i < 5; i++) last = run.ResolveDeath(DeathCause.Crush, 1, Vector2.zero);
            Assert.IsTrue(last.IsGameOver);
            Assert.IsTrue(run.IsGameOver);
            Assert.AreEqual(0, last.StonesLeft);
            Assert.AreEqual(WitchNoteKind.GameOver, last.WitchNote.Kind);
            Assert.AreEqual("note:gameover", last.WitchNote.Line.text);
            Assert.IsNull(last.Wheel);
            Assert.IsNull(last.ChosenHeirloom);
        }

        [Test]
        public void DeathsOneToFour_NeverGameOver_AcrossSeedsAndCauses()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var run = new RunState(_data.Config(seed));
                for (int i = 1; i <= 4; i++)
                {
                    var o = run.ResolveDeath((DeathCause)((seed + i) % 6), 1, Vector2.zero);
                    Assert.IsFalse(o.IsGameOver, $"seed {seed} death {i}");
                    Assert.AreEqual(5 - i, o.StonesLeft);
                    Assert.IsNotNull(o.ChosenHeirloom, $"seed {seed} death {i}: wheel must grant");
                    Assert.AreEqual("note:new", o.NewHeirloomNote.text);
                }
                Assert.AreEqual(5, run.OwnedHeirlooms.Count);
                Assert.AreEqual(4, run.WheelGrantedCount);
            }
        }

        [Test]
        public void ResolveAfterGameOver_Throws()
        {
            var run = new RunState(_data.Config());
            for (int i = 0; i < 5; i++) run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero);
            Assert.Throws<InvalidOperationException>(() => run.ResolveDeath(DeathCause.Bite, 1, Vector2.zero));
        }

        [Test]
        public void DeathMarkers_KeepAttemptAndPosition_AfterFloorReset()
        {
            var run = new RunState(_data.Config());
            var p1 = new Vector2(10f, 3f);
            var p2 = new Vector2(-4f, 20f);
            run.ResolveDeath(DeathCause.Bite, 1, p1);
            run.EnterFloor(1); // floor reset on re-entry; markers live on the run, not the floor
            run.ResolveDeath(DeathCause.Poison, 1, p2);
            run.EnterFloor(1);

            var markers = run.GetMarkersForFloor(1);
            Assert.AreEqual(2, markers.Count);
            Assert.AreEqual(1, markers[0].Attempt);
            Assert.AreEqual(p1, markers[0].Position);
            Assert.AreEqual(2, markers[1].Attempt);
            Assert.AreEqual(p2, markers[1].Position);
            Assert.AreEqual(DeathCause.Poison, markers[1].Cause);
        }

        [Test]
        public void RespawnFloor_IsHighestReached()
        {
            var run = new RunState(_data.Config());
            run.EnterFloor(2);
            var o = run.ResolveDeath(DeathCause.Crush, 2, Vector2.zero);
            Assert.AreEqual(2, o.RespawnFloor);
        }

        [Test]
        public void SeedForRun_IsSeedPlusRun()
        {
            Assert.AreEqual(105, RunState.SeedForRun(100, 5));
            var cfg = _data.Config(seed: 100);
            Assert.AreEqual(101, new RunState(cfg, runIndex: 1).Seed);
        }

        [Test]
        public void ChosenHeirloom_IsAddedAndNeverRepeated()
        {
            var run = new RunState(_data.Config(seed: 4));
            for (int i = 0; i < 4; i++) run.ResolveDeath(DeathCause.Sticky, 1, Vector2.zero);
            CollectionAssert.AllItemsAreUnique(run.OwnedHeirlooms);
        }
    }
}

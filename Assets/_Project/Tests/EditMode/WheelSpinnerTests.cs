using System.Collections.Generic;
using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    public class WheelSpinnerTests
    {
        private TestData _data;
        private List<HeirloomDefinition> _pool;
        private WheelTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _pool = _data.Heirlooms();
            _tuning = _data.Create<WheelTuning>();
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void SameSeedAndCauses_GiveSameHeirlooms()
        {
            var causes = new[] { DeathCause.Bite, DeathCause.Poison, DeathCause.Crush, DeathCause.Sticky };
            var first = new List<string>();
            var second = new List<string>();
            var cfgA = _data.Config(seed: 777);
            var cfgB = _data.Config(seed: 777);
            var runA = new RunState(cfgA);
            var runB = new RunState(cfgB);
            foreach (var c in causes)
            {
                first.Add(runA.ResolveDeath(c, 1, UnityEngine.Vector2.zero).ChosenHeirloom.id);
                second.Add(runB.ResolveDeath(c, 1, UnityEngine.Vector2.zero).ChosenHeirloom.id);
            }
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void SameSeed_DirectSpin_GivesSameSlicesAndAngle()
        {
            var a = WheelSpinner.Spin(_pool, null, DeathCause.Bite, _tuning, new SeededRandom(5));
            var b = WheelSpinner.Spin(_pool, null, DeathCause.Bite, _tuning, new SeededRandom(5));
            Assert.AreEqual(a.ResultIndex, b.ResultIndex);
            Assert.AreEqual(a.PointerAngle, b.PointerAngle);
            for (int i = 0; i < a.Slices.Count; i++)
                Assert.AreSame(a.Slices[i].Heirloom, b.Slices[i].Heirloom);
        }

        [Test]
        public void PointerAngle_AlwaysInsideChosenSlice()
        {
            for (int seed = 0; seed < 2000; seed++)
            {
                var r = WheelSpinner.Spin(_pool, null, (DeathCause)(seed % 6), _tuning, new SeededRandom(seed));
                Assert.AreEqual(r.ResultIndex, WheelResult.SliceIndexAt(r.PointerAngle, r.Slices.Count), "seed " + seed);
                Assert.AreEqual(r.ResultIndex, WheelResult.SliceIndexAt(r.TotalRotation, r.Slices.Count), "seed " + seed);
            }
        }

        [Test]
        public void FastForward_DoesNotChangeStopSlice()
        {
            var r = WheelSpinner.Spin(_pool, null, DeathCause.Crush, _tuning, new SeededRandom(99));
            var chosen = r.Chosen;
            float full = r.RotationAt(_tuning.spinDuration, _tuning.spinDuration);
            float fast = r.RotationAt(_tuning.fastForwardDuration, _tuning.fastForwardDuration);
            Assert.AreEqual(full, fast, 1e-4f);
            Assert.AreEqual(r.ResultIndex, WheelResult.SliceIndexAt(fast, r.Slices.Count));
            Assert.AreSame(chosen, r.Chosen);
        }

        [Test]
        public void ResultDecidedBeforeAnimation_RotationQueriesDoNotChangeIt()
        {
            var r = WheelSpinner.Spin(_pool, null, DeathCause.Explosion, _tuning, new SeededRandom(3));
            var chosen = r.Chosen;
            int index = r.ResultIndex;
            for (float t = 0f; t <= _tuning.spinDuration; t += 0.1f) r.RotationAt(t, _tuning.spinDuration);
            Assert.AreEqual(index, r.ResultIndex);
            Assert.AreSame(chosen, r.Chosen);
            Assert.AreEqual(_tuning.turns * 360f, r.TotalRotation - r.PointerAngle, 1e-3f);
        }

        [TestCase(0, 6)]
        [TestCase(3, 6)]
        [TestCase(4, 5)]
        [TestCase(6, 3)]
        [TestCase(8, 1)]
        public void SliceCount_IsMinOfSixAndRemaining(int ownedCount, int expected)
        {
            var owned = _pool.GetRange(0, ownedCount);
            var r = WheelSpinner.Spin(_pool, owned, DeathCause.Bite, _tuning, new SeededRandom(17));
            Assert.AreEqual(expected, r.Slices.Count);
        }

        [Test]
        public void AllOwned_SkipsWheel()
        {
            var r = WheelSpinner.Spin(_pool, _pool, DeathCause.Bite, _tuning, new SeededRandom(17));
            Assert.IsTrue(r.IsSkipped);
            Assert.IsNull(r.Chosen);
        }

        [Test]
        public void OwnedHeirloom_NeverAppearsInSlices()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var owned = new List<HeirloomDefinition> { _pool[seed % 9], _pool[(seed + 4) % 9] };
                var r = WheelSpinner.Spin(_pool, owned, (DeathCause)(seed % 6), _tuning, new SeededRandom(seed));
                var seen = new HashSet<HeirloomDefinition>();
                foreach (var s in r.Slices)
                {
                    CollectionAssert.DoesNotContain(owned, s.Heirloom);
                    Assert.IsTrue(seen.Add(s.Heirloom), "duplicate slice");
                }
            }
        }

        [Test]
        public void LinkedPick_SmallPool_WithinTwoPointsOfExpected()
        {
            // Owned 4 → pool 5 ≤ 6, so every candidate is on the wheel and P(linked) = linkedWeight·L / total.
            var owned = new List<HeirloomDefinition>
            {
                TestData.ById(_pool, "dedenin_inadi"), TestData.ById(_pool, "sirkeli_kan"),
                TestData.ById(_pool, "alevli_nefes"), TestData.ById(_pool, "kambur"),
            };
            const DeathCause cause = DeathCause.Bite; // linked left: yapiskan_dil, parlayan_gozler, titreme
            double expected = (3 * 3.0) / (3 * 3.0 + 2 * 1.0);
            Assert.AreEqual(expected, Simulate(owned, cause, 10000), 0.02);
        }

        [Test]
        public void LinkedPick_DesignExample_WithinTwoPointsOfExpected()
        {
            // Design §4.2 example: Bite, Dedenin İnadı owned → pool 8, 3 linked. Expected value is computed
            // exactly by enumerating every weighted draw of 6 slices without replacement.
            var owned = new List<HeirloomDefinition> { TestData.ById(_pool, "dedenin_inadi") };
            const DeathCause cause = DeathCause.Bite;
            var weights = new List<double>();
            var linked = new List<bool>();
            foreach (var h in _pool)
            {
                if (owned.Contains(h)) continue;
                bool l = h.IsLinkedTo(cause);
                linked.Add(l);
                weights.Add(l ? _tuning.linkedWeight : _tuning.unlinkedWeight);
            }
            double expected = ExactLinkedProbability(weights, linked, _tuning.sliceCount);
            Assert.AreEqual(expected, Simulate(owned, cause, 10000), 0.02);
        }

        private double Simulate(List<HeirloomDefinition> owned, DeathCause cause, int runs)
        {
            var rng = new SeededRandom(2024);
            int linkedHits = 0;
            for (int i = 0; i < runs; i++)
                if (WheelSpinner.Spin(_pool, owned, cause, _tuning, rng).Chosen.IsLinkedTo(cause)) linkedHits++;
            return linkedHits / (double)runs;
        }

        private static double ExactLinkedProbability(List<double> weights, List<bool> linked, int sliceCount)
        {
            int k = System.Math.Min(sliceCount, weights.Count);
            var used = new bool[weights.Count];
            var chosen = new List<int>();
            return Recurse(weights, linked, used, chosen, k, 1.0);
        }

        private static double Recurse(List<double> w, List<bool> linked, bool[] used, List<int> chosen, int k, double prob)
        {
            if (chosen.Count == k)
            {
                double total = 0, link = 0;
                foreach (int i in chosen) { total += w[i]; if (linked[i]) link += w[i]; }
                return prob * link / total;
            }
            double remaining = 0;
            for (int i = 0; i < w.Count; i++) if (!used[i]) remaining += w[i];
            double sum = 0;
            for (int i = 0; i < w.Count; i++)
            {
                if (used[i]) continue;
                used[i] = true; chosen.Add(i);
                sum += Recurse(w, linked, used, chosen, k, prob * w[i] / remaining);
                chosen.RemoveAt(chosen.Count - 1); used[i] = false;
            }
            return sum;
        }
    }
}

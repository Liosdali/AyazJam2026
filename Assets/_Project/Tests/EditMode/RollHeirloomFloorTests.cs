using System.Collections.Generic;
using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// AC9 (design/gdd/dynamic-flow.md §3.2 heirloom table, §5): every subset of the nine heirlooms, with max genDecay and
    /// harsh temporary effects, keeps the roll distance at or above rollDistFloor and the Adalet stat floors intact.
    /// </summary>
    public class RollHeirloomFloorTests
    {
        TestData _data;
        PlayerTuning _t;
        RunRules _rules;
        List<HeirloomDefinition> _pool;
        HeirloomModifiers[] _harsh;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _t = _data.Create<PlayerTuning>();
            _rules = _data.Create<RunRules>();
            _rules.genDecay = 0.3f;
            _pool = _data.Heirlooms();
            var sticky = HeirloomModifiers.Identity; sticky.spd = 0.5f; sticky.jump = 0.7f;
            var shrink = HeirloomModifiers.Identity; shrink.dmg = 0.7f;
            _harsh = new[] { sticky, shrink };
        }

        [TearDown] public void TearDown() => _data.Dispose();

        IEnumerable<PlayerStats> AllStats()
        {
            for (int mask = 0; mask < (1 << _pool.Count); mask++)
            {
                var owned = new List<HeirloomDefinition>();
                for (int i = 0; i < _pool.Count; i++) if ((mask & (1 << i)) != 0) owned.Add(_pool[i]);
                for (int deaths = 0; deaths <= 4; deaths++)
                {
                    yield return StatCalculator.Compute(_t, _rules, owned, deaths);
                    yield return StatCalculator.Compute(_t, _rules, owned, deaths, _harsh);
                }
            }
        }

        [Test]
        public void NinePresets_ArePresent() => Assert.AreEqual(9, _pool.Count);

        [Test]
        public void AllHeirlooms_RollDistance_NotBelowFloor()
        {
            float minDist = _t.rollDistance * _t.rollDistFloor;
            foreach (var s in AllStats())
            {
                float dm = RollMath.DistMult(s.Speed / _t.speedBase, _t.rollDistFloor);
                Assert.GreaterOrEqual(dm, _t.rollDistFloor);
                Assert.LessOrEqual(dm, 1f);
                Assert.GreaterOrEqual(RollMath.RollSpeed(_t.rollDistance, _t.rollDuration, dm) * _t.rollDuration, minDist - 1e-3f);
            }
        }

        [Test]
        public void MeleeCooldown_And_DmgMult_NotBelowStatFloor()
        {
            foreach (var s in AllStats())
            {
                Assert.GreaterOrEqual(s.DmgMult, _rules.statFloor);
                Assert.GreaterOrEqual(s.SpdMult, _rules.statFloor);
                Assert.Greater(s.MeleeCooldown, 0f);
            }
        }

        [Test]
        public void IFrame_NotScaledBySpeed()
        {
            var slow = new RollState(_t); slow.TryStart(1f, true, _rules.statFloor);
            var fast = new RollState(_t); fast.TryStart(1f, true, 1f);
            for (int i = 0; i < 14; i++)
            {
                Assert.AreEqual(fast.IFrameActive, slow.IFrameActive, "tick " + i);
                slow.Tick(1f / 60f); fast.Tick(1f / 60f);
            }
            Assert.Less(slow.Speed, fast.Speed);
        }
    }
}

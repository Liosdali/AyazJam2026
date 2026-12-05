using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    public class StatCalculatorTests
    {
        private TestData _data;
        private PlayerTuning _tuning;
        private RunRules _rules;
        private List<HeirloomDefinition> _pool;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _tuning = _data.Create<PlayerTuning>();
            _rules = _data.Create<RunRules>();
            _pool = _data.Heirlooms();
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void NoHeirlooms_GivesBaseStats()
        {
            var s = StatCalculator.Compute(_tuning, _rules, null, 0);
            Assert.AreEqual(100f, s.MaxHp, 1e-4f);
            Assert.AreEqual(140f, s.Speed, 1e-4f);
            Assert.AreEqual(1f, s.JumpEff, 1e-6f);
            Assert.AreEqual(Mathf.Sqrt(2f * 1100f * 66f), s.JumpVelocity, 1e-3f);
        }

        [Test]
        public void AllHeirloomSubsets_RespectFairnessFloors()
        {
            for (int mask = 0; mask < (1 << _pool.Count); mask++)
            {
                var owned = Subset(mask);
                for (int deaths = 0; deaths <= 4; deaths++)
                {
                    var s = StatCalculator.Compute(_tuning, _rules, owned, deaths);
                    AssertFloors(s, mask);
                }
            }
        }

        [Test]
        public void AllHeirloomSubsets_WithMaxDecayAndHarshTemporaryEffects_RespectFloors()
        {
            _rules.genDecay = 0.3f;
            var sticky = HeirloomModifiers.Identity; sticky.spd = 0.5f; sticky.jump = 0.7f;
            var shrink = HeirloomModifiers.Identity; shrink.dmg = 0.7f;
            var slow = HeirloomModifiers.Identity; slow.spd = 0.7f;
            var temp = new[] { sticky, shrink, slow };
            for (int mask = 0; mask < (1 << _pool.Count); mask++)
            {
                var s = StatCalculator.Compute(_tuning, _rules, Subset(mask), 4, temp);
                AssertFloors(s, mask);
            }
        }

        [Test]
        public void PunitiveModifier_IsClampedToFloors()
        {
            var bad = _data.Create<HeirloomDefinition>();
            bad.modifiers = HeirloomModifiers.Identity;
            bad.modifiers.hp = 0.1f; bad.modifiers.dmg = 0.05f; bad.modifiers.spd = 0.2f; bad.modifiers.jump = 0.1f;
            var s = StatCalculator.Compute(_tuning, _rules, new[] { bad }, 0);
            Assert.AreEqual(0.35f, s.HpMult, 1e-6f);
            Assert.AreEqual(0.35f, s.DmgMult, 1e-6f);
            Assert.AreEqual(0.35f, s.SpdMult, 1e-6f);
            Assert.AreEqual(0.6f, s.JumpEff, 1e-6f);
        }

        [Test]
        public void Kambur_ReducesJumpEffTo08()
        {
            var s = StatCalculator.Compute(_tuning, _rules, new[] { TestData.ById(_pool, "kambur") }, 0);
            Assert.AreEqual(0.8f, s.JumpEff, 1e-6f);
            Assert.AreEqual(Mathf.Sqrt(2f * 1100f * 66f * 0.8f), s.JumpVelocity, 1e-3f);
        }

        [Test]
        public void Titreme_MultipliesSpeedAndMeleeCooldown()
        {
            var s = StatCalculator.Compute(_tuning, _rules, new[] { TestData.ById(_pool, "titreme") }, 0);
            Assert.AreEqual(140f * 1.25f, s.Speed, 1e-3f);
            Assert.AreEqual(0.34f * 0.7f, s.MeleeCooldown, 1e-5f);
        }

        [Test]
        public void GenDecay_AppliesPerDeathToHpDmgSpd()
        {
            _rules.genDecay = 0.1f;
            var s = StatCalculator.Compute(_tuning, _rules, null, 2);
            Assert.AreEqual(0.81f, s.HpMult, 1e-5f);
            Assert.AreEqual(0.81f, s.DmgMult, 1e-5f);
            Assert.AreEqual(0.81f, s.SpdMult, 1e-5f);
            Assert.AreEqual(1f, s.JumpEff, 1e-6f);
        }

        private List<HeirloomDefinition> Subset(int mask)
        {
            var owned = new List<HeirloomDefinition>();
            for (int i = 0; i < _pool.Count; i++)
                if ((mask & (1 << i)) != 0) owned.Add(_pool[i]);
            return owned;
        }

        private static void AssertFloors(PlayerStats s, int mask)
        {
            Assert.GreaterOrEqual(s.HpMult, 0.35f, "hp mask " + mask);
            Assert.GreaterOrEqual(s.DmgMult, 0.35f, "dmg mask " + mask);
            Assert.GreaterOrEqual(s.SpdMult, 0.35f, "spd mask " + mask);
            Assert.GreaterOrEqual(s.JumpEff, 0.6f, "jump mask " + mask);
        }
    }
}

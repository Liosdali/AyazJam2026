using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>A4 kill momentum, design/gdd/dynamic-flow.md §3.5, §4.</summary>
    public class KillMomentumTests
    {
        TestData _data;
        PlayerTuning _t;

        [SetUp] public void SetUp() { _data = new TestData(); _t = _data.Create<PlayerTuning>(); }
        [TearDown] public void TearDown() => _data.Dispose();

        [Test] public void Mana_AddsRefund() => Assert.AreEqual(50f + _t.killManaRefund, KillMomentum.ManaAfterKill(50f, 100f, _t.killManaRefund), 1e-6f);
        [Test] public void Mana_CappedAtMax() => Assert.AreEqual(100f, KillMomentum.ManaAfterKill(97f, 100f, _t.killManaRefund), 1e-6f);

        [Test]
        public void Kill_RefundsRollCooldown()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f); r.End(RollEndReason.Timeout);
            KillMomentum.ApplyKill(r, _t);
            Assert.AreEqual(_t.rollCooldown - _t.killRollCdRefund, r.CooldownRemaining, 1e-6f);
        }

        [Test]
        public void ManyKills_StopAtRollCdMin()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f); r.End(RollEndReason.Timeout);
            for (int i = 0; i < 5; i++) KillMomentum.ApplyKill(r, _t);
            Assert.AreEqual(_t.rollCdMin, r.CooldownRemaining, 1e-6f);
        }
    }
}

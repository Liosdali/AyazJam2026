using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>A1 roll rules, design/gdd/dynamic-flow.md §3.2, §4, §8 AC1-5, AC11.</summary>
    public class RollStateTests
    {
        const float Dt = 1f / 60f;
        TestData _data;
        PlayerTuning _t;

        [SetUp] public void SetUp() { _data = new TestData(); _t = _data.Create<PlayerTuning>(); }
        [TearDown] public void TearDown() => _data.Dispose();

        void TickFor(RollState r, float seconds) { for (float s = 0f; s < seconds - 1e-6f; s += Dt) r.Tick(Dt); }
        void RunOut(RollState r) => TickFor(r, _t.rollDuration + _t.rollCooldown + 0.1f);

        // AC1
        [Test] public void DistMult_ClampsToFloor_AtSpeed035() => Assert.AreEqual(0.7f, RollMath.DistMult(0.35f, 0.7f), 1e-6f);
        [Test] public void DistMult_IsOne_AtFullSpeed() { Assert.AreEqual(1f, RollMath.DistMult(1f, 0.7f), 1e-6f); Assert.AreEqual(1f, RollMath.DistMult(1.15f, 0.7f), 1e-6f); }
        [Test] public void RollSpeed_Default_Is291() => Assert.AreEqual(64f / 0.22f, RollMath.RollSpeed(_t.rollDistance, _t.rollDuration, 1f), 1e-3f);
        [Test] public void RollSpeed_ZeroDuration_IsFinite() => Assert.IsFalse(float.IsInfinity(RollMath.RollSpeed(64f, 0f, 1f)));

        [Test]
        public void ZeroDuration_RollStillEnds()
        {
            _t.rollDuration = 0f;
            var r = new RollState(_t);
            Assert.IsTrue(r.TryStart(1f, true, 1f));
            r.Tick(Dt);
            Assert.IsFalse(r.IsRolling);
        }

        // AC2
        [Test] public void IFrame_InsideWindow_True() => Assert.IsTrue(RollMath.IsIFrame(0.1f, 0.02f, 0.16f));
        [Test] public void IFrame_BeforeStart_False() => Assert.IsFalse(RollMath.IsIFrame(0.01f, 0.02f, 0.16f));
        [Test] public void IFrame_AtEnd_False() => Assert.IsFalse(RollMath.IsIFrame(0.18f, 0.02f, 0.16f));
        [Test] public void Dot_NeverBlocked()
        {
            Assert.IsFalse(RollHurtRules.Blocks(true, true));
            Assert.AreEqual(HurtResolution.Hit, RollHurtRules.Resolve(0.5f, true, true));
        }

        [Test]
        public void IFrameActive_FollowsTimeline()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f);
            Assert.IsFalse(r.IFrameActive, "t=0 is before rollIFrameStart");
            TickFor(r, 0.05f);
            Assert.IsTrue(r.IFrameActive);
        }

        // AC3
        [Test]
        public void PerfectDodge_OnlyWhenInvulnInactive()
        {
            Assert.AreEqual(HurtResolution.BlockedByInvuln, RollHurtRules.Resolve(0.5f, true, false));
            Assert.AreEqual(HurtResolution.BlockedByRoll, RollHurtRules.Resolve(0f, true, false));
            Assert.AreEqual(HurtResolution.Hit, RollHurtRules.Resolve(0f, false, false));
        }

        [Test]
        public void PerfectDodge_ICD_SecondWithin06_Denied()
        {
            var r = new RollState(_t);
            Assert.IsTrue(r.TryConsumePerfectDodge());
            TickFor(r, 0.3f);
            Assert.IsFalse(r.TryConsumePerfectDodge());
        }

        [Test]
        public void PerfectDodge_AfterICD_Granted()
        {
            var r = new RollState(_t);
            Assert.IsTrue(r.TryConsumePerfectDodge());
            TickFor(r, _t.perfectDodgeICD + Dt);
            Assert.IsTrue(r.TryConsumePerfectDodge());
        }

        // AC4
        [Test]
        public void AirRoll_OncePerAirborne()
        {
            var r = new RollState(_t);
            Assert.IsTrue(r.TryStart(1f, false, 1f));
            Assert.IsTrue(r.StartedInAir);
            RunOut(r);
            Assert.IsFalse(r.CanStart(false));
            Assert.IsFalse(r.TryStart(1f, false, 1f));
        }

        [Test]
        public void AirRoll_ResetOnGround()
        {
            var r = new RollState(_t);
            r.TryStart(1f, false, 1f); RunOut(r);
            r.ResetAirRoll(); // Player calls this when Grounded
            Assert.IsTrue(r.CanStart(false));
        }

        [Test]
        public void AirRoll_ResetOnWall()
        {
            var r = new RollState(_t);
            r.TryStart(-1f, false, 1f);
            TickFor(r, 0.05f);
            r.End(RollEndReason.Wall); r.ResetAirRoll(); // Player: wall stop restores the air roll (GDD §5)
            Assert.IsTrue(r.AirRollAvailable);
        }

        [Test]
        public void GroundRoll_DoesNotConsumeAirRoll()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f);
            Assert.IsTrue(r.AirRollAvailable);
            RunOut(r);
            Assert.IsTrue(r.CanStart(false));
        }

        // AC5
        [Test]
        public void Cooldown_StartsAtRollEnd()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f);
            TickFor(r, 0.1f);
            Assert.AreEqual(0f, r.CooldownRemaining, 1e-6f);
            Assert.IsFalse(r.CanStart(true), "no second roll while rolling");
            TickFor(r, 0.2f);
            Assert.IsFalse(r.IsRolling);
            Assert.AreEqual(RollEndReason.Timeout, r.LastEndReason);
            Assert.That(r.CooldownRemaining, Is.GreaterThan(_t.rollCooldown - 0.1f));
        }

        [Test]
        public void WallEnd_StartsFullCooldown()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f);
            TickFor(r, 0.05f);
            r.End(RollEndReason.Wall);
            Assert.AreEqual(_t.rollCooldown, r.CooldownRemaining, 1e-6f);
        }

        [Test]
        public void Refund_NeverBelowZero()
        {
            var r = new RollState(_t);
            r.Refund(1f);
            Assert.AreEqual(0f, r.CooldownRemaining, 1e-6f);
            r.TryStart(1f, true, 1f); r.End(RollEndReason.Wall);
            TickFor(r, 0.4f);
            r.Refund(1f);
            Assert.AreEqual(0f, r.CooldownRemaining, 1e-6f);
        }

        [Test]
        public void Refund_RespectsRollCdMin_TotalCooldown()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f); r.End(RollEndReason.Wall);
            r.Refund(0.25f); r.Refund(0.30f);
            Assert.AreEqual(_t.rollCdMin, r.CooldownRemaining, 1e-6f);
        }

        [Test]
        public void Refund_DuringRoll_AppliesAtEnd()
        {
            var r = new RollState(_t);
            r.TryStart(1f, true, 1f);
            r.Refund(0.1f);
            r.End(RollEndReason.Timeout);
            Assert.AreEqual(_t.rollCooldown - 0.1f, r.CooldownRemaining, 1e-6f);
        }

        // AC11
        [Test]
        public void SameInputs_SameTimeline()
        {
            string Run()
            {
                var r = new RollState(_t);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 120; i++)
                {
                    if (i % 20 == 0) r.TryStart(i % 40 == 0 ? 1f : -1f, i % 3 == 0, 0.5f);
                    if (i == 30) r.Refund(_t.killRollCdRefund);
                    r.Tick(Dt);
                    sb.Append(r.IsRolling).Append(r.Elapsed.ToString("R")).Append(r.CooldownRemaining.ToString("R")).Append(r.IFrameActive).Append(';');
                }
                return sb.ToString();
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}

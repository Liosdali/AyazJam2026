using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>A3 hit-stop, design/gdd/dynamic-flow.md §3.4, §4, §8 AC10; engine notes REQUIRED 1.</summary>
    public class HitStopTests
    {
        TestData _data;
        PlayerTuning _t;

        [SetUp] public void SetUp() { _data = new TestData(); _t = _data.Create<PlayerTuning>(); }
        [TearDown] public void TearDown() => _data.Dispose();

        [Test]
        public void Sum_CappedAtHitStopCap()
        {
            var h = new HitStop(_t);
            h.Add(_t.hitStopHeavy); h.Add(_t.hitStopKill); h.Add(_t.hitStopHurt);
            Assert.AreEqual(_t.hitStopCap, h.Remaining, 1e-6f);
        }

        [Test]
        public void Advance_ReturnsZero_WhileFrozen()
        {
            var h = new HitStop(_t);
            h.Add(0.05f);
            Assert.AreEqual(0f, h.Advance(1f / 60f), 1e-6f);
            Assert.IsTrue(h.Frozen);
        }

        [Test]
        public void Advance_ReturnsDt_WhenNotFrozen()
        {
            var h = new HitStop(_t);
            Assert.AreEqual(1f / 60f, h.Advance(1f / 60f), 1e-7f);
        }

        [Test]
        public void Advance_ReturnsLeftover_WhenFreezeEndsMidFrame()
        {
            var h = new HitStop(_t);
            h.Add(0.03f);
            Assert.AreEqual(0f, h.Advance(1f / 60f), 1e-6f);
            Assert.AreEqual(2f / 60f - 0.03f, h.Advance(1f / 60f), 1e-5f);
            Assert.IsFalse(h.Frozen);
        }

        [Test]
        public void TotalGameTime_SameAt60And144Hz()
        {
            float Total(float dt)
            {
                var h = new HitStop(_t);
                h.Add(_t.hitStopKill);
                float sum = 0f;
                for (float real = 0f; real < 0.5f - 1e-6f; real += dt) sum += h.Advance(dt);
                return sum;
            }
            // 0.5 s of real time minus 0.03 s of freeze, whatever the frame rate.
            Assert.AreEqual(Total(1f / 60f), Total(1f / 144f), 1e-3f);
            Assert.AreEqual(0.5f - _t.hitStopKill, Total(1f / 60f), 1e-3f);
        }

        [Test]
        public void Clear_Unfreezes()
        {
            var h = new HitStop(_t);
            h.Add(0.1f); h.Clear();
            Assert.IsFalse(h.Frozen);
            Assert.AreEqual(1f / 60f, h.Advance(1f / 60f), 1e-7f);
        }

        [Test]
        public void Buffer_TicksWithRealDt_WhileFrozen()
        {
            var h = new HitStop(_t);
            var b = new ActionBuffer();
            h.Add(_t.hitStopCap);
            b.Press(BufferedAction.Melee, _t.meleeBuffer);
            float game = 0f;
            for (int i = 0; i < 6; i++) { b.Tick(1f / 60f); game += h.Advance(1f / 60f); } // 0.1 s real, all frozen
            Assert.AreEqual(0f, game, 1e-6f);
            Assert.AreEqual(_t.meleeBuffer - 0.1f, b.Remaining, 1e-4f);
            Assert.IsTrue(b.TryConsume(BufferedAction.Melee));
        }
    }
}

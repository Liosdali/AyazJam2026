using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>A2 single-slot Melee/Roll buffer, design/gdd/dynamic-flow.md §3.3, §5, §8 AC6.</summary>
    public class ActionBufferTests
    {
        const float Window = 0.12f;
        const float Dt = 1f / 60f;

        [Test]
        public void Buffered_FiresExactlyOnce()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Melee, Window);
            b.Tick(Dt);
            Assert.IsTrue(b.TryConsume(BufferedAction.Melee));
            Assert.IsFalse(b.TryConsume(BufferedAction.Melee));
        }

        [Test]
        public void Expires_AfterWindow()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Roll, Window);
            for (int i = 0; i < 8; i++) b.Tick(Dt); // 0.133 s > 0.12 s
            Assert.AreEqual(BufferedAction.None, b.Pending);
            Assert.IsFalse(b.TryConsume(BufferedAction.Roll));
        }

        [Test]
        public void StillPending_InsideWindow()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Roll, Window);
            for (int i = 0; i < 6; i++) b.Tick(Dt); // 0.1 s
            Assert.IsTrue(b.TryConsume(BufferedAction.Roll));
        }

        [Test]
        public void LastPressWins()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Melee, Window);
            b.Press(BufferedAction.Roll, Window);
            Assert.IsFalse(b.TryConsume(BufferedAction.Melee));
            Assert.IsTrue(b.TryConsume(BufferedAction.Roll));
        }

        [Test]
        public void Clear_OnHurt()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Melee, Window);
            b.Clear();
            Assert.IsFalse(b.TryConsume(BufferedAction.Melee));
        }

        [Test]
        public void ZeroWindow_UsableThisFrameOnly()
        {
            var b = new ActionBuffer();
            b.Press(BufferedAction.Melee, 0f);
            Assert.AreEqual(BufferedAction.Melee, b.Pending);
            b.Tick(Dt);
            Assert.AreEqual(BufferedAction.None, b.Pending);
        }
    }
}

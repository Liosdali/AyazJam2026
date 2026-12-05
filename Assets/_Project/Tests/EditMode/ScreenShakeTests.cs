using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>A3 deterministic shake, design/gdd/dynamic-flow.md §3.4, §8 AC11.</summary>
    public class ScreenShakeTests
    {
        const float Dt = 1f / 60f;
        const float Step = 0.033f;

        static List<Vector2Int> Timeline(float scale)
        {
            var s = new ScreenShake(Step);
            var list = new List<Vector2Int>();
            s.Add(3f, 0.2f);
            for (int i = 0; i < 15; i++) { if (i == 5) s.Add(1f, 0.06f); list.Add(s.Offset(scale)); s.Tick(Dt); }
            return list;
        }

        [Test] public void SameTimeline_SameOffsets() => CollectionAssert.AreEqual(Timeline(1f), Timeline(1f));

        [Test]
        public void Scale0_IsZero()
        {
            foreach (var o in Timeline(0f)) Assert.AreEqual(Vector2Int.zero, o);
        }

        [Test]
        public void Offsets_StayWithinAmplitude_AndMove()
        {
            bool moved = false;
            foreach (var o in Timeline(1f))
            {
                Assert.LessOrEqual(Mathf.Abs(o.x), 3); Assert.LessOrEqual(Mathf.Abs(o.y), 3);
                moved |= o != Vector2Int.zero;
            }
            Assert.IsTrue(moved);
        }

        [Test]
        public void Weaker_DoesNotReplaceStronger()
        {
            var a = new ScreenShake(Step); a.Add(3f, 0.2f); a.Add(1f, 0.06f);
            var b = new ScreenShake(Step); b.Add(3f, 0.2f);
            for (int i = 0; i < 6; i++) { Assert.AreEqual(b.Offset(1f), a.Offset(1f)); a.Tick(Dt); b.Tick(Dt); }
        }

        [Test]
        public void EndsAfterDuration()
        {
            var s = new ScreenShake(Step);
            s.Add(2f, 0.1f);
            for (int i = 0; i < 7; i++) s.Tick(Dt);
            Assert.IsFalse(s.Active);
            Assert.AreEqual(Vector2Int.zero, s.Offset(1f));
        }

        [Test]
        public void Clear_ReturnsToZero()
        {
            var s = new ScreenShake(Step);
            s.Add(3f, 0.2f); s.Clear();
            Assert.AreEqual(Vector2Int.zero, s.Offset(1f));
        }

        [Test]
        public void ZeroStep_IsGuarded()
        {
            var s = new ScreenShake(0f);
            s.Add(2f, 0.1f); s.Tick(Dt);
            Assert.DoesNotThrow(() => s.Offset(1f));
        }
    }
}

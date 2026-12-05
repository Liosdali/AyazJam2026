using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Normal / boss-arena camera framing ease and map clamp.</summary>
    public class CameraFramingTests
    {
        const float T = 0.6f;
        const float Normal = 10f, Wide = 12.5f;

        [Test]
        public void Starts_AtNormalFraming()
        {
            var f = new CameraFraming(T);
            Assert.AreEqual(Normal, f.ViewHeightTiles(Normal, Wide), 1e-4f);
            Assert.AreEqual(0f, f.Blend);
        }

        [Test]
        public void EasesToWide_InTransitionTime()
        {
            var f = new CameraFraming(T);
            for (int i = 0; i < 59; i++) f.Tick(0.01f, true);
            Assert.Less(f.Blend, 1f);
            f.Tick(0.02f, true);
            Assert.AreEqual(1f, f.Blend, 1e-4f);
            Assert.AreEqual(Wide, f.ViewHeightTiles(Normal, Wide), 1e-4f);
        }

        [Test]
        public void Ease_IsMonotonic_AndSmoothAtEnds()
        {
            var f = new CameraFraming(T);
            float prev = f.ViewHeightTiles(Normal, Wide);
            float firstStep = 0f;
            for (int i = 0; i < 70; i++)
            {
                f.Tick(0.01f, true);
                float v = f.ViewHeightTiles(Normal, Wide);
                Assert.GreaterOrEqual(v, prev - 1e-5f);
                if (i == 0) firstStep = v - prev;
                prev = v;
            }
            Assert.Less(firstStep, (Wide - Normal) * 0.01f / T, "smoothstep starts slower than linear");
        }

        [Test]
        public void EasesBack_WhenArenaLeftOrUnsealed()
        {
            var f = new CameraFraming(T);
            f.Snap(true);
            f.Tick(T * 0.5f, false);
            Assert.AreEqual(0.5f, f.Blend, 1e-4f);
            f.Tick(T, false);
            Assert.AreEqual(0f, f.Blend, 1e-4f);
            Assert.AreEqual(Normal, f.ViewHeightTiles(Normal, Wide), 1e-4f);
        }

        [Test]
        public void ZeroTransition_Snaps()
        {
            var f = new CameraFraming(0f);
            f.Tick(0.016f, true);
            Assert.AreEqual(1f, f.Blend);
        }

        [Test]
        public void ZeroDt_DoesNotMove()
        {
            var f = new CameraFraming(T);
            f.Tick(0f, true);
            Assert.AreEqual(0f, f.Blend);
        }

        [Test]
        public void Center_BlendsFollowToArenaCentre()
        {
            var f = new CameraFraming(T);
            var follow = new Vector2(100f, 50f); var arena = new Vector2(800f, 112f);
            Assert.AreEqual(follow, f.Center(follow, arena));
            f.Snap(true);
            Assert.AreEqual(arena, f.Center(follow, arena));
        }

        [Test]
        public void Clamp_KeepsViewInsideMap()
        {
            // map 960x480 px, view half 160x80
            var c = CameraFraming.ClampToMap(new Vector2(-50f, 9999f), 160f, 80f, 960f, 480f);
            Assert.AreEqual(160f, c.x); Assert.AreEqual(400f, c.y);
            c = CameraFraming.ClampToMap(new Vector2(9999f, -5f), 160f, 80f, 960f, 480f);
            Assert.AreEqual(800f, c.x); Assert.AreEqual(80f, c.y);
        }

        [Test]
        public void Clamp_MapSmallerThanView_Centres()
        {
            var c = CameraFraming.ClampToMap(new Vector2(0f, 0f), 400f, 300f, 640f, 192f);
            Assert.AreEqual(320f, c.x); Assert.AreEqual(96f, c.y);
        }
    }
}

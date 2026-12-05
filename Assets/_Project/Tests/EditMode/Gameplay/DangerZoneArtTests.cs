using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Sprites of the shared attack warning (DangerZone): sized to the patch, glow on the floor, outline on the border.</summary>
    public class DangerZoneArtTests
    {
        [Test]
        public void Glow_MatchesPatchSize_AndIsStrongestAlongTheFloor()
        {
            var s = PlaceholderArt.DangerGlow(20, 16);
            Assert.AreEqual(20, (int)s.rect.width);
            Assert.AreEqual(16, (int)s.rect.height);
            var t = s.texture;
            Assert.Greater(t.GetPixel(10, 0).a, t.GetPixel(10, 15).a, "bottom row (floor) should glow more than the top");
            Assert.Greater(t.GetPixel(10, 0).a, t.GetPixel(0, 0).a, "edges should fade");
        }

        [Test]
        public void Dash_DrawsOnlyOnTheBorder_AndMarchesWithPhase()
        {
            var a = PlaceholderArt.DangerDash(24, 12, 0).texture;
            var b = PlaceholderArt.DangerDash(24, 12, 1).texture;
            for (int y = 1; y < 11; y++) for (int x = 1; x < 23; x++) Assert.AreEqual(0f, a.GetPixel(x, y).a, $"inside pixel {x},{y}");
            Assert.AreEqual(1f, a.GetPixel(0, 0).a, "corners always drawn");
            bool differs = false;
            for (int x = 2; x < 22; x++) differs |= a.GetPixel(x, 0).a != b.GetPixel(x, 0).a;
            Assert.IsTrue(differs, "phase 1 should shift the dashes");
        }

        [Test]
        public void TinyPatch_IsClampedToAtLeast2px()
        {
            var s = PlaceholderArt.DangerGlow(0, 1);
            Assert.AreEqual(2, (int)s.rect.width);
            Assert.AreEqual(2, (int)s.rect.height);
        }
    }
}

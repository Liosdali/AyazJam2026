using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Text-map layout (design §6, §7.1) and tile collision used by every moving body.</summary>
    public class TileWorldTests
    {
        static readonly string[] Box3 = { "#####", "#...#", "#.n.#", "#...#", "#####" };

        [Test]
        public void KilerMap_Is149x40WithStartBossExitAndHiddenSteps()
        {
            Assert.AreEqual(40, FloorMaps.Kiler.Length);
            foreach (var row in FloorMaps.Kiler) Assert.AreEqual(149, row.Length);
            string all = string.Concat(FloorMaps.Kiler);
            // no kambur beam ('n'): no obstacle on the walking route (design/levels/kat-1-kiler.md §2).
            foreach (char c in new[] { '@', 'K', 'X', 'x', 'P', 'R', 'J', 'B', 'V' }) StringAssert.Contains(c.ToString(), all);
        }

        [Test]
        public void HubMap_Is40x12WithDoorDedeHearth()
        {
            Assert.AreEqual(12, FloorMaps.Hub.Length);
            foreach (var row in FloorMaps.Hub) Assert.AreEqual(40, row.Length);
            string all = string.Concat(FloorMaps.Hub);
            foreach (char c in new[] { '@', 'D', 'C', 'H', 's' }) StringAssert.Contains(c.ToString(), all);
        }

        [Test]
        public void MoveXIntoWall_StopsFlush()
        {
            var w = new TileWorld(Box3);
            var box = new Rect(20f, 16f, 10f, 14f); // inside, standing on the bottom wall
            float dx = w.MoveX(box, 100f, out bool hit);
            Assert.IsTrue(hit);
            Assert.AreEqual(64f - 30f, dx, 0.001f);
        }

        [Test]
        public void MoveYDownward_LandsOnFloor()
        {
            var w = new TileWorld(Box3);
            var box = new Rect(20f, 40f, 10f, 14f);
            float dy = w.MoveY(box, -100f, out bool hit);
            Assert.IsTrue(hit);
            Assert.AreEqual(16f - 40f, dy, 0.001f);
        }

        [Test]
        public void HunchBeam_Leaves12pxPassage()
        {
            var w = new TileWorld(Box3);
            Assert.IsTrue(w.SolidRect(2, 2, out var beam));
            Assert.AreEqual(TileWorld.BeamThickness, beam.height, 0.001f);
            // beam tile row 2 covers y 32..48; its solid part is the top 4 px (44..48).
            Assert.IsTrue(w.Overlaps(new Rect(36f, 32f, 10f, 14f)), "14 px tall hitbox hits the beam");
            Assert.IsFalse(w.Overlaps(new Rect(36f, 32f, 10f, 10f)), "Kambur 10 px hitbox fits under it");
        }

        [Test]
        public void HiddenSteps_BecomeSolidWhenStairsOpen()
        {
            var w = new TileWorld(new[] { "x" });
            Assert.IsFalse(w.SolidRect(0, 0, out _));
            w.HiddenStepsSolid = true;
            Assert.IsTrue(w.SolidRect(0, 0, out _));
        }

        [Test]
        public void OutsideMap_IsSolid()
        {
            var w = new TileWorld(Box3);
            Assert.IsTrue(w.IsSolidPoint(new Vector2(-5f, 20f)));
        }
    }
}

using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// AC9 second half (design/gdd/dynamic-flow.md §3.2 Kambur row, §5 wall edge case): a roll moved through
    /// <see cref="TileWorld.MoveX"/> never enters a wall for the base, Kambur and micro-shrink hitboxes.
    /// </summary>
    public class RollCollisionTests
    {
        // Row 2 (y 16-32) holds the obstacle; row 3 is the floor (y 0-16). Obstacle tile x=4 → px 64-80.
        static readonly string[] Wall = { "##########", "#........#", "#...#....#", "##########" };
        static readonly string[] Beam = { "##########", "#........#", "#...n....#", "##########" };
        const float StartX = 24f, FloorY = 16f;
        static readonly Vector2 Micro = new Vector2(6f, 9f); // İksirli Fare shrink hitbox (design §7.2), boundary value

        TestData _data;
        PlayerTuning _t;
        Vector2 _hunch;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _t = _data.Create<PlayerTuning>();
            var k = TestData.ById(_data.Heirlooms(), "kambur");
            _hunch = (k.parameters ?? new HeirloomParams()).hunchHitbox;
        }

        [TearDown] public void TearDown() => _data.Dispose();

        /// <summary>Simulates the roll's horizontal sweep like Player.TickRoll; returns the final centre x.</summary>
        float Roll(TileWorld w, Vector2 size)
        {
            var r = new RollState(_t);
            Assert.IsTrue(r.TryStart(1f, true, 1f));
            float x = StartX, dt = 1f / 60f;
            while (r.IsRolling)
            {
                var box = new Rect(x - size.x * 0.5f, FloorY, size.x, size.y);
                x += w.MoveX(box, r.Direction * r.Speed * dt, out bool hit);
                Assert.IsFalse(w.Overlaps(new Rect(x - size.x * 0.5f, FloorY, size.x, size.y)), "inside a wall at x=" + x);
                if (hit) { r.End(RollEndReason.Wall); break; }
                r.Tick(dt);
            }
            if (!r.IsRolling && r.LastEndReason == RollEndReason.Wall) Assert.AreEqual(_t.rollCooldown, r.CooldownRemaining, 1e-6f);
            return x;
        }

        [Test] public void RollMove_StopsAtWall_ForBase() => Assert.AreEqual(64f, Roll(new TileWorld(Wall), _t.hitboxSize) + _t.hitboxSize.x * 0.5f, 1e-3f);
        [Test] public void RollMove_StopsAtWall_ForHunch() => Assert.AreEqual(64f, Roll(new TileWorld(Wall), _hunch) + _hunch.x * 0.5f, 1e-3f);
        [Test] public void RollMove_StopsAtWall_ForMicro() => Assert.AreEqual(64f, Roll(new TileWorld(Wall), Micro) + Micro.x * 0.5f, 1e-3f);

        [Test]
        public void RollMove_UnderBeam_BaseStops_HunchAndMicroPass()
        {
            var w = new TileWorld(Beam);
            Assert.AreEqual(64f, Roll(w, _t.hitboxSize) + _t.hitboxSize.x * 0.5f, 1e-3f);
            Assert.Greater(Roll(w, _hunch), 80f);
            Assert.Greater(Roll(w, Micro), 80f);
        }

        [Test]
        public void RollMove_OpenFloor_TravelsAboutRollDistance()
        {
            var w = new TileWorld(new[] { "##########", "#........#", "#........#", "##########" });
            float travelled = Roll(w, _t.hitboxSize) - StartX;
            Assert.GreaterOrEqual(travelled, _t.rollDistance - 1f);
            Assert.LessOrEqual(travelled, _t.rollDistance + _t.rollDistance / _t.rollDuration / 60f + 1e-3f);
        }
    }
}

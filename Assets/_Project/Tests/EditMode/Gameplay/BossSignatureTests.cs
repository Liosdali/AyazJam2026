using System.Collections.Generic;
using System.Linq;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// production/todo-playtest-2026-12-05.md 6c-6e: each boss's signature attack against the room built for it (real
    /// FloorMaps + the attack assets SliceSetup writes), the hurt-area geometry, the boss fade and the belt drag.
    /// </summary>
    public class BossSignatureTests
    {
        // ---------------- fixtures: one floor's map, arena, boss floor and attacks ----------------

        sealed class Room
        {
            public TileWorld Map; public Rect Arena; public float FloorY; public float BossX; public BossDefinition Boss;
            public AttackDefinition Attack(AttackPattern p) => Boss.attacks.First(a => a != null && a.pattern == p);
        }

        static Room Load(string file, int index)
        {
            var f = AssetDatabase.LoadAssetAtPath<FloorDefinition>($"Assets/_Project/Data/Floors/{file}.asset");
            Assert.IsNotNull(f, file);
            var map = new TileWorld(FloorMaps.ForFloor(index));
            for (int row = 0; row < map.Height; row++)
                for (int x = 0; x < map.Width; x++)
                    if (map.At(x, row) == 'K')
                    {
                        var b = map.TileBottom(x, row);
                        return new Room { Map = map, Arena = map.TileRectToWorld(f.bossArena), FloorY = b.y, BossX = b.x, Boss = f.bossDefinition };
                    }
            Assert.Fail(file + ": no boss glyph");
            return null;
        }

        static Vector2 PlayerSize => AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Project/Data/PlayerTuning.asset").hitboxSize;

        static Rect StandingBox(float x, float feetY) => new Rect(x - PlayerSize.x * 0.5f, feetY, PlayerSize.x, PlayerSize.y);

        /// <summary>x of every surface inside the arena exactly <paramref name="upPx"/> above the boss floor with room for Torun on it.</summary>
        static List<float> SurfacesAt(Room r, float upPx)
        {
            var xs = new List<float>();
            for (float x = r.Arena.xMin + 24f; x < r.Arena.xMax - 24f; x += TileWorld.Tile)
            {
                float top = r.FloorY + upPx;
                if (r.Map.IsSolidPoint(new Vector2(x, top - 4f)) && !r.Map.Overlaps(StandingBox(x, top))) xs.Add(x);
            }
            return xs;
        }

        // ---------------- pure geometry ----------------

        [Test]
        public void FadeAlpha_GoesFromOneToZero()
        {
            Assert.AreEqual(1f, BossMoves.FadeAlpha(0f, 1.2f), 1e-5f);
            Assert.AreEqual(0.5f, BossMoves.FadeAlpha(0.6f, 1.2f), 1e-5f);
            Assert.AreEqual(0f, BossMoves.FadeAlpha(2f, 1.2f), 1e-5f);
        }

        [Test]
        public void RainLanes_FirstOnTorun_RestApartAndInside()
        {
            var lanes = BossMoves.RainLanes(200f, 5, 18f, 100f, 600f, new SeededRandom(7));
            Assert.AreEqual(200f, lanes[0], 1e-4f);
            Assert.GreaterOrEqual(lanes.Length, 4);
            for (int i = 0; i < lanes.Length; i++)
            {
                Assert.That(lanes[i], Is.InRange(109f, 591f));
                for (int j = i + 1; j < lanes.Length; j++) Assert.GreaterOrEqual(Mathf.Abs(lanes[i] - lanes[j]), 26f);
            }
        }

        [Test]
        public void TongueReach_OutHoldBack()
        {
            Assert.AreEqual(0.5f, BossMoves.TongueReach(0.1f, 0.2f, 0.15f), 1e-5f);
            Assert.AreEqual(1f, BossMoves.TongueReach(0.3f, 0.2f, 0.15f), 1e-5f);
            Assert.AreEqual(0f, BossMoves.TongueReach(0.6f, 0.2f, 0.15f), 1e-5f);
        }

        [Test]
        public void BoomerangOffset_OutAndBack()
        {
            Assert.AreEqual(0f, BossMoves.BoomerangOffset(0f, 300f, 1.6f), 1e-3f);
            Assert.AreEqual(300f, BossMoves.BoomerangOffset(0.8f, 300f, 1.6f), 1e-3f);
            Assert.AreEqual(0f, BossMoves.BoomerangOffset(1.6f, 300f, 1.6f), 1e-3f);
        }

        [Test]
        public void TeleportAndLeap_PickTheFarSide()
        {
            var arena = new Rect(0f, 0f, 544f, 288f);
            Assert.Greater(BossMoves.TeleportX(100f, arena, 25f), 400f);
            Assert.Less(BossMoves.TeleportX(450f, arena, 25f), 100f);
            Assert.Less(BossMoves.LeapX(450f, arena, 34f), 100f);
        }

        [Test]
        public void CentreOffset_BottomPivotArt_MovesDownByHalfItsHeight()
        {
            var tex = new Texture2D(8, 16);
            var go = new GameObject("centre_offset_test");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0f, 0f, 8f, 16f), new Vector2(0.5f, 0f), 16f);
                var off = Vis.CentreOffset(sr, 10f);
                Assert.AreEqual(-5f, off.y, 1e-4f, "drawn 10 px tall from its bottom: centre it by moving down 5");
                Assert.AreEqual(0f, off.x, 1e-4f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(tex); }
        }

        // ---------------- boss death (6d) and belts (6c) ----------------

        [Test]
        public void EveryBoss_FadesOutAfterDeath()
        {
            foreach (var (file, i) in new[] { ("floor2_burokrasi", 2), ("floor3_teraryum", 3), ("floor4_mutfak", 4), ("floor5_cadi_odasi", 5) })
                Assert.Greater(Load(file, i).Boss.defeatFadeSeconds, 0f, file);
        }

        [Test]
        public void Belt_DragsOnlyFeetStandingOnIt_InItsDirection()
        {
            var belt = AssetDatabase.LoadAssetAtPath<HazardDefinition>("Assets/_Project/Data/Floors/queue_belt.asset");
            Assert.Greater(belt.pushSpeed, 0f, "queue_belt.pushSpeed");
            var z = new HazardZone { Def = belt, Kind = ZoneKind.Sticky, Rect = new Rect(100f, 32f, 48f, 4f), PushDir = -1f };
            Assert.AreEqual(-belt.pushSpeed, z.PushVelocity(new Vector2(120f, 32f), true), 1e-4f);
            Assert.AreEqual(0f, z.PushVelocity(new Vector2(120f, 32f), false), "airborne");
            Assert.AreEqual(0f, z.PushVelocity(new Vector2(200f, 32f), true), "beside the belt");
        }

        [Test]
        public void Muhurdar_BeltsInRoom_RunTowardsTheBoss()
        {
            var r = Load("floor2_burokrasi", 2);
            int belts = 0;
            for (int row = 0; row < r.Map.Height; row++)
                for (int x = 0; x < r.Map.Width; x++)
                {
                    if (r.Map.At(x, row) != 'Q') continue;
                    var b = r.Map.TileBottom(x, row);
                    if (!r.Arena.Contains(b + Vector2.up)) continue;
                    belts++;
                }
            Assert.GreaterOrEqual(belts, 2, "belts on the boss-room floor");
        }

        // ---------------- signature attack vs its room (6e) ----------------

        [Test]
        public void Frog_TongueSweepsTheFloor_LilyPadsAreAboveIt()
        {
            var r = Load("floor3_teraryum", 3);
            var t = r.Attack(AttackPattern.Tongue);
            var band = BossMoves.TongueRect(r.BossX, -1f, t.range, r.FloorY, t.radius, t.secondaryHeight);
            Assert.GreaterOrEqual(t.range, (r.Arena.width - 2f * TileWorld.Tile) * 0.6f, "tongue reaches across most of the room");
            Assert.IsTrue(band.Overlaps(StandingBox(r.BossX - 60f, r.FloorY)), "hits Torun on the floor");
            var pads = SurfacesAt(r, 2f * TileWorld.Tile);
            Assert.GreaterOrEqual(pads.Count, 6, "lily-pad tiles 2 up");
            foreach (var x in pads) Assert.IsFalse(band.Overlaps(StandingBox(x, r.FloorY + 32f)), "safe on a pad at x=" + x);
        }

        [Test]
        public void Kitchen_FloodFillsTheFloor_CountersStayDry_LidHitsCounters()
        {
            var r = Load("floor4_mutfak", 4);
            var flood = r.Attack(AttackPattern.Flood);
            Assert.IsNotNull(flood.hazardSpawn); Assert.Greater(flood.hazardSpawn.damage, 0f);
            var water = BossMoves.FloodRect(r.Arena, r.FloorY, flood.secondaryHeight);
            Assert.IsTrue(water.Overlaps(StandingBox(r.BossX - 40f, r.FloorY)), "floor is flooded");
            var counters = SurfacesAt(r, 2f * TileWorld.Tile);
            Assert.GreaterOrEqual(counters.Count, 6, "counter tiles 2 up");
            var lid = r.Attack(AttackPattern.Boomerang);
            foreach (var x in counters)
            {
                var onCounter = StandingBox(x, r.FloorY + 32f);
                Assert.IsFalse(water.Overlaps(onCounter), "dry on the counter at x=" + x);
                var lane = BossMoves.BoomerangLane(r.BossX, x >= r.BossX ? 1f : -1f, lid.range, r.FloorY, lid.radius, lid.secondaryHeight);
                if (Mathf.Abs(x - r.BossX) <= lid.range) Assert.IsTrue(lane.Overlaps(onCounter), "lid reaches the counter at x=" + x);
            }
            var lowLane = BossMoves.BoomerangLane(r.BossX, -1f, lid.range, r.FloorY, lid.radius, lid.secondaryHeight);
            Assert.IsFalse(lowLane.Overlaps(StandingBox(r.BossX - 40f, r.FloorY)), "the lid flies over the floor");
        }

        [Test]
        public void RainRooms_HaveShelterUnderAPlatform()
        {
            foreach (var (file, i) in new[] { ("floor2_burokrasi", 2), ("floor5_cadi_odasi", 5) })
            {
                var r = Load(file, i);
                Assert.IsNotNull(r.Attack(AttackPattern.Rain), file);
                float ceiling = r.Arena.yMax - TileWorld.Tile;
                int sheltered = 0;
                for (float x = r.Arena.xMin + 24f; x < r.Arena.xMax - 24f; x += TileWorld.Tile)
                {
                    float land = BossMoves.LandY(r.Map, x, ceiling, r.Arena.yMin, r.FloorY);
                    if (land > r.FloorY + 24f && !r.Map.Overlaps(StandingBox(x, r.FloorY))) sheltered++;
                }
                Assert.GreaterOrEqual(sheltered, 6, file + ": floor tiles a rain lane cannot reach");
            }
        }

        [Test]
        public void LeapAndTeleportTargets_AreClearForTheBoss()
        {
            foreach (var (file, i, p) in new[] { ("floor3_teraryum", 3, AttackPattern.Leap), ("floor5_cadi_odasi", 5, AttackPattern.Teleport) })
            {
                var r = Load(file, i);
                Assert.IsNotNull(r.Attack(p), file);
                var size = r.Boss.size; float margin = size.x * 0.5f + 8f;
                foreach (float x in new[] { BossMoves.TeleportX(r.Arena.xMin, r.Arena, margin), BossMoves.TeleportX(r.Arena.xMax, r.Arena, margin) })
                    Assert.IsFalse(r.Map.Overlaps(new Rect(x - size.x * 0.5f, r.FloorY, size.x, size.y)), file + ": boss fits at x=" + x);
                Assert.IsFalse(r.Map.Overlaps(new Rect(r.BossX - size.x * 0.5f, r.FloorY, size.x, size.y)), file + ": boss fits at its spawn");
            }
        }
    }
}

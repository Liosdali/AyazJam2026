using System;
using System.Reflection;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IstenmeyenMiras.Tests
{
    /// <summary>
    /// Regression (production/todo-playtest-2026-12-05.md 6a): creatures fell into pits and paced there forever, waited at
    /// ledges facing Torun, and flyers sat in the corner where their way home was blocked. Fixed-dt loops, no randomness.
    /// </summary>
    public class EnemyUnstuckTests
    {
        const float Dt = 1f / 60f;

        // Height 7. Floor top y = 48; pit columns 4-5 (x 64-96) two tiles deep, pit floor y = 16.
        static readonly string[] Pit =
        {
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "####..######",
            "####..######",
            "############",
        };

        // Height 8. Platform columns 7-13 with top y = 64 (its left ledge at x = 112); lower floor top y = 16.
        static readonly string[] Ledge =
        {
            "##############",
            "#............#",
            "#............#",
            "#............#",
            "#......#######",
            "#......#######",
            "#......#######",
            "##############",
        };

        // Height 8. Column 8 (x 128-144) is solid floor to ceiling: no way between the two chambers.
        static readonly string[] Wall =
        {
            "####################",
            "#.......#..........#",
            "#.......#..........#",
            "#.......#..........#",
            "#.......#..........#",
            "#.......#..........#",
            "#.......#..........#",
            "####################",
        };

        GameObject _root;
        GameInput _input;
        Level _level;
        TestData _data;

        [SetUp]
        public void SetUp()
        {
            var db = Resources.Load<GameDatabase>("GameDatabase");
            Assert.IsNotNull(db);
            _data = new TestData();
            _root = new GameObject("EnemyUnstuckTests");
            _input = new GameInput();
            _level = new Level(new GameSession(db), GameplayData.Load(db), 0, _root.transform, _input, null);
        }

        [TearDown]
        public void TearDown()
        {
            _input?.Dispose();
            if (_root != null) Object.DestroyImmediate(_root);
            _data.Dispose();
        }

        /// <summary>Swaps the level's collision map for a test map (Level.Map has a private setter).</summary>
        void UseMap(string[] rows) =>
            typeof(Level).GetProperty(nameof(Level.Map)).GetSetMethod(true).Invoke(_level, new object[] { new TileWorld(rows) });

        void Step(Enemy e) { _level.Time += Dt; e.Tick(Dt); }

        /// <summary>A ground walker with the leg_pot numbers (Patrol 35, Chase 60, 12×12, sight 160×80), harmless.</summary>
        EnemyDefinition WalkerDef()
        {
            var d = _data.Create<EnemyDefinition>();
            d.id = "test_walker"; d.behaviour = EnemyBehaviour.Walker; d.hp = 10f; d.size = new Vector2(12f, 12f);
            d.patrolSpeed = 35f; d.chaseSpeed = 60f; d.sightX = 160f; d.sightY = 80f; d.damage = 0f;
            d.states = new[] { new StateTiming { name = "Patrol", speed = 35f }, new StateTiming { name = "Chase", speed = 60f } };
            return d;
        }

        /// <summary>A flyer with the flying_file numbers (Hover 40 / 24, Return 60, Cooldown 1.4, 12×8), harmless.</summary>
        EnemyDefinition FlyerDef()
        {
            var d = _data.Create<EnemyDefinition>();
            d.id = "test_flyer"; d.behaviour = EnemyBehaviour.Flyer; d.hp = 10f; d.size = new Vector2(12f, 8f); d.damage = 0f;
            d.states = new[]
            {
                new StateTiming { name = "Hover", speed = 40f, range = 24f }, new StateTiming { name = "Return", speed = 60f },
                new StateTiming { name = "Cooldown", duration = 1.4f },
            };
            return d;
        }

        [Test]
        public void WalkerInTwoWideTwoDeepPit_ClimbsOutWithinThreeSeconds()
        {
            // Arrange: no Torun, so it only patrols.
            UseMap(Pit);
            _level.Player = null;
            var walker = Enemy.Create(_level, WalkerDef(), _level.Map.TileBottom(4, 5));
            float floorTop = _level.Map.TileBottom(3, 3).y; // 48

            // Act
            bool escaped = false;
            int ticks = 0;
            for (; ticks < 180 && !escaped; ticks++)
            {
                Step(walker);
                escaped = walker.Grounded && walker.Pos.y >= floorTop - 0.01f;
            }

            // Assert
            Assert.IsTrue(escaped, $"still in the pit after 3 s (pos {walker.Pos})");
            Assert.IsFalse(_level.Map.Overlaps(walker.Box), "ended inside a wall");
        }

        [Test]
        public void ChasingWalkerAtLedge_MovesAgainWithinTwoSeconds()
        {
            // Arrange: walker on the platform right at its left ledge, Torun below on the lower floor (seen, unreachable).
            UseMap(Ledge);
            _level.Player.Pos = _level.Map.TileBottom(3, 6);
            var walker = Enemy.Create(_level, WalkerDef(), new Vector2(118f, 64f));
            for (int i = 0; i < 15; i++) Step(walker);
            float edgeX = walker.Pos.x;
            Assert.IsTrue(walker.Grounded && walker.LedgeAhead(-1f), "precondition: waits at the ledge");

            // Act
            bool moved = false;
            for (int i = 0; i < 120 && !moved; i++)
            {
                Step(walker);
                Assert.GreaterOrEqual(walker.Pos.y, 64f - 0.01f, "walked off the ledge");
                moved = Mathf.Abs(walker.Pos.x - edgeX) > 4f;
            }

            // Assert
            Assert.IsTrue(moved, $"still standing at the ledge after 2 s (x {walker.Pos.x}, edge {edgeX})");
        }

        [Test]
        public void FlyerReturningWithHomeBehindWall_DoesNotStayAgainstWallOverOneAndAHalfSeconds()
        {
            // Arrange: home in the left chamber, the flyer in the right one 8 px above home height, put into Return.
            UseMap(Wall);
            _level.Player = null;
            var flyer = (Flyer)Enemy.Create(_level, FlyerDef(), new Vector2(64f, 48f)); // home (64, 52)
            flyer.Pos = new Vector2(160f, 60f);
            var state = typeof(Flyer).GetField("_s", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(state);
            state.SetValue(flyer, Enum.Parse(state.FieldType, "Return"));

            // Act: longest unbroken time touching a side wall over 6 s.
            int run = 0, worst = 0;
            for (int i = 0; i < 360; i++)
            {
                Step(flyer);
                var b = flyer.Box;
                bool touching = _level.Map.Overlaps(new Rect(b.x - 1f, b.y, b.width, b.height)) ||
                                _level.Map.Overlaps(new Rect(b.x + 1f, b.y, b.width, b.height));
                run = touching ? run + 1 : 0;
                worst = Mathf.Max(worst, run);
            }

            // Assert
            Assert.LessOrEqual(worst * Dt, 1.5f, $"pressed against the wall for {worst * Dt:0.00} s (pos {flyer.Pos})");
        }
    }
}

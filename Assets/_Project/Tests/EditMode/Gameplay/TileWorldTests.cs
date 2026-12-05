using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;
using System.Linq;
using System.Reflection;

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

        public class CombatVisualTests
        {
            GameObject _root;
            GameInput _input;
            Level _level;
            GameplayData _data;

            [SetUp]
            public void SetUp()
            {
                var db = Resources.Load<GameDatabase>("GameDatabase");
                Assert.IsNotNull(db);
                _data = GameplayData.Load(db);
                _root = new GameObject("CombatVisualTests");
                _input = new GameInput();
                _level = new Level(new GameSession(db), _data, 0, _root.transform, _input, null);
            }

            [TearDown]
            public void TearDown()
            {
                _input?.Dispose();
                if (_root != null) Object.DestroyImmediate(_root);
            }

            SpriteRenderer[] Effects(string spriteName) => _level.Root.GetComponentsInChildren<SpriteRenderer>()
                .Where(s => s.gameObject.name == "Fx" && s.sprite != null && s.sprite.name == spriteName).ToArray();

            [Test]
            public void BoltWallImpact_PlaysSparkAtWall()
            {
                Vector2 start = Vector2.zero, end = Vector2.zero;
                bool found = false;
                for (int y = 1; y < _level.Map.Height - 1 && !found; y++)
                    for (int x = 1; x < _level.Map.Width - 1 && !found; x++)
                    {
                        var p = new Vector2(x * 16f + 8f, y * 16f + 8f);
                        if (!_level.Map.IsSolidPoint(p) && _level.Map.IsSolidPoint(p + Vector2.right * 16f))
                        { start = p; end = p + Vector2.right * 16f; found = true; }
                    }
                Assert.IsTrue(found);
                var bolt = new Projectile { Kind = ProjKind.Bolt, Pos = start, Vel = end - start, Life = 2f, Radius = 3f };
                _level.Projectiles.Add(bolt);
                typeof(Level).GetMethod("TickProjectiles", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_level, new object[] { 1f });
                Assert.IsTrue(bolt.Dead);
                var spark = Effects("hit_spark").Single();
                Assert.Greater(spark.transform.position.x * 16f, start.x);
                Assert.Less(spark.transform.position.x * 16f, end.x);
            }

            [Test]
            public void BoltEnemyImpact_PlaysSameSparkAndDealsDamage()
            {
                var enemy = Enemy.Create(_level, _data.Rat, new Vector2(100f, 100f));
                _level.Enemies.Add(enemy);
                var bolt = new Projectile { Kind = ProjKind.Bolt, Pos = enemy.Center - Vector2.right * 8f, Vel = Vector2.right * 8f, Life = 2f, Radius = 3f, Damage = 1f };
                _level.Projectiles.Add(bolt);
                typeof(Level).GetMethod("TickProjectiles", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_level, new object[] { 1f });
                Assert.IsTrue(bolt.Dead);
                Assert.AreEqual(enemy.MaxHp - 1f, enemy.Hp);
                Assert.AreEqual(1, Effects("hit_spark").Length);
            }

            [Test]
            public void PaperGust_SendsPaperInAttackDirection()
            {
                _level.PaperGust(new Vector2(100f, 100f), Vector2.left, 110f, 25f);
                var paper = Effects("gust_paper");
                Assert.AreEqual(12, paper.Length);
                var effects = (System.Collections.Generic.List<Fx>)typeof(Level).GetField("_fx", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_level);
                foreach (var fx in effects)
                {
                    var before = fx.Sr.transform.position;
                    fx.Tick(0.1f);
                    Assert.Less(fx.Sr.transform.position.x, before.x);
                }
            }

            [TestCase(true)]
            [TestCase(false)]
            public void EnemyDeath_LeavesIndependentVisualWithOrWithoutClip(bool hasClip)
            {
                var def = Object.Instantiate(_data.Slime);
                try
                {
                    def.onDeath = null;
                    if (!hasClip) def.deathClip = null;
                    else Assert.IsNotNull(def.deathClip);
                    var enemy = Enemy.Create(_level, def, new Vector2(100f, 100f));
                    enemy.Hurt(new Hit { Damage = def.hp + 1f, Kind = HitKind.Melee, Dir = Vector2.right });
                    Assert.IsTrue(enemy.Dead);
                    Assert.AreEqual(8, Effects("shard").Length);
                    var visuals = _level.Root.GetComponentsInChildren<SpriteRenderer>().Where(s => s.gameObject.name == "Fx").ToArray();
                    Assert.IsTrue(visuals.Any(s => s.sortingOrder == Order.Enemy && (hasClip ? s.GetComponent<Animator>() != null : s.sprite == enemy.Sr.sprite)));
                }
                finally { Object.DestroyImmediate(def); }
            }

            [TestCase("big_ferment")]
            [TestCase("waiting_princess")]
            public void ArmorBreak_EmitsShardsOnce(string id)
            {
                var def = Object.Instantiate(_data.Boss);
                try
                {
                    def.id = id; def.armor = 10f; def.hp = 100f; def.phaseThreshold = 0f;
                    var boss = new BossFerment(_level, _data, new Vector2(100f, 100f), def) { Active = true };
                    var hit = new Hit { Kind = HitKind.Melee, ArmorDamage = 10f, Dir = Vector2.right };
                    boss.Hurt(hit);
                    Assert.AreEqual(0f, boss.Armor);
                    Assert.AreEqual(14, Effects("shard").Length);
                    boss.Hurt(hit);
                    Assert.AreEqual(14, Effects("shard").Length);
                }
                finally { Object.DestroyImmediate(def); }
            }

            [Test]
            public void Fx_FadesLinearlyAndMovesInWorldPixels()
            {
                var sr = Vis.Sprite(_level.Root, "TestFx", PlaceholderArt.White, Order.Enemy, Vector2.zero);
                sr.color = new Color(1f, 1f, 1f, 0.8f);
                var fx = new Fx { Sr = sr, Life = 1f, MaxLife = 1f, Velocity = new Vector2(16f, 0f) };
                fx.Tick(0.25f); fx.Tick(0.25f);
                Assert.AreEqual(0.4f, sr.color.a, 0.001f);
                Assert.AreEqual(0.5f, sr.transform.position.x, 0.001f);
            }
        }
    }
}

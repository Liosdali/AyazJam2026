using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using IstenmeyenMiras.Gameplay;

namespace IstenmeyenMiras.Tests
{
    public class KilerRouteTests
    {
        const float Dt = 1f / 60f;
        Keyboard keyboard;
        GameInput input;
        GameDatabase db;
        HeirloomDefinition handicap;
        GameObject host;
        Level level;
        GameSession session;
        InputSettings.UpdateMode previousMode;
        InputSettings.EditorInputBehaviorInPlayMode previousFocus;
        InputSettings.BackgroundBehavior previousBackground;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            previousMode = InputSystem.settings.updateMode;
            previousFocus = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            input = new GameInput();
            input.Enable();
            db = Object.Instantiate(Resources.Load<GameDatabase>("GameDatabase"));
            db.runRules = Object.Instantiate(db.runRules);
            handicap = ScriptableObject.CreateInstance<HeirloomDefinition>();
            handicap.modifiers.spd = handicap.modifiers.jump = 0.01f;
            db.runRules.startingHeirlooms = new[] { handicap };
            host = new GameObject("Route test");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            level?.Destroy();
            Object.Destroy(host); Object.Destroy(handicap); Object.Destroy(db.runRules); Object.Destroy(db);
            input.Dispose();
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = previousMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousFocus;
            InputSystem.settings.backgroundBehavior = previousBackground;
            yield return new ExitPlayMode();
        }

        void EnterKiler()
        {
            session = new GameSession(db);
            session.RequestEnterTower();
            level = new Level(session, GameplayData.Load(db), 1, host.transform, input, host.AddComponent<Camera>());
            Assert.AreEqual(49f, session.Stats().Speed, 0.001f);
            Assert.AreEqual(0.6f, session.Stats().JumpEff, 0.001f);
        }

        void Press(params Key[] keys)
        {
            InputSystem.Update();
            InputState.Change(keyboard, new KeyboardState(keys));
        }

        // Follow the route with the real player controller. Only the player advances during traversal,
        // so an enemy shove, rat buff or death cannot supply the momentum needed to pass a ledge.
        void WalkTo(string goal, System.Func<Vector2, bool> reached, int direction, bool shaft = false, float jumpFromX = float.PositiveInfinity)
        {
            var p = level.Player;
            bool jumpHeld = false;
            int wallJumps = 0;
            for (int frame = 0; frame < 2400; frame++)
            {
                if (reached(p.Pos))
                {
                    if (shaft)
                    {
                        TestContext.WriteLine($"{goal}: {wallJumps} duvar sıçraması");
                        Assert.That(wallJumps, Is.InRange(1, 6), goal);
                    }
                    return;
                }
                bool jump = (p.WallAhead(direction) || p.Pos.x >= jumpFromX) && p.Grounded;
                if (shaft && !p.Grounded && p.Vel.y < 175f)
                    jump |= p.WallAhead(-1) || p.WallAhead(1);
                if (jumpHeld) jump = p.Vel.y > (shaft ? 175f : 0f);
                var arrow = direction > 0 ? Key.D : Key.A;
                if (jump) Press(arrow, Key.Space); else Press(arrow);
                Assert.AreEqual(direction, input.Horizontal, "Horizontal input");
                jumpHeld = jump;
                bool airborne = !p.Grounded;
                float vy = p.Vel.y;
                p.SampleInput(Dt);
                p.Tick(Dt);
                if (airborne && p.Vel.y > vy && p.Vel.y > 175f) wallJumps++;
            }
            Assert.Fail($"{goal}: Torun {p.Pos}, velocity {p.Vel}, grounded {p.Grounded}");
        }

        void Traverse(bool hunch, bool sticky = false)
        {
            if (hunch) handicap.behaviourFlags = HeirloomBehaviour.Hunch;
            EnterKiler();
            if (sticky)
                level.Zones.Add(new HazardZone { Kind = ZoneKind.Sticky, Def = level.Data.StickyFloor,
                    Rect = new Rect(0, 0, level.Map.WidthPx, level.Map.HeightPx), Permanent = true });
            WalkTo("A şaft girişi", p => p.x >= 56 * 16 + 5, 1);
            WalkTo("A şaft çıkışı", p => p.y >= 144, 1, true);
            WalkTo("B şaft girişi", p => p.x <= 2 * 16, -1);
            WalkTo("B şaft çıkışı", p => p.y >= 272, -1, true);
            WalkTo("Kavanoz Kapısı", p => p.x >= 42 * 16, 1);
            Assert.AreEqual(hunch ? 10 : 14, level.Player.Size.y);
            WalkTo("Kasa", p => p.x >= 43 * 16 && p.y >= 304, 1);
            WalkTo("Birinci raf", p => p.x >= 46 * 16 && p.y >= 336, 1, jumpFromX: 44 * 16);
            WalkTo("İkinci raf", p => p.x >= 50 * 16 + 5 && p.y >= 336, 1, jumpFromX: 49 * 16 - 5);
            var boss = level.Boss;
            boss.Tick(Dt);
            Assert.IsTrue(boss.Active);
            boss.Hurt(new Hit { Damage = 100000, ArmorDamage = boss.MaxArmor });
            boss.Tick(boss.defeatDelay + Dt);
            Assert.IsTrue(boss.Dead && level.StairsOpen);
            WalkTo("Çıkış", p => p.x >= 58 * 16 && p.y >= 384, 1);
            Press(Key.E);
            level.Tick(Dt);
            Assert.AreEqual(GamePhase.SliceEnd, session.Phase);
        }

        [UnityTest] public IEnumerator StandardBodyCompletesRoute() { Traverse(false); yield break; }
        [UnityTest] public IEnumerator HunchedBodyCompletesRoute() { Traverse(true); yield break; }
        [UnityTest] public IEnumerator StickyGroundAtFloorsCompletesRoute() { Traverse(false, true); yield break; }

        [UnityTest]
        public IEnumerator ShelfAvoidsSlamAndPocketBecomesPoisonous()
        {
            EnterKiler();
            var boss = level.Boss;
            var p = level.Player;
            p.Pos = level.Map.TileBottom(46, 8);
            float hp = p.Hp;
            WaitForSlam();
            Assert.AreEqual(hp, p.Hp, "64 px above the landing, the shelf should clear the 48 px slam.");
            Assert.AreEqual(2, level.Projectiles.Count(pr => pr.Kind == ProjKind.Wave));
            p.Pos = level.Map.TileBottom(41, 12);
            WaitForSlam();
            Assert.Less(p.Hp, hp, "Slam still threatens the pocket.");
            Assert.IsFalse(level.Map.Overlaps(boss.Box), "The slam must not leave the boss inside the crate or wall.");
            Assert.IsFalse(boss.Box.Overlaps(p.Box), "Torun fits in the pocket; the 40 px boss cannot.");

            boss.Hurt(new Hit { ArmorDamage = boss.MaxArmor });
            boss.Hurt(new Hit { Damage = boss.MaxHp / 2 });
            for (int i = 0; i < 290; i++) boss.Tick(Dt);
            Assert.AreEqual(2, boss.Phase);
            var gas = level.Zones.Where(z => z.Kind == ZoneKind.Vapour).OrderBy(z => z.Rect.xMin).ToArray();
            Assert.AreEqual(2, gas.Length);
            Assert.AreEqual(64f, gas[0].Rect.width);
            Assert.AreEqual(64f, gas[1].Rect.width);
            Assert.AreEqual(160f, gas[1].Rect.xMin - gas[0].Rect.xMax);
            Assert.IsTrue(gas[0].Overlaps(p.Box));
            hp = p.Hp;
            do { level.Tick(Dt); } while (level.GameDt <= 0f);
            Assert.LessOrEqual(p.Hp, hp - gas[0].Def.damage + 0.05f);
            Assert.Greater(gas[0].TickTimer, 0f);
            foreach (int x in new[] { 45, 48, 50, 52 })
            {
                p.Pos = level.Map.TileBottom(x, 8);
                Assert.IsFalse(gas.Any(z => z.Overlaps(p.Box)), $"Shelf at {x}");
            }
            yield break;
        }

        void WaitForSlam()
        {
            int initial = level.Projectiles.Count(pr => pr.Kind == ProjKind.Wave);
            for (int i = 0; i < 900; i++)
            {
                level.Boss.Tick(Dt);
                if (level.Projectiles.Count(pr => pr.Kind == ProjKind.Wave) > initial) return;
            }
            Assert.Fail("Boss did not complete a slam.");
        }
    }
}

using NUnit.Framework;
using UnityEngine;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Boss-room seal state machine (door closes when Torun is fully inside, opens when the boss is dead).</summary>
    public class ArenaSealTests
    {
        const float Tween = 0.3f;
        const float Dt = 0.1f;
        // Door x40 rows 11-12 style: world rect 16 wide; arena to the right of it.
        static readonly Rect Door = new Rect(640f, 32f, 16f, 48f);
        static readonly Rect Arena = new Rect(640f, 0f, 320f, 224f);

        static ArenaSeal Make(float tween = Tween, bool enabled = true) => new ArenaSeal(enabled, tween);
        static SealInput Inside(bool alive = true) => new SealInput { PlayerFullyInside = true, DoorBlocked = false, BossAlive = alive };
        static SealInput Outside() => new SealInput { PlayerFullyInside = false, DoorBlocked = false, BossAlive = true };

        [Test]
        public void FreshSeal_IsOpenAndNotSolid()
        {
            var s = Make();
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
            Assert.AreEqual(0f, s.Progress);
        }

        [Test]
        public void PlayerOutside_NeverSeals()
        {
            var s = Make();
            for (int i = 0; i < 20; i++) s.Tick(Dt, Outside());
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
        }

        [Test]
        public void PlayerFullyInside_BossAlive_ClosesThenSeals()
        {
            var s = Make();
            s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Closing, s.State);
            Assert.IsTrue(s.IsSolid, "solid from the first closing frame so nobody slips out");
            s.Tick(Dt, Inside()); s.Tick(Dt, Inside()); s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Sealed, s.State);
            Assert.AreEqual(1f, s.Progress, 1e-4f);
        }

        [Test]
        public void PlayerStandingInDoorway_DefersSeal()
        {
            var s = Make();
            // Not fully inside: the player box still overlaps the doorway.
            for (int i = 0; i < 10; i++) s.Tick(Dt, Outside());
            Assert.IsFalse(s.IsSolid);
            s.Tick(Dt, Inside());
            Assert.IsTrue(s.IsSolid);
        }

        [Test]
        public void BodyInDoorway_DefersSeal_NeverTrapsAnything()
        {
            var s = Make();
            var blocked = Inside(); blocked.DoorBlocked = true;
            for (int i = 0; i < 10; i++) s.Tick(Dt, blocked);
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
            s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Closing, s.State);
        }

        [Test]
        public void BossDead_OpensSealedDoor()
        {
            var s = Make();
            for (int i = 0; i < 5; i++) s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Sealed, s.State);
            s.Tick(Dt, Inside(false));
            Assert.AreEqual(SealState.Opening, s.State);
            Assert.IsFalse(s.IsSolid, "open for the stairs flow immediately");
            for (int i = 0; i < 5; i++) s.Tick(Dt, Inside(false));
            Assert.AreEqual(SealState.Open, s.State);
            Assert.AreEqual(0f, s.Progress);
        }

        [Test]
        public void BossDefeatedWhileClosing_ReversesFromCurrentProgress_AndNeverReseals()
        {
            var s = Make();
            s.Tick(Dt, Inside());
            s.Tick(Dt, Inside());
            float mid = s.Progress;
            Assert.AreEqual(SealState.Closing, s.State);
            s.Tick(Dt, Inside(false));
            Assert.AreEqual(SealState.Opening, s.State);
            Assert.Less(s.Progress, mid);
            for (int i = 0; i < 10; i++) s.Tick(Dt, Inside(true)); // even a stale "alive" never closes it again
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
        }

        [Test]
        public void BossAlreadyDead_NeverSeals()
        {
            var s = Make();
            for (int i = 0; i < 10; i++) s.Tick(Dt, Inside(false));
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
        }

        [Test]
        public void Disabled_NeverSeals()
        {
            var s = Make(Tween, false);
            for (int i = 0; i < 10; i++) s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Open, s.State);
            Assert.IsFalse(s.IsSolid);
        }

        [Test]
        public void ZeroTween_SealsInstantly()
        {
            var s = Make(0f);
            s.Tick(Dt, Inside());
            Assert.AreEqual(SealState.Sealed, s.State);
            s.Tick(Dt, Inside(false));
            s.Tick(Dt, Inside(false));
            Assert.AreEqual(SealState.Open, s.State);
        }

        [Test]
        public void FrozenFrame_ZeroDt_DoesNotAdvanceTween()
        {
            var s = Make();
            s.Tick(Dt, Inside());
            float p = s.Progress;
            s.Tick(0f, Inside());
            Assert.AreEqual(p, s.Progress);
        }

        [Test]
        public void NewSealAfterDeath_StartsOpen()
        {
            var dead = Make();
            for (int i = 0; i < 5; i++) dead.Tick(Dt, Inside());
            Assert.IsTrue(dead.IsSolid);
            var respawn = Make(); // the level is rebuilt on death: a fresh ArenaSeal
            Assert.AreEqual(SealState.Open, respawn.State);
            Assert.IsFalse(respawn.IsSolid);
        }

        // ---------- geometry helper ----------

        [Test]
        public void IsFullyInside_RequiresWholeBoxPastDoor()
        {
            var inside = new Rect(660f, 32f, 10f, 14f);
            var straddling = new Rect(650f, 32f, 10f, 14f); // xMin 650 < door.xMax 656
            var touching = new Rect(656f, 32f, 10f, 14f);   // xMin == door.xMax
            Assert.IsTrue(ArenaSeal.IsFullyInside(inside, Door, Arena));
            Assert.IsFalse(ArenaSeal.IsFullyInside(straddling, Door, Arena));
            Assert.IsTrue(ArenaSeal.IsFullyInside(touching, Door, Arena));
        }

        [Test]
        public void IsFullyInside_OutsideSide_IsFalse()
        {
            var outside = new Rect(600f, 32f, 10f, 14f);
            Assert.IsFalse(ArenaSeal.IsFullyInside(outside, Door, Arena));
        }

        [Test]
        public void IsFullyInside_DoorOnRightSide_Mirrors()
        {
            var arena = new Rect(0f, 0f, 320f, 224f);
            var door = new Rect(320f, 32f, 16f, 48f);
            Assert.IsTrue(ArenaSeal.IsFullyInside(new Rect(300f, 32f, 10f, 14f), door, arena));
            Assert.IsFalse(ArenaSeal.IsFullyInside(new Rect(314f, 32f, 10f, 14f), door, arena));
        }
    }
}

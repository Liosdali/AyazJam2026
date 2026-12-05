using System.Collections;
using System.Linq;
using System.Reflection;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IstenmeyenMiras.Tests
{
    public class KilerReentryTests
    {
        // Inspect the floor built by the same director that handles the tower door in Game.unity.
        static Level CurrentFloor(GameplayDirector director) =>
            (Level)typeof(GameplayDirector).GetField("_level", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(director);

        [UnityTest]
        public IEnumerator DeathRebuildsKilerAndRestartClearsRunHistory()
        {
            yield return new EnterPlayMode();
            var host = new GameObject("Kiler re-entry test");
            try
            {
                var session = new GameSession(Resources.Load<GameDatabase>("GameDatabase"));
                var director = host.AddComponent<GameplayDirector>();
                director.enabled = false; // Advance the simulation explicitly.
                director.Init(session);
                session.RequestStart();
                session.RequestOpeningDone();
                session.RequestEnterTower();
                var floor = CurrentFloor(director);
                var start = floor.Player.Pos;
                var initialHeirlooms = session.Run.OwnedHeirlooms.ToArray();
                floor.Tick(1f / 60f);
                var initialEnemies = floor.Enemies.Select(e => e.Def.id).ToArray();
                var manaOrb = floor.Orbs.Single(o => !o.Heal);
                floor.Player.Pos = manaOrb.Pos;
                floor.Tick(1f / 60f);
                Assert.IsFalse(floor.Orbs.Contains(manaOrb));
                var rat = floor.Enemies.First(e => e is PotionRat);
                rat.Hurt(new Hit { Damage = rat.Hp });
                Assert.IsTrue(rat.Dead);
                var boss = floor.Boss;
                boss.Active = true;
                boss.Hurt(new Hit { Damage = 100000, ArmorDamage = boss.Armor });
                boss.Tick(boss.defeatDelay + 0.01f);
                Assert.IsTrue(boss.Dead && floor.StairsOpen && floor.Map.HiddenStepsSolid);

                var deathPosition = floor.Player.Pos;
                session.ReportPlayerDied(DeathCause.Poison, deathPosition);
                Assert.AreEqual(GamePhase.Wheel, session.Phase);
                var granted = session.LastDeath.ChosenHeirloom;
                Assert.IsNotNull(granted);
                session.RequestWheelDone();
                Assert.IsTrue(CurrentFloor(director).IsHub);
                session.RequestEnterTower();
                var next = CurrentFloor(director);
                Assert.AreEqual(start, next.Player.Pos);
                Assert.AreEqual(next.Boss.MaxHp, next.Boss.Hp);
                Assert.AreEqual(next.Boss.MaxArmor, next.Boss.Armor);
                Assert.AreEqual(1, next.Boss.Phase);
                Assert.IsFalse(next.Boss.Dead || next.StairsOpen || next.Map.HiddenStepsSolid);
                Assert.AreEqual(1, next.Orbs.Count(o => o.Heal));
                Assert.AreEqual(1, next.Orbs.Count(o => !o.Heal));
                next.Tick(1f / 60f);
                CollectionAssert.AreEquivalent(initialEnemies, next.Enemies.Select(e => e.Def.id));
                Assert.IsTrue(next.Enemies.All(e => !e.Dead && e.Hp == e.MaxHp));
                Assert.AreEqual(4, session.Run.StonesLeft);
                CollectionAssert.AreEquivalent(initialHeirlooms.Concat(new[] { granted }), session.Run.OwnedHeirlooms);
                var marker = session.Run.GetMarkersForFloor(1).Single();
                Assert.AreEqual(deathPosition, marker.Position);
                Assert.AreEqual(1, marker.Attempt);
                Assert.IsNotNull(next.Root.Find("DeathMarker"));

                for (int death = 2; death <= 5; death++)
                {
                    session.ReportPlayerDied(DeathCause.Bite, start);
                    if (death < 5) { session.RequestWheelDone(); session.RequestEnterTower(); }
                }
                Assert.AreEqual(GamePhase.GameOver, session.Phase);
                Assert.IsNull(session.LastDeath.Wheel);
                session.RequestRestart();
                session.RequestStart();
                session.RequestOpeningDone();
                session.RequestEnterTower();
                Assert.AreEqual(5, session.Run.StonesLeft);
                Assert.IsEmpty(session.Run.DeathMarkers);
                Assert.IsNull(CurrentFloor(director).Root.Find("DeathMarker"));
                CollectionAssert.AreEquivalent(initialHeirlooms, session.Run.OwnedHeirlooms);
            }
            finally { Object.Destroy(host); }
            yield return new ExitPlayMode();
        }
    }
}

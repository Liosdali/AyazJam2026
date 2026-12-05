using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Explicit Torun motion transition table, design/gdd/dynamic-flow.md §3.2 (tongue/roll interaction).</summary>
    public class PlayerMotionRulesTests
    {
        [Test] public void Normal_To_Rolling_Allowed() => Assert.IsTrue(PlayerMotionRules.Allowed(PlayerMotion.Normal, PlayerMotion.Rolling));
        [Test] public void Rolling_To_Pulling_Disallowed() => Assert.IsFalse(PlayerMotionRules.Allowed(PlayerMotion.Rolling, PlayerMotion.Pulling));
        [Test] public void Pulling_To_Rolling_Allowed() => Assert.IsTrue(PlayerMotionRules.Allowed(PlayerMotion.Pulling, PlayerMotion.Rolling));
        [Test] public void Rolling_To_Normal_Allowed() => Assert.IsTrue(PlayerMotionRules.Allowed(PlayerMotion.Rolling, PlayerMotion.Normal));

        [Test]
        public void Dead_IsTerminal_AndReachableFromAll()
        {
            foreach (PlayerMotion to in System.Enum.GetValues(typeof(PlayerMotion)))
                Assert.IsFalse(PlayerMotionRules.Allowed(PlayerMotion.Dead, to), "Dead -> " + to);
            foreach (PlayerMotion from in new[] { PlayerMotion.Normal, PlayerMotion.Rolling, PlayerMotion.Pulling })
                Assert.IsTrue(PlayerMotionRules.Allowed(from, PlayerMotion.Dead), from + " -> Dead");
        }

        [Test]
        public void NoSelfTransitions()
        {
            foreach (PlayerMotion m in System.Enum.GetValues(typeof(PlayerMotion)))
                Assert.IsFalse(PlayerMotionRules.Allowed(m, m), m.ToString());
        }
    }
}

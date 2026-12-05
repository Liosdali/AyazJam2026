using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    public class HeirloomRulesTests
    {
        private TestData _data;
        private HeirloomDefinition _inat;
        private HeirloomDefinition _other;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            var pool = _data.Heirlooms();
            _inat = TestData.ById(pool, "dedenin_inadi");
            _other = TestData.ById(pool, "titreme");
        }

        [TearDown]
        public void TearDown() => _data.Dispose();

        [Test]
        public void DedeninInadi_BlocksHealOrbPickup()
        {
            Assert.IsFalse(HeirloomRules.CanPickupHealOrb(new[] { _other, _inat }));
        }

        [Test]
        public void WithoutDedeninInadi_HealOrbPickupAllowed()
        {
            Assert.IsTrue(HeirloomRules.CanPickupHealOrb(new[] { _other }));
        }

        [TestCase(9.9f, 1.6f)]
        [TestCase(1f, 1.6f)]
        [TestCase(10f, 1f)]
        [TestCase(50f, 1f)]
        public void DedeninInadi_DamageMultiplierBelowTenPercent(float hp, float expected)
        {
            Assert.AreEqual(expected, HeirloomRules.OutgoingDamageMultiplier(new[] { _inat }, hp, 100f), 1e-6f);
        }

        [Test]
        public void WithoutDedeninInadi_NoLowHpBonus()
        {
            Assert.AreEqual(1f, HeirloomRules.OutgoingDamageMultiplier(new[] { _other }, 1f, 100f), 1e-6f);
        }
    }
}

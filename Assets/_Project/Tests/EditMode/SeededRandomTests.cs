using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            for (int i = 0; i < 1000; i++)
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentSequences()
        {
            var a = new SeededRandom(1);
            var b = new SeededRandom(2);
            int same = 0;
            for (int i = 0; i < 100; i++)
                if (a.NextUInt() == b.NextUInt()) same++;
            Assert.Less(same, 5);
        }

        [Test]
        public void Next01_StaysInUnitInterval()
        {
            var r = new SeededRandom(7);
            for (int i = 0; i < 10000; i++)
            {
                double v = r.Next01();
                Assert.GreaterOrEqual(v, 0.0);
                Assert.Less(v, 1.0);
            }
        }

        [Test]
        public void RangeInt_StaysWithinBounds()
        {
            var r = new SeededRandom(9);
            for (int i = 0; i < 10000; i++)
            {
                int v = r.Range(3, 8);
                Assert.That(v, Is.InRange(3, 7));
            }
        }

        [Test]
        public void WeightedIndex_NeverPicksZeroWeight()
        {
            var r = new SeededRandom(11);
            var w = new[] { 0f, 1f, 0f, 2f };
            for (int i = 0; i < 5000; i++)
            {
                int idx = r.WeightedIndex(w);
                Assert.That(idx == 1 || idx == 3, "picked " + idx);
            }
        }

        [Test]
        public void WeightedIndex_AllZero_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, new SeededRandom(1).WeightedIndex(new[] { 0f, 0f }));
        }

        [Test]
        public void WeightedIndex_MatchesWeightsOverManySamples()
        {
            var r = new SeededRandom(123);
            var w = new[] { 1f, 3f };
            int ones = 0;
            const int n = 20000;
            for (int i = 0; i < n; i++)
                if (r.WeightedIndex(w) == 1) ones++;
            Assert.AreEqual(0.75, ones / (double)n, 0.02);
        }
    }
}

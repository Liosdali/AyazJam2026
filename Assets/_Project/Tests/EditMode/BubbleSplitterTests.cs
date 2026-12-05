using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    public class BubbleSplitterTests
    {
        [Test]
        public void ShortLine_StaysOneBubble()
        {
            Assert.AreEqual(1, BubbleSplitter.Split("Kısa satır.").Count);
        }

        [Test]
        public void LongLine_SplitsAtWordsWithoutChangingThem()
        {
            string text = "Adım atmadan önce niye dilekçe yazar gibi bekliyorsun evladım? Hızlan biraz, devlet memuru mu oldun başımıza! Bir de çay koy.";
            var parts = BubbleSplitter.Split(text);
            Assert.AreEqual(2, parts.Count);
            foreach (var p in parts) Assert.LessOrEqual(p.Length, 120);
            Assert.AreEqual(text, string.Join(" ", parts));
        }
    }
}

using System.Linq;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Integrity of the Kiler map (design/levels/kat-1-kiler.md, QA cases MAP-*).</summary>
    public class KilerMapTests
    {
        static readonly string[] Map = FloorMaps.Kiler;

        static int Count(char c) => Map.Sum(r => r.Count(ch => ch == c));

        [Test]
        public void Map_Is60By30()
        {
            Assert.AreEqual(30, Map.Length);
            foreach (var row in Map) Assert.AreEqual(60, row.Length, row);
        }

        [Test]
        public void EnemyCounts_MatchDesign()
        {
            // Arrange/Act: counts from the map. Assert: design §Quick Reference.
            Assert.AreEqual(1, Count('@'), "start");
            Assert.AreEqual(5, Count('P'), "Patlayan Turşu");
            Assert.AreEqual(7, Count('R'), "İksirli Fare");
            Assert.AreEqual(3, Count('J'), "Reçel Balçığı");
            Assert.AreEqual(6, Count('B'), "şişe rafı");
            Assert.AreEqual(1, Count('K'), "boss");
        }

        [Test]
        public void BossDoor_IsOpenGapInSolidWall()
        {
            // Door x40 rows 11-12 (FloorDefinition.bossDoor); wall above, floor below.
            Assert.AreEqual('.', Map[11][40]);
            Assert.AreEqual('.', Map[12][40]);
            Assert.AreEqual('#', Map[10][40]);
            Assert.AreEqual('#', Map[13][40]);
        }

        [Test]
        public void Shafts_AreTwoTilesWide()
        {
            // A→B shaft x56-57 rows 21-28, B→C shaft x1-2 rows 6-20: open, walled on both sides.
            for (int row = 21; row <= 28; row++)
            {
                Assert.AreEqual("..", Map[row].Substring(56, 2), $"A shaft row {row}");
                Assert.AreEqual('#', Map[row][58], $"A shaft right wall row {row}");
            }
            for (int row = 6; row <= 20; row++)
                Assert.AreEqual("..", Map[row].Substring(1, 2), $"B shaft row {row}");
        }
    }
}

using System.Linq;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Integrity of the two-storey Kiler map (tools/level-viewer/layouts.py `kiler`; counts from design/levels/kat-1-kiler.md §5).</summary>
    public class KilerMapTests
    {
        static readonly string[] Map = FloorMaps.Kiler;

        static int Count(char c) => Map.Sum(r => r.Count(ch => ch == c));

        static bool Solid(int x, int row, bool stairs) =>
            row < 0 || row >= Map.Length || x < 0 || x >= Map[0].Length || Map[row][x] == '#' || (stairs && Map[row][x] == 'x');

        [Test]
        public void Map_Is149By40()
        {
            Assert.AreEqual(40, Map.Length);
            foreach (var row in Map) Assert.AreEqual(149, row.Length, row);
        }

        [Test]
        public void EnemyCounts_MatchDesign()
        {
            // Arrange/Act: counts from the map. Assert: design §5 totals (about half of v2's 15).
            Assert.AreEqual(1, Count('@'), "start");
            Assert.AreEqual(3, Count('P'), "Patlayan Turşu");
            Assert.AreEqual(4, Count('R'), "İksirli Fare");
            Assert.AreEqual(1, Count('J'), "Reçel Balçığı");
            Assert.AreEqual(1, Count('B'), "şişe rafı");
            Assert.AreEqual(1, Count('K'), "boss");
        }

        [Test]
        public void BossDoor_IsOpenGapInSolidWall()
        {
            // Door x115 rows 10-15 (FloorDefinition.bossDoor); wall above, floor below.
            for (int row = 10; row <= 15; row++) Assert.AreEqual('.', Map[row][115], $"door row {row}");
            Assert.AreEqual('#', Map[9][115]);
            Assert.AreEqual('#', Map[16][115]);
        }

        [Test]
        public void Route_NeedsAtMostTwoTileJumps()
        {
            // Walk and jump from '@' with the worst-case jump (40 px: up 2 tiles, over 2 empty columns): the boss room
            // is reachable, and once the stairs turn solid the exit 'X' is too.
            Assert.IsTrue(Reachable(false).Any(c => c.x > 115), "boss");
            Assert.IsTrue(Reachable(true).Any(c => Map[c.row][c.x] == 'X'), "exit after boss");
        }

        static System.Collections.Generic.HashSet<(int row, int x)> Reachable(bool stairs)
        {
            int startRow = System.Array.FindIndex(Map, r => r.Contains('@'));
            var start = (startRow, Map[startRow].IndexOf('@'));
            var seen = new System.Collections.Generic.HashSet<(int row, int x)> { start };
            var queue = new System.Collections.Generic.Queue<(int row, int x)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var (r, x) = queue.Dequeue();
                foreach (int dir in new[] { -1, 1 })
                    for (int up = 0; up <= 2; up++)
                    {
                        int peak = r - up;
                        bool clear = true;
                        for (int k = 1; k <= up; k++) clear &= !Solid(x, r - k, stairs);   // head room to rise
                        for (int d = 1; d <= 3 && clear; d++)                                // up to 2 empty columns
                        {
                            int nx = x + d * dir;
                            if (Solid(nx, peak, stairs)) break;
                            int fr = peak;
                            while (!Solid(nx, fr + 1, stairs)) fr++;                         // land or fall
                            if (seen.Add((fr, nx))) queue.Enqueue((fr, nx));
                        }
                    }
            }
            return seen;
        }
    }
}

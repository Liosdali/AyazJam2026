using System.Collections.Generic;
using System.Linq;
using IstenmeyenMiras.Gameplay;
using NUnit.Framework;

namespace IstenmeyenMiras.Tests
{
    /// <summary>Every tower floor (1-5) can be played start to end: boss reachable, exit reachable once the stairs appear.</summary>
    public class TowerFloorsTests
    {
        static IEnumerable<int> Floors => Enumerable.Range(1, FloorMaps.TopFloor);

        [TestCaseSource(nameof(Floors))]
        public void Floor_Is40RowsWithStartBossAndExit(int floor)
        {
            // Arrange
            var map = FloorMaps.ForFloor(floor);
            // Act
            string all = string.Concat(map);
            // Assert
            Assert.IsNotNull(map);
            Assert.AreEqual(40, map.Length);
            foreach (var row in map) Assert.AreEqual(map[0].Length, row.Length);
            Assert.AreEqual(1, all.Count(c => c == '@'), "one start");
            Assert.AreEqual(1, all.Count(c => c == 'K'), "one boss");
            StringAssert.Contains("X", all);
            StringAssert.Contains("x", all);
        }

        [TestCaseSource(nameof(Floors))]
        public void Route_ReachesBossAndExitWithWorstCaseJump(int floor)
        {
            // Arrange: worst-case jump (40 px): up 2 tiles, across 2 empty columns.
            var map = FloorMaps.ForFloor(floor);
            int kRow = System.Array.FindIndex(map, r => r.Contains('K')), kX = map[kRow].IndexOf('K');
            // Act
            var before = Reachable(map, false);
            var after = Reachable(map, true);
            // Assert
            Assert.IsTrue(before.Any(c => c.row == kRow && System.Math.Abs(c.x - kX) <= 3), "boss");
            Assert.IsTrue(after.Any(c => map[c.row][c.x] == 'X'), "exit after boss");
        }

        [Test]
        public void TopFloor_IsFive()
        {
            Assert.AreEqual(5, FloorMaps.TopFloor);
            Assert.IsNull(FloorMaps.ForFloor(6));
        }

        static bool Solid(string[] m, int x, int row, bool stairs) =>
            row < 0 || row >= m.Length || x < 0 || x >= m[0].Length || m[row][x] == '#' || (stairs && m[row][x] == 'x');

        static HashSet<(int row, int x)> Reachable(string[] m, bool stairs)
        {
            int startRow = System.Array.FindIndex(m, r => r.Contains('@'));
            var start = (startRow, m[startRow].IndexOf('@'));
            var seen = new HashSet<(int row, int x)> { start };
            var queue = new Queue<(int row, int x)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var (r, x) = queue.Dequeue();
                foreach (int dir in new[] { -1, 1 })
                    for (int up = 0; up <= 2; up++)
                    {
                        bool clear = true;
                        for (int k = 1; k <= up; k++) clear &= !Solid(m, x, r - k, stairs);
                        int peak = r - up;
                        for (int d = 1; d <= 3 && clear; d++)
                        {
                            int nx = x + d * dir;
                            if (Solid(m, nx, peak, stairs)) break;
                            int fr = peak;
                            while (!Solid(m, nx, fr + 1, stairs)) fr++;
                            if (seen.Add((fr, nx))) queue.Enqueue((fr, nx));
                        }
                    }
            }
            return seen;
        }
    }
}

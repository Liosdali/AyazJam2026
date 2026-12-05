using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Tile grid built from a text map (one char per tile, row 0 = top, y down as in design §7.1).
    /// World space is in pixels with y up; tile (x, row) covers x*16..x*16+16 and (Height-1-row)*16..+16.
    /// Collision is exact axis-aligned sweeps against tile rects; outside the map counts as solid.
    /// Pure C#: unit-testable without a scene.
    /// </summary>
    public sealed class TileWorld
    {
        /// <summary>Pixels per tile (design: 16 px = 1 unit).</summary>
        public const float Tile = 16f;
        /// <summary>Hunch beam ('n') blocks only the top part of its tile, leaving a 12 px passage (design §5 Kambur).</summary>
        public const float BeamThickness = 4f;

        readonly char[,] _cells;
        public int Width { get; }
        public int Height { get; }
        /// <summary>Hidden steps ('x') become solid once the boss is dead (stairs open).</summary>
        public bool HiddenStepsSolid { get; set; }
        public float WidthPx => Width * Tile;
        public float HeightPx => Height * Tile;

        /// <summary>Builds the grid. Short rows are padded with '.'.</summary>
        public TileWorld(string[] rows)
        {
            Height = rows.Length;
            int w = 0;
            foreach (var r in rows) if (r.Length > w) w = r.Length;
            Width = w;
            _cells = new char[w, Height];
            for (int row = 0; row < Height; row++)
                for (int x = 0; x < w; x++)
                    _cells[x, row] = x < rows[row].Length ? rows[row][x] : '.';
        }

        /// <summary>Char at a tile; '#' outside the map.</summary>
        public char At(int x, int row) => x < 0 || row < 0 || x >= Width || row >= Height ? '#' : _cells[x, row];

        /// <summary>Bottom-centre of a tile in world px.</summary>
        public Vector2 TileBottom(int x, int row) => new Vector2(x * Tile + Tile * 0.5f, (Height - 1 - row) * Tile);
        /// <summary>Centre of a tile in world px.</summary>
        public Vector2 TileCenter(int x, int row) => TileBottom(x, row) + new Vector2(0f, Tile * 0.5f);
        /// <summary>World-px rect of a design tile rect (x, y-down, w, h).</summary>
        public Rect TileRectToWorld(RectInt r) => new Rect(r.x * Tile, (Height - r.y - r.height) * Tile, r.width * Tile, r.height * Tile);

        /// <summary>True if the char collides.</summary>
        public bool IsSolidChar(char c) => c == '#' || c == 'n' || (c == 'x' && HiddenStepsSolid);

        /// <summary>Solid part of a tile, if any.</summary>
        public bool SolidRect(int x, int row, out Rect r)
        {
            char c = At(x, row);
            float x0 = x * Tile, y0 = (Height - 1 - row) * Tile;
            if (c == 'n') { r = new Rect(x0, y0 + Tile - BeamThickness, Tile, BeamThickness); return true; }
            if (IsSolidChar(c)) { r = new Rect(x0, y0, Tile, Tile); return true; }
            r = default; return false;
        }

        void Range(Rect b, out int x0, out int x1, out int r0, out int r1)
        {
            x0 = Mathf.FloorToInt(b.xMin / Tile) - 1; x1 = Mathf.FloorToInt(b.xMax / Tile) + 1;
            int yb = Mathf.FloorToInt(b.yMin / Tile) - 1, yt = Mathf.FloorToInt(b.yMax / Tile) + 1;
            r0 = Height - 1 - yt; r1 = Height - 1 - yb;
        }

        /// <summary>True if any solid overlaps the box (strict overlap).</summary>
        public bool Overlaps(Rect box)
        {
            Range(box, out int x0, out int x1, out int r0, out int r1);
            for (int row = r0; row <= r1; row++)
                for (int x = x0; x <= x1; x++)
                    if (SolidRect(x, row, out var r) && r.xMin < box.xMax - 0.001f && r.xMax > box.xMin + 0.001f &&
                        r.yMin < box.yMax - 0.001f && r.yMax > box.yMin + 0.001f) return true;
            return false;
        }

        /// <summary>
        /// Makes the hidden steps ('x') solid (stairs open after the boss dies) and returns the offset that moves
        /// <paramref name="box"/> out of them if it now sits inside one (otherwise zero).
        /// </summary>
        public Vector2 OpenHiddenSteps(Rect box)
        {
            HiddenStepsSolid = true;
            if (!Overlaps(box)) return Vector2.zero;
            // Lift first (on a staircase that is where he would end up): the first tile top above his feet that frees him.
            int baseRow = Mathf.FloorToInt(box.yMin / Tile);
            for (int k = 1; k <= MaxUnstickTiles; k++)
            {
                var up = new Vector2(0f, (baseRow + k) * Tile - box.yMin);
                if (Overlaps(Shift(box, up))) continue;
                // Only through the steps themselves: never up through a wall or ceiling onto whatever lies above it.
                HiddenStepsSolid = false;
                bool blocked = Overlaps(Rect.MinMaxRect(box.xMin, box.yMin, box.xMax, box.yMax + up.y));
                HiddenStepsSolid = true;
                if (blocked) break;
                return up;
            }
            // No room above: the nearest free spot sideways at the same height, 1 px at a time.
            for (int d = 1; d <= MaxUnstickTiles * (int)Tile; d++)
                foreach (float s in new[] { -1f, 1f })
                {
                    var side = new Vector2(s * d, 0f);
                    if (!Overlaps(Shift(box, side))) return side;
                }
            return Vector2.zero;   // walled in: leave him; cannot happen with boss_room() stairs
        }

        /// <summary>How far <see cref="OpenHiddenSteps"/> looks for a free spot (boss_room() stairs are 5 tiles high).</summary>
        const int MaxUnstickTiles = 6;

        static Rect Shift(Rect r, Vector2 d) { r.position += d; return r; }

        /// <summary>True if a point is inside a solid.</summary>
        public bool IsSolidPoint(Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x / Tile), row = Height - 1 - Mathf.FloorToInt(p.y / Tile);
            return SolidRect(x, row, out var r) && r.Contains(p);
        }

        /// <summary>Moves a box horizontally; returns the allowed distance. <paramref name="hit"/> is true when blocked.</summary>
        public float MoveX(Rect box, float dx, out bool hit)
        {
            hit = false;
            if (dx == 0f) return 0f;
            var sweep = Rect.MinMaxRect(Mathf.Min(box.xMin, box.xMin + dx), box.yMin, Mathf.Max(box.xMax, box.xMax + dx), box.yMax);
            Range(sweep, out int x0, out int x1, out int r0, out int r1);
            for (int row = r0; row <= r1; row++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!SolidRect(x, row, out var r)) continue;
                    if (!(r.yMin < box.yMax - 0.001f && r.yMax > box.yMin + 0.001f)) continue;
                    if (dx > 0f && r.xMin >= box.xMax - 0.001f && r.xMin < box.xMax + dx) { dx = r.xMin - box.xMax; hit = true; }
                    else if (dx < 0f && r.xMax <= box.xMin + 0.001f && r.xMax > box.xMin + dx) { dx = r.xMax - box.xMin; hit = true; }
                }
            return dx;
        }

        /// <summary>Moves a box vertically; returns the allowed distance. <paramref name="hit"/> is true when blocked.</summary>
        public float MoveY(Rect box, float dy, out bool hit)
        {
            hit = false;
            if (dy == 0f) return 0f;
            var sweep = Rect.MinMaxRect(box.xMin, Mathf.Min(box.yMin, box.yMin + dy), box.xMax, Mathf.Max(box.yMax, box.yMax + dy));
            Range(sweep, out int x0, out int x1, out int r0, out int r1);
            for (int row = r0; row <= r1; row++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!SolidRect(x, row, out var r)) continue;
                    if (!(r.xMin < box.xMax - 0.001f && r.xMax > box.xMin + 0.001f)) continue;
                    if (dy > 0f && r.yMin >= box.yMax - 0.001f && r.yMin < box.yMax + dy) { dy = r.yMin - box.yMax; hit = true; }
                    else if (dy < 0f && r.yMax <= box.yMin + 0.001f && r.yMax > box.yMin + dy) { dy = r.yMax - box.yMin; hit = true; }
                }
            return dy;
        }

        /// <summary>Marches a ray in 2 px steps; returns the distance to the first solid or maxDist.</summary>
        public float Raycast(Vector2 from, Vector2 dir, float maxDist, out bool hit)
        {
            dir = dir.normalized;
            for (float d = 0f; d <= maxDist; d += 2f)
                if (IsSolidPoint(from + dir * d)) { hit = true; return d; }
            hit = false; return maxDist;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Geometry and timing of the per-boss signature attacks (production/todo-playtest-2026-12-05.md 6d, 6e), kept free of
    /// scene objects so the hurt areas can be tested. All positions are world px (y up); the warning rect a boss shows is
    /// always the same rect it damages.
    /// </summary>
    public static class BossMoves
    {
        /// <summary>Alpha of a defeated boss <paramref name="elapsed"/> s into its fade: 1 → 0 over <paramref name="duration"/>.</summary>
        public static float FadeAlpha(float elapsed, float duration) => duration <= 0f ? 0f : 1f - Mathf.Clamp01(elapsed / duration);

        /// <summary>
        /// Rain lanes (stamps, pillows): the first on Torun's x, the rest seeded across [minX, maxX], each at least
        /// <paramref name="width"/> + 8 px from the others so every lane can be read on its own.
        /// </summary>
        public static float[] RainLanes(float playerX, int count, float width, float minX, float maxX, SeededRandom rng)
        {
            float half = width * 0.5f;
            minX += half; maxX -= half;
            var lanes = new List<float> { Mathf.Clamp(playerX, minX, maxX) };
            for (int tries = 0; lanes.Count < count && tries < count * 20; tries++)
            {
                float x = rng.Range(minX, maxX);
                bool clear = true;
                foreach (var l in lanes) if (Mathf.Abs(l - x) < width + 8f) { clear = false; break; }
                if (clear) lanes.Add(x);
            }
            return lanes.ToArray();
        }

        /// <summary>Top of the first solid surface below <paramref name="ceilingY"/> at <paramref name="x"/>: where a dropped object lands.</summary>
        public static float LandY(TileWorld map, float x, float ceilingY, float minY, float fallback)
        {
            for (float y = ceilingY - TileWorld.Tile * 0.5f; y > minY; y -= TileWorld.Tile)
                if (map.IsSolidPoint(new Vector2(x, y))) return Mathf.Floor(y / TileWorld.Tile) * TileWorld.Tile + TileWorld.Tile;
            return fallback;
        }

        /// <summary>Hurt/warning rect of a rain lane: <paramref name="width"/> wide, from its landing surface up to the ceiling.</summary>
        public static Rect RainRect(float x, float width, float landY, float ceilingY) =>
            new Rect(x - width * 0.5f, landY, width, Mathf.Max(4f, ceilingY - landY));

        /// <summary>
        /// The frog's tongue band: from the boss's front edge towards <paramref name="dir"/>, <paramref name="length"/> px long,
        /// between <paramref name="low"/> and <paramref name="low"/> + <paramref name="height"/> above the boss's floor.
        /// Low enough that standing on a 2-tile platform (32 px) or jumping clears it.
        /// </summary>
        public static Rect TongueRect(float frontX, float dir, float length, float floorY, float low, float height) =>
            dir >= 0f ? new Rect(frontX, floorY + low, length, height) : new Rect(frontX - length, floorY + low, length, height);

        /// <summary>Tongue reach 0..1 at <paramref name="t"/> s: out over <paramref name="outTime"/>, held, back over <paramref name="outTime"/>.</summary>
        public static float TongueReach(float t, float outTime, float holdTime)
        {
            if (t <= 0f) return 0f;
            if (t < outTime) return t / outTime;
            if (t < outTime + holdTime) return 1f;
            return Mathf.Clamp01(1f - (t - outTime - holdTime) / outTime);
        }

        /// <summary>The soup flood: the arena floor between its inner walls, <paramref name="depth"/> px deep.</summary>
        public static Rect FloodRect(Rect arena, float floorY, float depth) =>
            new Rect(arena.xMin + TileWorld.Tile, floorY, arena.width - 2f * TileWorld.Tile, depth);

        /// <summary>Lid boomerang offset from its thrower at <paramref name="t"/> s: 0 → <paramref name="range"/> → 0 over <paramref name="duration"/>.</summary>
        public static float BoomerangOffset(float t, float range, float duration) =>
            duration <= 0f ? 0f : range * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));

        /// <summary>Lane the lid flies in: <paramref name="range"/> px from the thrower's x, <paramref name="low"/>..+<paramref name="height"/> above the floor.</summary>
        public static Rect BoomerangLane(float fromX, float dir, float range, float floorY, float low, float height) =>
            dir >= 0f ? new Rect(fromX, floorY + low, range, height) : new Rect(fromX - range, floorY + low, range, height);

        /// <summary>Where the witch reappears: on the arena side away from Torun, <paramref name="margin"/> px in from the wall.</summary>
        public static float TeleportX(float playerX, Rect arena, float margin)
        {
            float left = arena.xMin + TileWorld.Tile + margin, right = arena.xMax - TileWorld.Tile - margin;
            return playerX - left > right - playerX ? left : right;
        }

        /// <summary>Where the frog lands: the arena side away from its current x (it leaps across the room).</summary>
        public static float LeapX(float bossX, Rect arena, float margin)
        {
            float left = arena.xMin + TileWorld.Tile + margin, right = arena.xMax - TileWorld.Tile - margin;
            return bossX - left > right - bossX ? left : right;
        }
    }
}

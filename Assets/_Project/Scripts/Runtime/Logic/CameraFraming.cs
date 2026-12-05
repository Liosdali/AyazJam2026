using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Normal / boss-arena camera framing (user decision A). Holds a 0..1 blend that moves toward 1 while the wide
    /// (arena) framing is wanted and back to 0 otherwise, taking <c>transitionSeconds</c> end to end; sizes and centre
    /// follow a smoothstep of it. Feed it REAL (unscaled) dt. Pure C#.
    /// </summary>
    public sealed class CameraFraming
    {
        readonly float _seconds;

        /// <summary>Raw linear blend, 0 = normal framing, 1 = arena framing.</summary>
        public float Blend { get; private set; }
        /// <summary>Smoothstep of <see cref="Blend"/>.</summary>
        public float Eased => Blend * Blend * (3f - 2f * Blend);

        /// <param name="transitionSeconds">Full ease time; 0 = instant.</param>
        public CameraFraming(float transitionSeconds) { _seconds = Mathf.Max(0f, transitionSeconds); }

        /// <summary>Moves the blend toward the wanted framing.</summary>
        public void Tick(float dtReal, bool wide)
        {
            float target = wide ? 1f : 0f;
            if (_seconds <= 0f) { if (dtReal > 0f) Blend = target; return; }
            if (dtReal <= 0f) return;
            Blend = Mathf.MoveTowards(Blend, target, dtReal / _seconds);
        }

        /// <summary>Jumps to a framing without easing (level start).</summary>
        public void Snap(bool wide) { Blend = wide ? 1f : 0f; }

        /// <summary>Current view height in tiles.</summary>
        public float ViewHeightTiles(float normalTiles, float wideTiles) => Mathf.Lerp(normalTiles, wideTiles, Eased);

        /// <summary>Camera centre between the follow target and the arena centre (px).</summary>
        public Vector2 Center(Vector2 follow, Vector2 arenaCenter) => Vector2.Lerp(follow, arenaCenter, Eased);

        /// <summary>Keeps a view of half size (halfW, halfH) inside the map; a map smaller than the view is centred.</summary>
        public static Vector2 ClampToMap(Vector2 c, float halfW, float halfH, float mapW, float mapH)
        {
            c.x = mapW <= halfW * 2f ? mapW * 0.5f : Mathf.Clamp(c.x, halfW, mapW - halfW);
            c.y = mapH <= halfH * 2f ? mapH * 0.5f : Mathf.Clamp(c.y, halfH, mapH - halfH);
            return c;
        }
    }
}

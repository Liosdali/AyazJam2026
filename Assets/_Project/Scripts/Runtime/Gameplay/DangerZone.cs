using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// The one attack warning every boss and enemy uses, so Torun learns a single rule: a glowing patch of floor is about to hurt.
    /// A heat glow rises from the patch, a dashed outline marches round it (faster as the strike nears), four corner
    /// brackets close in from outside to the patch edge over the wind-up, and embers lift off the floor more and more often.
    /// For the last <see cref="UrgentTime"/> seconds it all turns hot orange, and a "!" bobs over the attacker.
    /// <see cref="Flash"/> marks the strike itself (light pop, floor ring, dust).
    /// Pass an empty rect for a "!" alone (attacks whose area is already drawn by their own sprite).
    /// Rects are in world px, y up, like <see cref="Body.Box"/>. Visual only: timing and hit areas are the caller's.
    /// </summary>
    public sealed class DangerZone
    {
        public const float UrgentTime = 0.15f;
        public Rect Rect => _r;
        static readonly Color Warn = new Color(1f, 0.22f, 0.14f), Urgent = new Color(1f, 0.62f, 0.22f); // urgent: hot orange, never white (white read as a glitch)
        const float BracketStart = 7f;   // px outside the patch the corner brackets start from

        readonly Level _l;
        readonly SpriteRenderer _glow, _dash, _bang;
        readonly SpriteRenderer[] _corners;
        Rect _r;
        float _t, _emberT, _dashT;
        int _phase, _emberN;
        readonly float _dur;
        readonly Vector2? _bangAt;

        public DangerZone(Level l, Rect px, float duration, Vector2? bangAt = null)
        {
            _l = l; _r = px; _dur = Mathf.Max(0.01f, duration); _bangAt = bangAt;
            if (px.width > 0f)
            {
                _glow = Vis.Sprite(l.Root, "DangerGlow", null, Order.Telegraph - 2, px.center);
                _dash = Vis.Sprite(l.Root, "DangerDash", null, Order.Telegraph - 1, px.center);
                _corners = new SpriteRenderer[4];
                for (int i = 0; i < 4; i++)
                {
                    _corners[i] = Vis.Sprite(l.Root, "DangerCorner", PlaceholderArt.DangerCorner, Order.Telegraph, px.center);
                    _corners[i].transform.rotation = Quaternion.Euler(0f, 0f, -90f * i); // TL, TR, BR, BL
                }
                Resize();
            }
            if (bangAt.HasValue) _bang = Vis.Sprite(l.Root, "DangerBang", PlaceholderArt.Bang, Order.Telegraph + 2, bangAt.Value);
            Place();
        }

        /// <summary>Moves the patch (a slam that still tracks Torun).</summary>
        public void SetRect(Rect px)
        {
            bool resized = Mathf.RoundToInt(px.width) != Mathf.RoundToInt(_r.width) || Mathf.RoundToInt(px.height) != Mathf.RoundToInt(_r.height);
            _r = px;
            if (resized) Resize();
            Place();
        }

        public void Tick(float dt)
        {
            _t = Mathf.Min(_dur, _t + dt);
            float k = _t / _dur;
            if (_dash != null)
            {
                _dashT -= dt;
                if (_dashT <= 0f) { _dashT = Mathf.Lerp(0.12f, 0.04f, k); _phase = (_phase + 1) & 3; Resize(); }
                _emberT -= dt;
                if (_emberT <= 0f) { _emberT = Mathf.Lerp(0.14f, 0.035f, k); Ember(); }
            }
            Place();
        }

        void Resize()
        {
            int w = Mathf.Max(2, Mathf.RoundToInt(_r.width)), h = Mathf.Max(2, Mathf.RoundToInt(_r.height));
            _glow.sprite = PlaceholderArt.DangerGlow(w, h);
            _dash.sprite = PlaceholderArt.DangerDash(w, h, _phase);
        }

        void Place()
        {
            float k = Mathf.Clamp01(_t / _dur);
            bool urgent = _dur - _t < UrgentTime;
            var col = urgent ? Urgent : Warn;
            if (_glow != null)
            {
                var c = col; c.a = (0.35f + 0.35f * k) * (0.8f + 0.2f * Mathf.Abs(Mathf.Sin(_l.Time * (6f + 10f * k))));
                _glow.transform.position = Vis.ToWorld(_r.center); _glow.color = c;
                var d = col; d.a = urgent ? 1f : 0.55f + 0.35f * k;
                _dash.transform.position = Vis.ToWorld(_r.center); _dash.color = d;

                float o = BracketStart * (1f - k * k);   // eases in, snaps shut at the strike
                var tl = new Vector2(_r.xMin - o, _r.yMax - 1f + o);
                var tr = new Vector2(_r.xMax - 1f + o, _r.yMax - 1f + o);
                var br = new Vector2(_r.xMax - 1f + o, _r.yMin - o);
                var bl = new Vector2(_r.xMin - o, _r.yMin - o);
                var pts = new[] { tl, tr, br, bl };
                var bc = urgent ? new Color(1f, 0.92f, 0.55f) : new Color(1f, 0.45f, 0.3f, 0.6f + 0.4f * k);
                for (int i = 0; i < 4; i++)
                {
                    _corners[i].transform.position = Vis.ToWorld(pts[i] + new Vector2(0.5f, 0.5f));
                    _corners[i].color = bc;
                }
            }
            if (_bang != null)
            {
                float bob = Mathf.Sin(_l.Time * 14f) * 1.5f;
                _bang.transform.position = Vis.ToWorld(_bangAt.Value + new Vector2(0f, bob));
                _bang.color = urgent ? Color.white : new Color(1f, 0.85f, 0.2f);
            }
        }

        /// <summary>One spark lifting off the floor of the patch (golden-ratio spread: even, and the same every run).</summary>
        void Ember()
        {
            _emberN++;
            float u = (_emberN * 0.618034f) % 1f;
            var pos = new Vector2(_r.xMin + 1f + u * Mathf.Max(0f, _r.width - 2f), _r.yMin + 1f);
            bool urgent = _dur - _t < UrgentTime;
            var c = urgent ? new Color(1f, 0.85f, 0.4f) : (_emberN % 3 == 0 ? new Color(1f, 0.75f, 0.35f) : new Color(1f, 0.38f, 0.22f));
            var fx = _l.Burst(PlaceholderArt.Ember, pos, 0.5f, c, 0f, Order.Telegraph);
            fx.Velocity = new Vector2((u - 0.5f) * 10f, 14f + Mathf.Min(24f, _r.height) * (0.6f + u));
        }

        /// <summary>The "now" frame of the warning: a light pop over the struck area, a ring on the floor and dust kicked out.</summary>
        public static void Flash(Level l, Rect px)
        {
            int w = Mathf.Max(2, Mathf.RoundToInt(px.width)), h = Mathf.Max(2, Mathf.RoundToInt(px.height));
            l.Burst(PlaceholderArt.DangerGlow(w, h), px.center, 0.16f, new Color(1f, 0.93f, 0.75f, 0.95f), 0f, Order.Telegraph + 1);

            var floor = new Vector2(px.center.x, px.yMin + 1f);
            int r = Mathf.Clamp(Mathf.RoundToInt(px.width * 0.35f), 4, 24);
            var ring = l.Burst(PlaceholderArt.Ring(r), floor, 0.22f, new Color(1f, 0.8f, 0.45f, 0.55f), 0f, Order.Telegraph + 1);
            ring.Sr.transform.localScale = new Vector3(1f, 0.3f, 1f);   // flattened onto the floor

            int n = Mathf.Clamp(Mathf.RoundToInt(px.width / 6f), 4, 10);
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0.5f : i / (float)(n - 1);
                float side = u < 0.5f ? -1f : 1f;
                var p = new Vector2(Mathf.Lerp(px.xMin, px.xMax, u), px.yMin + 1f);
                var d = l.Burst(PlaceholderArt.Dust, p, 0.38f, new Color(0.85f, 0.78f, 0.68f, 0.75f), 0f, Order.Telegraph + 1);
                d.Velocity = new Vector2(side * (18f + 22f * Mathf.Abs(u - 0.5f) * 2f), 10f + 8f * (i % 2));
            }
        }

        public void Destroy()
        {
            if (_glow != null) Object.Destroy(_glow.gameObject);
            if (_dash != null) Object.Destroy(_dash.gameObject);
            if (_corners != null) foreach (var c in _corners) if (c != null) Object.Destroy(c.gameObject);
            if (_bang != null) Object.Destroy(_bang.gameObject);
        }
    }
}

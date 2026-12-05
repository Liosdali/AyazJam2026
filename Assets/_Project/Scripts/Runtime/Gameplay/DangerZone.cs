using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// The one attack warning every boss and enemy uses, so Torun learns a single rule: a red patch of floor is about to hurt.
    /// The patch pulses, a brighter fill grows across it over the wind-up, it turns hot orange for the last
    /// <see cref="UrgentTime"/> seconds, and a "!" bobs over the attacker. <see cref="Flash"/> marks the strike itself.
    /// Pass an empty rect for a "!" alone (attacks whose area is already drawn by their own sprite).
    /// Rects are in world px, y up, like <see cref="Body.Box"/>.
    /// </summary>
    public sealed class DangerZone
    {
        public const float UrgentTime = 0.15f;
        public Rect Rect => _r;
        static readonly Color Warn = new Color(1f, 0.18f, 0.12f), Urgent = new Color(1f, 0.5f, 0.25f); // urgent: hot orange, never white (white read as a glitch)

        readonly Level _l;
        readonly SpriteRenderer _bg, _fill, _bang;
        Rect _r;
        float _t;
        readonly float _dur;
        readonly Vector2? _bangAt;

        public DangerZone(Level l, Rect px, float duration, Vector2? bangAt = null)
        {
            _l = l; _r = px; _dur = Mathf.Max(0.01f, duration); _bangAt = bangAt;
            if (px.width > 0f)
            {
                _bg = Vis.Sprite(l.Root, "DangerBg", PlaceholderArt.White, Order.Telegraph - 2, px.center);
                _fill = Vis.Sprite(l.Root, "DangerFill", PlaceholderArt.White, Order.Telegraph - 1, px.center);
            }
            if (bangAt.HasValue) _bang = Vis.Sprite(l.Root, "DangerBang", PlaceholderArt.Bang, Order.Telegraph + 2, bangAt.Value);
            Place();
        }

        /// <summary>Moves the patch (a slam that still tracks Torun).</summary>
        public void SetRect(Rect px) { _r = px; Place(); }

        public void Tick(float dt)
        {
            _t = Mathf.Min(_dur, _t + dt);
            Place();
        }

        void Place()
        {
            float k = Mathf.Clamp01(_t / _dur);
            bool urgent = _dur - _t < UrgentTime;
            if (_bg != null)
            {
                _bg.transform.position = Vis.ToWorld(_r.center);
                _bg.transform.localScale = new Vector3(_r.width, _r.height, 1f);
                var c = urgent ? Urgent : Warn;
                c.a = 0.16f + 0.12f * Mathf.Abs(Mathf.Sin(_l.Time * (6f + 8f * k)));
                _bg.color = c;
                _fill.transform.position = Vis.ToWorld(_r.center);
                _fill.transform.localScale = new Vector3(Mathf.Max(0.01f, _r.width * k), _r.height, 1f); // grows out from the middle
                var f = urgent ? Urgent : Warn;
                f.a = urgent ? 0.6f : 0.4f;
                _fill.color = f;
            }
            if (_bang != null)
            {
                float bob = Mathf.Sin(_l.Time * 14f) * 1.5f;
                _bang.transform.position = Vis.ToWorld(_bangAt.Value + new Vector2(0f, bob));
                _bang.color = urgent ? Color.white : new Color(1f, 0.85f, 0.2f);
            }
        }

        /// <summary>Brief white flash over the struck area: the "now" frame of the warning.</summary>
        public static void Flash(Level l, Rect px)
        {
            var sr = Vis.Sprite(l.Root, "StrikeFlash", PlaceholderArt.White, Order.Telegraph + 1, px.center);
            sr.transform.localScale = new Vector3(px.width, px.height, 1f);
            sr.color = new Color(1f, 1f, 0.9f, 0.85f);
            Object.Destroy(sr.gameObject, 0.1f);
        }

        public void Destroy()
        {
            if (_bg != null) Object.Destroy(_bg.gameObject);
            if (_fill != null) Object.Destroy(_fill.gameObject);
            if (_bang != null) Object.Destroy(_bang.gameObject);
        }
    }
}

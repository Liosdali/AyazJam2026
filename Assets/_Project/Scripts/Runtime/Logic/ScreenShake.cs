using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>
    /// A3 deterministic whole-pixel camera shake (design/gdd/dynamic-flow.md §3.4): a fixed 8-direction pattern indexed by
    /// floor(elapsed / step), amplitude decays linearly, scaled by screenShakeScale (accessibility). No RNG.
    /// Ticked with real dt (keeps moving during hit-stop).
    /// </summary>
    public sealed class ScreenShake
    {
        static readonly Vector2[] Pattern =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f),
        };

        readonly float _step;
        float _amp, _dur, _elapsed;

        /// <summary><paramref name="stepSeconds"/> = PlayerTuning.shakeStep (guarded against 0).</summary>
        public ScreenShake(float stepSeconds) { _step = Mathf.Max(RollMath.Epsilon, stepSeconds); }

        /// <summary>A shake is running.</summary>
        public bool Active => _dur > 0f && _elapsed < _dur;

        /// <summary>Starts a shake; the stronger (or, at equal strength, the longer-remaining) one wins. Shakes do not add.</summary>
        public void Add(float px, float duration)
        {
            if (px <= 0f || duration <= 0f) return;
            if (!Active || px > _amp || (Mathf.Approximately(px, _amp) && duration > _dur - _elapsed))
            {
                _amp = px; _dur = duration; _elapsed = 0f;
            }
        }

        /// <summary>Advances by real dt.</summary>
        public void Tick(float dtReal)
        {
            if (!Active || dtReal <= 0f) return;
            _elapsed += dtReal;
            if (_elapsed >= _dur) Clear();
        }

        /// <summary>Whole-pixel camera offset; <paramref name="scale"/> 0 → (0, 0).</summary>
        public Vector2Int Offset(float scale)
        {
            if (!Active || scale <= 0f) return Vector2Int.zero;
            float k = 1f - _elapsed / Mathf.Max(RollMath.Epsilon, _dur);
            float a = _amp * k * Mathf.Clamp01(scale);
            var d = Pattern[Mathf.FloorToInt(_elapsed / _step) % Pattern.Length];
            return new Vector2Int(Mathf.RoundToInt(d.x * a), Mathf.RoundToInt(d.y * a));
        }

        /// <summary>Stops the shake (camera returns to the unshaken position).</summary>
        public void Clear() { _amp = 0f; _dur = 0f; _elapsed = 0f; }
    }
}

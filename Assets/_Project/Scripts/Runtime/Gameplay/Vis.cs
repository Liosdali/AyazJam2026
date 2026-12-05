using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>Sorting orders. Telegraphs and text draw above the darkness overlay (design §7.3).</summary>
    public static class Order
    {
        public const int Backdrop = -20, BackTile = -10, Tile = 0, Prop = 5, Hazard = 8, Enemy = 10, Boss = 12, Player = 20,
            Projectile = 25, Darkness = 100, Telegraph = 110, Text = 120;
    }

    /// <summary>Small helpers for code-built visuals. Positions are in world px; transforms use 16 px per unit.</summary>
    public static class Vis
    {
        static Material _mat;
        static Font _font;

        /// <summary>Unlit sprite material when URP's 2D unlit shader is available (no 2D lights needed).</summary>
        public static Material SpriteMaterial
        {
            get
            {
                if (_mat == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null) _mat = new Material(sh);
                }
                return _mat;
            }
        }

        public static void SetFont(Font f) { if (f != null) _font = f; }
        static Font DefaultFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Vector3 ToWorld(Vector2 px) => new Vector3(px.x / TileWorld.Tile, px.y / TileWorld.Tile, 0f);

        public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, int order, Vector2 px)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = ToWorld(px);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = order;
            if (SpriteMaterial != null) sr.sharedMaterial = SpriteMaterial;
            return sr;
        }

        /// <summary>World-space text; <paramref name="pxHeight"/> is its line height in game px (WorldTextTests).</summary>
        public static TextMesh Text(Transform parent, string text, Vector2 px, float pxHeight, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.position = ToWorld(px);
            var tm = go.AddComponent<TextMesh>();
            tm.font = DefaultFont; tm.fontSize = 48; tm.characterSize = pxHeight / TileWorld.Tile / 48f * 8.95f;   // measured: 8.95 makes a line pxHeight tall (1.4 drew ~1/6 of it)
            tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center; tm.color = color; tm.text = text;
            var mr = go.GetComponent<MeshRenderer>();
            if (tm.font != null) mr.sharedMaterial = tm.font.material;
            mr.sortingOrder = Order.Text;
            return tm;
        }

        /// <summary>Sprite from data or placeholder; if a clip exists it is sampled on the object every frame by <see cref="ClipPlayer"/>.</summary>
        public static Sprite Pick(Sprite data, Sprite fallback) => data != null ? data : fallback;

        /// <summary>Scales <paramref name="sr"/> so its sprite is <paramref name="px"/> game px tall (art projectiles of any import size).</summary>
        /// <summary>Offset that centres <paramref name="sr"/>'s sprite (drawn <paramref name="px"/> tall) on its position.</summary>
        public static Vector2 CentreOffset(SpriteRenderer sr, float px)
        {
            if (sr == null || sr.sprite == null || sr.sprite.rect.height <= 0f) return Vector2.zero;
            var s = sr.sprite;
            // A bottom pivot (0) draws the art above its position: move it down by half its height.
            return new Vector2((s.pivot.x / s.rect.width - 0.5f) * px * s.rect.width / s.rect.height, (s.pivot.y / s.rect.height - 0.5f) * px);
        }

        public static void FitHeight(SpriteRenderer sr, float px)
        {
            if (sr == null || sr.sprite == null) return;
            float h = sr.sprite.bounds.size.y;
            if (h > 0f) sr.transform.localScale = Vector3.one * (px / TileWorld.Tile / h);
        }
    }

    /// <summary>Plays a data AnimationClip by sampling it (no Animator needed). Falls back to whatever sprite is set.</summary>
    public sealed class ClipPlayer
    {
        readonly GameObject _go;
        AnimationClip _clip;
        float _t;
        /// <summary>
        /// Binds to <paramref name="go"/>. Players refuse to sample non-legacy clips on an object without an Animator, so
        /// an empty one (no controller, never driven) is added; the clip is still sampled manually.
        /// </summary>
        public ClipPlayer(GameObject go)
        {
            _go = go;
            if (go != null && go.GetComponent<Animator>() == null) go.AddComponent<Animator>();
        }

        /// <summary>Selects a clip (null = keep the static sprite). Returns true if a clip is playing.</summary>
        public bool Play(AnimationClip clip, float dt)
        {
            if (clip == null) { _clip = null; return false; }
            if (clip != _clip) { _clip = clip; _t = 0f; }
            _t += dt;
            float len = Mathf.Max(0.01f, clip.length);
            clip.SampleAnimation(_go, clip.isLooping ? _t % len : Mathf.Min(_t, len));
            return true;
        }
    }
}

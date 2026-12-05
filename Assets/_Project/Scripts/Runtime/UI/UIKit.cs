using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>Palette for the warm village-tale look (parchment, ink, witch-red seal).</summary>
    public static class UIColors
    {
        public static readonly Color Parchment = new Color(0.96f, 0.89f, 0.72f, 1f);
        public static readonly Color ParchmentDark = new Color(0.86f, 0.74f, 0.52f, 1f);
        public static readonly Color Ink = new Color(0.27f, 0.17f, 0.09f, 1f);
        public static readonly Color InkSoft = new Color(0.45f, 0.32f, 0.2f, 1f);
        public static readonly Color Seal = new Color(0.72f, 0.12f, 0.1f, 1f);
        public static readonly Color Backdrop = new Color(0.1f, 0.06f, 0.05f, 0.82f);
        public static readonly Color Night = new Color(0.08f, 0.06f, 0.14f, 1f);
        public static readonly Color Hp = new Color(0.78f, 0.2f, 0.16f, 1f);
        public static readonly Color ManaBar = new Color(0.25f, 0.42f, 0.85f, 1f);
        public static readonly Color ArmorBar = new Color(0.62f, 0.78f, 0.74f, 1f);
        public static readonly Color BarBack = new Color(0.18f, 0.12f, 0.08f, 0.85f);
        public static readonly Color Witch = new Color(0.52f, 0.28f, 0.62f, 1f);
        public static readonly Color Buff = new Color(0.18f, 0.45f, 0.18f, 1f);
        public static readonly Color DebuffC = new Color(0.62f, 0.16f, 0.12f, 1f);

        /// <summary>Default wedge colours when WheelTuning.sliceColors is empty.</summary>
        public static readonly Color[] Wedges =
        {
            new Color(0.85f, 0.42f, 0.2f), new Color(0.95f, 0.78f, 0.35f), new Color(0.45f, 0.6f, 0.3f),
            new Color(0.55f, 0.35f, 0.6f), new Color(0.3f, 0.55f, 0.65f), new Color(0.78f, 0.3f, 0.35f),
        };

        /// <summary>Stable colour for an id (icon placeholders).</summary>
        public static Color ForId(string id)
        {
            int h = 17;
            if (id != null) foreach (char c in id) h = h * 31 + c;
            return Wedges[Mathf.Abs(h) % Wedges.Length];
        }
    }

    /// <summary>Code-built uGUI helpers and generated placeholder sprites.</summary>
    public static class UIKit
    {
        private static Font _font;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Font for all text; set by UIRoot from GameDatabase.uiFont or the built-in LegacyRuntime.ttf.</summary>
        public static Font Font
        {
            get { if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return _font; }
            set => _font = value;
        }

        // ------------------------------------------------------------ layout

        /// <summary>Creates a child RectTransform stretched between anchors with pixel offsets.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            return rt;
        }

        /// <summary>Full-stretch child.</summary>
        public static RectTransform Fill(Transform parent, string name) => Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        /// <summary>Fixed-size child centred on an anchor point.</summary>
        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        /// <summary>Adds an Image to a RectTransform.</summary>
        public static Image Img(RectTransform rt, Color color, Sprite sprite = null, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color; img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Parchment panel with an ink border.</summary>
        public static Image Parchment(RectTransform rt, Color? color = null)
        {
            var img = Img(rt, color ?? UIColors.Parchment, PanelSprite);
            img.type = Image.Type.Sliced;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = UIColors.Ink; o.effectDistance = new Vector2(3f, -3f);
            return img;
        }

        /// <summary>Legacy text that fills its rect.</summary>
        public static Text Label(RectTransform rt, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Text child stretched over the parent with padding.</summary>
        public static Text Text(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal, float pad = 0f)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            return Label(rt, text, size, color, align, style);
        }

        /// <summary>Parchment button with a label.</summary>
        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
        {
            var rt = Box(parent, name, anchor, pos, size);
            var img = Parchment(rt);
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.93f, 0.75f); cb.selectedColor = new Color(1f, 0.85f, 0.55f);
            cb.pressedColor = new Color(0.85f, 0.7f, 0.5f);
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            Text(rt, "Label", label, 26, UIColors.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            return b;
        }

        /// <summary>Wood button art set by UIRoot from GameDatabase; null falls back to parchment.</summary>
        public static Sprite WoodButtonSprite;
        /// <summary>Wood panel art set by UIRoot from GameDatabase; null falls back to parchment.</summary>
        public static Sprite WoodPanelSprite;

        /// <summary>Menu button on the wood art (light lettering, brighter on hover/select, darker when pressed).</summary>
        public static Button WoodButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
        {
            if (WoodButtonSprite == null) return Button(parent, name, label, anchor, pos, size, onClick);
            var rt = Box(parent, name, anchor, pos, size);
            var img = Img(rt, Color.white, WoodButtonSprite, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(0.82f, 0.82f, 0.82f); cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.62f, 0.62f, 0.62f);
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(onClick);
            var t = Text(rt, "Label", label, 30, UIColors.Parchment, TextAnchor.MiddleCenter, FontStyle.Bold);
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.18f, 0.1f, 0.05f); o.effectDistance = new Vector2(2f, -2f);
            return b;
        }

        /// <summary>Wood panel when the art exists, otherwise parchment.</summary>
        public static Image WoodPanel(RectTransform rt) =>
            WoodPanelSprite != null ? Img(rt, Color.white, WoodPanelSprite) : Parchment(rt);

        /// <summary>Horizontal fill bar; returns the fill Image (set fillAmount).</summary>
        public static Image Bar(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color fill, out Text label)
        {
            var back = Rect(parent, name, aMin, aMax, oMin, oMax);
            Img(back, UIColors.BarBack);
            var o = back.gameObject.AddComponent<Outline>(); o.effectColor = UIColors.Ink; o.effectDistance = new Vector2(2f, -2f);
            var f = Rect(back, "Fill", Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            var img = Img(f, fill);
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = 0; img.fillAmount = 1f;
            label = Text(back, "Label", "", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sh = label.gameObject.AddComponent<Shadow>(); sh.effectColor = Color.black;
            return img;
        }

        /// <summary>Heirloom icon: data sprite or a coloured tile with the initial.</summary>
        public static void HeirloomIcon(RectTransform rt, HeirloomDefinition h)
        {
            if (h != null && h.iconSprite != null) { Img(rt, Color.white, h.iconSprite, true).preserveAspect = true; return; }
            Img(rt, h != null ? UIColors.ForId(h.id) : Color.gray, RoundSprite, true);
            var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = UIColors.Ink; o.effectDistance = new Vector2(2f, -2f);
            string initial = h != null && !string.IsNullOrEmpty(h.displayName) ? h.displayName.Substring(0, 1) : "?";
            var t = Text(rt, "Initial", initial, Mathf.RoundToInt(rt.sizeDelta.y * 0.55f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.gameObject.AddComponent<Shadow>().effectColor = UIColors.Ink;
        }

        /// <summary>Name without the parenthetical part, for small labels.</summary>
        public static string ShortName(HeirloomDefinition h)
        {
            if (h == null) return "";
            string n = h.displayName ?? "";
            int p = n.IndexOf('(');
            return p > 0 ? n.Substring(0, p).Trim() : n;
        }

        /// <summary>Rich-text line: italic stage direction above the text.</summary>
        public static string WithStage(DialogueLine line, string text)
        {
            if (line == null || string.IsNullOrEmpty(line.stageDirection)) return text;
            return "<i>(" + line.stageDirection + ")</i>\n" + text;
        }

        // ------------------------------------------------------------ generated sprites

        /// <summary>1×1 white.</summary>
        public static Sprite White => Get("white", () => MakeTex(4, 4, (x, y) => Color.white));

        /// <summary>Panel with soft dark edge (9-sliced).</summary>
        public static Sprite PanelSprite => Get("panel", () =>
        {
            var tex = MakeTexRaw(32, 32, (x, y) =>
            {
                int d = Mathf.Min(Mathf.Min(x, 31 - x), Mathf.Min(y, 31 - y));
                if (d == 0) return new Color(0.75f, 0.62f, 0.42f, 1f);
                float n = Mathf.PerlinNoise(x * 0.31f, y * 0.29f) * 0.06f;
                return new Color(1f - n, 1f - n, 1f - n, 1f);
            });
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
        });

        /// <summary>Filled circle.</summary>
        public static Sprite RoundSprite => Get("round", () => MakeTex(64, 64, (x, y) =>
        {
            float dx = x - 31.5f, dy = y - 31.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(31.5f - d));
        }));

        /// <summary>Muska stone, intact: a polished violet gem.</summary>
        public static Sprite StoneIntact => Get("stone", () => MakeTex(32, 32, (x, y) => Stone(x, y, false)));

        /// <summary>Muska stone, cracked.</summary>
        public static Sprite StoneCracked => Get("stoneCracked", () => MakeTex(32, 32, (x, y) => Stone(x, y, true)));

        private static Color Stone(int x, int y, bool cracked)
        {
            float dx = x - 15.5f, dy = y - 15.5f;
            float d = Mathf.Sqrt(dx * dx * 1.2f + dy * dy);
            if (d > 14f) return Color.clear;
            if (d > 12.5f) return UIColors.Ink;
            Color c = cracked ? new Color(0.42f, 0.38f, 0.4f) : new Color(0.55f, 0.3f, 0.78f);
            if (!cracked && dx < -2 && dy > 2 && d < 8) c = Color.Lerp(c, Color.white, 0.45f);
            if (cracked)
            {
                // zig-zag crack from top to bottom
                int cx = 15 + ((y / 4) % 2 == 0 ? (y % 4) - 2 : 2 - (y % 4));
                if (Mathf.Abs(x - cx) <= 0) return UIColors.Ink;
            }
            return c;
        }

        /// <summary>Downward pointer triangle for the wheel.</summary>
        public static Sprite Pointer => Get("pointer", () => MakeTex(32, 40, (x, y) =>
        {
            float half = (y / 39f) * 15.5f; // wide at the top, tip at the bottom
            float dx = Mathf.Abs(x - 15.5f);
            if (dx > half) return Color.clear;
            return dx > half - 2.5f || y > 36 ? UIColors.Ink : UIColors.Seal;
        }));

        /// <summary>Placeholder: Torun as a skeleton holding a broom.</summary>
        public static Sprite Skeleton => Get("skeleton", () => MakeTex(48, 64, (x, y) =>
        {
            Color bone = new Color(0.93f, 0.9f, 0.82f), dark = UIColors.Ink, wood = new Color(0.55f, 0.36f, 0.18f), straw = new Color(0.86f, 0.72f, 0.3f);
            // skull
            float sx = x - 20f, sy = y - 50f;
            if (sx * sx + sy * sy < 64f)
            {
                if ((x == 17 || x == 23) && (y == 51 || y == 52)) return dark;
                if (y == 46 && x >= 18 && x <= 22 && x % 2 == 0) return dark;
                return bone;
            }
            // spine and ribs
            if (x == 20 && y >= 22 && y <= 42) return bone;
            if (y >= 30 && y <= 40 && y % 3 == 0 && Mathf.Abs(x - 20) <= 6) return bone;
            // pelvis
            if (y >= 19 && y <= 22 && Mathf.Abs(x - 20) <= 5) return bone;
            // legs
            if ((x == 17 || x == 23) && y >= 4 && y < 19) return bone;
            if (y == 4 && (x >= 14 && x <= 17 || x >= 23 && x <= 26)) return bone;
            // arm reaching to the broom
            if (y == 36 && x > 20 && x <= 32) return bone;
            // broom
            if (x >= 33 && x <= 34 && y >= 12 && y <= 52) return wood;
            if (y >= 2 && y < 12 && Mathf.Abs(x - 33.5f) <= (12 - y) * 0.6f + 2f) return (x + y) % 3 == 0 ? wood : straw;
            return Color.clear;
        }));

        /// <summary>A wheel of <paramref name="colors"/>.Length wedges; wedge i spans [i·A,(i+1)·A) clockwise from the top.</summary>
        public static Sprite MakeWheel(Color[] colors, int size = 512)
        {
            int n = Mathf.Max(1, colors.Length);
            float half = size * 0.5f, slice = 360f / n;
            var tex = MakeTexRaw(size, size, (x, y) =>
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > half - 1f) return Color.clear;
                if (r > half - 10f) return UIColors.Ink;
                if (r < 18f) return r < 14f ? UIColors.Seal : UIColors.Ink;
                float a = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; if (a < 0f) a += 360f;
                float within = a % slice;
                float edgePx = Mathf.Min(within, slice - within) * Mathf.Deg2Rad * r;
                if (edgePx < 1.8f) return UIColors.Ink;
                return colors[Mathf.Min(n - 1, (int)(a / slice))];
            });
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private delegate Color PixelFn(int x, int y);

        private static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            s = make(); Cache[key] = s; return s;
        }

        private static Sprite MakeTex(int w, int h, PixelFn fn)
        {
            var tex = MakeTexRaw(w, h, fn);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D MakeTexRaw(int w, int h, PixelFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x, y);
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}

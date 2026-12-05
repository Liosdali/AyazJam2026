using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Generated pixel-art placeholders (Point filter, 16 PPU). Used only when a data asset's Sprite/AnimationClip is null.
    /// Patterns are ASCII rows, top to bottom; '.' is transparent.
    /// </summary>
    public static class PlaceholderArt
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static readonly Dictionary<char, Color32> Pal = new Dictionary<char, Color32>
        {
            { 'k', new Color32(22, 16, 26, 255) }, { 's', new Color32(232, 180, 140, 255) }, { 'h', new Color32(96, 58, 30, 255) },
            { 'b', new Color32(60, 92, 172, 255) }, { 'p', new Color32(52, 50, 72, 255) }, { 'w', new Color32(245, 245, 235, 255) },
            { 'e', new Color32(30, 20, 30, 255) }, { 'g', new Color32(74, 150, 60, 255) }, { 'G', new Color32(40, 92, 40, 255) },
            { 'l', new Color32(150, 205, 90, 255) }, { 'r', new Color32(196, 40, 52, 255) }, { 'R', new Color32(112, 20, 44, 255) },
            { 'm', new Color32(232, 120, 170, 255) }, { 'y', new Color32(242, 212, 80, 255) }, { 'o', new Color32(232, 132, 40, 255) },
            { 'n', new Color32(122, 82, 50, 255) }, { 'N', new Color32(72, 46, 30, 255) }, { 'c', new Color32(132, 130, 142, 255) },
            { 'C', new Color32(82, 80, 92, 255) }, { 'u', new Color32(206, 162, 62, 255) }, { 'U', new Color32(140, 100, 40, 255) },
            { 'v', new Color32(150, 80, 204, 255) }, { 'V', new Color32(206, 146, 255, 255) }, { 'a', new Color32(172, 212, 232, 200) },
            { 'A', new Color32(110, 150, 182, 230) }, { 'x', new Color32(222, 222, 222, 255) }, { 'z', new Color32(222, 142, 152, 255) },
        };

        static Sprite Make(string key, Texture2D tex, Vector2 pivot)
        {
            tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp; tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, TileWorld.Tile);
            s.name = key; Cache[key] = s; return s;
        }

        static Texture2D Blank(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            t.SetPixels32(px);
            return t;
        }

        /// <summary>Sprite from ASCII rows (top first). Rows are padded to the widest.</summary>
        public static Sprite Pattern(string key, string[] rows, Vector2 pivot)
        {
            if (Cache.TryGetValue(key, out var c)) return c;
            int w = 0; foreach (var r in rows) w = Mathf.Max(w, r.Length);
            int h = rows.Length;
            var t = Blank(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (Pal.TryGetValue(rows[y][x], out var col)) t.SetPixel(x, h - 1 - y, col);
            return Make(key, t, pivot);
        }

        static readonly Vector2 Bottom = new Vector2(0.5f, 0f), Center = new Vector2(0.5f, 0.5f);

        public static Sprite White => Box("white", 1, 1, Color.white, Color.white, Center);

        /// <summary>Filled box with an outline.</summary>
        public static Sprite Box(string key, int w, int h, Color fill, Color outline, Vector2 pivot)
        {
            if (Cache.TryGetValue(key, out var c)) return c;
            var t = Blank(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                t.SetPixel(x, y, x == 0 || y == 0 || x == w - 1 || y == h - 1 ? outline : fill);
            return Make(key, t, pivot);
        }

        /// <summary>Filled circle, optionally soft-edged.</summary>
        public static Sprite Circle(string key, int radius, Color col, bool soft)
        {
            if (Cache.TryGetValue(key, out var c)) return c;
            int s = radius * 2; var t = Blank(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                if (d > 1f) continue;
                var k = col; if (soft) k.a *= Mathf.Clamp01((1f - d) * 2.2f) * (0.7f + 0.3f * (((x * 7 + y * 13) % 5) / 4f));
                t.SetPixel(x, y, k);
            }
            return Make(key, t, Center);
        }

        /// <summary>Soft light pool: alpha falls off smoothly from the centre to 0 at the rim (no flat core, no dither).</summary>
        public static Sprite Glow(string key, int radius, Color col)
        {
            if (Cache.TryGetValue(key, out var c)) return c;
            int s = radius * 2; var t = Blank(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                if (d > 1f) continue;
                var k = col; float f = 1f - d; k.a *= f * f;
                t.SetPixel(x, y, k);
            }
            return Make(key, t, Center);
        }

        /// <summary>Circle sector pointing +x (pivot at centre): an arc band when inner &gt; 0, a cone otherwise.</summary>
        public static Sprite Sector(string key, int radius, float halfAngleDeg, float inner01, Color col)
        {
            if (Cache.TryGetValue(key, out var c)) return c;
            int s = radius * 2; var t = Blank(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                var v = new Vector2(x + 0.5f - radius, y + 0.5f - radius);
                float d = v.magnitude / radius;
                if (d > 1f || d < inner01) continue;
                if (Mathf.Abs(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg) > halfAngleDeg) continue;
                var k = col; k.a *= inner01 > 0f ? 1f : Mathf.Lerp(1f, 0.35f, d);
                t.SetPixel(x, y, k);
            }
            return Make(key, t, Center);
        }

        /// <summary>Radius in px of the transparent hole in <see cref="Darkness"/> at scale 1.</summary>
        public const float DarknessHoleRadius = 32f;

        /// <summary>Darkness mask: transparent disc (radius 32 px) in a 512 px square, opaque outside (alpha only; tint black).
        /// At light radius R the square reaches 8R from Torun, enough to cover the 26 × 15 tile view.</summary>
        public static Sprite Darkness()
        {
            const string key = "darkness";
            if (Cache.TryGetValue(key, out var c)) return c;
            const int s = 512; float r = DarknessHoleRadius; var t = Blank(s, s);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / r;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, d))));
            }
            var sp = Make(key, t, Center);
            t.filterMode = FilterMode.Bilinear;
            return sp;
        }

        /// <summary>Stone brick tile (variant 0-2 chosen by position hash, deterministic).</summary>
        public static Sprite Brick(int variant, bool background)
        {
            string key = "brick" + variant + background;
            if (Cache.TryGetValue(key, out var c)) return c;
            var t = Blank(16, 16);
            Color baseC = background ? new Color(0.17f, 0.14f, 0.16f) : new Color(0.38f, 0.33f, 0.31f);
            Color mortar = background ? new Color(0.10f, 0.08f, 0.10f) : new Color(0.20f, 0.17f, 0.17f);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                bool m = y % 8 == 0 || (x + (y / 8 % 2 == 0 ? 0 : 8) + variant * 3) % 16 == 0;
                float n = ((x * 31 + y * 17 + variant * 7) % 9) / 90f;
                t.SetPixel(x, y, m ? mortar : baseC + new Color(n, n * 0.8f, n * 0.6f, 0f));
            }
            if (!background) for (int x = 0; x < 16; x++) t.SetPixel(x, 15, new Color(0.52f, 0.47f, 0.42f));
            return Make(key, t, Vector2.zero);
        }

        public static Sprite Beam => Box("beam", 16, 4, new Color(0.45f, 0.3f, 0.18f), new Color(0.25f, 0.16f, 0.1f), new Vector2(0f, -3f));
        public static Sprite Step => Box("step", 16, 16, new Color(0.52f, 0.36f, 0.2f), new Color(0.3f, 0.2f, 0.1f), Vector2.zero);

        public static Sprite Window()
        {
            if (Cache.TryGetValue("window", out var c)) return c;
            var t = Blank(16, 16);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                Color k = y < 5 ? new Color(0.35f, 0.55f, 0.25f) : y < 7 ? new Color(0.55f, 0.6f, 0.3f) : new Color(0.35f, 0.5f, 0.75f);
                if (x == 0 || x == 15 || y == 0 || y == 15 || x == 7 || y == 10) k = new Color(0.3f, 0.2f, 0.12f);
                t.SetPixel(x, y, k);
            }
            return Make("window", t, Vector2.zero);
        }

        public static Sprite Torun => Pattern("torun", new[]
        {
            "...khhhhk...", "..khhhhhhk..", "..khsssshk..", "..ksesseskk.", "..kssssssk..", "...ksmmsk...",
            "..kbbbbbbk..", ".kbbbbbbbbk.", ".ksbbbbbbsk.", ".ksbbbbbbsk.", "..kbbbbbbk..", "..kppppppk..",
            "..kppkkppk..", "..kppk.kpk..", "..kppk.kpk..", "..kNNk.kNNk.",
        }, Bottom);

        public static Sprite Dede => Pattern("dede", new[]
        {
            "....kNNNNNNk....", "...kNNNNNNNNNk..", "....ksssssk.....", "....ksesesk.....", "....kxxxxxk.....",
            "....kxxssxk.....", ".....kxxxk......", "...kccccccck....", "..kccccccccck...", "..kscccccccsk...",
            "..kscccccccsk...", "...kpppppppk....", "nnnnnnnnnnnnnnnn", "n.kpppppppk...n.", "n.kpk...kpk...n.",
            "n.kpk...kpk...n.", "n.kNk...kNk...n.", "n..............n",
        }, Bottom);

        public static Sprite Samovar => Pattern("samovar", new[]
        {
            "...kuk....", "..kuuuk...", "...kkk....", "..kuuuk...", ".kuuuuuk..", "kuuyuuuukk",
            "kuyuuuuuk.", "kuuuuuuuk.", "kUuuuuuUk.", ".kUuuuUk..", "..kUUUk...", "..kuuuk...", ".kuuuuuk..", ".kkkkkkk..",
        }, Bottom);

        public static Sprite Hearth => Pattern("hearth", new[]
        {
            "........v.....V.........", ".......vVv...vVv........", "......vVVVv.vVVVv.......", ".....kvVoVvvvVyVvk......",
            "....kcvoyoVvVoyovck.....", "...kcCvoyyovoyyovCck....", "..kcCCcvooooooovcCCck...", "..kcCcccNNNNNNNNccCck...",
            ".kcCcCcccccccccccCcCck..", ".kcccCccCccCccCccccCck..", "kcCcccCcccCcccCcccCccck.", "kcccCcccCcccCcccCcccck..",
            "kkkkkkkkkkkkkkkkkkkkkk..",
        }, Bottom);

        public static Sprite Pickle => Pattern("pickle", new[]
        {
            "...kkkk...", "..kglggk..", ".kggglggk.", ".kgwegweGk", ".kggggggk.", ".kglgglgk.", ".kgggggGk.",
            ".kgGgggGk.", ".kggglggk.", ".kgGgggGk.", ".kggggggk.", "..kgggGk..", "..kGkkGk..", "..kk..kk..",
        }, Bottom);

        public static Sprite Rat => Pattern("rat", new[]
        {
            "....kkkk....", "z.kcvVcck.k.", "zkccvcccckek", ".zkcccccccck", "..kcccccckk.", "...kk..kk...",
        }, Bottom);

        public static Sprite RatTail => Pattern("rat_tail", new[]
        {
            "z...........", "z...kkkk....", "z.kcvVcck.k.", "zkccvcccckek", ".kcccccccck.", "..kcccccckk.", "...kk..kk...",
        }, Bottom);

        public static Sprite Slime => Pattern("slime", new[]
        {
            "......kkkk......", "....kkrrrrkk....", "...krrmrrrrrk...", "..krrmrrrrrrrk..", ".krrrwerrrwerrk.",
            ".krrrrrrrrrrrrk.", "krrRrrrrrrrrRrrk", "krRrrrrRrrrrrRrk", "krrrrrrrrrrrrrrk", "kRrrrRrrrrRrrrRk",
            ".kRRRRRRRRRRRRk.", "..kkkkkkkkkkkk..",
        }, Bottom);

        public static Sprite Blob => Pattern("blob", new[]
        {
            "..kkkk..", ".krmrrk.", "krwrrwrk", "krrrrrrk", "kRrrrRrk", ".kkkkkk.",
        }, Bottom);

        public static Sprite Bottle => Pattern("bottle", new[] { ".kk.", ".kk.", "kGGk", "kgGk", "kglk", "kGGk", "kggk", "kkkk" }, Center);

        public static Sprite Shelf => Pattern("shelf", new[]
        {
            "nNnNnNnNnNnNnNnN", "..kk......kk....", ".kGGk....kRRk...", ".kgGk.kk.kRRk.kk", ".kGGkkGGkkrRkkGG", "NNNNNNNNNNNNNNNN",
        }, new Vector2(0.5f, 1f));


        public static Sprite DeathMarker => Pattern("death_marker", new[]
        {
            "...kkkk...", "..kcccck..", ".kccckcck.", ".kcckccck.", ".kccckcck.", ".kckccCck.", "kCccckcCck", "kkkkkkkkkk",
        }, Bottom);

        public static Sprite Door()
        {
            if (Cache.TryGetValue("door", out var c)) return c;
            var t = Blank(32, 48);
            for (int y = 0; y < 48; y++) for (int x = 0; x < 32; x++)
            {
                float dx = x - 15.5f, dy = y - 32f;
                bool inArch = y < 32 || dx * dx + dy * dy < 16f * 16f;
                if (!inArch) continue;
                bool edge = x < 2 || x > 29 || (y >= 32 && dx * dx + dy * dy > 14f * 14f);
                Color k = edge ? new Color(0.25f, 0.22f, 0.24f) : (x % 6 == 0 ? new Color(0.28f, 0.17f, 0.09f) : new Color(0.45f, 0.29f, 0.15f));
                if ((y == 12 || y == 30) && !edge) k = new Color(0.2f, 0.2f, 0.22f);
                if (x == 24 && y > 18 && y < 22) k = new Color(0.9f, 0.75f, 0.3f);
                t.SetPixel(x, y, k);
            }
            return Make("door", t, Bottom);
        }

        public static Sprite Stairs()
        {
            if (Cache.TryGetValue("stairs", out var c)) return c;
            var t = Blank(48, 80);
            for (int y = 0; y < 80; y++) for (int x = 0; x < 48; x++)
            {
                int stepIndex = y / 10;
                if (x < 48 - stepIndex * 6 - 6 && x > 2) continue;
                t.SetPixel(x, y, y % 10 == 9 ? new Color(0.75f, 0.6f, 0.35f) : new Color(0.5f, 0.36f, 0.2f));
            }
            return Make("stairs", t, new Vector2(0.5f, 0f));
        }

        /// <summary>Büyük Fermente: a walking glass jar of pickles with a rusty lid (40 × 48).</summary>
        public static Sprite Golem(bool armored, bool lidOpen)
        {
            string key = "golem" + armored + lidOpen;
            if (Cache.TryGetValue(key, out var c)) return c;
            var t = Blank(48, 56);
            var glass = armored ? new Color(0.62f, 0.8f, 0.88f, 0.85f) : new Color(0.62f, 0.8f, 0.6f, 0.55f);
            var brine = new Color(0.75f, 0.78f, 0.35f, 0.9f);
            for (int y = 0; y < 56; y++) for (int x = 0; x < 48; x++)
            {
                Color k = Color.clear;
                bool body = x >= 6 && x <= 41 && y >= 4 && y <= 44;
                bool rounded = body && !((x < 9 || x > 38) && (y < 7 || y > 41));
                if (rounded)
                {
                    k = y < 34 ? brine : glass;
                    if (x == 6 || x == 41 || y == 4 || y == 44) k = new Color(0.15f, 0.2f, 0.25f);
                    else if (armored && (x == 10 || x == 11) && y > 10 && y < 40) k = new Color(1f, 1f, 1f, 0.8f);
                    else if (!armored && ((x * 3 + y * 5) % 23 == 0)) k = new Color(0.1f, 0.1f, 0.12f);
                    float p1 = ((x - 16) * (x - 16)) / 16f + ((y - 20) * (y - 20)) / 100f;
                    float p2 = ((x - 30) * (x - 30)) / 16f + ((y - 18) * (y - 18)) / 90f;
                    if (p1 < 1f || p2 < 1f) k = new Color(0.25f, 0.55f, 0.2f);
                    if ((x == 22 || x == 26) && y == 30) k = new Color(0.95f, 0.9f, 0.2f);
                }
                if (y >= 45 && y <= 49 && x >= 8 && x <= 39 && !lidOpen) k = (x + y) % 4 == 0 ? new Color(0.5f, 0.25f, 0.12f) : new Color(0.68f, 0.35f, 0.15f);
                if (lidOpen && y >= 48 && y <= 52 && x >= 30 && x <= 46) k = new Color(0.68f, 0.35f, 0.15f);
                if ((x < 6 && x >= 1 && y > 16 && y < 30) || (x > 41 && x <= 46 && y > 16 && y < 30)) k = new Color(0.22f, 0.45f, 0.18f);
                if ((x >= 10 && x <= 16 || x >= 31 && x <= 37) && y < 4) k = new Color(0.22f, 0.4f, 0.16f);
                if (k.a > 0f) t.SetPixel(x, y, k);
            }
            return Make(key, t, Bottom);
        }

        public static Sprite Puddle(int w) => Box("puddle" + w, Mathf.Max(2, w), 3, new Color(0.85f, 0.95f, 0.2f, 0.85f), new Color(0.6f, 0.8f, 0.1f, 0.9f), Bottom);
        public static Sprite Sticky(int w) => Box("sticky" + w, Mathf.Max(2, w), 3, new Color(0.55f, 0.05f, 0.2f, 0.9f), new Color(0.35f, 0.02f, 0.12f, 1f), Bottom);
        public static Sprite PoisonCloud(int r) => Circle("poison" + r, Mathf.Max(2, r), new Color(0.45f, 0.85f, 0.25f, 0.55f), true);
        public static Sprite Vapour => Box("vapour", 4, 4, new Color(0.85f, 0.9f, 0.6f, 0.45f), new Color(0.75f, 0.85f, 0.45f, 0.55f), Vector2.zero);
        public static Sprite HealOrb => Circle("orb_heal", 3, new Color(0.95f, 0.2f, 0.25f), false);
        public static Sprite ManaOrb => Circle("orb_mana", 3, new Color(0.3f, 0.5f, 1f), false);
        public static Sprite BoltSprite => Circle("bolt", 3, new Color(0.8f, 0.5f, 1f), false);
        public static Sprite VinegarBall => Circle("vinegar_ball", 3, new Color(0.85f, 0.95f, 0.2f), false);
        public static Sprite Shadow => Box("shadow", 16, 3, new Color(0f, 0f, 0f, 0.6f), new Color(0f, 0f, 0f, 0.35f), Bottom);
        public static Sprite Shockwave => Pattern("shockwave", new[] { "..V..", ".VvV.", ".VvV.", "VvvvV", "VvvvV", "vvvvv" }, Bottom);
        public static Sprite Ring(int r) => Sector("ring" + r, r, 180f, 0.82f, new Color(1f, 0.7f, 0.2f, 0.9f));
        public static Sprite MeleeArc(int r, float half) => Sector("melee" + r + "_" + half, r, half, 0.7f, new Color(1f, 1f, 0.85f, 0.9f));
        public static Sprite Cone(string key, int r, float half, Color col) => Sector(key + r + "_" + half, r, half, 0f, col);
        public static Sprite Bang => Pattern("bang", new[] { ".yy.", ".yy.", ".yy.", ".yy.", "....", ".yy." }, Bottom);
        // ---- attack warning (DangerZone): white sprites, tinted at runtime ----

        /// <summary>Heat glow the size of a warning patch: strongest along the floor (bottom), fading up and at the sides.</summary>
        public static Sprite DangerGlow(int w, int h)
        {
            w = Mathf.Clamp(w, 2, 512); h = Mathf.Clamp(h, 2, 256);
            string key = "danger_glow" + w + "x" + h;
            if (Cache.TryGetValue(key, out var c)) return c;
            var t = Blank(w, h);
            float edge = Mathf.Min(5f, w * 0.5f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float up = h <= 1 ? 0f : y / (float)(h - 1);              // 0 at the floor
                float side = Mathf.Clamp01(Mathf.Min(x + 0.5f, w - x - 0.5f) / edge);
                float a = (0.25f + 0.75f * (1f - up) * (1f - up)) * side;
                if (((x + y) & 1) == 0) a *= 0.85f;                        // light pixel dither keeps it from looking like a flat box
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return Make(key, t, Center);
        }

        /// <summary>Dashed 1 px outline of a warning patch; <paramref name="phase"/> 0..3 marches the dashes.</summary>
        public static Sprite DangerDash(int w, int h, int phase)
        {
            w = Mathf.Clamp(w, 2, 512); h = Mathf.Clamp(h, 2, 256); phase &= 3;
            string key = "danger_dash" + w + "x" + h + "_" + phase;
            if (Cache.TryGetValue(key, out var c)) return c;
            var t = Blank(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                bool border = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                if (!border) continue;
                bool corner = (x < 2 || x > w - 3) && (y < 2 || y > h - 3);
                if (corner || (x + y + phase) % 4 < 2) t.SetPixel(x, y, Color.white);
            }
            return Make(key, t, Center);
        }

        /// <summary>3 px L bracket, its corner pixel on the pivot; rotate 0/90/180/270 for the four corners.</summary>
        public static Sprite DangerCorner => Pattern("danger_corner", new[] { "www", "w..", "w.." }, new Vector2(0.5f / 3f, 2.5f / 3f));

        /// <summary>Gold down-pointing arrow over the open exit (todo-playtest-2026-12-05 3d).</summary>
        public static Sprite ExitArrow => Pattern("exit_arrow", new[] { ".kkkkkkk.", "kyyyyyyyk", ".kyyyyyk.", "..kyyyk..", "...kyk...", "....k...." }, Bottom);

        public static Sprite Ember => Box("ember", 1, 2, Color.white, Color.white, Center);
        public static Sprite Dust => Circle("dust", 2, new Color(1f, 1f, 1f, 0.9f), true);

        public static Sprite Seal =>Box("seal", 2, 2, new Color(0.9f, 0.1f, 0.1f), new Color(0.9f, 0.1f, 0.1f), Center);
    }
}

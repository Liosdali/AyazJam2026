using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IstenmeyenMiras.EditorSetup
{
    /// <summary>
    /// Data-driven sprite-sheet cutter. Reads Assets/_Project/Art/Sprites/cut-table.json and writes one PNG per
    /// entry to Sprites/&lt;Category&gt;/Cut/&lt;name&gt;.png. The source JPGs have a baked checkerboard "transparency"
    /// pattern and printed labels; this tool flood-fills the checkerboard from the crop border to alpha 0, drops
    /// label text and neighbouring fragments by connected-component analysis, defringes the edge by 1 px and aligns
    /// animation sets on one shared bottom-centre canvas. No scaling or filtering is applied.
    /// Entry modes: "sprite" (default: flood + component filter + trim), "all" (flood, keep every non-text
    /// component, trim), "layer" (flood only, trim), "opaque" (copy the crop untouched), "glow" (alpha from brightness, for soft glows).
    /// </summary>
    public static class SpriteSheetCutter
    {
        [Serializable]
        private class CutEntry
        {
            public string sheet;
            public string name;
            public int x, y, w, h;
            public string anchor;
            public string set;
            public string mode;
            public int nopocket; // 1 = skip the enclosed-checker-pocket pass (UI text, dark gems)
            public int ex, ey, ew, eh; // optional exclusion rect (sheet coords) painted as checker before the flood, to hide label text
            public int loose; // 1 = also remove tinted (glow-blended) checker squares
        }

        [Serializable]
        private class CutTable
        {
            public CutEntry[] entries;
        }

        private class Img
        {
            public int w, h;
            public Color32[] px; // top-down
        }

        private class Result
        {
            public string category, name, set;
            public int w, h, cx; // cx = main-cluster centre x inside the trimmed image
            public Color32[] px; // top-down
        }

        private const string SpriteRel = "Assets/_Project/Art/Sprites/";
        private const int MarginPx = 38;     // keep side fragments within this distance of the main component
        private const int MinCompPx = 8;     // drop specks smaller than this

        /// <summary>Menu entry point.</summary>
        [MenuItem("Tools/Istenmeyen Miras/Cut Sprite Sheets")]
        public static void Run()
        {
            try
            {
                RunInternal();
            }
            catch (Exception e)
            {
                Debug.LogError("[SpriteSheetCutter] FAILED: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void RunInternal()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string spriteDir = Path.Combine(root, SpriteRel);
            string json = File.ReadAllText(Path.Combine(spriteDir, "cut-table.json"));
            CutTable table = JsonUtility.FromJson<CutTable>(json);

            var cache = new Dictionary<string, Img>();
            var results = new List<Result>();
            var cleaned = new HashSet<string>();

            foreach (CutEntry e in table.entries)
            {
                string cat = e.sheet.Substring(0, e.sheet.IndexOf('/'));
                string outDir = Path.Combine(spriteDir, cat, "Cut");
                if (cleaned.Add(outDir))
                {
                    if (Directory.Exists(outDir))
                        foreach (string f in Directory.GetFiles(outDir, "*.png*")) File.Delete(f);
                    Directory.CreateDirectory(outDir);
                }
                if (!cache.TryGetValue(e.sheet, out Img img))
                {
                    img = LoadJpg(Path.Combine(spriteDir, e.sheet));
                    cache[e.sheet] = img;
                }
                Result r = Cut(img, e);
                r.category = cat;
                results.Add(r);
            }

            // Shared canvases for animation sets.
            var sets = new Dictionary<string, List<Result>>();
            foreach (Result r in results)
                if (!string.IsNullOrEmpty(r.set))
                {
                    if (!sets.TryGetValue(r.set, out var l)) sets[r.set] = l = new List<Result>();
                    l.Add(r);
                }
            foreach (var kv in sets) AlignSet(kv.Value);

            int count = 0;
            foreach (Result r in results)
            {
                WritePng(Path.Combine(spriteDir, r.category, "Cut", r.name + ".png"), r.px, r.w, r.h);
                count++;
            }

            BuildContactSheets(results, Path.Combine(root, "production", "qa", "evidence", "sprite-cuts"));
            AssetDatabase.Refresh();
            Debug.Log("[SpriteSheetCutter] Done. Wrote " + count + " sprites.");
            foreach (Result r in results) Debug.Log("[SpriteSheetCutter] " + r.category + "/" + r.name + " " + r.w + "x" + r.h);
        }

        private static Img LoadJpg(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            Color32[] bu = tex.GetPixels32();
            var img = new Img { w = tex.width, h = tex.height, px = new Color32[bu.Length] };
            for (int y = 0; y < img.h; y++)
                Array.Copy(bu, (img.h - 1 - y) * img.w, img.px, y * img.w, img.w);
            UnityEngine.Object.DestroyImmediate(tex);
            return img;
        }

        // Player/Enemies sheets use bluish checker tones A~(14,15,20) / B~(47,48,56) and have near-black
        // outlines that must survive; the other sheets use neutral tones ~(0,0,0) / ~(40,40,45).
        private static bool _neutral;
        private static int _loose;
        private static bool _noPocket;

        private struct CheckerGrid
        {
            public double sx, sy, ox, oy; public int even, odd;
            /// <summary>Brightness of the checker square under sheet pixel (x, y).</summary>
            public int Under(int x, int y) => ((int)Math.Floor((x - ox) / sx) + (int)Math.Floor((y - oy) / sy)) % 2 == 0 ? even : odd;
        }

        /// <summary>
        /// The sheet's checkerboard (it is rescaled, so squares are a fractional number of px): square size and phase from
        /// tone changes along the top row and left column (clear of art and labels), and the two tones' brightness.
        /// </summary>
        private static CheckerGrid Checker(Img src)
        {
            int V(int x, int y) { var c = src.px[y * src.w + x]; return Math.Max(c.r, Math.Max(c.g, c.b)); }
            const int rowY = 3, colX = 3; // px row 0 is the sheet's top (LoadJpg flips it)
            int lo = 255, hi = 0;
            for (int x = 0; x < src.w; x++) { int v = V(x, rowY); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            int mid = (lo + hi) / 2;
            var ex = new List<int>(); var ey = new List<int>();
            for (int x = 1; x < src.w; x++) if ((V(x, rowY) > mid) != (V(x - 1, rowY) > mid)) ex.Add(x);
            for (int y = 1; y < src.h; y++) if ((V(colX, y) > mid) != (V(colX, y - 1) > mid)) ey.Add(y);
            double sx = ex.Count > 2 ? (ex[ex.Count - 1] - ex[0]) / (double)(ex.Count - 1) : 32;
            double sy = ey.Count > 2 ? (ey[ey.Count - 1] - ey[0]) / (double)(ey.Count - 1) : sx;
            var g = new CheckerGrid { sx = sx, sy = sy, ox = ex.Count > 0 ? ex[0] : 0, oy = ey.Count > 0 ? ey[0] : 0, even = hi, odd = lo };
            // the square just right of the first x edge on the top row: which tone is it, and which parity?
            int sampleX = (int)(g.ox + sx * 0.5);
            bool light = V(sampleX, rowY) > mid;
            bool evenParity = ((int)Math.Floor((sampleX - g.ox) / sx) + (int)Math.Floor((rowY - g.oy) / sy)) % 2 == 0;
            if (light != evenParity) { g.even = lo; g.odd = hi; }
            Debug.Log($"[SpriteSheetCutter] checker sx={sx:0.00} sy={sy:0.00} ox={g.ox} oy={g.oy} lo={lo} hi={hi} edges {ex.Count}/{ey.Count}");
            return g;
        }

        private static bool IsBg(Color32 c, int tol)
        {
            int mx = Math.Max(c.r, Math.Max(c.g, c.b)), mn = Math.Min(c.r, Math.Min(c.g, c.b));
            if (_neutral)
            {
                int extra = tol > 50 ? 6 : 0;
                if (_loose > 0) return mx - mn <= 30 && mx <= 72 + extra;
                if (mx - mn > 12 + extra || c.b < c.r - 4) return false;
                return mx <= 58 + extra;
            }
            if (c.b < c.r) return false;
            int da = Math.Abs(c.r - 14) + Math.Abs(c.g - 15) + Math.Abs(c.b - 20);
            int db = Math.Abs(c.r - 47) + Math.Abs(c.g - 48) + Math.Abs(c.b - 56);
            return da < tol || db < tol;
        }

        private static bool IsTone(Color32 c, bool light)
        {
            int mx = Math.Max(c.r, Math.Max(c.g, c.b));
            return light ? mx >= 24 : mx < 24;
        }

        private static bool IsBright(Color32 c)
        {
            int mn = Math.Min(c.r, Math.Min(c.g, c.b));
            int mx = Math.Max(c.r, Math.Max(c.g, c.b));
            return mn > 110 && mx - mn < 34;
        }

        private static Result Cut(Img src, CutEntry e)
        {
            int w = Math.Min(e.w, src.w - e.x), h = Math.Min(e.h, src.h - e.y);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) Array.Copy(src.px, (e.y + y) * src.w + e.x, px, y * w, w);
            string mode = string.IsNullOrEmpty(e.mode) ? "sprite" : e.mode;
            _loose = e.loose; _noPocket = e.nopocket > 0;
            _neutral = !(e.sheet.StartsWith("Player/") || e.sheet.StartsWith("Enemies/"));
            var res = new Result { name = e.name, set = e.set };

            if (mode == "opaque")
            {
                for (int i = 0; i < px.Length; i++) px[i].a = 255;
                res.w = w; res.h = h; res.px = px; res.cx = w / 2;
                return res;
            }

            if (mode == "glow")
            {
                var ck = Checker(src);
                // Soft glows over the checkerboard cannot be flood-filled: keep what is brighter than its lightest
                // square (value ~60), fading in up to ~140, and trim. Loses the faint haze, keeps sparkles and beams.
                int gX0 = w, gY0 = h, gX1 = -1, gY1 = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = px[y * w + x];
                        int mx = Math.Max(c.r, Math.Max(c.g, c.b));
                        int under = ck.Under(e.x + x, e.y + y);
                        // glow drawn over the square: observed = under + k (255 - under); drop faint haze (k < 0.18)
                        double k = (mx - under) / (double)Math.Max(1, 255 - under);
                        double al = Math.Max(0.0, Math.Min(1.0, (k - 0.18) / 0.45));
                        int a = (int)(al * 255);
                        if (a > 0 && k > 0.01)
                        {
                            // un-mix the square's grey so edges are not dark
                            byte U(byte v) => (byte)Math.Max(0, Math.Min(255, (v - (1 - k) * under) / k));
                            c = new Color32(U(c.r), U(c.g), U(c.b), (byte)a);
                            px[y * w + x] = c;
                        }
                        else px[y * w + x].a = 0;
                        if (a > 0) { gX0 = Math.Min(gX0, x); gY0 = Math.Min(gY0, y); gX1 = Math.Max(gX1, x); gY1 = Math.Max(gY1, y); }
                    }
                if (gX1 < 0) { res.w = 1; res.h = 1; res.px = new Color32[1]; return res; }
                int gTW = gX1 - gX0 + 1, gTH = gY1 - gY0 + 1;
                var gt = new Color32[gTW * gTH];
                for (int y = 0; y < gTH; y++) Array.Copy(px, (gY0 + y) * w + gX0, gt, y * gTW, gTW);
                res.w = gTW; res.h = gTH; res.px = gt; res.cx = gTW / 2;
                return res;
            }

            if (e.ew > 0)
                for (int yy = Math.Max(e.ey, e.y); yy < Math.Min(e.ey + e.eh, e.y + h); yy++)
                    for (int xx = Math.Max(e.ex, e.x); xx < Math.Min(e.ex + e.ew, e.x + w); xx++)
                        px[(yy - e.y) * w + (xx - e.x)] = _neutral ? new Color32(0, 0, 0, 255) : new Color32(14, 15, 20, 255);
            // 1. flood fill checkerboard from the border
            var bg = new bool[w * h];
            var stack = new Stack<int>();
            void Seed(int i) { if (!bg[i] && IsBg(px[i], 42)) { bg[i] = true; stack.Push(i); } }
            for (int x = 0; x < w; x++) { Seed(x); Seed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { Seed(y * w); Seed(y * w + w - 1); }
            while (stack.Count > 0)
            {
                int i = stack.Pop(); int cx0 = i % w, cy0 = i / w;
                if (cx0 > 0) Seed(i - 1);
                if (cx0 < w - 1) Seed(i + 1);
                if (cy0 > 0) Seed(i - w);
                if (cy0 < h - 1) Seed(i + w);
            }

            // 1b. enclosed checker pockets (e.g. between an arm and a tool): bg-like regions that contain
            // both checker tones and are big enough to not be an eye or outline.
            {
                var seen = new bool[w * h];
                var pocket = new List<int>();
                for (int s0 = 0; s0 < seen.Length && !_noPocket; s0++)
                {
                    if (seen[s0] || bg[s0] || !IsBg(px[s0], 42)) continue;
                    pocket.Clear(); stack.Push(s0); seen[s0] = true;
                    int mnx = w, mny = h, mxx = -1, mxy = -1, nl = 0, nd = 0;
                    while (stack.Count > 0)
                    {
                        int i = stack.Pop(); pocket.Add(i);
                        int xx = i % w, yy = i / w;
                        if (xx < mnx) mnx = xx; if (xx > mxx) mxx = xx; if (yy < mny) mny = yy; if (yy > mxy) mxy = yy;
                        if (IsTone(px[i], true)) nl++; else nd++;
                        if (xx > 0) Pk(i - 1); if (xx < w - 1) Pk(i + 1); if (yy > 0) Pk(i - w); if (yy < h - 1) Pk(i + w);
                    }
                    if (pocket.Count >= 90 && mxx - mnx >= 10 && mxy - mny >= 10 && nl * 100 >= pocket.Count * 10 && nd * 100 >= pocket.Count * 10)
                        foreach (int i in pocket) bg[i] = true;
                }
                void Pk(int j) { if (!seen[j] && !bg[j] && IsBg(px[j], 42)) { seen[j] = true; stack.Push(j); } }
            }

            // 2. connected components of foreground (8-connectivity)
            var comp = new int[w * h];
            var stats = new List<int[]>(); // count, minx, miny, maxx, maxy, bright
            for (int i = 0; i < comp.Length; i++) comp[i] = bg[i] ? -1 : 0;
            int next = 0;
            for (int s = 0; s < comp.Length; s++)
            {
                if (comp[s] != 0) continue;
                next++;
                var st = new int[] { 0, w, h, -1, -1, 0 };
                comp[s] = next; stack.Push(s);
                while (stack.Count > 0)
                {
                    int i = stack.Pop(); int xx = i % w, yy = i / w;
                    st[0]++;
                    if (xx < st[1]) st[1] = xx; if (yy < st[2]) st[2] = yy;
                    if (xx > st[3]) st[3] = xx; if (yy > st[4]) st[4] = yy;
                    if (IsBright(px[i])) st[5]++;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = xx + dx, ny = yy + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int j = ny * w + nx;
                            if (comp[j] == 0) { comp[j] = next; stack.Push(j); }
                        }
                }
                stats.Add(st);
            }

            int main = -1, best = -1;
            for (int k = 0; k < stats.Count; k++) if (stats[k][0] > best) { best = stats[k][0]; main = k + 1; }
            var keep = new bool[stats.Count + 1];
            if (main > 0)
            {
                int[] m = stats[main - 1];
                for (int k = 1; k <= stats.Count; k++)
                {
                    int[] s2 = stats[k - 1];
                    if (k == main || mode == "layer") { keep[k] = true; continue; }
                    bool text = s2[5] * 100 >= s2[0] * (s2[0] < 600 ? 22 : 45);
                    if (text || s2[0] < MinCompPx) continue;
                    if (mode == "all") { keep[k] = true; continue; }
                    int gx = Math.Max(0, Math.Max(m[1] - s2[3], s2[1] - m[3]));
                    int gy = Math.Max(0, Math.Max(m[2] - s2[4], s2[2] - m[4]));
                    keep[k] = Math.Max(gx, gy) <= MarginPx;
                }
            }
            for (int i = 0; i < px.Length; i++)
            {
                if (comp[i] > 0 && keep[comp[i]]) px[i].a = 255;
                else { px[i] = new Color32(0, 0, 0, 0); }
            }

            // 3. defringe: drop 1 px of checker-coloured JPEG halo along the edge
            var kill = new List<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (px[i].a == 0) continue;
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 ||
                        px[i - 1].a == 0 || px[i + 1].a == 0 || px[i - w].a == 0 || px[i + w].a == 0;
                    if (!edge) continue;
                    Color32 c = px[i];
                    if (_neutral)
                    {
                        int mx = Math.Max(c.r, Math.Max(c.g, c.b)), mn = Math.Min(c.r, Math.Min(c.g, c.b));
                        if (mx - mn <= 12 && mn >= 24 && mx <= 80) kill.Add(i);
                    }
                    else if (c.b >= c.r + 2 && IsBg(c, 70)) kill.Add(i);
                }
            foreach (int i in kill) px[i] = new Color32(0, 0, 0, 0);

            // 4. trim to bounding box
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a != 0)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            if (x1 < 0) { x0 = 0; y0 = 0; x1 = 0; y1 = 0; }
            int tw = x1 - x0 + 1, th = y1 - y0 + 1;
            var tp = new Color32[tw * th];
            for (int y = 0; y < th; y++) Array.Copy(px, (y0 + y) * w + x0, tp, y * tw, tw);
            res.w = tw; res.h = th; res.px = tp;
            res.cx = main > 0 ? ((stats[main - 1][1] + stats[main - 1][3]) / 2) - x0 : tw / 2;
            res.cx = Mathf.Clamp(res.cx, 0, tw - 1);
            return res;
        }

        // Same canvas for every frame; main-component centre on the canvas centre, bottoms aligned.
        private static void AlignSet(List<Result> set)
        {
            int half = 0, hmax = 0;
            foreach (Result r in set)
            {
                half = Math.Max(half, Math.Max(r.cx + 1, r.w - r.cx));
                hmax = Math.Max(hmax, r.h);
            }
            int cw = half * 2;
            foreach (Result r in set)
            {
                var np = new Color32[cw * hmax];
                int ox = half - r.cx - 1, oy = hmax - r.h;
                for (int y = 0; y < r.h; y++)
                    Array.Copy(r.px, y * r.w, np, (oy + y) * cw + ox, r.w);
                r.px = np; r.w = cw; r.h = hmax; r.cx = half;
            }
        }

        private static void WritePng(string path, Color32[] topDown, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var bu = new Color32[w * h];
            for (int y = 0; y < h; y++) Array.Copy(topDown, y * w, bu, (h - 1 - y) * w, w);
            tex.SetPixels32(bu);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void BuildContactSheets(List<Result> results, string dir)
        {
            Directory.CreateDirectory(dir);
            var cats = new Dictionary<string, List<Result>>();
            foreach (Result r in results)
            {
                if (!cats.TryGetValue(r.category, out var l)) cats[r.category] = l = new List<Result>();
                l.Add(r);
            }
            var bgc = new Color32(0x20, 0x28, 0x40, 255);
            foreach (var kv in cats)
            {
                const int W = 2600, pad = 14;
                var placed = new List<(Result r, int f, int x, int y)>();
                int cx = pad, cy = pad, rowH = 0;
                foreach (Result r in kv.Value)
                {
                    int f = Math.Max(1, (int)Math.Ceiling(Math.Max(r.w, r.h) / 560.0));
                    int dw = (r.w + f - 1) / f, dh = (r.h + f - 1) / f;
                    if (cx + dw + pad > W) { cx = pad; cy += rowH + pad; rowH = 0; }
                    placed.Add((r, f, cx, cy));
                    cx += dw + pad; rowH = Math.Max(rowH, dh);
                }
                int H = cy + rowH + pad;
                var sheet = new Color32[W * H];
                for (int i = 0; i < sheet.Length; i++) sheet[i] = bgc;
                foreach (var p in placed)
                {
                    int f = p.f;
                    for (int y = 0; y < p.r.h; y += f)
                        for (int x = 0; x < p.r.w; x += f)
                        {
                            Color32 c = p.r.px[y * p.r.w + x];
                            if (c.a == 0) continue;
                            int tx = p.x + x / f, ty = p.y + y / f;
                            sheet[ty * W + tx] = new Color32(c.r, c.g, c.b, 255);
                        }
                }
                WritePng(Path.Combine(dir, kv.Key.ToLowerInvariant() + "-contact.png"), sheet, W, H);
                string order = "";
                foreach (var p in placed) order += p.r.name + " ";
                Debug.Log("[SpriteSheetCutter] contact " + kv.Key + " order: " + order);
            }
        }
    }
}

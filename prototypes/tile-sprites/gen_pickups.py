# PROTOTYPE - NOT FOR PRODUCTION
"""Heal/mana orb sprites and Dede's dialogue portrait (cropped from his sit-idle frame).
Run: python gen_pickups.py -> out/orb_heal.png, out/orb_mana.png, out/portrait_*.png, out/frog_tongue_body.png, out/frog_tongue_tip.png
"""
import os, struct, zlib
from gen_tiles import Canvas, hx, mix, OUT

HERE = os.path.dirname(os.path.abspath(__file__))
DEDE = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "Sprites", "Player", "Cut", "dede_sit_idle_01.png")


def read_png(path):
    """Minimal 8-bit RGB/RGBA non-interlaced PNG reader -> (w, h, rows of (r,g,b,a))."""
    data = open(path, "rb").read()
    pos, idat, w = 8, b"", 0
    while pos < len(data):
        n, typ = struct.unpack(">I4s", data[pos:pos + 8]); body = data[pos + 8:pos + 8 + n]; pos += 12 + n
        if typ == b"IHDR": w, h, depth, ctype, _, _, inter = struct.unpack(">IIBBBBB", body)
        elif typ == b"IDAT": idat += body
    assert depth == 8 and ctype in (2, 6) and inter == 0, (depth, ctype, inter)
    bpp = 4 if ctype == 6 else 3
    raw, stride, prev, rows, i = zlib.decompress(idat), w * bpp, bytearray(w * bpp), [], 0
    for _ in range(h):
        f = raw[i]; line = bytearray(raw[i + 1:i + 1 + stride]); i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0; b = prev[x]; c = prev[x - bpp] if x >= bpp else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append([tuple(line[x:x + bpp]) + ((255,) if bpp == 3 else ()) for x in range(0, stride, bpp)])
        prev = line
    return w, h, rows


def orb(core, light, dark, glint):
    """9x9 round orb: dark rim, shaded body, a glint and a small symbol."""
    c = Canvas(9, 9, wrap_y=False)
    for y in range(9):
        for x in range(9):
            d = ((x - 4) ** 2 + (y - 4) ** 2) ** 0.5
            if d > 4.4: continue
            if d > 3.5: c.set(x, y, dark)
            else: c.set(x, y, mix(light, core, min(1.0, ((x - 3) ** 2 + (y - 3) ** 2) ** 0.5 / 3.5)))
    c.set(2, 2, glint); c.set(3, 2, glint); c.set(2, 3, mix(glint, light, 0.5))
    return c


def heal_orb():
    c = orb(hx("c8202c"), hx("ff7a7a"), hx("4a0a12"), hx("fff0f0"))
    for (x, y) in [(4, 4), (6, 4), (4, 5), (5, 5), (6, 5), (5, 6)]: c.set(x, y, hx("ffd0d0"))
    return c


def mana_orb():
    c = orb(hx("2848c8"), hx("7aa8ff"), hx("0a1440"), hx("f0f6ff"))
    for (x, y) in [(5, 3), (5, 4), (4, 5), (5, 5), (6, 5), (5, 6)]: c.set(x, y, hx("d8e8ff"))  # sparkle
    return c


SPRITES = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art", "Sprites")


def framed(sample, src_size, bg_in, bg_out, size=144):
    """Round wood-rimmed portrait: sample(sx, sy) -> rgba of a src_size x src_size picture, scaled to size."""
    c = Canvas(size, size, wrap_y=False)
    r = size / 2.0
    rim, rim_hi = hx("2e1c13"), hx("c99558")
    for y in range(size):
        for x in range(size):
            d = ((x + 0.5 - r) ** 2 + (y + 0.5 - r) ** 2) ** 0.5
            if d > r: continue
            if d > r - 3: c.set(x, y, rim); continue
            if d > r - 5: c.set(x, y, rim_hi if y < r else mix(rim_hi, rim, 0.5)); continue
            col = mix(bg_in, bg_out, d / r)
            p = sample(int(x * src_size / size), int(y * src_size / size))
            if p and p[3] > 0: col = mix(col, p[:3] + (255,), p[3] / 255.0)
            c.set(x, y, col)
    return c


def crop(path, x0, y0, side, bg_in, bg_out):
    w, h, px = read_png(path)
    def sample(sx, sy):
        sx, sy = x0 + sx, y0 + sy
        return px[sy][sx] if 0 <= sx < w and 0 <= sy < h else None
    return framed(sample, side, bg_in, bg_out)


def portrait_dede():
    return crop(DEDE, 196, 0, 150, hx("7a5634"), hx("4a3020"))


def portrait_torun():
    return crop(os.path.join(SPRITES, "Player", "Cut", "player_idle_01.png"), 48, -4, 130, hx("4a6e8e"), hx("26384a"))


def portrait_cadi():
    return crop(os.path.join(SPRITES, "Bosses", "Cut", "cadi_idle_01.png"), 2, -6, 136, hx("5e3a7a"), hx("2a1a3a"))


def seal_art():
    """48x48 original pixel-art seal pup on a frosty background (title badge, AYAZJAM)."""
    c = Canvas(48, 48, wrap_y=False)
    for y in range(48):
        for x in range(48): c.set(x, y, mix(hx("9fd4f0"), hx("3c78b4"), y / 47))
    for (x, y) in [(6, 8), (12, 4), (38, 6), (42, 14), (8, 18), (40, 22), (30, 3), (20, 7)]:   # snow
        c.set(x, y, hx("ffffff")); c.set(x + 1, y, hx("dff2ff")); c.set(x, y + 1, hx("dff2ff"))
    def ell(cx, cy, rx, ry, x, y): return ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
    body, shade, hi, line = hx("c4ccd6"), hx("8a96a6"), hx("eef2f7"), hx("2a3242")
    for y in range(48):
        for x in range(48):
            b = ell(24, 47, 20, 11, x, y); hd = ell(24, 27, 15, 12.5, x, y)
            if hd <= 1 or b <= 1:
                inner = min(hd, b)
                col = body
                if (x - 24) + (y - 27) * 0.6 > 9: col = shade
                if (x - 24) + (y - 27) < -12: col = hi
                c.set(x, y, col if inner < 0.86 else line)
    for (x, y) in [(15, 21), (16, 22), (33, 20), (31, 31), (12, 29), (35, 26)]:        # spots
        c.set(x, y, hx("9aa6b4"))
    for (ex, ey) in [(18, 25), (30, 25)]:                                          # big eyes
        for y in range(ey - 3, ey + 3):
            for x in range(ex - 2, ex + 3):
                if ell(ex, ey - 0.5, 2.6, 3.2, x, y) <= 1: c.set(x, y, hx("0e1018"))
        c.set(ex - 1, ey - 2, hx("ffffff")); c.set(ex, ey - 2, hx("ffffff")); c.set(ex + 1, ey + 1, hx("6a7890"))
    for y in range(28, 38):                                                        # muzzle
        for x in range(16, 33):
            if ell(24, 33, 7.5, 4.6, x, y) <= 1: c.set(x, y, hx("e6eaf0"))
    c.rect(22, 30, 5, 1, hx("1a1e28")); c.rect(23, 31, 3, 1, hx("1a1e28")); c.set(24, 32, hx("1a1e28"))   # nose
    for (x, y) in [(22, 34), (23, 35), (24, 34), (25, 35), (26, 34)]: c.set(x, y, hx("4a5466"))         # smile
    for (x, y) in [(19, 32), (20, 34), (28, 32), (29, 34)]: c.set(x, y, hx("6a7890"))                    # whisker dots
    for k in range(6):                                                             # whiskers
        c.set(15 - k, 32 + k // 3, hx("f8fbff")); c.set(15 - k, 34 + k // 2, hx("f8fbff"))
        c.set(33 + k, 32 + k // 3, hx("f8fbff")); c.set(33 + k, 34 + k // 2, hx("f8fbff"))
    for (x, y) in [(19, 31), (29, 31)]: c.set(x, y, hx("f0b0b8"))                  # cheeks
    for x in range(6, 42):                                                          # red scarf
        for y in range(40, 43):
            if ell(24, 47, 20, 11, x, y) <= 0.9: c.set(x, y, hx("c8303a") if y < 42 else hx("8a1a24"))
    c.rect(30, 42, 4, 5, hx("c8303a")); c.rect(30, 46, 4, 1, hx("8a1a24")); c.set(31, 43, hx("e85a60"))
    return c


def portrait_seal():
    art = seal_art()
    return framed(lambda x, y: art.get(x, y), 48, hx("9fd4f0"), hx("3c78b4"))


# Prenses Bekleyen's tongue, colours sampled from prenses_tongue_01.png. The body is uniform along x so the game
# can stretch it to any reach without blurring pixels; the tip faces right (the game flips it for a left lick).
T_LINE, T_SHADE, T_BASE, T_HI, T_GROOVE = hx("5a1a2a"), hx("b04858"), hx("e47578"), hx("f6a8aa"), hx("c0505e")
TONGUE_ROWS = [T_LINE, T_HI, T_BASE, T_BASE, T_GROOVE, T_BASE, T_SHADE, T_SHADE, T_LINE, None]   # 10 px: the game band height


def tongue_body():
    c = Canvas(4, len(TONGUE_ROWS), wrap_y=False)
    for y, col in enumerate(TONGUE_ROWS):
        if col:
            for x in range(4): c.set(x, y, col)
    return c


def tongue_tip():
    """12x10: the body's stripes run in from the left and end in a round, sticky bulb."""
    W, H = 12, len(TONGUE_ROWS)
    c = Canvas(W, H, wrap_y=False)
    cx, cy, r = 6.5, 5.0, 5.0
    for y in range(H):
        for x in range(W):
            d = ((x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2) ** 0.5
            if x < 6 and TONGUE_ROWS[y]: c.set(x, y, TONGUE_ROWS[y]); continue
            if d > r: continue
            if d > r - 1.0: c.set(x, y, T_LINE); continue
            shade = (y + 0.5 - cy) / r          # light from above
            col = T_HI if shade < -0.45 else T_BASE if shade < 0.35 else T_SHADE
            c.set(x, y, col)
    c.set(8, 2, hx("fff0f0")); c.set(9, 2, hx("fff0f0"))                # wet glint
    for x in range(6, 9): c.set(x, 4, mix(T_GROOVE, T_BASE, (x - 5) / 4))    # groove fades out in the bulb
    return c


PORTRAITS = {"dede": portrait_dede, "torun": portrait_torun, "cadi": portrait_cadi, "fok": portrait_seal}


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    heal_orb().save(os.path.join(OUT, "orb_heal.png"))
    tongue_body().save(os.path.join(OUT, "frog_tongue_body.png"))
    tongue_tip().save(os.path.join(OUT, "frog_tongue_tip.png"))
    mana_orb().save(os.path.join(OUT, "orb_mana.png"))
    pics = {k: f() for k, f in PORTRAITS.items()}
    for k, pic in pics.items(): pic.save(os.path.join(OUT, f"portrait_{k}.png"))
    # review sheet: portraits at 1x in a row
    sheet = Canvas(len(pics) * 154 + 6, 156, wrap_y=False)
    for y in range(sheet.h):
        for x in range(sheet.w): sheet.set(x, y, hx("2a2430"))
    for n, pic in enumerate(pics.values()):
        for y in range(pic.h):
            for x in range(pic.w):
                p = pic.get(x, y)
                if p[3]: sheet.set(6 + n * 154 + x, 6 + y, p)
    sheet.save(os.path.join(OUT, "_portraits_sheet.png"))
    print("ok")

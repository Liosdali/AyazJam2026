# PROTOTYPE - NOT FOR PRODUCTION
"""Themed window sprites, one per floor (32 px wide). Placed top-aligned on each map 'w' cell by Level.
Run: python gen_windows.py   -> out/window_<floor>.png
"""
import os, math, random
from gen_tiles import Canvas, hx, mix, OUT


class Win(Canvas):
    def __init__(self, w, h):
        super().__init__(w, h, (0, 0, 0, 0), wrap_y=False)

    def set(self, x, y, c):
        if c is None or not (0 <= x < self.w and 0 <= y < self.h):
            return
        self.px[y][x] = c


def shape_mask(w, h, top):
    """top: 'rect' | 'round' | 'gothic'. Returns inside(x, y)."""
    R = w / 2.0
    def inside(x, y):
        if not (0 <= x < w and 0 <= y < h): return False
        cx = x + 0.5 - R
        if top == "round" and y < R:
            return cx * cx + (y + 0.5 - R) ** 2 <= R * R
        if top == "gothic":
            ah = w * 0.85                      # arch height
            if y < ah:
                t = (y + 0.5) / ah            # 0 at the point
                hw = R * math.sqrt(max(0.0, 1 - (1 - t) ** 2)) ** 0.8
                return abs(cx) <= hw
        return True
    return inside


def frame(c, inside, outer, inner, hi, thick=2):
    """Paint a frame `thick` px inside the mask edge; returns glass(x, y)."""
    def depth(x, y):
        for d in range(thick + 1):
            for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                if not inside(x + dx, y + dy): return d
        return thick + 1
    glass = set()
    for y in range(c.h):
        for x in range(c.w):
            if not inside(x, y): continue
            d = depth(x, y)
            if d <= 1: c.set(x, y, outer)
            elif d <= thick: c.set(x, y, hi if (not inside(x - thick, y) or not inside(x, y - thick)) else inner)
            else: glass.add((x, y))
    return lambda x, y: (x, y) in glass


def sky(c, glass, top, bottom):
    for y in range(c.h):
        for x in range(c.w):
            if glass(x, y): c.set(x, y, mix(top, bottom, y / max(1, c.h - 1)))


def sill(c, y, col, hi, dark):
    for x in range(c.w):
        c.set(x, y, hi); c.set(x, y + 1, col); c.set(x, y + 2, dark)


# ---------------------------------------------------------------- floors
def win_hub():
    c = Win(32, 40); rng = random.Random(1)
    ins = shape_mask(32, 36, "rect")
    g = frame(c, ins, hx("2e1a0e"), hx("6b4226"), hx("a8743e"), 2)
    sky(c, g, hx("6fa6dc"), hx("b9dcf2"))
    for x in range(32):                           # hills + field
        hill = 22 + int(2.5 * math.sin(x * 0.35))
        for y in range(hill, 34):
            if g(x, y): c.set(x, y, hx("6f9f45") if y < hill + 2 else hx("4f7f35") if (x + y) % 5 else hx("5f8f3d"))
    for (x, y) in [(8, 8), (9, 8), (10, 7), (11, 7), (12, 8), (13, 8), (9, 9), (12, 9), (10, 9), (11, 9)]:
        if g(x, y): c.set(x, y, hx("f4f8fb"))
    for y in range(2, 34): c.set(15, y, hx("6b4226")); c.set(16, y, hx("4a2c18"))     # mullions
    for x in range(2, 30): c.set(x, 17, hx("6b4226")); c.set(x, 18, hx("4a2c18"))
    for y in range(2, 30):                       # red gingham curtains, gathered toward the sides
        lw = max(1, 7 - y // 6)
        for i in range(lw):
            col = hx("b83a32") if ((i + y) // 2) % 2 else hx("e7d6c2")
            c.set(2 + i, y, col); c.set(29 - i, y, col)
    for x in range(2, 30):                       # valance
        c.set(x, 2, hx("8c2a26")); c.set(x, 3, hx("b83a32") if x % 2 else hx("e7d6c2"))
    sill(c, 35, hx("7d4f2d"), hx("c99558"), hx("3e2616"))
    c.rect(20, 30, 6, 5, hx("b0603a")); c.rect(20, 30, 6, 1, hx("d07a48"))           # flower pot
    for (x, y, k) in [(21, 28, "e04848"), (23, 27, "f0c040"), (25, 28, "e04848"), (22, 29, "4f8a3a"), (24, 29, "4f8a3a")]:
        c.set(x, y, hx(k))
    return c


def win_kiler():
    c = Win(32, 22)
    ins = shape_mask(32, 22, "rect")
    g = frame(c, ins, hx("1a1a1e"), hx("4a4a50"), hx("6e6e74"), 3)
    sky(c, g, hx("1a2340"), hx("2c3a5a"))
    for (x, y) in [(7, 5), (19, 4), (25, 7), (12, 8)]: c.set(x, y, hx("c8d4f0"))
    c.rect(25, 4, 3, 3, hx("e8e4c8")); c.set(25, 4, hx("1a2340"))                       # moon
    for x in range(3, 29):                                                          # grass at ground level outside
        h = 2 + (x * 7) % 4
        for y in range(19 - h, 19):
            if g(x, y): c.set(x, y, hx("3a5a2a") if y > 19 - h else hx("5a8a3a"))
    for bx in (8, 13, 18, 23):                                                      # iron bars
        for y in range(3, 19): c.set(bx, y, hx("2a2a30")); c.set(bx + 1, y, hx("55555e"))
    for x in range(3, 29): c.set(x, 10, hx("2a2a30"))
    for i in range(5): c.set(3 + i, 3 + i, hx("d0d0d8")); c.set(3, 3 + i, hx("a8a8b0")); c.set(3 + i, 3, hx("a8a8b0"))  # cobweb
    for x in range(0, 32, 8):                                                       # stone block joints
        for y in range(0, 22, 11): c.set(x, y, hx("2c2d33"))
    return c


def win_burokrasi():
    c = Win(32, 40)
    ins = shape_mask(32, 37, "round")
    g = frame(c, ins, hx("1d212c"), hx("4a5468"), hx("6a7488"), 3)
    sky(c, g, hx("8a95a8"), hx("c4ccd6"))                                           # overcast
    for x in range(32):                                                             # far office blocks
        top = 25 + (4 if (x // 5) % 2 else 0)
        for y in range(top, 37):
            if g(x, y): c.set(x, y, hx("5a6478") if not (x % 3 == 1 and y % 3 == 0) else hx("e8d890"))
    for y in range(3, 22):                                                          # venetian blinds, one slat crooked
        for x in range(32):
            if not g(x, y): continue
            tilt = 1 if (y == 15 and x > 18) else 0
            c.set(x, y + tilt, hx("e4dcc4") if y % 2 == 0 else hx("b8ae94"))
    for y in range(3, 24): c.set(24, y, hx("6a604c"))                              # cord
    c.set(24, 24, hx("c9a24a"))
    for y in range(22, 37): c.set(15, y, hx("4a5468")); c.set(16, y, hx("2c3242"))  # mullion
    c.rect(6, 27, 7, 8, hx("efe5cc"))                                               # taped notice
    for yy in (29, 31, 33): c.rect(7, yy, 5, 1, hx("8a8070"))
    c.set(6, 27, hx("d8c890")); c.set(12, 27, hx("d8c890")); c.rect(8, 28, 3, 1, hx("b02a2a"))
    sill(c, 37, hx("4a5468"), hx("8a94a8"), hx("1d212c"))
    return c


def win_teraryum():
    c = Win(32, 40); rng = random.Random(4)
    ins = shape_mask(32, 38, "round")
    g = frame(c, ins, hx("4a3610"), hx("a8843a"), hx("e0c070"), 2)
    sky(c, g, hx("2f5a44"), hx("4f8a64"))
    for _ in range(9):                                                              # leaves pressed on the glass
        x, y = rng.randint(2, 29), rng.randint(6, 34)
        for j in range(-2, 3):
            for i in range(-3, 4):
                if i * i / 9 + j * j / 4 <= 1 and g(x + i, y + j):
                    c.set(x + i, y + j, hx("1f4a2a") if j < 1 else hx("173a20"))
        c.set(x, y, hx("2f6a3a"))
    for x in list(range(2, 30)):                                                    # brass mullions
        for y in (15, 26): c.set(x, y, hx("a8843a")) if g(x, y) else None
    for y in range(2, 38):
        for x in (11, 20): c.set(x, y, hx("a8843a")) if g(x, y) else None
    for _ in range(26):                                                             # condensation
        x, y = rng.randint(2, 29), rng.randint(2, 36)
        if g(x, y): c.set(x, y, hx("bfe8d0")); c.set(x, y + 1, hx("7fb89a")) if g(x, y + 1) else None
    for (x, y) in [(6, 9), (25, 30), (15, 21)]:                                     # glowing spores
        c.set(x, y, hx("6af2d2"))
    return c


def win_mutfak():
    c = Win(32, 40)
    ins = lambda x, y: 6 <= x < 26 and 0 <= y < 36
    g = frame(c, ins, hx("3b1d14"), hx("8c5234"), hx("b07048"), 2)
    sky(c, g, hx("5f9ad8"), hx("b2d6f0"))
    for x in range(32):
        for y in range(24, 34):
            if g(x, y): c.set(x, y, hx("6fa045") if y < 26 else hx("4f8035"))
    for y in range(2, 34): c.set(15, y, hx("8c5234")); c.set(16, y, hx("5c2f1f"))
    for x in range(8, 24): c.set(x, 17, hx("8c5234"))
    for y in range(18, 34):                                                         # steam on the lower panes
        for x in range(8, 24):
            if g(x, y) and (x * 3 + y * 5) % 4 < (y - 16) // 4 + 1:
                c.set(x, y, mix(c.get(x, y), hx("eef2f4"), 0.55))
    for side in (0, 26):                                                            # open shutters
        for y in range(1, 34):
            for i in range(6):
                col = hx("3f6a70") if (y % 3) else hx("2c4c52")
                if i in (0, 5): col = hx("24383c")
                c.set(side + i, y, col)
    for y in range(2, 11):                                                          # garlic braid hanging inside
        c.set(11, y, hx("c8b48a"))
    for (x, y) in [(10, 6), (12, 8), (10, 10), (12, 11)]:
        c.rect(x, y, 2, 2, hx("efe6d0")); c.set(x, y + 1, hx("c8b89a"))
    sill(c, 36, hx("8c5234"), hx("c98a52"), hx("3b1d14"))
    c.rect(19, 32, 4, 4, hx("8fbfa0")); c.rect(19, 31, 4, 1, hx("c9a24a"))         # jar on the sill
    return c


def win_cadi():
    c = Win(32, 40); rng = random.Random(6)
    ins = shape_mask(32, 38, "gothic")
    g = frame(c, ins, hx("0d0812"), hx("3a2848"), hx("5e4a7a"), 2)
    pal = [hx("2a1a5a"), hx("4a2a8a"), hx("6a3aaa"), hx("8a2a7a"), hx("1a2a6a")]
    cells = {}
    for y in range(c.h):                                                            # stained glass: irregular cells, lead lines
        for x in range(c.w):
            if not g(x, y): continue
            key = ((x + (y // 6) % 2 * 3) // 6, y // 6)
            if key not in cells: cells[key] = rng.choice(pal)
            lead = (x + (y // 6) % 2 * 3) % 6 == 0 or y % 6 == 0
            c.set(x, y, hx("120a18") if lead else cells[key])
    for y in range(10, 22):                                                         # crescent moon
        for x in range(9, 23):
            d1 = (x - 16) ** 2 + (y - 16) ** 2
            d2 = (x - 19) ** 2 + (y - 14) ** 2
            if d1 <= 30 and d2 > 22 and g(x, y): c.set(x, y, hx("f4ecc0") if d1 < 20 else hx("d8c890"))
    for (x, y) in [(10, 8), (22, 26), (8, 30), (24, 12), (14, 33)]:                 # stars
        if g(x, y): c.set(x, y, hx("fff6d0"))
    sill(c, 37, hx("3a2848"), hx("5e4a7a"), hx("0d0812"))
    for (x, n) in [(5, 3), (27, 2)]:                                                # wax drips over the sill
        for k in range(n): c.set(x, 38 + k if 38 + k < 40 else 39, hx("d9cfb4"))
    return c


WINDOWS = {"hub": win_hub, "kiler": win_kiler, "burokrasi": win_burokrasi,
           "teraryum": win_teraryum, "mutfak": win_mutfak, "cadi": win_cadi}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for k, f in WINDOWS.items():
        f().save(os.path.join(OUT, f"window_{k}.png"))
    # upscaled contact sheet for review
    S, pad = 6, 8
    ws = [f() for f in WINDOWS.values()]
    sheet = Win(sum(w.w * S + pad for w in ws) + pad, 40 * S + 2 * pad)
    for y in range(sheet.h):
        for x in range(sheet.w): sheet.px[y][x] = hx("2a2430")
    ox = pad
    for w in ws:
        for y in range(w.h):
            for x in range(w.w):
                p = w.px[y][x]
                if p[3] == 0: continue
                for j in range(S):
                    for i in range(S): sheet.px[pad + y * S + j][ox + x * S + i] = p
        ox += w.w * S + pad
    sheet.save(os.path.join(OUT, "_windows_sheet.png"))
    print("ok")

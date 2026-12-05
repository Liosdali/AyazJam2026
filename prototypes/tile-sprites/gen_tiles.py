# PROTOTYPE - NOT FOR PRODUCTION
"""Generates 16px pixel-art tile textures for every floor (staging only, not imported into Unity).

Format matches Level.ArtTile():
  wall_<floor>.png   64x64  seamless both ways, cut into 16x16 by (x % 4, row % 4)
  floor_<floor>.png 128x32  row 0 = walkable surface, row 1 = transition into the wall art; tiles horizontally
Run:  py -3 gen_tiles.py   (no dependencies)
"""
import os, random, struct, zlib

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
T = 16


# ---------------------------------------------------------------- canvas / png
def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def mix(c, d, t):
    return tuple(int(round(c[i] + (d[i] - c[i]) * t)) for i in range(4))


class Canvas:
    def __init__(self, w, h, fill=(0, 0, 0, 0), wrap_y=True):
        self.w, self.h, self.wrap_y = w, h, wrap_y
        self.px = [[fill] * w for _ in range(h)]

    def ok(self, x, y):
        return self.wrap_y or 0 <= y < self.h

    def set(self, x, y, c):
        if c is None or not self.ok(x, y):
            return
        self.px[y % self.h][x % self.w] = c

    def get(self, x, y):
        return self.px[y % self.h][x % self.w]

    def rect(self, x, y, w, h, c):
        for j in range(h):
            for i in range(w):
                self.set(x + i, y + j, c)

    def save(self, path):
        raw = b"".join(b"\x00" + b"".join(struct.pack("4B", *p) for p in row) for row in self.px)
        def chunk(t, d):
            return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
        png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
        with open(path, "wb") as f:
            f.write(png)


# ---------------------------------------------------------------- building blocks
def block(c, x, y, w, h, pal, rng, mortar, bevel=True, speck=0.12):
    """One stone/brick block: pal = [dark, base, mid, light]; 1px mortar on its right and bottom."""
    base = pal[1] if rng.random() < 0.5 else pal[2]
    for j in range(h - 1):
        for i in range(w - 1):
            col = base
            if rng.random() < speck:
                col = pal[0] if rng.random() < 0.5 else pal[3 if base is pal[2] else 2]
            c.set(x + i, y + j, col)
    if bevel:
        for i in range(w - 1):
            c.set(x + i, y, pal[3])
            c.set(x + i, y + h - 2, pal[0])
        for j in range(h - 1):
            c.set(x, y + j, mix(c.get(x, y + j), pal[3], 0.5))
            c.set(x + w - 2, y + j, pal[0])
    for i in range(w):
        c.set(x + i, y + h - 1, mortar)
    for j in range(h):
        c.set(x + w - 1, y + j, mortar)


def course_wall(c, rows, pal, mortar, rng, bevel=True, speck=0.12):
    """rows: list of (height, x_offset, [widths summing to canvas width])."""
    y = 0
    for h, off, widths in rows:
        x = off
        for w in widths:
            block(c, x, y, w, h, pal, rng, mortar, bevel, speck)
            x += w
        y += h


def crack(c, x, y, n, col, rng):
    for _ in range(n):
        c.set(x, y, col)
        x += rng.choice([-1, 0, 1]); y += 1


def noise_fill(c, x0, y0, w, h, pal, rng, weights):
    for j in range(h):
        for i in range(w):
            c.set(x0 + i, y0 + j, rng.choices(pal, weights)[0])


def pebble(c, x, y, w, h, dark, base, light):
    for j in range(h):
        for i in range(w):
            if (i in (0, w - 1)) and (j in (0, h - 1)):
                continue
            c.set(x + i, y + j, base)
    for i in range(1, w - 1):
        c.set(x + i, y + h - 1, dark)
    c.set(x + 1, y + 1, light)


def root(c, x, y, n, col, hi, rng):
    for _ in range(n):
        c.set(x, y, col); c.set(x, y - 1, hi) if rng.random() < 0.3 else None
        x += 1
        y += rng.choice([-1, 0, 0, 1])


# ---------------------------------------------------------------- walls (64x64, seamless)
def wall_burokrasi():
    rng = random.Random(2)
    c = Canvas(128, 64)
    pal = [hx("1d212c"), hx("2c3242"), hx("343b4d"), hx("4a5468")]
    rows = []
    for r in range(8):
        rows.append((8, 0 if r % 2 == 0 else 8, [16] * 8))
    course_wall(c, rows, pal, hx("14171f"), rng)
    # filing drawers set into the wall (one per 64x64 so it doesn't read as a grid)
    for (dx, dy) in [(68, 17)]:
        c.rect(dx, dy, 22, 13, hx("3a2a20"))
        for k in range(2):
            yy = dy + 1 + k * 6
            c.rect(dx + 1, yy, 20, 5, hx("5a3e2a"))
            for i in range(20): c.set(dx + 1 + i, yy, hx("6e4c33"))
            c.rect(dx + 9, yy + 2, 4, 1, hx("c9a24a"))            # brass handle
            c.rect(dx + 2, yy + 1, 4, 2, hx("e2d6b4"))             # label card
    # pale paper slivers poking out of the mortar
    for (px, py) in [(12, 7), (50, 39), (100, 47)]:
        c.rect(px, py, 5, 1, hx("d8ccae")); c.set(px + 1, py + 1, hx("b3a689"))
    return c


def wall_teraryum():
    rng = random.Random(3)
    c = Canvas(64, 64)
    soil = [hx("1a1710"), hx("241f15"), hx("2d261a"), hx("372e1f")]
    noise_fill(c, 0, 0, 64, 64, soil, rng, [2, 5, 4, 1])
    # soft clumps
    for _ in range(26):
        x, y = rng.randrange(64), rng.randrange(64)
        for j in range(rng.randint(2, 4)):
            for i in range(rng.randint(3, 6)):
                if rng.random() < 0.7: c.set(x + i, y + j, soil[3] if j == 0 else soil[2])
    for _ in range(14):
        w = rng.randint(3, 5)
        pebble(c, rng.randrange(64), rng.randrange(64), w, rng.randint(2, 3), hx("2a2a26"), hx("4f4c42"), hx("77725f"))
    for _ in range(5):
        root(c, rng.randrange(64), rng.randrange(64), rng.randint(10, 22), hx("5a4128"), hx("7a5a38"), rng)
    for _ in range(7):                                           # bioluminescent specks
        x, y = rng.randrange(64), rng.randrange(64)
        c.set(x, y, hx("6af2d2")); c.set(x + 1, y, hx("2a8f7f")); c.set(x, y + 1, hx("2a8f7f"))
    return c


def wall_mutfak():
    rng = random.Random(4)
    c = Canvas(64, 64)
    pal = [hx("3b1d14"), hx("5c2f1f"), hx("6b3824"), hx("8e5233")]
    rows = [(8, 0 if r % 2 == 0 else 8, [16, 16, 16, 16]) for r in range(8)]
    course_wall(c, rows, pal, hx("24130d"), rng)
    # soot streaks and a few warm-lit bricks
    for _ in range(4):
        x = rng.randrange(64)
        for y in range(rng.randrange(64), rng.randrange(64) + 12):
            if rng.random() < 0.6: c.set(x, y, mix(c.get(x, y), hx("120a08"), 0.5))
    for (bx, by) in [(2, 16), (40, 40)]:
        for j in range(6):
            for i in range(13):
                c.set(bx + i, by + 1 + j, mix(c.get(bx + i, by + 1 + j), hx("c8642a"), 0.25))
    return c


def wall_cadi():
    rng = random.Random(5)
    c = Canvas(64, 64)
    pal = [hx("170e1f"), hx("261a33"), hx("2e2040"), hx("45325c")]
    rows = [(16, 0, [24, 16, 24]), (16, 12, [16, 28, 20]), (16, 4, [20, 20, 24]), (16, 20, [28, 16, 20])]
    course_wall(c, rows, pal, hx("0d0812"), rng, speck=0.1)
    for _ in range(3):
        crack(c, rng.randrange(64), rng.randrange(64), 6, hx("0d0812"), rng)
    # faint glowing runes
    runes = [["x.x", ".x.", "x.x"], ["xxx", "x..", "xxx"], [".x.", "xxx", ".x."], ["x..", "xxx", "..x"]]
    for (rx, ry), g in zip([(8, 5), (38, 22), (16, 38), (48, 54)], runes):
        for j, line in enumerate(g):
            for i, ch in enumerate(line):
                if ch == "x":
                    c.set(rx + i, ry + j, hx("9a5ee0"))
                    c.set(rx + i + 1, ry + j + 1, mix(c.get(rx + i + 1, ry + j + 1), hx("6a3ab0"), 0.4))
    return c


# ---------------------------------------------------------------- floor strips (128x32, row0 surface, row1 transition)
def strip():
    return Canvas(128, 32, wrap_y=False)


def floor_hub():
    rng = random.Random(10)
    c = strip()
    wood = [hx("3e2616"), hx("6b4226"), hx("7d4f2d"), hx("a8743e")]
    # floorboards seen edge-on: 2px polished lip, then board face with grain
    x = 0
    for w in [28, 20, 32, 24, 24]:
        base = rng.choice(wood[1:3])
        for i in range(w):
            c.set(x + i, 0, hx("c99558")); c.set(x + i, 1, wood[3])
            for y in range(2, 13):
                col = base
                if (y + (i // 7)) % 5 == 0 and rng.random() < 0.7: col = wood[0] if base is wood[1] else wood[1]
                c.set(x + i, y, col)
            c.set(x + i, 13, wood[0])
        c.set(x, 2, wood[3]); c.set(x + w - 1, 2, wood[0])
        for y in range(2, 13): c.set(x + w - 1, y, wood[0])
        c.set(x + 3, 6, hx("2a1a10")); c.set(x + w - 4, 6, hx("2a1a10"))        # nails
        x += w
    # rug fringe hanging over the edge
    for i in range(44, 92):
        c.set(i, 0, hx("8c2a26")); c.set(i, 1, hx("b8433a") if (i // 3) % 2 else hx("d9a441"))
        c.set(i, 2, hx("6e1f1c"))
        if i % 2 == 0: c.set(i, 3, hx("e0c48a"))
    # beam + dark stone foundation (blends into the Kiler wall)
    c.rect(0, 14, 128, 2, hx("2a1a10"))
    stone = [hx("1c1d24"), hx("262833"), hx("2d303c"), hx("3a3e4c")]
    rows = [(8, 0, [16] * 8), (10, 8, [16] * 8)]
    y = 16
    for h, off, ws in rows:
        xx = off
        for w in ws:
            block(c, xx, y, w, h, stone, rng, hx("12131a"))
            xx += w
        y += h - 2 if y == 16 else h
    return c


def floor_kiler():
    rng = random.Random(11)
    c = strip()
    dirt = [hx("2b261f"), hx("3b342a"), hx("4a4236"), hx("5c5344")]
    # cobbles on the surface row
    x = 0
    while x < 128:
        w = rng.randint(7, 12)
        h = rng.randint(5, 7)
        y = 3 + rng.randint(0, 1)
        pal = [hx("2c2d33"), hx("4a4a50"), hx("55555a"), hx("75757a")]
        block(c, x, y, w, h + 1, pal, rng, hx("1a1a1e"), speck=0.15)
        x += w
    noise_fill(c, 0, 10, 128, 6, dirt, rng, [2, 4, 3, 1])
    for i in range(128):                          # top lip: packed dirt with moss tufts
        c.set(i, 2, dirt[3]); c.set(i, 3, mix(c.get(i, 3), dirt[3], 0.4))
    tx = 0
    while tx < 128:
        tx += rng.randint(6, 16)
        for k in range(rng.randint(3, 6)):
            hgt = rng.randint(1, 3)
            for y in range(hgt):
                c.set(tx + k, 2 - y, hx("4f7a2f") if y < hgt - 1 else hx("7fae45"))
            c.set(tx + k, 3, hx("3a5a24"))
    # slime drip
    c.rect(70, 3, 4, 2, hx("6fbf3f")); c.set(71, 5, hx("6fbf3f")); c.set(71, 6, hx("4f9a2f"))
    # row1: stones fading into the dark wall
    stone = [hx("1c1d24"), hx("262833"), hx("2d303c"), hx("3a3e4c")]
    for xx in range(0, 128, 16):
        block(c, xx + (0 if (xx // 16) % 2 else 4), 16, 16, 8, stone, rng, hx("12131a"))
        block(c, xx + 8, 24, 16, 8, stone, rng, hx("12131a"))
    for i in range(128):
        if rng.random() < 0.5: c.set(i, 16, dirt[0])
    return c


def floor_burokrasi():
    rng = random.Random(12)
    c = strip()
    wood = [hx("2e1c13"), hx("4a2e1f"), hx("5e3a26"), hx("7a4c30"), hx("93613c")]
    # polished top edge
    for i in range(128):
        c.set(i, 0, hx("b07a4a")); c.set(i, 1, wood[4]); c.set(i, 2, wood[3]); c.set(i, 11, wood[0])
    # herringbone parquet band
    for y in range(3, 11):
        for i in range(128):
            k = (i + (y if (i // 8) % 2 == 0 else -y)) % 8
            col = wood[2] if (i // 8) % 2 == 0 else wood[1]
            if k == 0: col = wood[0]
            elif k == 1: col = wood[3]
            c.set(i, y, col)
    # dark red carpet runner edge
    c.rect(0, 12, 128, 3, hx("5a1a1c"))
    for i in range(0, 128, 4): c.set(i, 12, hx("8a3030")); c.set(i + 2, 14, hx("c9a24a"))
    c.rect(0, 15, 128, 1, hx("1d0c0d"))
    # scattered papers & a stamp mark on the lip
    for (px, w) in [(9, 6), (40, 5), (77, 7), (108, 5)]:
        c.rect(px, 0, w, 1, hx("efe5cc")); c.rect(px + 1, 1, w - 2, 1, hx("cfc2a2"))
    c.set(60, 1, hx("b02a2a")); c.set(61, 1, hx("b02a2a"))
    # row1: blue-grey stone like the wall
    pal = [hx("1d212c"), hx("2c3242"), hx("343b4d"), hx("4a5468")]
    for xx in range(0, 128, 16):
        block(c, xx, 16, 16, 8, pal, rng, hx("14171f"))
        block(c, xx + 8, 24, 16, 8, pal, rng, hx("14171f"))
    return c


def floor_teraryum():
    rng = random.Random(13)
    c = strip()
    soil = [hx("1a1710"), hx("241f15"), hx("2d261a"), hx("372e1f")]
    noise_fill(c, 0, 5, 128, 27, soil, rng, [2, 5, 4, 1])
    for i in range(128):                        # moss mat
        top = 4 + (1 if rng.random() < 0.25 else 0)
        for y in range(top, 8):
            c.set(i, y, hx("2f5a2a") if y > top else hx("4f8a3a"))
        if rng.random() < 0.5: c.set(i, 8, hx("2a4a22"))
        if rng.random() < 0.3: c.set(i, 9, hx("243f1e"))
    for i in range(128):                        # grass blades poking up (transparent sky above)
        if rng.random() < 0.55:
            hgt = rng.randint(1, 4)
            for y in range(hgt):
                c.set(i, 4 - y, hx("5a9a3f") if y < hgt - 1 else hx("8fcf5a"))
    for (mx, kind) in [(14, 0), (47, 1), (90, 0), (115, 1)]:        # glow mushrooms / sprouts
        if kind == 0:
            c.rect(mx, 2, 3, 1, hx("6af2d2")); c.set(mx + 1, 1, hx("bafff0")); c.set(mx + 1, 3, hx("cfc7a0"))
        else:
            c.set(mx, 3, hx("e8d8a8")); c.set(mx - 1, 2, hx("e8d8a8")); c.set(mx + 1, 2, hx("e8d8a8")); c.set(mx, 2, hx("fff0c8"))
    for _ in range(9):
        pebble(c, rng.randrange(128), rng.randint(10, 28), rng.randint(3, 5), 2, hx("2a2a26"), hx("4f4c42"), hx("77725f"))
    for _ in range(5):
        root(c, rng.randrange(128), rng.randint(9, 26), rng.randint(8, 18), hx("5a4128"), hx("7a5a38"), rng)
    return c


def floor_mutfak():
    rng = random.Random(14)
    c = strip()
    cream = [hx("a8987a"), hx("cbbb96"), hx("e2d4ae")]
    dark = [hx("1c1618"), hx("2a2224"), hx("3a3034")]
    for i in range(128):                        # wooden counter-like lip
        c.set(i, 0, hx("c98a52")); c.set(i, 1, hx("8a5430")); c.set(i, 2, hx("5c341e"))
    for y in range(3, 15):                      # checker tiles, 8x6 each, 1px grout
        for i in range(128):
            cell = ((i // 8) + ((y - 3) // 6)) % 2
            pal = cream if cell == 0 else dark
            ty, tx = (y - 3) % 6, i % 8
            col = pal[1]
            if ty == 0 or tx == 0: col = pal[2]
            if ty == 5 or tx == 7: col = pal[0]
            if rng.random() < 0.04: col = pal[0]
            c.set(i, y, col)
    for (sx, sy) in [(21, 5), (66, 10), (101, 6)]:   # stains / chipped corners
        c.set(sx, sy, hx("8c5a2a")); c.set(sx + 1, sy, hx("6e4220")); c.set(sx, sy + 1, hx("6e4220"))
    c.rect(0, 15, 128, 1, hx("24130d"))
    pal = [hx("3b1d14"), hx("5c2f1f"), hx("6b3824"), hx("8e5233")]
    for xx in range(0, 128, 16):
        block(c, xx, 16, 16, 8, pal, rng, hx("24130d"))
        block(c, xx + 8, 24, 16, 8, pal, rng, hx("24130d"))
    return c


def floor_cadi():
    rng = random.Random(15)
    c = strip()
    pal = [hx("170e1f"), hx("2a1c38"), hx("33244a"), hx("4d3a66")]
    x = 0
    for w in [20, 14, 26, 18, 22, 28]:          # flagstones
        block(c, x, 4, w, 11, pal, rng, hx("0d0812"))
        x += w
    for i in range(128):
        c.set(i, 3, hx("5e4a7a")); c.set(i, 4, mix(c.get(i, 4), hx("5e4a7a"), 0.5))
    # glowing rune crack across stones
    for (cx, cy, n) in [(10, 7, 8), (58, 6, 9), (100, 8, 7)]:
        for k in range(n):
            c.set(cx + k, cy + (k % 3 == 1) - (k % 4 == 3), hx("b070ff"))
            c.set(cx + k, cy + 1 + (k % 3 == 1) - (k % 4 == 3), hx("5a2e8a"))
    # candle stubs + wax pools on the lip (transparent above)
    for mx in (34, 86, 117):
        c.rect(mx - 2, 3, 6, 1, hx("d9cfb4"))                  # wax pool on the lip
        c.rect(mx, 1, 2, 2, hx("e8e0c8")); c.set(mx + 1, 2, hx("bfb596"))  # stub
        c.set(mx, 0, hx("ffcf5a")); c.set(mx + 1, 0, hx("ff8a2a"))          # flame
        c.set(mx + 2, 4, hx("d9cfb4")); c.set(mx + 2, 5, hx("d9cfb4")); c.set(mx + 2, 6, hx("b3a98c"))
    c.rect(0, 15, 128, 1, hx("0d0812"))
    wpal = [hx("170e1f"), hx("261a33"), hx("2e2040"), hx("45325c")]
    for xx in range(0, 128, 24):
        block(c, xx, 16, 24, 16, wpal, rng, hx("0d0812"), speck=0.1)
    return c


WALLS = {"burokrasi": wall_burokrasi, "teraryum": wall_teraryum, "mutfak": wall_mutfak, "cadi": wall_cadi}
FLOORS = {"hub": floor_hub, "kiler": floor_kiler, "burokrasi": floor_burokrasi,
          "teraryum": floor_teraryum, "mutfak": floor_mutfak, "cadi": floor_cadi}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for k, f in WALLS.items():
        f().save(os.path.join(OUT, f"wall_{k}.png"))
    for k, f in FLOORS.items():
        f().save(os.path.join(OUT, f"floor_{k}.png"))
    print("ok", sorted(os.listdir(OUT)))

# PROTOTYPE - NOT FOR PRODUCTION
"""Boss-room stairs per floor (todo-playtest-2026-12-05 3c): step body + step top (16x16) and an exit stairwell (32x64).
Run: python gen_stairs.py -> out/step_<floor>.png, out/steptop_<floor>.png, out/exit_<floor>.png
"""
import os, random
from gen_tiles import hx, mix, OUT
from gen_windows import Win

FLOORS = ["kiler", "burokrasi", "teraryum", "mutfak", "cadi"]


def bevel_block(c, pal, mortar, rng, speck=0.12):
    dark, base, mid, light = pal
    for y in range(16):
        for x in range(16):
            col = base if (x + y * 3) % 7 else mid
            if rng.random() < speck: col = dark if rng.random() < 0.5 else mid
            c.set(x, y, col)
    for i in range(16):
        c.set(i, 0, light); c.set(0, i, mix(c.get(0, i), light, 0.5))
        c.set(i, 15, mortar); c.set(15, i, mortar); c.set(i, 14, dark); c.set(14, i, mix(c.get(14, i), dark, 0.6))


def step(key, top):
    c = Win(16, 16); rng = random.Random(hash((key, top)) & 0xFFFF)
    if key == "kiler":
        bevel_block(c, [hx("2c2d33"), hx("4a4a50"), hx("55555a"), hx("75757a")], hx("1a1a1e"), rng)
        if top:
            for x in range(16):
                h = 1 + (x * 5) % 3
                for y in range(h): c.set(x, y, hx("4f7a2f") if y else hx("7fae45"))
    elif key == "burokrasi":                     # stacked archive boxes
        for y in range(16):
            for x in range(16):
                c.set(x, y, hx("9a7a4e") if (x + y) % 9 else hx("8a6a40"))
        for x in range(16): c.set(x, 7, hx("5e4a2e")); c.set(x, 15, hx("4a3820")); c.set(x, 8, hx("b8956a"))
        for y in range(16): c.set(0, y, hx("b8956a")); c.set(15, y, hx("5e4a2e"))
        c.rect(5, 2, 6, 3, hx("efe5cc")); c.rect(6, 3, 4, 1, hx("8a8070"))      # labels
        c.rect(3, 10, 5, 3, hx("efe5cc")); c.set(4, 11, hx("b02a2a"))
        if top:
            c.rect(2, 0, 9, 1, hx("efe5cc")); c.rect(3, 1, 7, 1, hx("cfc2a2"))    # loose papers on top
            c.set(12, 0, hx("d8ccae")); c.set(13, 0, hx("d8ccae"))
    elif key == "teraryum":                      # mossy soil block with a root
        pal = [hx("1a1710"), hx("2d261a"), hx("372e1f"), hx("4a3d28")]
        for y in range(16):
            for x in range(16): c.set(x, y, pal[(x * 7 + y * 13 + (x * y) % 5) % 4])
        for x in range(16): c.set(x, 15, hx("120f0a")); c.set(15, x, hx("120f0a"))
        for x in range(2, 13): c.set(x, 9 + (x // 4) % 2, hx("6a4c2e"))
        c.set(5, 5, hx("6af2d2")); c.set(11, 12, hx("6af2d2"))
        if top:
            for x in range(16): c.set(x, 2, hx("2f5a2a") if x % 3 else hx("3f7a33"))
            for x in range(16):
                for y in range(rng.randint(2, 4)): c.set(x, y, hx("8fcf5a") if y == 0 else hx("5a9a3f"))
    elif key == "mutfak":                        # wooden crate
        for y in range(16):
            for x in range(16): c.set(x, y, hx("8a5430") if (y // 5) % 2 == 0 else hx("7a4a2a"))
        for x in range(16):
            c.set(x, 0, hx("c98a52")); c.set(x, 15, hx("3b1d14"))
            for yy in (5, 10): c.set(x, yy, hx("5c341e"))
        for y in range(16): c.set(0, y, hx("5c341e")); c.set(15, y, hx("3b1d14"))
        for i in range(1, 15): c.set(i, i, hx("5c341e"))                           # cross brace
        for (x, y) in [(2, 2), (13, 2), (2, 13), (13, 13)]: c.set(x, y, hx("2a1a10"))
        if top:
            c.rect(3, 0, 4, 1, hx("e0c48a")); c.set(10, 0, hx("e04848")); c.set(11, 0, hx("4f8a3a"))  # onion + herb on the lid
    elif key == "cadi":
        bevel_block(c, [hx("170e1f"), hx("2a1c38"), hx("33244a"), hx("4d3a66")], hx("0d0812"), rng, 0.1)
        for (x, y) in [(5, 6), (6, 7), (7, 6), (8, 7), (9, 6)]: c.set(x, y, hx("b070ff"))
        if top:
            c.rect(10, 0, 2, 1, hx("e8e0c8")); c.set(10, 1, hx("d9cfb4")); c.set(12, 1, hx("d9cfb4"))
    return c


EXITS = {   # frame outer, frame inner, frame light, inside light
    "kiler":     ("1a1a1e", "4a4a50", "75757a", "e8c890"),
    "burokrasi": ("2e1c13", "5e3a26", "93613c", "f0e0b0"),
    "teraryum":  ("1f3a1a", "3f6a2a", "7fae45", "c8f0a0"),
    "mutfak":    ("3b1d14", "8e5233", "c98a52", "ffd890"),
    "cadi":      ("0d0812", "3a2848", "6e5a8a", "d8b0ff"),
}


def exit_(key):
    W, H = 32, 64
    c = Win(W, H)
    o, i, l, light = (hx(v) for v in EXITS[key])
    R = W / 2.0
    def inside(x, y):
        if not (0 <= x < W and 0 <= y < H): return False
        if y < R: return (x + 0.5 - R) ** 2 + (y + 0.5 - R) ** 2 <= R * R
        return True
    def depth(x, y):
        for d in range(4):
            for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                if not inside(x + dx, y + dy): return d
        return 4
    for y in range(H):
        for x in range(W):
            if not inside(x, y): continue
            d = depth(x, y)
            if y >= H - 1 and d > 3: d = 4
            if d <= 1: c.set(x, y, o)
            elif d <= 3: c.set(x, y, l if (not inside(x - 2, y) or not inside(x, y - 2)) else i)
            else:                                              # dark stairwell, lighter toward the top
                t = 1 - y / H
                c.set(x, y, mix(hx("0c0a0e"), light, 0.15 + 0.45 * t * t))
    for k in range(7):                                         # steps climbing to the top right
        y0 = H - 4 - k * 7
        x0 = 4 + k * 3
        for x in range(x0, W - 4):
            if c.get(x, y0)[3] and depth(x, y0) > 3:
                c.set(x, y0, mix(light, hx("ffffff"), 0.2))
                for yy in range(1, 6):
                    if depth(x, y0 + yy) > 3: c.set(x, y0 + yy, mix(c.get(x, y0 + yy), hx("0c0a0e"), 0.35))
    if key == "burokrasi":                                     # green exit sign over the arch
        c.rect(9, 3, 14, 6, hx("1f8a4a")); c.rect(10, 4, 12, 4, hx("2fb060"))
        for (x, y) in [(13, 5), (14, 5), (15, 5), (16, 4), (16, 6), (17, 5)]: c.set(x, y, hx("f0fff0"))
    if key == "teraryum":
        rng = random.Random(7)
        for _ in range(18):
            x, y = rng.randrange(W), rng.randrange(H)
            if inside(x, y) and depth(x, y) <= 3: c.set(x, y, hx("8fcf5a") if rng.random() < 0.5 else hx("2f5a2a"))
    if key == "cadi":
        for x in (3, 27):
            c.rect(x, 40, 2, 4, hx("e8e0c8")); c.set(x, 39, hx("ffcf5a"))
    return c


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for k in FLOORS:
        step(k, False).save(os.path.join(OUT, f"step_{k}.png"))
        step(k, True).save(os.path.join(OUT, f"steptop_{k}.png"))
        exit_(k).save(os.path.join(OUT, f"exit_{k}.png"))
    # review sheet: each floor's stairs (5 columns, 1-5 high) with the exit above the top step
    S = 4
    sheet = Win(len(FLOORS) * (6 * 16 + 4) * S, 11 * 16 * S)
    for y in range(sheet.h):
        for x in range(sheet.w): sheet.px[y][x] = hx("2a2430")
    def blit(img, ox, oy):
        for y in range(img.h):
            for x in range(img.w):
                p = img.px[y][x]
                if p[3] == 0: continue
                for j in range(S):
                    for i2 in range(S):
                        yy, xx = (oy + y) * S + j, (ox + x) * S + i2
                        if 0 <= yy < sheet.h and 0 <= xx < sheet.w: sheet.px[yy][xx] = p
    for n, k in enumerate(FLOORS):
        ox = n * (6 * 16 + 4)
        body, top, ex = step(k, False), step(k, True), exit_(k)
        floor_y = 10 * 16
        for col in range(5):
            hgt = col + 1
            for h in range(hgt):
                blit(top if h == hgt - 1 else body, ox + col * 16, floor_y - (h + 1) * 16)
        blit(ex, ox + 4 * 16 - 8, floor_y - 5 * 16 - 64)
    sheet.save(os.path.join(OUT, "_stairs_sheet.png"))
    print("ok")

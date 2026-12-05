# PROTOTYPE - NOT FOR PRODUCTION
"""Foundation strips under the background furniture bands (todo-playtest-2026-12-05 item 1).
64 x 64, tiled horizontally only: rows 0-5 a ledge lip, then the floor's wall texture darkened, the last 28 rows
fading to transparent. Run: python gen_foundations.py -> out/foundation_<floor>.png
"""
import os, random
from gen_tiles import Canvas, hx, mix, OUT, WALLS, course_wall

W, H, LIP, FADE = 64, 64, 6, 28

LEDGES = {   # top highlight, face, underside, bracket
    "hub":       ("c99558", "8a5a32", "3e2616", "2a1a10"),
    "kiler":     ("75757a", "4a4a50", "2c2d33", "1a1a1e"),
    "burokrasi": ("b07a4a", "5e3a26", "2e1c13", "1d0c0d"),
    "teraryum":  ("8fcf5a", "3f7a33", "2a241a", "1a1710"),
    "mutfak":    ("c98a52", "8a5430", "3b1d14", "24130d"),
    "cadi":      ("6e5a8a", "3a2848", "1a1022", "0d0812"),
}


def stone_wall():
    rng = random.Random(21)
    c = Canvas(64, 64)
    pal = [hx("1c1d24"), hx("262833"), hx("2d303c"), hx("3a3e4c")]
    course_wall(c, [(8, 0 if r % 2 == 0 else 8, [16] * 4) for r in range(8)], pal, hx("12131a"), rng)
    return c


def foundation(key):
    wall = WALLS[key]() if key in WALLS else stone_wall()
    hi, face, under, brk = (hx(v) for v in LEDGES[key])
    c = Canvas(W, H, wrap_y=False)
    shade = hx("0a080c")
    for y in range(LIP, H):
        for x in range(W):
            p = wall.get(x, y - LIP)
            col = mix(p, shade, 0.74)          # well below the front tiles: reads as background, never as collision
            a = 215
            if y >= H - FADE:
                a = int(215 * (H - y) / (FADE + 1))
            c.set(x, y, (col[0], col[1], col[2], a))
    for x in range(W):                                    # ledge lip
        c.set(x, 0, hi); c.set(x, 1, face); c.set(x, 2, face); c.set(x, 3, under)
        c.set(x, 4, mix(c.get(x, 4), shade, 0.6)); c.set(x, 5, mix(c.get(x, 5), shade, 0.35))
    if key == "teraryum":
        for x in range(0, W, 3):
            c.set(x, 0, hx("5a9a3f")); c.set(x + 1, 0, hx("8fcf5a"))
    for bx in (12, 44):                                   # small brackets holding the ledge
        for k in range(4):
            c.set(bx, 4 + k, brk); c.set(bx + 1, 4 + k, brk)
            if k < 3: c.set(bx + 2 + k - 1, 4 + k, brk) if k > 0 else None
    return c


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for k in LEDGES:
        foundation(k).save(os.path.join(OUT, f"foundation_{k}.png"))
    print("ok")

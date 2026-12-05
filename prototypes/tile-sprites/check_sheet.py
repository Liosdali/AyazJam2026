# PROTOTYPE - NOT FOR PRODUCTION
"""Self-check: composes each floor into a mock level (same cut rule as Level.ArtTile) and writes an upscaled PNG."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_tiles import WALLS, FLOORS, Canvas, hx

MAP = [
    "........................",
    "........................",
    "........................",
    "..............######....",
    "........................",
    "......#####.............",
    "......#####.............",
    "#################..#####",
    "#################..#####",
    "#################..#####",
]
BG = {"hub": "3a2e24", "kiler": "2a2c34", "burokrasi": "2e2a26", "teraryum": "2a4a30", "mutfak": "4a2e1e", "cadi": "2e1e2e"}


def compose(name):
    floor = FLOORS[name]()
    wall = WALLS[name]() if name in WALLS else None
    W, H = len(MAP[0]) * 16, len(MAP) * 16
    c = Canvas(W, H, hx(BG[name]))
    for row, line in enumerate(MAP):
        for x, ch in enumerate(line):
            if ch != "#": continue
            depth = 0
            while depth < 2 and row - depth - 1 >= 0 and MAP[row - depth - 1][x] == "#": depth += 1
            art = floor if depth < 2 else wall
            if art is None:
                for j in range(16):
                    for i in range(16): c.set(x * 16 + i, row * 16 + j, hx("1c1d24"))
                continue
            cx = x % (art.w // 16)
            cy = depth if art is floor else row % (art.h // 16)
            for j in range(16):
                for i in range(16):
                    p = art.px[cy * 16 + j][cx * 16 + i]
                    if p[3] > 0: c.set(x * 16 + i, row * 16 + j, p)
    return c


S = 3
names = list(FLOORS)
cols = 2
W, H = len(MAP[0]) * 16, len(MAP) * 16
out = Canvas(W * S * cols + 8, (H * S + 8) * ((len(names) + 1) // cols), hx("000000"))
for k, n in enumerate(names):
    lv = compose(n)
    ox, oy = (k % cols) * (W * S + 8), (k // cols) * (H * S + 8)
    for y in range(H):
        for x in range(W):
            p = lv.px[y][x]
            for j in range(S):
                for i in range(S):
                    out.px[oy + y * S + j][ox + x * S + i] = p
out.save(sys.argv[1])
print("saved")

"""Full-height (40-row) floor layouts, one distinct route idea per floor.

Each floor keeps its design's boss room block (door column to right wall, rows 0-19) and its enemy roster and counts;
only the route around them is new. Rows: 0 = top. A "surface" row is the solid tile Torun stands on; he stands
in the row above it. Rules checked by the viewer: required steps <= 2 tiles, required gaps <= 2 columns
(worst-case 40 px jump), no spot from which the boss becomes unreachable; ledges 3+ up are optional.
"""

H = 40


class Canvas:
    def __init__(self, w):
        self.w = w
        self.g = [['#'] * w for _ in range(H)]

    def air(self, x0, x1, y0, y1):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = '.'

    def solid(self, x0, x1, y0, y1):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = '#'

    def slab(self, x0, x1, surface, thick=1):
        self.solid(x0, x1, surface, surface + thick - 1)

    def column(self, x0, x1, surface, bottom):
        """Solid block from its surface row down to `bottom` (stairs, cabinets, counters)."""
        self.solid(x0, x1, surface, bottom)

    def put(self, x, row, ch):
        assert self.g[row][x] == '.', ('occupied', x, row, self.g[row][x], ch)
        self.g[row][x] = ch

    def stand(self, x, surface, ch):
        """Places a ground object on the surface row (checks the surface is solid)."""
        assert self.g[surface][x] in '#T', ('no ground', x, surface)
        self.put(x, surface - 1, ch)

    def paste(self, block, bx, by, mirror=False):
        for r, row in enumerate(block):
            row = row[::-1] if mirror else row
            for i, ch in enumerate(row):
                self.g[by + r][bx + i] = ch

    def rows(self):
        return [''.join(r) for r in self.g]


def boss_block(rows, door):
    return [r[door:] for r in rows]


BOSS_W = 32   # arena interior width in tiles (was 22)


# Inside of each boss room, built for its boss's signature attack (production/todo-playtest-2026-12-05.md 6e).
# Entries: ('slab', x0, x1, up) = 1-tile platform whose top is `up` tiles above the floor (air under it);
# ('block', x0, x1, up) = solid from the floor up to `up` tiles (a counter); ('belt', x) = queue belt 'Q' on the floor.
# Columns are 1..32 inside the room; keep 2-6 and 27-31 clear for the frog's leap / witch's teleport, and the boss's
# own walking strip around column 19 ('K') at least as wide as the boss.
ROOMS = {
    'default': [('slab', 5, 9, 2), ('slab', 12, 17, 4), ('slab', 20, 24, 2)],
    # Mühürdar: stamps rain on marked lanes; the low shelves (2 tiles of air under them) are shelters, belts drag to him.
    'stamp': [('slab', 3, 7, 3), ('slab', 10, 14, 5), ('slab', 21, 25, 3), ('belt', 9), ('belt', 23)],
    # Prenses: the tongue sweeps the floor; lily pads 2 up are out of its reach. Leap lands in 2-6 / 27-31.
    'frog': [('slab', 8, 10, 2), ('slab', 13, 15, 2), ('slab', 22, 24, 2), ('slab', 17, 19, 4)],
    # Fokurdayan Baba: the soup flood fills the floor, the counters stay dry; the lid flies at counter height.
    'kitchen': [('block', 3, 6, 2), ('block', 10, 13, 2), ('block', 24, 26, 2), ('slab', 7, 9, 5)],
    # Uykusuz Cadı: beds and a wardrobe shelter from the pillow rain; she teleports to either far side.
    'witch': [('slab', 7, 11, 3), ('slab', 13, 17, 6), ('slab', 21, 25, 3)],
}


def boss_room(c, bx, floor, door='.', mirror=False, buttons=False, kind='default'):
    """Builds a sealed boss room whose door column is `bx` and whose floor surface is row `floor`.

    Interior: BOSS_W wide, up to 16 tall. Two low shelves (2 up) and a high middle shelf (4 up) for vertical play,
    all optional; boss in the open; exit stairs 'x' (solid after the boss dies) rising 1 tile a step to 'X' in the
    far corner. With mirror=True the room extends left of `bx` and its door faces right.
    """
    h = min(16, floor - 1)
    w = BOSS_W
    blk = [['#'] * (w + 2) for _ in range(h + 3)]          # row 0 ceiling, rows 1..h air, floor below
    for r in range(1, h + 1):
        for i in range(1, w + 1):
            blk[r][i] = '.'
    f = h + 1                                              # floor surface row inside the block
    for r in range(f - 6, f):
        blk[r][0] = door                                   # 6-tile doorway
    for item in ROOMS[kind]:
        if item[0] == 'belt':
            blk[f - 1][item[1]] = 'Q'
            continue
        what, a, b, up = item
        for i in range(a, b + 1):
            for r in (range(f - up, f) if what == 'block' else [f - up]):
                blk[r][i] = '#'
    for k in range(5):                                     # exit stairs, 1 to 5 tiles high
        for r in range(f - 1 - k, f):
            blk[r][w - 4 + k] = 'x'
    for r in (f - 6, f - 7):                               # exit zone right above the top two steps
        blk[r][w] = 'X'; blk[r + 1][w - 1] = 'X'
    blk[f - 1][19] = 'K'
    if buttons:
        blk[f - 1][2] = 'N'; blk[f - 1][26] = 'N'
    top = floor - h - 1
    for r, row in enumerate(blk):
        row = row[::-1] if mirror else row
        x0 = bx - (w + 1) if mirror else bx
        for i, ch in enumerate(row):
            c.g[top + r][x0 + i] = ch


def kiler(rows):
    """Two-storey cellar: lower pickle cellar, a shelf shaft in the middle, the long upper store, boss at its end."""
    c = Canvas(149)
    c.air(1, 57, 22, 35)                      # lower cellar, floor surface 36
    c.air(58, 69, 4, 35)                      # shelf shaft
    c.air(70, 114, 4, 15)                     # upper store, floor surface 16
    # lower cellar terrain: two-step block, pit, hill, pit, optional high shelf
    c.column(10, 11, 35, 36); c.column(12, 14, 34, 36)
    c.air(19, 20, 36, 37)
    c.column(30, 35, 34, 36)
    c.air(44, 45, 36, 37)
    c.slab(38, 41, 30)
    # shelf shaft ledges, 2 rows apart, zig-zag, top one on the right next to the store
    for i, s in enumerate(range(18, 35, 2)):
        c.slab(*((65, 68) if i % 2 == 0 else (59, 62)), s)
    # upper store: dip, stepping ledges to an orb above the bottle shelf
    c.air(76, 77, 16, 17)
    c.slab(92, 93, 13); c.slab(95, 98, 10)
    boss_room(c, 115, 16, door='G')
    for x, ch in [(2, 'o'), (5, '@'), (16, 'R'), (26, 'P'), (40, 'P'), (51, 'R')]:
        c.stand(x, 36, ch)
    for x in (23, 24, 25):
        c.stand(x, 36, 'V')
    c.stand(39, 30, 'o')
    for x in (8, 28, 48):
        c.put(x, 22, 'L')
    for x in (18, 38):
        c.put(x, 24, 'w')
    c.put(63, 10, 'L'); c.put(60, 23, 'L')
    for x, ch in [(80, 'R'), (88, 'P'), (101, 'J'), (106, 'R')]:
        c.stand(x, 16, ch)
    for x in (83, 84, 85):
        c.stand(x, 16, 'V')
    c.put(92, 4, 'B')
    c.stand(96, 10, 'o')
    for x in (74, 100, 112):
        c.put(x, 4, 'L')
    c.put(82, 5, 'w')
    return c.rows()


def burokrasi(rows):
    """Rising offices: three rooms climb diagonally, joined by stairs and filing-cabinet steps; boss top right."""
    c = Canvas(139)
    c.air(1, 41, 26, 35)                      # room A (waiting hall), floor 36
    c.column(36, 37, 34, 36); c.column(38, 39, 32, 36); c.column(40, 41, 30, 36)
    c.air(42, 73, 14, 27)                     # room B (archive), floor 28
    c.air(74, 104, 4, 17)                     # room C (stamp office), floor 18 then 16
    c.air(74, 84, 18, 27)
    c.column(74, 75, 26, 27); c.column(76, 78, 24, 27); c.column(79, 81, 22, 27); c.column(82, 84, 20, 27)
    c.column(100, 104, 16, 17)
    c.air(15, 16, 36, 37)                     # first gap
    c.air(63, 64, 28, 29)
    c.slab(51, 53, 24); c.slab(44, 49, 20)    # optional terrace with the queue belt and an orb
    boss_room(c, 105, 16, buttons=True, kind='stamp')
    for x, ch in [(5, '@'), (12, 'L'), (26, 'Z'), (33, 'T')]:
        c.stand(x, 36, ch)
    c.put(20, 30, 'F')
    for x, ch in [(57, 'L'), (60, 'I'), (67, 'Z'), (71, 'T')]:
        c.stand(x, 28, ch)
    c.put(52, 20, 'F'); c.put(50, 14, 'M')
    for x, ch in [(45, 'Q'), (46, 'Q'), (48, 'o')]:
        c.stand(x, 20, ch)
    c.put(92, 10, 'F'); c.stand(95, 18, 'L'); c.stand(102, 16, 'T')
    for x in (20, 60, 90):
        c.put(x, {20: 27, 60: 15, 90: 5}[x], 'w')
    return c.rows()


def teraryum(rows):
    """Into the terrarium: start on a high terrace, drop through tiers to the pond basin, climb the vines to a
    boss room set halfway up the glass."""
    c = Canvas(140)
    c.air(1, 30, 3, 11)                       # T1, floor 12
    c.air(31, 50, 6, 15)                      # T2, floor 16
    c.air(51, 70, 10, 21)                     # T3, floor 22
    c.air(71, 105, 10, 35)                    # descent and basin, floor 36
    c.air(40, 70, 30, 35)                     # optional moss cave under T3
    c.air(35, 36, 16, 17)
    for i, (x0, s) in enumerate([(71, 24), (73, 26), (75, 28), (77, 30), (79, 32)]):
        c.slab(x0, x0 + 1, s, 2)              # floating stone steps down into the basin
    boss_room(c, 106, 27, kind='frog')        # boss floor surface 27, halfway up
    c.slab(101, 105, 27)                      # arrival strip at the door
    c.slab(96, 99, 29); c.slab(101, 104, 31); c.slab(96, 99, 33); c.column(100, 104, 35, 36)
    for x, ch in [(4, '@'), (8, 'L'), (24, 'U')] + [(x, 'm') for x in range(14, 20)]:
        c.stand(x, 12, ch)
    for x, ch in [(40, 'F'), (45, 'L')]:
        c.stand(x, 16, ch)
    for x, ch in [(58, 'S'), (64, 'U'), (66, 'L')]:
        c.stand(x, 22, ch)
    for x, ch in [(86, 'F'), (91, 'S'), (84, 'L'), (41, 'o'), (44, 'c'), (48, 'y'), (49, 'y')]:
        c.stand(x, 36, ch)
    c.slab(60, 63, 18); c.stand(61, 18, 'o')  # optional ledge over T3
    for x in (10, 20, 45, 90):
        c.put(x, {10: 4, 20: 4, 45: 7, 90: 12}[x], 'w')
    return c.rows()


def mutfak(rows):
    """Down into the cauldron: start on the high shelf, stairs down into the big kitchen, then down again to the
    boss room at the very bottom."""
    c = Canvas(138)
    c.air(1, 40, 2, 9)                        # top shelf, floor 10
    c.air(41, 85, 2, 23)                      # big kitchen, floor 24
    for i, s in enumerate(range(12, 25, 2)):
        c.column(41 + 2 * i, 42 + 2 * i, s, 39)
    c.air(86, 103, 14, 37)                    # pantry stairs down to the bottom, floor 38
    for i, s in enumerate(range(26, 37, 2)):
        c.column(86 + 2 * i, 87 + 2 * i, s, 39)
    c.column(98, 103, 38, 39)
    c.air(66, 67, 24, 25)
    c.slab(56, 58, 20); c.slab(62, 66, 16)    # optional hanging racks with an orb
    boss_room(c, 104, 38, kind='kitchen')
    c.g[10][14] = 'T'                         # hot plate in the floor
    for x, ch in [(2, 'o'), (5, '@'), (10, 'L'), (22, 'A')]:
        c.stand(x, 10, ch)
    c.put(30, 4, 'U')
    for x, ch in [(58, 'Z'), (60, 'L'), (62, 'S'), (63, 'S'), (72, 'A')]:
        c.stand(x, 24, ch)
    c.put(78, 16, 'U'); c.stand(64, 16, 'o')
    c.stand(92, 32, 'Z'); c.stand(100, 38, 'L')
    for x in (8, 25, 50, 75):
        c.put(x, 3, 'w')
    return c.rows()


def cadi(rows):
    """The sleepless spiral: a low corridor into the giant bedroom, up the furniture in a spiral, then left along
    the upper corridor to the witch's room, top left (mirrored so its door faces right)."""
    c = Canvas(110)
    c.air(1, 60, 28, 35)                      # lower corridor, floor 36
    c.air(61, 107, 4, 35)                     # giant bedroom, floor 36
    c.air(34, 62, 8, 16)                      # upper corridor, floor 17
    c.slab(86, 97, 34, 2)                     # bed
    c.slab(100, 103, 32, 4)                   # nightstand
    c.slab(104, 107, 30, 6)                   # dresser, flush with the wall (no 1-tile well)
    for x0, s in [(98, 28), (92, 26), (85, 24), (78, 22), (71, 20), (64, 18)]:
        c.slab(x0, x0 + 4, s)                 # shelves and curtain rods spiralling up and left
    c.slab(61, 62, 17)                        # upper corridor floor reaches into the bedroom
    c.slab(70, 73, 15)                        # optional chandelier ledge
    c.air(40, 41, 36, 37)
    boss_room(c, 33, 17, door='D', mirror=True, kind='witch')
    for x, ch in [(2, 'o'), (6, '@'), (10, 'S'), (15, 'L'), (28, 'G'), (45, 'T'), (50, 'L')]:
        c.stand(x, 36, ch)
    c.put(80, 28, 'Y')
    c.stand(72, 15, 'o')
    for x, ch in [(38, 'F'), (46, 'S'), (55, 'L')]:
        c.stand(x, 17, ch)
    for x in (66, 80, 95):
        c.put(x, 6, 'w')
    c.put(90, 12, 'L')
    return c.rows()


LAYOUTS = {'kat-1-kiler': kiler, 'kat-2-burokrasi': burokrasi, 'kat-3-teraryum': teraryum,
           'kat-4-mutfak': mutfak, 'kat-5-cadi-odasi': cadi}

IDEAS = {
    'kat-1-kiler': 'İki katlı kiler: alt mahzen, ortada raf kuyusu, uzun üst depo; boss üst katın sonunda.',
    'kat-2-burokrasi': 'Yükselen ofisler: üç oda çapraz yükselir; merdiven ve dosya dolabı basamakları; boss sağ üstte.',
    'kat-3-teraryum': 'Fanusa iniş: yüksek terastan gölete inilir, sarmaşıklarla tırmanılır; boss yarı yükseklikte.',
    'kat-4-mutfak': 'Kazanın dibine: üst raftan büyük mutfağa, oradan kilere hep aşağı; boss en altta.',
    'kat-5-cadi-odasi': 'Uykusuz sarmal: alt koridor, dev yatak odasında mobilyalardan sarmal tırmanış; boss sol üstte.',
}

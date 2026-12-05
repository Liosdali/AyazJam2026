"""Terrain pass: turns a flat design map into one with hills, pits and floating ledges.

Features per floor are explicit column ranges, so the result is reviewable in the viewer. Objects standing on the
ground (enemies, lanterns, signs, puddles) ride the new ground up or down; flying and hanging ones stay put.
Rules (PlayerTuning: jump 66 px, worst case 40 px): required steps <= 2 tiles, required pits <= 2 wide and at most
2 deep so a fall is climbed out of, never fatal; ledges 3+ tiles up are optional and hold an orb.
"""

# (kind, x0, x1, amount): raise = ground up N tiles, pit = ground down N tiles,
# ledge = 1-tile platform whose top surface is row N; orb = 'o' standing on a ledge at (x0, row amount).
FEATURES = {
    'kat-1-kiler': [
        ('raise', 10, 11, 1), ('raise', 12, 14, 2), ('pit', 19, 20, 2),
        ('pit', 33, 34, 2), ('raise', 44, 49, 2), ('ledge', 40, 43, 9), ('orb', 41, 0, 8), ('pit', 52, 53, 2),
        ('pit', 84, 85, 2), ('ledge', 87, 89, 13), ('ledge', 91, 93, 11), ('orb', 92, 0, 10), ('raise', 96, 99, 2),
    ],
    'kat-2-burokrasi': [
        # archive-box pyramid (2-tile steps); its top is a long full jump left onto the old terrace and its orb
        ('raise', 22, 23, 2), ('raise', 24, 25, 4), ('raise', 26, 28, 5), ('raise', 29, 30, 4), ('raise', 31, 32, 2),
        ('pit', 44, 45, 2),
        ('raise', 60, 63, 2), ('ledge', 64, 67, 11), ('orb', 66, 0, 10), ('pit', 86, 87, 2), ('raise', 90, 94, 1),
    ],
    'kat-3-teraryum': [
        ('pit', 47, 48, 2), ('raise', 55, 59, 2), ('ledge', 60, 63, 10), ('orb', 62, 0, 9),
        ('pit', 77, 78, 2),
    ],
    'kat-4-mutfak': [
        ('raise', 40, 43, 2), ('raise', 50, 53, 1), ('pit', 66, 67, 1), ('raise', 76, 80, 2),
        ('ledge', 82, 85, 14), ('orb', 84, 0, 13), ('pit', 92, 93, 1),
    ],
    'kat-5-cadi-odasi': [
        ('raise', 20, 23, 1), ('raise', 24, 27, 2), ('raise', 28, 30, 1), ('pit', 40, 41, 2),
        ('raise', 50, 55, 2), ('ledge', 57, 59, 13), ('orb', 58, 0, 12), ('pit', 70, 71, 2),
    ],
}

# Boss door column per floor: the boss room (door column to the right wall) moves up into a new 20-row band
# on top, keeping its own rows, and the last `width` columns of the hall become a zig-zag climb up to it.
BOSS_CLIMB = {'kat-1-kiler': 115, 'kat-2-burokrasi': 105, 'kat-3-teraryum': 106, 'kat-4-mutfak': 104,
              'kat-5-cadi-odasi': 86}
CLIMB_WIDTH = 10

GROUND_RIDERS = set('@PRJVLTSZIAFUGmcy')  # stand on the floor; flying/hanging chars are not in the floor row


def apply(slug, rows):
    g = [list(r) for r in rows]
    h = len(g)

    def ground(x):
        r = h
        while r > 0 and g[r - 1][x] == '#':
            r -= 1
        return r

    for kind, x0, x1, n in FEATURES.get(slug, []):
        if kind == 'orb':
            assert g[n][x0] == '.' and g[n + 1][x0] == '#', (slug, kind, x0, n)
            g[n][x0] = 'o'
            continue
        if kind == 'ledge':
            for x in range(x0, x1 + 1):
                assert g[n][x] == '.', (slug, kind, x, n)
                g[n][x] = '#'
            continue
        for x in range(x0, x1 + 1):
            top = ground(x)
            rider = g[top - 1][x] if g[top - 1][x] in GROUND_RIDERS else None
            if rider:
                g[top - 1][x] = '.'
            if kind == 'raise':
                for r in range(top - n, top):
                    assert g[r][x] == '.', (slug, kind, x, r, g[r][x])
                    g[r][x] = '#'
                new_top = top - n
            else:  # pit
                assert top + n < h, (slug, 'pit would open the bottom', x)
                for r in range(top, top + n):
                    g[r][x] = '.'
                new_top = top + n
            if rider:
                assert g[new_top - 1][x] == '.', (slug, 'rider blocked', x)
                g[new_top - 1][x] = rider
    d = BOSS_CLIMB.get(slug)
    if d is not None:
        g = boss_climb(slug, g, d)
    return [''.join(r) for r in g]


def boss_climb(slug, low, d):
    h, w = len(low), len(low[0])
    kr = next(r for r in range(h) if 'K' in low[r])
    fr = kr + 1                                   # boss floor surface row (same in the new top band)
    assert low[fr][d] == '#' and low[kr][d] != '#', (slug, 'door', d)
    c0 = d - CLIMB_WIDTH
    up = [['#'] * w for _ in range(h)]
    for r in range(h):
        for x in range(d, w):
            up[r][x] = low[r][x]
            low[r][x] = '#'
    for x in range(c0, d):
        r = 0
        while low[r][x] == '#':                   # open the hall ceiling over the shaft
            low[r][x] = '.'
            r += 1
        for r in range(fr - 7, h):
            up[r][x] = '.'
    g = up + low
    for x in range(c0 + 6, d):                    # arrival strip in front of the boss door
        g[fr][x] = '#'
    gt = len(g)
    while g[gt - 1][c0 + 2] == '#':
        gt -= 1                                   # shaft ground surface row
    rows = list(range(gt - 2, fr, -2))            # ledge surfaces, 2 tiles apart, bottom to top
    for i, row in enumerate(reversed(rows)):      # top ledge on the left, then alternate
        xs = range(c0 + 1, c0 + 4) if i % 2 == 0 else range(c0 + 6, c0 + 9)
        for x in xs:
            assert g[row][x] in '.Lw', (slug, 'ledge blocked', x, row, g[row][x])
            g[row][x] = '#'
            if g[row - 1][x] == '.' and i % 3 == 1 and x == xs[1]:
                g[row - 1][x] = 'L'               # a lantern every third ledge
    if g[fr - 1][d - 3] == '.':
        g[fr - 1][d - 3] = 'L'
    return g

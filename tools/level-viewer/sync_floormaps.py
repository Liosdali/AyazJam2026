"""Writes the floor maps of layouts.py into Assets/_Project/Scripts/Runtime/Gameplay/FloorMaps.cs.

Run from the repo root: python tools/level-viewer/sync_floormaps.py
Keeps the game's own edits to the generated rows: boss doors 'G'/'D' are open air ('.') in the game (the door is
FloorDefinition.bossDoor), and Mutfak's hot plate 'T' at (14, 10) is solid floor there.
"""
import io
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import layouts  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CS = os.path.join(ROOT, 'Assets', '_Project', 'Scripts', 'Runtime', 'Gameplay', 'FloorMaps.cs')
NAMES = {'kat-1-kiler': 'Kiler', 'kat-2-burokrasi': 'Burokrasi', 'kat-3-teraryum': 'Teraryum',
         'kat-4-mutfak': 'Mutfak', 'kat-5-cadi-odasi': 'CadiOdasi'}


def game_rows(slug):
    rows = [list(r) for r in layouts.LAYOUTS[slug](None)]
    for r in rows:
        for x, ch in enumerate(r):
            if ch in 'GD' and slug != 'kat-5-cadi-odasi' or (slug == 'kat-5-cadi-odasi' and ch == 'D' and x == 33):
                r[x] = '.'
    if slug == 'kat-4-mutfak':
        rows[10][14] = '#'
    return [''.join(r) for r in rows]


src = io.open(CS, encoding='utf-8').read()
for slug, name in NAMES.items():
    m = re.search(r'(public static readonly string\[\] ' + name + r' =\s*\{)(.*?)(\};)', src, re.S)
    assert m, name
    indent = re.search(r'\n(\s*)"', m.group(2)).group(1)
    body = ''.join(f'\n{indent}"{row}",' for row in game_rows(slug)) + '\n' + indent[:-4]
    src = src[:m.start(2)] + body + src[m.end(2):]
io.open(CS, 'w', encoding='utf-8', newline='').write(src)
print('ok')

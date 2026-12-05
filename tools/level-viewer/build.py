"""Builds tools/level-viewer/haritalar.html from the map blocks in design/levels/*.md.

Run: py -3 -I tools/level-viewer/build.py   (from the repo root)
The map block of each design doc is the source of truth; this page only shows it.
"""
import io
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import terrain  # noqa: E402,F401
import layouts  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
E, H, D, X, O, S, L, N = 'enemy', 'hazard', 'door', 'exit', 'orb', 'solid', 'light', 'npc'
DECO = 'deco'

LEVELS = [
    ('hub-dirilis-ocagi', 'Ocak', 'Diriliş Ocağı', {
        'H': ['Diriliş ocağı (uyanma noktası)', L], 'N': ['Cadının notu panosu (Tab)', DECO], 'b': ['Kitaplık (süs)', DECO],
        'v': ['Sarmaşık (süs)', DECO], 'C': ['Dede, kamp sandalyesinde', N], 's': ['Semaver', DECO],
        'S': ['Kule tabelası', DECO], 'D': ['Kule kapısı (Kat 1’e)', D]}, '', [
        'Düz tek zemin, engel ve yaratık yok. Okuma sırası: ocak → pano → Dede → kapı.',
        'Oyunda henüz eski 40×12 tek ekran Ocak var; bu 56×13 tasarım işlenmedi.',
        'Dede 6 tile yaklaşınca kendiliğinden konuşur (tasarımcı önerisi, onay bekliyor).']),
    ('kat-1-kiler', 'Kat 1 Kiler', 'Kat 1: Kiler ve İksir Deposu (v3)', {
        'P': ['Patlayan Turşu', E], 'R': ['İksirli Fare', E], 'J': ['Reçel Balçığı', E],
        'V': ['Sirke birikintisi', H], 'B': ['Küflü şişe rafı (tavandan düşer)', H],
        'G': ['Boss kapısı (içeri girince kapanır)', D]}, '', [
        'Oyunda olan sürüm bu. Üç salon tek rotada: Kavanoz Rafları, Turşu Mahzeni (plato), İksir Tezgâhı.',
        'Rampa x25-30 yukarı, x65-70 aşağı; her adım 1 tile.',
        'Boss odası x116-137; raflar x117-120 ve x129-132 (32 px, isteğe bağlı).']),
    ('kat-2-burokrasi', 'Kat 2 Bürokrasi', 'Kat 2: Lanet Bürokrasi ve Arşiv', {
        'F': ['Uçan Dosya', E], 'Z': ['Zımba Böceği', E], 'I': ['Mürekkep Kalemi', E],
        'M': ['Tavan mührü (x46-48 alanı)', H], 'Q': ['Sıra şeridi (isteğe bağlı terasta)', H],
        'N': ['Sıra Numarası butonu (kalkanı düşürür)', D], 'T': ['Yön tabelası', DECO]}, '', [
        'Mühürdar’ın kalkanı köşelerdeki iki butonla düşer; süreler (6 s / 8 s / 3 tur) tahmini.',
        'Henüz oyunda yok: 3 düşman ve boss kodlanmalı.']),
    ('kat-3-teraryum', 'Kat 3 Teraryum', 'Kat 3: Teraryum', {
        'F': ['Üzgün Kurbağa', E], 'S': ['Bacaklı Saksı', E], 'U': ['Küskün Süpürge', E],
        'm': ['Kaygan yosun (tek ders)', H], 'y': ['Etobur sarmaşık (isteğe bağlı oda)', H],
        'c': ['Polen çiçeği (isteğe bağlı oda)', H]}, '', [
        'Prenses Bekleyen’in su dalgaları üç sabit birikintiden çıkar, duvarda söner.',
        'Henüz oyunda yok: 3 düşman ve boss kodlanmalı.']),
    ('kat-4-mutfak', 'Kat 4 Mutfak', 'Kat 4: Mutfak', {
        'U': ['Uçan Oklava', E], 'A': ['Alevli Biber', E], 'Z': ['Tencere Kapağı', E],
        'S': ['Buhar deliği (tek ders)', H], 'T': ['Sıcak sac (zeminin yerine)', H]}, 'T', [
        'Yüksek salondan x25-30 basamaklarıyla alçak salona inilir.',
        'Henüz oyunda yok: 3 düşman ve boss kodlanmalı.']),
    ('kat-5-cadi-odasi', 'Kat 5 Cadı', 'Kat 5: Uykusuz Cadı', {
        'D': ['Boss kapısı', D], 'S': ['Tabela', DECO], 'F': ['Şömine ve süt: can yenileme', O],
        'Y': ['Uçan Yastık', E], 'T': ['Canlı Ev Terliği', E], 'G': ['Uykulu Hayalet', E]}, '', [
        'Boss yenilince çıkış kapanış sahnesini başlatır (sonrası: jenerik/menü/Ocak, karar bekliyor).',
        'Raflar x91-93 ve x97-99 havada; altlarından yürünür.',
        'Henüz oyunda yok: düşmanlar ve Cadı kodlanmalı.']),
]


def map_block(text):
    blocks = re.findall(r"```[a-z]*\n(.*?)```", text, re.S)
    best = max(blocks, key=lambda b: sum(1 for line in b.splitlines() if line.startswith('#')))
    rows = [line for line in best.splitlines() if line.strip()]
    assert len({len(r) for r in rows}) == 1, 'uneven rows'
    return rows


data = []
for slug, tab, name, legend, solid, notes in LEVELS:
    src = io.open(os.path.join(ROOT, 'design', 'levels', slug + '.md'), encoding='utf-8').read()
    rows = map_block(src)
    entry = {'id': slug, 'tab': tab, 'name': name, 'legend': legend, 'solid': solid, 'notes': notes, 'map': rows}
    if slug in layouts.LAYOUTS:
        entry['proposal'] = layouts.LAYOUTS[slug](rows)
        entry['proposalNotes'] = [
            'Yeni öneri (40 satır): ' + layouts.IDEAS[slug],
            'Zorunlu yol: en fazla 2 tile tırmanış ve 2 sütun boşluk (ağır mirasla bile); 3+ tile raflar isteğe bağlı orb.',
            'Düşman ve tehlike sayıları tasarımdakiyle aynı; boss odası tasarımdaki blok.']
    feats = None
    if feats:
        k = lambda kind: sum(1 for f in feats if f[0] == kind)
        entry['proposal'] = terrain.apply(slug, rows)
        entry['proposalNotes'] = [
            f"Yeni öneri: {k('raise')} yükselti, {k('pit')} sığ çukur, {k('ledge')} havada raf, {k('orb')} yeni orb.",
            'Harita 40 satır: boss odası üstteki yeni bantta; salonun sonundaki kuyuda 2 tile aralıklı zikzak raflarla zıplayarak çıkılır.',
            'Zorunlu yol: en fazla 2 tile tırmanış ve 2 tile boşluk; düşen alttaki rafa ya da zemine iner, sıkışmaz.',
            'Havada raflar ve orb isteğe bağlı: çoğu tam zıplama (66 px) ister.']
    data.append(entry)

here = os.path.dirname(os.path.abspath(__file__))
page = io.open(os.path.join(here, 'template.html'), encoding='utf-8').read()
page = page.replace('__DATA__', json.dumps(data, ensure_ascii=False).replace('</', '<\\/'))
io.open(os.path.join(here, 'haritalar.html'), 'w', encoding='utf-8', newline='\n').write(page)
print('wrote haritalar.html,', sum(len(d['map']) for d in data), 'rows')

# Diriliş Ocağı (Hub) Yerleşim Belgesi

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/hub-dirilis-ocagi/layout.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi). Karar: Ocak 56 tile geniş ve yatay kayar; `design/unity-slice.md` §6'daki 40×12 tek ekran bu belgeyle değişir.

Durum: Taslak v1 | Kaynak: design/unity-slice.md §3, §4.1, §4.3, §6, §9 | Canon: design/narrative/story.md (değişmedi)
Bu belge unity-slice §6'daki "tek ekran 40x12" kararını değiştirir (bkz. Açık sorular 1). Süre: ilk giriş ~40 sn, sonraki dönüşler 10-25 sn (Dede balonları dahil).

## 1. Niyet

- Hub bir dinlenme nefesidir: tehlike yok, düşman yok, engel yok. Oyuncu ölümden sonra buraya gelince "yanlış bir şey yapmadım, sadece sıradaki deneme" hissini almalı.
- Tek düz zemin, 56 tile geniş. Basamak, çukur, kutu, tavan engeli yok. Torun sağa basarak her şeye ulaşır (140 px/s: ocaktan kapıya ~4,7 sn).
- Okuma sırası soldan sağa: uyan (ocak) -> konuş (Dede) -> çık (kapı). Her durak bir öncekinden ~15 tile sonra, kamera (17,8 tile) bir durağı ortalarken sıradakinin ışığını kenarda gösterir.
- Sıcak/serin kontrast: sol ve orta sıcak turuncu (ocak, semaver, fenerler); sağ uç kule kapısının soğuk mor parıltısı. Gözü doğal olarak sağa çeker.
- Eski haritalardaki sorun (belirsiz hedef, ilgisiz engel) burada çözülür: engel yok, hedef tek (kapı), yön tek (sağ).

## 2. Boyut ve yön bulma

Boyut: 56 x 13 tile (896 x 208 px). Satır 0 tavan duvarı; satır 1-10 hava (10 tile = kamera yüksekliği, dikey kaydırma yok); satır 11-12 zemin. Tüm nesneler satır 10'da zemin üstünde durur. Kamera yalnız yatay takip eder, uçlarda duvarda kilitlenir.

| Ipucu | Nerede | Ne söyler |
|---|---|---|
| Mor köz parıltısı + titreyen ışık | Ocak, x8 | "Buraya dirildin" (başlangıç noktası) |
| Sıcak ışık halkası + buhar sütunu | Semaver, x25 | "Yakın, konuşulacak biri var" |
| Dede'nin oturuş animasyonu (sit_idle, arada make_tea) | x23 | Canlı hareket, gözü çeker |
| E ipucu balonu (yaklaşınca, 2 tile) | Dede, ocak, pano, kapı | Etkileşim var |
| Mor parlayan kapı + nabız ışığı, uzaktan görünür | x49 | Hedef. Kamera Dede'de iken sağ kenarda parıltı sızar |
| Ahşap tabela (ok + "KULE") | x46 | Kapıya işaret, ok sağa |
| Fener sırası (satır 3), sağa doğru azalan sıcaklık | x8, x24, x49 | Soldan sağa yön ritmi |
| Zemin: sürekli, tek tonlu taş + sağa doğru hafif aşınmış izli şerit | Satır 11 | Yürüme hattı |

## 3. Harita

56 x 13. Satır 0 üstte. 1 karakter = 1 tile.

```
########################################################
#......................................................#
#......................................................#
#.......L...............L........................L.....#
#...........w...w.................w...w................#
#......................................................#
#......................................................#
#......................................................#
#......................................................#
#......................................................#
#....@..H.....N....b...C.s....................S..D..v..#
########################################################
########################################################
```

Okuma anahtarı (x = sütun, 0 tabanlı): oyuncu başlangıcı '@' x5 | ocak 'H' x8 | pano 'N' x14 | kitaplık 'b' x19 | Dede 'C' x23 | semaver 's' x25 | tabela 'S' x46 | kapı 'D' x49 | sarmaşık 'v' x52. Fenerler x8, x24, x49 (satır 3). Pencere fonu x12, x16, x34, x38 (satır 4).

Not: Harita blokundaki satırlar 3 ve 4 yukarıdaki sütun listesiyle uyumlu yazılmıştır; makine denetiminde uzunluk 56 olmalıdır.

Mevcut legend'den: '#' katı, '.' boş, '@' başlangıç, 'H' ocak, 'C' Dede, 's' semaver, 'D' kapı, 'L' fener, 'w' pencere fonu (FloorMaps.cs).

### Legend extension (yeni karakterler)

| Karakter | Anlam | Çarpışma | Sanat kaynağı |
|---|---|---|---|
| N | Cadının notu / envanter ipucu panosu (Tab) | Yok (arka plan + etkileşim) | prosp.jpg: ahşap pano/küçük tabela, yoksa 1.kat.jpg tahta panel |
| S | Kule tabelası (ok + yazı) | Yok (arka plan) | prosp.jpg tahta tabela, yoksa metin sprite'ı |
| b | Kitaplık (süs) | Yok (arka plan) | prosp.jpg kitaplık |
| v | Sarmaşık (süs) | Yok (arka plan) | prosp.jpg sarmaşık |

Tüm yeni karakterler yürünebilir arka plandır: oyuncu içinden geçer, hiçbiri hareketi engellemez.

## 4. Etkileşim listesi

| Nesne | Tetikleyici | Ne olur | Metin anahtarı |
|---|---|---|---|
| Ocak H (x8) | Sahne girişi (otomatik) | Torun ocağın solundaki '@' x5'te doğar, mor köz efekti, can/mana dolu (§4.1 adım 7) | - |
| Ocak H | İlk giriş, otomatik | Açılış sahnesinin son repliği Dede balonu olarak oynar: "Vay be, tam da tarlanın ortasına dikti kuleyi..." (aynen) | `hub.first_visit` |
| Ocak H | E, 2 tile içinde | Kısa not: ölüm sayısı ve kalan taş (HUD ile aynı veri). Yeni oyun sistemi yok | `hub.hearth.status` |
| Dede C (x23) | Dirilişten sonra otomatik, Torun 6 tile içine girince (veya 3 sn sonra yine de başlar) | §4.3 sırasıyla: 1) stones==1 ise "Son hakka", aksi halde o kattaki ilk ölümse kat diyaloğu; 2) yeni yadigarın repliği; 3) yadigar sayısı >=3 ise "3 veya daha fazla miras" | `dede.after_death.floorN`, `dede.last_stone`, `dede.heirloom.<id>`, `dede.many_heirlooms` |
| Dede C | E (balon ilerletme) | Sonraki balon; Esc hepsini geçer; replik sırasında Torun yürüyebilir (§4.3) | - |
| Dede C | Replikler bittikten sonra E | Son yadigar repliği tekrar oynar (§6) | `dede.heirloom.<id>` |
| Semaver s (x25) | Yok | Yalnız dekor/ışık; Dede make_tea animasyonuyla bağlı | - |
| Pano N (x14) | E, 2 tile içinde | Cadının son notu kısa tekrar gösterilir + "Tab: yadigarlar" ipucu satırı. Not seçimi §4.3 | `hub.board.note`, `hub.board.tab_hint` |
| Tabela S (x46) | Yok (yalnız görsel) | Ok + "KULE" | `hub.sign.tower` |
| Kapı D (x49) | E, 1,5 tile içinde | Torun ulaşılan en yüksek katın başına geçer; kat düşmanları ve boss sıfırlanır, ölüm işaretleri kalır (§4.1 adım 8). Dede balonu açıksa kapanır | `hub.door.prompt` |
| Kapı D | İlk giriş, Dede konuşması bitmeden | Kapı çalışır, kilitleme yok (oyuncuyu bekletmeyiz) | - |

Bağlantılar:
- Çarktan dönüş: sahne Diriliş Ocağı'na geçer (§4.1 adım 7), ekran 0,5 sn karartmadan açılır, Torun '@' x5'te ocağa bakar ve ocak köz efekti 1 kez parlar. Yürüme hemen açık.
- Kat 1'e çıkış: 'D' -> Kat 1 (Kiler) başlangıç '@' noktası. İlk çıkışta her zaman Kat 1; sonraki dönüşlerde ulaşılan en yüksek katın başı. Geçiş 0,3 sn kararma.
- Kat 1'den hub'a tek yol ölüm ve çarktır; hub'da kat seçimi yok.

## 5. Görsel yön, props ve ışıklar

Stil: Tiles/1.kat.jpg ile aynı el çizimi piksel ve renk dili; hub daha açık ve sıcak olmalı.

- Zemin ve duvar: 1.kat.jpg taş/ahşap dokusunun aydınlık varyantı, tek tip, düz.
- Arka plan (parallax, çarpışmasız): sol uzakta köy evleri ve tarla (story: tarlanın ortasına dikilen kule). Sağ uzakta kule silüeti; muska çatlak sayısı kuledeki çatlak taşlarla gösterilir (§6, HUD ile aynı veri).
- Ocak H: prosp.jpg şömine; mor köz (diriliş efekti). Tek güçlü ışık kaynağı, sıcak turuncu + mor köz.
- Dede C + semaver s: character.jpg sit_idle (varsayılan), make_tea (konuşma öncesi/arası), cheer_wave (Torun ilk girdiğinde ve yadigar iyi/komikse). Semaver prosp.jpg.
- Kapı D: kule taş kapısı, mor kenar parıltısı, 1 sn nabız; yaklaşınca parlaklık artar.
- Dekor propları (en fazla 2): kitaplık b (Dede'nin arkasında, "evin içi" hissi) ve sarmaşık v (kapının yanında, kuleyi doğaya bağlar). Kasa/mezar kullanılmaz (mezar tonu ölüm hissi verir).
- Işıklar: 3 fener (x8, x24, x49), hafif titreme; ocak ve semaver kendi ışık halkası. Kapının ışığı en güçlü ve soğuk renk, böylece sağ hedef olarak okunur.
- Okunabilirlik: kamera 17,8 x 10 tile; Dede+semaver+kitaplık tek karede (x19-25), ocak+pano (x8-14) tek karede, tabela+kapı+sarmaşık (x46-52) tek karede.
- Ses (audio-director ile): tonal, ocak çıtırtısı + uzak rüzgar; Dede yakınında çay buharı; kapı yakınında alçak mor uğultu; ölüm sonrası girişte ocak "pof" sesi.

## 6. Açık sorular

1. unity-slice §6 40x12 diyor; bu belge 56x13 öneriyor (kullanıcı geri bildirimi: büyük ve rahat). Game-designer §6'yı güncellemeyi onaylar mı?
2. Tab envanter ipucu hub'da pano ile mi, yoksa yalnız HUD'da mı gösterilsin? §6 pano istemiyor, bu eklemedir.
3. Dede konuşması otomatik mi başlasın (6 tile) yoksa yalnız E ile mi? Öneri: otomatik, çünkü §4.3 "Ocak'ta, sırayla" der ve oyuncu ne yapacağını bilsin.
4. Kapı ilk replik bitmeden çalışsın mı? Öneri: evet, kullanıcı bekletilmez.
5. Sol köy/tarla arka planı için sanat sheet'inde uygun parça var mı, yoksa kule silüeti yeterli mi (art-director)?

# Kat 3: Teraryum (Başarısız Deneyler ve Teraryum) - Seviye Yerleşimi

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/kat-3-teraryum/layout.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi).

> Durum: TASLAK v1 (level-designer, 2026-12-05). Kaynaklar: design/narrative/story.md (Kat 3, canon değişmedi), design/unity-slice.md §8, kullanıcı geri bildirimi 2026-12-05.
> Süre tahmini: 6-8 dk yeni oyuncu (yürüyüş yaklaşık 1,5 dk, 5 karşılaşma 2 dk, dinlenme/okuma 1 dk, boss 2-3 dk).
> Not: sanat dosyaları (Enemies.jpg, Bsses.jpg, 3.kat.jpg, prosp.jpg) bu taslakta incelenmedi; bölüm 7 hikaye ve slice metnine dayanır (bkz. Açık sorular).

## 1. Niyet ve duygusal yay

- Kat 1 sıkışık raflar ve dar geçitlerdi. Kat 3 tersi: ferah, cam kubbeli, tek ve geniş bir sera salonu. Oyuncu "kaybolmuş" değil "içeri alınmış" hisseder.
- Duygu yayı: merak (cam duvarlar, ışık huzmeleri), hafif hüzün (üzgün kurbağalar, başarısız deney etiketleri), boss kapısında tatlı-tekinsiz gerilim (taçlı kurbağa kız bekliyor).
- Öğretim sırası: kaygan yosun (zararsız tek ders), Kurbağa, Saksı, Süpürge, üçlü birleşim. Her karşılaşma tek şey öğretir.
- Önceki katlardan farkı: yolu raf, sandık, su birikintisi ya da dar baca kesmez. Rota tek düz koridor, yükseklik yalnız 3 basamaklı rampalardır. Tuzaklar yolun dışındaki çıkmaz köşede durur.

## 2. Boyut, rota ve yön bulma

- Harita: 130 x 20 tile (2080 x 320 px), tek yönlü sol → sağ. Ana salon serbest yüksekliği 11 tile (teras) ve 14 tile (başlangıç). Boss odası iç hacmi 22 x 12.
- Kritik yol: Başlangıç x17 → yosun şeridi x23-28 → 3 basamaklı yükseliş x31-39 → Uzun Teras x40-86 → 3 basamaklı iniş x87-95 → Antre x96-105 (fener) → boss kapısı x106 → arena x107-128 → (boss ölünce) basamaklar → çıkış X x127-128.
- İsteğe bağlı: "Yosun Köşesi" x1-13, başlangıcın solunda çıkmaz oda. İçinde orb deposu, 2 tehlike, 1 Süpürge. Levha açıkça "çıkmaz, ödül" der; ana akışın tersi yönde olduğu için kritik yoldan kimseyi yanlışlıkla çekmez.

Yön ipuçları (kat diline özgü: ateş böceği ışık yolu, cam kubbe huzmesi, kurbağa korosu, bataklık fenerleri):

| Konum (x) | İpucu | Ne söyler |
|---|---|---|
| 15 | Çatal levhası: sağ ok "Kule", sol ok "Yosun Köşesi (çıkmaz, ödül)" | Tek çatal; ana yol sağda |
| 17-19 | Başlangıç feneri + sağa bakan ahşap ok levhası "Prenses →" | Sağa git |
| 20-100 | Sağa süzülen ateş böceği akışı | Salon boyunca genel yön |
| 31-39 | Rampa kenarında yukarı-sağa düşen ışık huzmesi | Basamaklar yürünebilir |
| 41, 62, 84, 100 | Fener (21-23 tile arayla) + küçük dinlenme çimi | Dinlenme noktası; sonraki fener görünür |
| 40-95 | Salonun sağ ucunda altın taç parıltısı (boss kapısından sızan ışık) | Hedef uzaktan görünür (teras x40'tan 66 tile) |
| 87-95 | Yosuna gömülü fener renkli taş patika | İniş rampası ana yol |
| 96-105 | Antre: kapı üstünde taç kabartması, kapıdan kurbağa korosu yükselir | Boss kapısı burası |
| 127-128 | Boss sonrası basamaklar belirir, X üstünde yeşil ışık huzmesi | Çıkış |

Hiçbir prop yürüme alanını kesmez. "Kurbağa Parkuru" bariyeri yalnız Yosun Köşesi'nin arka fon süsüdür.

## 3. Harita

130 sütun x 20 satır, satır 0 üstte, sütun 0 solda, 1 karakter = 1 tile. Ayakta durulan satır (s): x1-30 = 16, x31-33 = 15, x34-36 = 14, x37-86 = 13, x87-89 = 14, x90-92 = 15, x93-128 = 16; s'nin altı dolgudur. Boss kapısı x106'da (satır 11-16 açık, motor mühürler). Tüm 'x' hücreleri (satır 11-16, x117-128) boss ölünce katı olur.

```
##################################################################################################################################
##################################################################################################################################
##################################################################################################################################
#.........................................................................................................########################
#.........................................................................................................########################
#.........w...............w.....................w.................w.................w...............w.....#.....w.........w......#
#.........................................................................................................#......................#
#.........................................................................................................#......................#
#.........................................................................................................#....................XX#
#.........................................................................................................#....................XX#
#.........................................................................................................#....................XX#
#..............................................................................................................................xx#
#............................................................................................................................xxxx#
#........................................L...F.....S..........L.........U...F...S...L.............................###......xxxxxx#
#....................................##################################################..................................xxxxxxxx#
#.................................########################################################...................####......xxxxxxxxxx#
#.o.yy..c..U.....@.L...mmmmmm..##############################################################.......L..............K.xxxxxxxxxxxx#
##################################################################################################################################
##################################################################################################################################
##################################################################################################################################
```

Okuma anahtarı: satır 16 = ana zemin satırı (soldan: Yosun Köşesi o, y, c, U; sonra @ başlangıç, L fener, m kaygan yosun). Satır 13 = Teras üstü (L fenerler, F/S/U düşmanlar, satır 13'te x114-116 raf B). Satır 15 x109-112 raf A. K = boss başlangıcı. XX = çıkış bölgesi. w = pencere arka fonu.

Legend extension (Kat 3'e yeni karakterler; mevcut #, ., x, X, @, L, K, w, o aynen kullanılır):

| Karakter | Anlamı | Not |
|---|---|---|
| F | Üzgün Kurbağa | zıplar, ağlayınca arkasında kaygan gözyaşı birikintisi |
| S | Bacaklı Saksı | diken fırlatır, toprağa gömülür |
| U | Küskün Süpürge | düşük hasar, Torun'u iter |
| m | Kaygan yosun zemini (tehlike 1) | ayakta durulan hücrede işaret; yürünebilir, sürtünme düşük |
| y | Etobur sarmaşık (tehlike 2) | basılınca kısa süre yakalar; yalnız Yosun Köşesi |
| c | Polen çiçeği (tehlike 3) | aralıklı patlar, zehir bulutu; yalnız Yosun Köşesi |

Büyük/küçük harf notu: Kat 1'deki P, R, J, V, B ile çakışma yoktur (y, c, m küçük harf, yeni).

## 4. Erişilebilirlik kanıtı

Kural: gerekli adım ≤16 px, gerekli boşluk 0, serbest yükseklik ≥6, duvar zıplaması ve yuvarlanma yok. En kötü durum zıplama 40 px, en kötü hız 49 px/s.

| Parça | x aralığı | Yükseklik/adım | Serbest yükseklik | Boşluk | Gerekli yetenek |
|---|---|---|---|---|---|
| Başlangıç salonu | 17-30 | düz (s=16) | 14 | yok | yürümek |
| Kaygan yosun | 23-28 | düz, çukur yok | 14 | yok | yürümek (kayar ama tuzak yok) |
| Yükseliş | 31-39 | 3 basamak x 16 px (x31, x34, x37) | 11-14 | yok | yürümek ya da tek zıplama (40 ≥ 16) |
| Uzun Teras | 40-86 | düz (s=13) | 11 | yok | yürümek |
| İniş | 87-95 | 3 basamak x 16 px aşağı | 11-14 | yok | yürümek |
| Antre | 96-105 | düz (s=16) | 14 | yok | yürümek |
| Boss kapısı | 106 | düz | 6 (satır 11-16) | yok | yürümek |
| Arena | 107-128 | düz (s=16) | 12 | yok | yürümek; raflar isteğe bağlı |
| Raf A / B (isteğe bağlı) | 109-112 / 114-116 | zeminden 32 px / A'dan 32 px | - | yok | tek zıplama (40 ≥ 32) |
| Çıkış basamakları (boss sonrası) | 117-128 | 6 basamak x 16 px | 10+ | yok | yürümek ya da tek zıplama |

Kritik yol uzunluğu x17 → x105 = 88 tile (1408 px): 140 px/s ile 10 s, 49 px/s ile 29 s. Tek ders tehlikesi m (x23-28), çukur ve itme tuzağı yok. Tehlike y ve c yalnız isteğe bağlı çıkmaz odadadır.

## 5. Karşılaşma planı

| # | Düşman | x (satır 13) | Neden (tek ders) |
|---|---|---|---|
| 1 | F Üzgün Kurbağa | 45 | İlk yaratık, 27 sakin tile sonra. Öğretir: zıplayıp gelir, ağlayınca kaygan birikinti bırakır; birikinti kaçınılabilir |
| 2 | S Bacaklı Saksı | 51 | Öğretir: diken fırlatır, gömülüyken vurulmaz; bekle, çıkınca vur |
| 3 | U Küskün Süpürge | 72 | Öğretir: hasarı düşük, iter; teras düz olduğu için itme zararsız |
| 4 | F Üzgün Kurbağa | 76 | Süpürge itişi + kurbağa birikintisi: iki dersin birleşimi |
| 5 | S Bacaklı Saksı | 80 | Üç tür aynı 9 tile içinde; ardından x84 feneri ödül gibi dinlenme |
| 6 | U Küskün Süpürge (isteğe bağlı) | 11 (satır 16) | Yosun Köşesi: iterek c (x8) ve y (x4-5) tuzaklarına sürer; yalnız meraklıya |

TOPLAM: 6 normal düşman (5 zorunlu rota, 1 isteğe bağlı) + 1 boss. Tehlike TOPLAM: 3 (m yolda ders, y ve c çıkmaz odada).
Sakin aralıklar: x17-44 (28 tile, fener x19, x41), x52-71 (20 tile, fener x62), x81-105 (25 tile, fener x84, x100).

Tempo grafiği (süre ekseni yaklaşık dk, yoğunluk 0-5):

```
yoğ. 5 |                                        BBBBB
     4 |                              ####
     3 |           ##     ####  
     2 |    m
     1 |_____________..______....._______antre
         0   1       2   3     4  5 6     7(dk)
         giriş F S   sakin  U F S  sakin  boss
```

Ses/müzik: giriş x1-39 hafif su damlası ve sera ambiyansı; teras x40'ta kurbağa korosu belirir; karşılaşma kümeleri (x44-52, x71-81) ritmik perküsyon katmanı; antre x96'da müzik sönüp tek çalgı; kapı kapanınca boss teması; boss ölünce yeşil ışıkla çıkış motifi.

## 6. Boss odası: Prenses Bekleyen

- Oda: x107-128, satır 5-16 (22 x 12), düz zemin (s=16). Kapı x106 (satır 11-16). Torun x ≥ 108'e geçip tamamen içeri girince kapı mühürlenir, boss ölünce açılır ve 'x' basamaklar belirir. Antre x96-105 sakin, fener x100.
- Raflar (nilüfer yaprağı görünümü): A x109-112 (zeminden 32 px), B x114-116 (A'dan 32 px). İsteğe bağlı güvenli noktalar. K boss başlangıcı x115, satır 16.
- Dil "öpücük": 0,8 s uyarı, yatay tek hat, menzil en çok 8 tile. Zeminde yatay gider; raftaki ya da zıplayan Torun'u çekmesi balance kararıdır.
- Yüksek zıplama inişi: yere gölge, 1 s uyarı; iniş alanı 3 tile.
- Su şok dalgaları: zeminde 3 sabit su birikintisi (görsel, kaygan değil) x110, x114, x121. Prenses birinin üstüne iner, iki yöne 1 tile yüksek (16 px) dalga gider, hız 80 px/s, duvara çarpınca söner (yansımaz). Zıplama (40 px) ya da raf (32 px+) ile aşılır. Kapı mühürlü olduğu için dalga antreye taşmaz. Birikintiler basamakların altında kalır, boss ölünce görünmez olur.
- Boss ölünce: kapı açılır, 'x' basamaklar belirir (x117-128), çıkış X x127-128 (satır 8-10) yeşil huzmeyle yanar.
- Ölüm: Torun ölürse Vasiyet Ruleti (mevcut kural), oda boss tam canıyla sıfırlanır, kapı açılır.

## 7. Görsel yön, props ve ışıklar

- Cam kubbeden yeşil-amber huzmeler (w pencereleri), yosun kaplı taş zemin, nilüfer yaprağı raflar, arka planda kırık deney şişeleri ve "Deney No: 41, Prens (olmadı)" gibi etiketler (hikaye notu, Provisional, narrative-director onayı gerek).
- Fenerler sıcak amber, boss kapısı altın, çıkış yeşil. Yol açık tonlu, tehlikeler (y, c, m) koyu/ıslak tonlu: ilk bakışta ayırt edilir.
- Su: salon boyunca arka planda gölet, ön planda yürünebilir zeminden ayrı (yolu kesmez).
- Kurbağa Parkuru bariyer prop'u yalnız Yosun Köşesi arka fonu.

## 8. Açık sorular

1. Sanat dosyaları incelenmedi: Kurbağa, Saksı, Süpürge ve Prenses sprite ayak izi/boyutları 16 px tile ile uyumlu mu?
2. 16 px basamaklarda otomatik step-up mı var, yoksa oyuncu tek zıplamayla mı çıkacak? (Bu taslak ikisinin de çalıştığını varsayar.)
3. Kaygan yosun sürtünme katsayısı ve boss dil menzili/çekiş kuralı balance kararı: kim sahip?
4. Orb deposu içeriği: Kat 1'deki gibi 1 can + 1 mana mı?
5. Düşman sayısı alt sınırda (6). 7. düşman eklenmeli mi, yoksa yarı sayı hedefi için böyle mi kalsın?

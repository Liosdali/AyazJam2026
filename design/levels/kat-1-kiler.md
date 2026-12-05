# Level: Kat 1: Kiler ve İksir Deposu

> Derlenmiş seviye belgesi (`/team-level`, 2026-12-05). Çalışma taslakları:
> `production/levels/kat-1-kiler/layout.md` (ayrıntılı kanıt tabloları, ışık/prop listesi) ve
> `production/qa/test-cases/kat-1-kiler-cases.md` (test vakaları). Ekip: `team.size: individual`;
> anlatı, sanat, sistem ve erişilebilirlik girdileri level-designer tarafından verildi, uzman ajan çağrılmadı.
> Durum: tasarım onaylandı, **henüz koda işlenmedi** (`FloorMaps.cs` eski haritayı taşıyor).

## Quick Reference

| Alan | Değer |
|---|---|
| Konum | Kulenin 1. katı; cadının kileri ve iksir deposu |
| Boyut | 60 × 30 tile (16 px), zikzak: A sol→sağ, B sağ→sol, C sol→sağ, arena sağ üst |
| Giriş | Diriliş Ocağı (hub) kapısı → A başlangıcı (x2, satır 28) |
| Çıkış | Boss ölünce sağ üstte açılan merdiven (`X`) → Kat 2 |
| Hedef süre | A 1.5 dk · B 2-3 dk · C 2 dk · boss 1-1.5 dk · toplam 6-9 dk (yeni oyuncu), üst sınır 12 dk |
| İlk ölüm hedefi | ~2 dk oturum süresi; plan: B x38-49 Turşu + şişe rafı birleşimi |
| Düşmanlar | Patlayan Turşu ×5 · İksirli Fare ×7 · Reçel Balçığı ×3 · şişe rafı ×6 · boss Büyük Fermente |
| Kullanıcı kararları | B→C ikinci wall jump şaftı · A şaftı 2 tile · boss çarpışma kutusu 44 px (görsel 48) · kamera ~22×12.5 tile · zemin kenar ışığı |
| Komşu alanlar | Diriliş Ocağı: **UNRESOLVED** (belge yok) · Kat 2 Bürokrasi ve Arşiv: **UNRESOLVED** (belge yok) |

## Narrative Context

Cadı kötü değil, uykusuz; Kiler düzensiz, ihmal edilmiş ve komik. Kat 1 oyuncuya üç şey öğretir:
(1) ölmek komik ve cezasız, (2) karanlıkta ışığa güven, (3) her tehdit okunur bir telegraf taşır.
Kaynak: `design/narrative/story.md` (kanon). Dede'nin Kat 1 ölüm repliği ("doğal antibiyotik… bir kavanoz
getir") mekândaki "DEDE BEY'in turşusu" etiketiyle çarpışarak güldürür.

| Bölüm | Duygu | Tansiyon (0-10) |
|---|---|---|
| A Kavanoz Rafları | Merak, sıcaklık, "ben bunu yaparım" | 1 → 6 |
| B Turşu Mahzeni | Rahatsızlık, bataklık, ilk gerçek baskı | 3 → 8 |
| C İksir Tezgâhı | Yalnızlık, soğuk mor ışık, en karanlık | 5 → 9 |
| Boss arenası | Zirve ve tahliye | 9 → 10 → 2 |

## Layout

### Overview Map

60 × 30, satır 0 üstte, kolon x 0-59. Gösterge `FloorMaps.cs` ile aynı (`#` katı · `.` boş · `n` kambur kirişi ·
`x` boss sonrası katılaşan merdiven, artık çok hücreli · `X` çıkış · `@` başlangıç · `P` Turşu · `R` fare ·
`J` Balçık · `V` sirke · `B` şişe rafı · `L` fener · `K` boss · `o` küre zulası · `w` pencere). Yeni karakter yok.

```
############################################################
#########################################...............XXX#
#########################################...............XXX#
#########################################...............XXX#
################....w....################...............XXX#
################.........################...............XXX#
#.............B................B.....B..#.................x#
#.......................................#...............xxx#
#...................P...................#...............xxx#
#..............###########..............#....####.###..xxxx#
#..............##.....................L.#..............xxxx#
#............####..........................##........xxxxxx#
#............####..J...R....R..P..R........##....K...xxxxxx#
#..#########################################################
#..#........########..B.......w..........B.................#
#..#........########.......................................#
#..#........########.......................................#
#..#........########......########.........................#
#..#..L..............................................L.....#
#.................................##.......................#
#.........P....J....R...J.nnnoonnn##.R......P..............#
########################################################..##
#...w.................w...........w...B.........w.....##..##
#.........L...........................................##..##
#.....................................................##..##
#.............#######.................................##..##
#......#######............................L...........##..##
#......#######...................##.......................##
#.@..#########..........P.....V..##......R..V.....R.......##
############################################################
```

Okuma anahtarı: A satır 22-28 (zemin satır 29), B satır 14-20 (zemin satır 21), C satır 6-12 (zemin satır 13),
arena x41-58 satır 1-12. A→B şaftı x56-57 (satır 21-28), B→C şaftı x1-2 (satır 6-20), kapı x40 satır 11-12.

### Critical Path

1. **A:** başlangıç → kutu (+16) → Kavanoz Dağı (+32) → raf yürüyüşü (+16), Turşu #1'i yukarıdan gör → kova (+32)
   → şişe rafını tek başına tanı → 2 fare → A→B şaftı (2 tile, 128 px wall jump, ortada nefes oyuğu).
2. **B (sağdan sola):** giriş nişi + fener → Turşu + raf → fare (açık alan) → kambur kirişi üstünden geçiş
   (+16) → Balçık açık alanda + raf + fare (B zirvesi) → alçak koridorda Balçık → Turşu #2 + fener →
   B→C şaftı (2 tile, 128 px).
3. **C (soldan sağa):** c1/c2 basamakları (+32/+32) → tezgâh yürüyüşü → Turşu üstünde raf, 3 fare → kavanoz
   kapısı önü (fener, nefes) → arena.
4. **Arena:** kenar kutusu (+32) → raf #1 (+32) → raf #2 (16 px boşluk) → boss → merdiven 32/32/32/16 px → `X`.

**Erişilebilirlik garantisi:** zorunlu her basamak ≤ 32 px (en kötü durum zıplaması 40 px, 8 px pay), zorunlu
tek yatay boşluk 16 px (7.5 px pay). İki şaft 2 tile genişliğinde; wall jump yatay itmesi sabit 170 px/s
(`Player.cs:368`, hız çarpanıyla ölçeklenmez), her sıçrama net ≥ +24.7 px. Hiçbir zorunlu geçiş roll'a
dayanmaz. Düşme hasarı yok (zorunlu inişler 48-64 px). 21 satırlık kanıt tablosu: taslak §4.1.

### Optional Paths

- **B Askı** (x26-33, kutu üstünden +32): kambur geçidinin üstünden alternatif yürüyüş.
- **B kambur tüneli** (x26-33, 12 px geçit): yalnız Eğik Duruş / Kambur yadigarıyla; içinde küre zulası `oo`.
- **C Alembik Altı** (x17-25, tavan 48 px): çıkmaz oyuk, Balçık + fare, defter notu (#12).
- **Roll kısayolları** (onaylanmamış, yalnız not): A raf yürüyüşünden Turşu'ya düşmeden geçiş, Askı ucundan
  atlayış, raf #1→#2 aynı seviyeden roll.

### Points of Interest

| # | İsim | Konum | Rol |
|---|---|---|---|
| 1 | Kavanoz Dağı | A x5-13 | İlk siluet, zıplama dersi; tepesinde 42 numara terlik |
| 2 | Sarımsak Perdesi | A x35-41 | Şişe rafının işareti: sarımsaklar rafla birlikte sallanır |
| 3 | Ay Işığı Hüzmesi | B x30 | Kambur tünelinin ipucu: ışık sütunu tünele iner |
| 4 | Fıçı Sırası | B x12-19 | Alçak koridor; üstte ağır raf, altta fıçılar |
| 5 | Alembik Bacası | C x16-24, satır 4-5 | Mor parlayan dikey baca; C'nin yön işareti |
| 6 | Kavanoz Kapısı | x40 | Dev kavanoz kapağı çerçevesi, amber fener; boss girişi |

## Encounters

### Combat Encounters

Sayılar `design/unity-slice.md` §7.1 ile birebir.

| Bölüm | Düşman | x | Amaç |
|---|---|---|---|
| A | Turşu #1 | x24 (devriye 21-27) | Tek başına; raf yürüyüşünden uyandırmadan gözlenir (dikey 64 > görüş 48) |
| A | Şişe rafı | x38 | Düşmansız; telegrafı güvenle öğren |
| A | Fare #1, #2 | x41, x50 | Açık alanda windup'ı öğren |
| B | Turşu #1 + raf #1 | x44 / x41 | Birleşim dersi; İLK ÖLÜM adayı |
| B | Fare #1 | x37 | Açık salon |
| B | Balçık #1 + raf #2 + fare #2 | x24 / x22 / x20 | B zirvesi; en fazla 3 eşzamanlı durum (yapışkan + zehir + fare etkisi) |
| B | Balçık #2 | x15 | Dar koridor: oyuncu dışarı çekmeyi öğrenir |
| B | Turşu #2 | x10 | Şaft önü son sınav |
| C | Turşu #1 | x20, raf üstü | Dar yürüyüşte baskı |
| C | Balçık | x19 (Alembik Altı) | Opsiyonel oyuk |
| C | Fare #1-3 | x23, x28, x34 | Kapıya doğru yoğunlaşma |
| C | Turşu #2 | x31 | Fare yanında: patlama düşmana da vurur (öğretici fırsat) |
| C | Raf #1-3 | x14, x31, x37 | Bacanın altında raf yok |
| Arena | Büyük Fermente | x49 | §7.4 kuralları; iç alan 288 px, gaz fazında x45-54'e (160 px) daralır, iki raf da güvenli bölgede |

Boss çarpışma kutusu **44 px yükseklik** (görsel 48 px): raf altı açıklık 48 px, 4 px pay.

### Non-Combat Encounters

- Zıplama dersi (A başı), sirke kayma dersi (x30, düşmansız), iki wall jump şaftı (beceri tekrarı).
- 12 okunur/süs hikaye detayı (cadının sesinden etiketler, tabelalar, defter), metin ≤ 120 karakter,
  anahtar `kat1.prop.*`. Tam liste: taslak §3. Örnekler:
  - A başlangıç: "KİLER. Terlikle girmeyin. Zaten terlik kalmadı."
  - A yürüyüş nişi: "DEDE BEY'in turşusu. Ödünç verildi. 40 yıl iade yok. 3. ihtar."
  - C tezgâh: "Pzt: muska 5 taş. Sal: 5 taş. Çar: Dede. Muska notu: 5 taş = 5 hak."
  - Kavanoz Kapısı: "BÜYÜK FERMENTE. 6 ay dinlenecek. UYANDIRMAYIN."

## Pacing Chart

| Süre (kata girişten) | Konum | Olay | Tansiyon |
|---|---|---|---|
| 0:00-0:25 | A x1-13 | Zıplama dersi | 1-2 |
| 0:25-0:55 | A x14-27 | Turşu #1 (ilk tehlike) | 4 |
| 0:55-1:20 | A x28-40 | Sirke, kova, tek raf | 3-4 |
| 1:20-1:50 | A x41-53 | 2 fare | 5-6 |
| 1:50-2:20 | A şaftı | Wall jump | 6 |
| 2:20-2:30 | B giriş | Nefes #1 | 2 |
| 2:30-3:10 | B x38-49 | Turşu + raf (ilk ölüm adayı) | 7 |
| 3:40-4:00 | B kambur geçidi | Gizem, nefes #2 | 2-3 |
| 4:00-4:50 | B x20-25 | Balçık + raf + fare | 8 |
| 5:20-5:40 | B şaft önü | Turşu #2, nefes #3 | 5 |
| 5:40-7:10 | C | Tezgâh, 3 fare, 3 raf | 5-9 |
| 7:10-7:25 | Kapı önü | Nefes #4 | 2 |
| 7:25-8:40 | Arena | Boss | 9-10 |
| 8:40+ | Merdiven | Tahliye | 2 |

"İlk tehlike 30-60 s" hedefi açılış sahnesi ve ocak dahil **oturum süresi** olarak okunur; kata girişten
sayılınca Turşu #1'e ~0:25'te varılır.

## Audio Direction

- Telegraf sesleri (görsel dışı ipucu): raf sallanması = ahşap gıcırtısı, Turşu fuse = hızlanan tik,
  fare windup = ince çığlık.
- Bölüm ambiyansı önerisi: A fener cızırtısı, B damla ve fokurdama, C alembik vınlaması.
- Dinamik Akış ses olayları (roll, mükemmel kaçış, öldürme, zırh kırılması): `production/combat/dynamic-flow-audio-events.md`.

## Visual Direction

| Bölüm | Baskın renk | Aksan | Işık karakteri |
|---|---|---|---|
| A | Sıcak fener amberi #E8A33C, ahşap/taş | Pencerelerden ay mavisi #7A9CC8 | Geometrinin kestiği sıcak havuzlar |
| B | Bulanık yeşil-sarı sirke #B5B84A → #6E7A2E | Amber yalnız nişlerde | Yarı sıcak, düşük zemin parlaklığı |
| C | Soğuk mor iksir #8A5CD6, koyu mavi taş | Pembe-mor buhar | En karanlık; ışık kavanozlardan gelir |
| Arena | Turşu yeşili + kırmızı telegraf | Kapı feneri amberi | Düz ve okunur |

- **Çizilmiş sanata uyum (2026-12-05):** Kullanıcının sprite sayfaları (`Art/Sprites/Tiles/1.kat.jpg`) Kat 1'i
  şöyle gösteriyor: soğuk mavi-gri tuğla duvar, barlı pencereler ve örümcek ağları (ön katman), kahverengi
  ahşap raflar, kavanozlar, sarımsak ve soğan örgüleri (orta katman), kemerli tuğla mahzen, fıçılar ve zincirler
  (uzak katman), kırık cam, yeşil sızıntı ve kırmızı sıvı lekeli taş zemin. Bu bölümdeki renk tablosu (amber/sirke/mor)
  yön olarak kalır ama sanat çizilmiş hâliyle baskındır: A bölümünde sıcak fener ışığı raflara, B'de yeşil
  sızıntı ve fıçılara, C'de mor iksir parıltısına vurgu verir. Arka plan üç paralaks katmandır, tile seti değildir;
  katı yüzeyler zemin şeridinden ve duvar katmanından kesilen tile'larla çizilir.
- Şekil dili: güvenli şekiller yuvarlak (kavanoz, fıçı), tehlike şekilleri keskin (kırık şişe, çatlak).
- Işık: oyuncu ışığı 96 px, ortam %15 aynı kalır. Fenerler düz disk değil, geometriyle şekillenen ışık.
  Dünyanın kendi ışıkları (pencere hüzmeleri, sirke fıçısı parıltısı, iksir kavanozları, alembik) oyuncu
  yarıçapı dışında da seviyenin şeklini verir. **Zemin kenar ışığı:** katı tile üst kenarı %35 parlaklıkta,
  karanlıktan bağımsız. Işık listesi (konum, yarıçap, renk, titreşim): taslak §7.3.
- **Kamera (güncellendi 2026-12-05):** Normal odalarda ~10 tile yüksekliğinde (~17.8 tile geniş, bugün 15 tile
  yüksek); karakterler büyük görünür. Boss odasına girince arenanın tamamını gösteren geniş açıya (~12.5 tile
  yüksek) geçer. Çarpışma kutuları ve harita değişmez. **Boss odası kapısı:** oyuncu içeri girince kapanır,
  boss ölünce açılır (`design/unity-slice.md` §7.4).
- Renk körlüğü: sirke = yatay dalgalı şerit + kabarcık, zehir = yuvarlak buhar + X işareti, fener = alev ikonu
  + titreşim. Hiçbir ayrım yalnız renge dayanmaz.

## Collectibles and Secrets

- **Küre zulası** `oo` (B x29-30, kambur tünelinin içi): bir can + bir mana küresi; ipucu Ay Işığı Hüzmesi.
- **Alembik Altı** (C): hikaye notu #12 ve fare/Balçık riski karşılığında keşif.
- Gizli içeriğin hiçbiri roll'a bağlı değil.

## Technical Notes

**Uygulama (henüz yapılmadı, ayrı onayla):**
1. `FloorMaps.Kiler` dizisini yukarıdaki haritayla değiştir. `x` artık çok hücreli bir yığın: ayrıştırıcının
   bunu kabul ettiği doğrulanmalı.
2. `FloorDefinition`'a `props[]` (12 hikaye detayı + yer işaretleri) ve `lights[]` eklenir; değerler kodda değil,
   veri dosyasında: ortam %15, kenar ışığı %35, oyuncu ışığı 96 px, fener 64 px, raf tetik 160 px / 4-7 s / 0.7 s.
3. Boss `size` yüksekliği 44 px (çarpışma), görsel 48 px.
4. Kamera ortografik boyutu ~22 × 12.5 tile.
5. Testler: `production/qa/test-cases/kat-1-kiler-cases.md` içindeki AUTO vakalar EditMode olarak
   (`KilerMapTests`, `KilerReachabilityTests`, `KilerEncounterLayoutTests`), en kötü durum jumpEff 0.6 /
   49 px/s / kambur 10×10 ile.

**Kabul kriterleri (8):** test vakaları belgesindeki liste: otomatik paketler geçer, zorunlu yol roll'a
bağlı değil, sıkışma ve açık sıra kırma yok, boss ve gaz fazı çalışır, ≥ 5 yeni oyuncu zaman hedeflerini
tutturur, `production/qa/evidence/kat1/` altında görsel kanıt, kat çıkışı çalışır.

**`design/unity-slice.md` ile uyuşmazlıklar** (o dosya değiştirilmedi; ayrıca onaylanırsa güncellenir):
- §7.1: A şaftı 4 → 2 tile; B→C "kırık raf merdiveni" → ikinci wall jump şaftı; C'de Alembik Bacası ve tezgâh.
- §7.1: "ilk tehlike 30-60 s" = oturum süresi.
- §7.3: düşme hasarı yok; zemin kenar ışığı.
- §7.4: arena iç alanı 288 px (320 duvarlar dahil), gaz 160 px'e daralır (192 değil); kenar kutusu eklendi.
- Kamera ~22 × 12.5 tile.

**Açık sorular:**
1. Yeniden girişte ne sıfırlanır: düşmanlar, küre zulası, ölü boss, ölüm işaretleri (run'lar arası)?
2. Kavanoz Ezme'nin 48 px yarıçapı, 64 px yükseklikteki raftaki oyuncuya ulaşıyor mu?
3. Arenadaki kasa köşesi (x41-42) 1. fazda boss'u güvenle dövmeye izin veriyor, gaz fazında ölümcül:
   playtest'te bakılacak.
4. Komşu alanlar: Diriliş Ocağı ve Kat 2 için seviye belgesi (UNRESOLVED).

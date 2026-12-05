# Kat 1: Kiler ve İksir Deposu — Seviye Tasarımı v2 (Layout Revizyonu)

Durum: TASARIM TASLAĞI (kod ve mevcut dosyalara dokunulmadı). Kaynaklar: `FloorMaps.cs` (`Kiler`), `design/unity-slice.md` §3, §7.1-7.4, §9, `design/game-brief.md` (Look, First minute), `design/narrative/story.md` (kanon).
Tahmini süre: A 1.5 dk · B 2-3 dk · C 2 dk · boss 1-1.5 dk · toplam 6-9 dk (yeni oyuncu).

## 0. Önce bulgular: mevcut haritada ulaşılamaz noktalar (en kötü durum: 40 px zıplama, 49 px/s)

| Konum (mevcut harita) | Sorun | Sonuç |
|---|---|---|
| A, x10-12, satır 26-28 | 48 px (3 tile) kutu | 40 px'te geçilmez |
| A, x57-58 satır 26 sekmesi | zeminden +48 px | geçilmez |
| A şaftı x55-58 (4 tile geniş) | duvar-duvar 54 px; wall jump push sabitse 0.32 s, hız çarpanıyla ölçeklenirse 0.9 s → düşüşte kazanç negatif | en kötü durumda tırmanılamaz |
| B, kambur bloğu x26-33 satır 18-19 | üst yüz zeminden +48 px, çevresi kapalı | Kambur yoksa B'den geçiş yok |
| B, "kırık raf merdiveni" (x3-5 satır 18, x0-2 satır 15) | adımlar 48 px | geçilmez |
| Boss rafları satır 10 | zeminden +48 px, çıkış yok | raf kullanılamaz |
| Çıkış merdiveni (`xxx` satır 6) | zeminden +112 px, tek sıra | boss sonrası çıkış ulaşılamaz |

Bunların hepsi yeni haritada giderildi (bkz. §4 tablo).

## 1. Niyet ve duygusal yay

Kat 1 oyuncuya üç şey öğretir: (1) ölmek komik ve cezasız, (2) karanlıkta ışığa güven, (3) her tehdit bir "okunur" telegraf taşır. Cadı kötü değil, uykusuz: Kiler düzensiz, ihmal edilmiş ve komik; korku değil, "burayı kim topladı?" hissi.

| Bölüm | Duygu | Mekanik odak | Tansiyon (0-10) |
|---|---|---|---|
| A Kavanoz Rafları | Merak, sıcaklık, "ben bunu yaparım" | Zıplama (16 → 32 px), Turşu'yu yukarıdan gör, şişe rafını tek başına tanı, fare, wall jump | 1 → 6 |
| B Turşu Mahzeni | Rahatsızlık, bataklık, ilk gerçek baskı | Turşu+şişe, açık alanda Balçık, dar koridorda Balçık, gizli geçit | 3 → 8 |
| C İksir Tezgâhı | Yalnızlık, soğuk mor ışık, "en karanlık" | Dikey tezgâh, Turşu üstünde şişe, en yoğun fare | 5 → 9 |
| Boss | Zirve ve tahliye | 2 raf, daralan gaz, çıkış merdiveni | 9 → 10 → 2 |

### Tempo eğrisi (yeni oyuncu, süre kat girişinden)

| Süre | Konum | Olay | Tansiyon | Not |
|---|---|---|---|---|
| 0:00-0:25 | A x1-13 | Kutu (+16), Kavanoz Dağı (+48): zıplama dersi | 1-2 | tehdit yok, vitrin: Torun'un silueti |
| 0:25-0:55 | A x14-27 | Raf yürüyüşünden Turşu #1'i yukarıdan gör (dikey 64 px > görüş 48, uyanmaz); 2 mermiyle öldür veya Ters C | 4 | İLK TEHLİKE (not: aşağıda zamanlama uyarısı) |
| 0:55-1:20 | A x28-40 | Sirke birikintisi, kova (+32), şişe rafı TEK BAŞINA (telegrafı öğren) | 3-4 | nefes |
| 1:20-1:50 | A x41-53 | 2 fare, sirke #2 | 5-6 | fare windup'ı öğren |
| 1:50-2:20 | A şaft | Wall jump (128 px) | 6 | beceri zirvesi, ORTA noktada nefes oyuğu |
| 2:20-2:30 | B x50-58 | Giriş nişi, fener | 2 | nefes #1 |
| 2:30-3:10 | B x38-49 | Turşu #1 + şişe rafı #1 | 7 | İLK ÖLÜM adayı (hedef ~2:30-3:00 toplam oyun süresi) |
| 3:10-3:40 | B x34-40 | Fare açık alanda | 5 | |
| 3:40-4:00 | B x26-35 | Kambur geçidi, Ay Işığı hüzmesi, kutu/askı | 2-3 | gizem + nefes #2 |
| 4:00-4:50 | B x20-25 | Balçık açık alanda + şişe rafı #2 + fare | 8 | B zirvesi |
| 4:50-5:20 | B x12-19 | Alçak koridor: Balçık dar yerde | 6 | |
| 5:20-5:40 | B x4-11 | Turşu #2 + fener, sonra B→C şaftı (128 px) | 5 | nefes #3 (fener) |
| 5:40-7:10 | C | Tezgâh yürüyüşü, Alembik Altı (opsiyonel), 3 fare + Turşu #2 + 3 raf | 5-9 | |
| 7:10-7:25 | C x36-39 | Kavanoz kapısı önü, fener | 2 | nefes #4, boss öncesi |
| 7:25-8:40 | Arena | Boss | 9-10 | |
| 8:40+ | Merdiven | Tahliye | 2 | |

İLK ÖLÜM ZAMANLAMASI: Hedef ~2 dk (A sonu / B başı). Plan: B x38-49 Turşu+şişe birleşimi. Not: "30-60 s ilk tehlike" 140 px/s'de x24'e 3 sn demek; bu süre Açılış sahnesi + Hub gezintisi dahil toplam oturum süresi olarak okunmalı (bkz. §7 doküman değişikliği #6).

## 2. Görsel yön

### 2.1 Renk sıcaklığı (bölüm başına)

| Bölüm | Baskın renk | Aksan | Işık karakteri |
|---|---|---|---|
| A | Sıcak fener amberi (#E8A33C), kahverengi ahşap/taş | pencerelerden soğuk ay mavisi (#7A9CC8) | sıcak havuzlar, geometrinin gölge kestiği |
| B | Bulanık yeşil-sarı sirke (#B5B84A → #6E7A2E), nemli taş | amber fener sadece nişlerde | tam yarı-sıcak; zemin parlaklığı düşük |
| C | Soğuk mor iksir parıltısı (#8A5CD6), koyu mavi taş | pembe-mor damıtma buharı | en karanlık; ışık BURADA kavanozlardan gelir |
| Arena | Turşu yeşili + kırmızı tehlike telegrafı | fener amberi (kapı) | düz ve okunur; telegraf her şeyin üstünde |

### 2.2 Şekil dili
Kavanozlar (yuvarlak gövde, düz kapak), raflar (yatay tahta + çapraz destek), fıçılar (çember bantlı), asılı sarımsak örgüleri (dikey zikzak), damla tepsileri (sığ dikdörtgen + damla). Tehlike şekilleri keskin ve açılı (şişe kırığı, çatlak), güvenli şekiller yuvarlak. Gerçek çizim; düz daire yok (brief kuralı).

### 2.3 Dikkat çekici yerler (isimli)

| # | İsim | Konum (tile) | Rol |
|---|---|---|---|
| 1 | Kavanoz Dağı | A x5-13 | ilk silüt, zıplama dersi; tepesinde terlik |
| 2 | Sarımsak Perdesi | A x35-41 (rafın etrafı) | şişe rafı işareti: asılı sarımsaklar rafla birlikte sallanır |
| 3 | Ay Işığı Hüzmesi | B x30 (`w`) tünelin üstü | gizli geçidin ipucu: ışık sütunu kambur tüneline iner |
| 4 | Fıçı Sırası | B x12-19 | alçak koridor; üstte ağır raf ünitesi, altında fıçılar |
| 5 | Alembik Bacası | C x16-24 (satır 4-5 boşluk) | mor parlayan dikey baca; C'nin yön işareti |
| 6 | Kavanoz Kapısı | C/arena x40 | dev kavanoz kapağı kapı çerçevesi, amber fener |

### 2.4 Işık nasıl okunur (harita şekillendirir)
- Oyuncu 96 px yarıçap: değişmez (doc §7.3). Fener 64 px: düz disk yerine 2D ışık + gölge kesici (yüzeyler ışığı keser), böylece havuz raf altlarında şekillenir.
- Dünyanın kendi ışığı (RECOMMENDED): A pencere hüzmeleri (4 adet, soğuk koni), B sirke fıçısı yeşil parıltısı (2 adet, düşük), C parlayan iksir kavanozları (6 adet) + Alembik Bacası darbesi. Bunlar oyuncu yarıçapının DIŞINDA bile şekil ipucu verir: seviye "kıyı çizgisi" okunur.
- Yüzey kenar ışığı (BLOCKING sorun için çözüm): katı tile üst kenarı karanlıktan bağımsız 35% parlaklıkta çizilir (unlit rim sprite). Böylece %15 ortam değeri değişmez ama zemin/raf silueti okunur. (Doc §7.3 ile çelişmez; bkz. §7 #5.)
- Telegraflar karanlığın üstünde (doc): şişe gölgesi, Turşu yanıp sönmesi, boss işaretleri.

## 3. Çevresel hikâye (12 detay; metin ≤120 karakter, anahtar: `kat1.prop.*`)

| # | Bölüm / konum (x,satır) | Tür | Metin / açıklama (TR) |
|---|---|---|---|
| 1 | A (3,27) başlangıç | okunur tabela | "KİLER. Terlikle girmeyin. Zaten terlik kalmadı." |
| 2 | A (10,25) Kavanoz Dağı tepesi | okunur etiket | "42 numara terlik (sol). Kayıp. Ödül: uyku." (yanında tek terlik sprite) |
| 3 | A (17,24) yürüyüş nişi | okunur kavanoz | "DEDE BEY'in turşusu. Ödünç verildi. 40 yıl iade yok. 3. ihtar." |
| 4 | A (30,27) sirke yanı | okunur tabela | "KAYGAN. Sirke döktüm, silmedim. Saat 04:00'tü." |
| 5 | A şaft (58,24) oyuk | okunur duvar yazısı | "Duvardan duvara. Merdiven alacak param yok." |
| 6 | A (38,22) raf yanı | süs | sarımsak örgüleri, çatlak şişeler, etiketsiz "DİKKAT ŞİŞE" resmi |
| 7 | B (54,19) giriş kasası | okunur etiket | "Salamura, 3 yıllık. Bakmayın. Bakış mayayı bozar." |
| 8 | B (29,19) kambur tünel | okunur kâğıt | "Fare yolu. Büyükler giremez. İçerideki herhangi bir şey benimdir." |
| 9 | B (14,19) koridor duvarı | okunur not | "Reçel kaçtı. Kapıyı kapatın. Bunu 2. kez yazıyorum." |
| 10 | B (7,19) merdiven önü | süs | takvim: tüm günler daire içinde "UYKU", çizili |
| 11 | C (6,12) tezgâh | okunur defter | "Pzt: muska 5 taş. Sal: 5 taş. Çar: Dede. Muska notu: 5 taş = 5 hak." |
| 12 | C Alembik Altı (21,12) + kapı (39,10) | okunur 2 satır | "İade edilmeyen: 1 muska. Faiz: lanet." / kapıda: "BÜYÜK FERMENTE. 6 ay dinlenecek. UYANDIRMAYIN." |

Ton: cadı yorgun ve resmî ("ihtar", "iade"); Dede'nin ölüm repliği ("doğal antibiyotik, bir kavanoz getir") #3 ve #7 ile çarpışarak güler. Hepsi tek satır, metin anahtarıyla; söz oyunu çevirisi gerekirse (turşu/ayran) lokalizasyon notu eklenir.

## 4. Yerleşim (revize harita)

Biçim: 60 × 30, satır 0 üstte, 1 karakter = 16 px. Yeni gösterge karakteri YOK. 'x' artık çok hücreli merdiven (boss sonrası katılaşır), 'n' ve `oo` aynı.

Bu blok `FloorMaps.Kiler` dizisine satır satır yapıştırılır (30 satır, her satır tam 60 karakter; satır sayısı ve uzunluk otomatik doğrulandı). Satır numarası 0'dan başlar, kolon x 0-59.

```
############################################################
#########################################...............XXX#
#########################################...............XXX#
#########################################...............XXX#
################....w....################...............XXX#
################.........################...............XXX#
#.............B................B.....B..#.................x#
#.......................................#...............xxx#
#...................P.................L.#...............xxx#
#..............###########..............#....####.###..xxxx#
#..............##.......................#..............xxxx#
#............####..........................##........xxxxxx#
#............####..J...R....R..P..R........##....K...xxxxxx#
#..#########################################################
#..#........########..B..................B.................#
#..#........########..........w............................#
#..#..L.....########.................................L.....#
#..#........########......########.........................#
#..#.......................................................#
#.................................##.......................#
#.........P....J....R...J.nnnoonnn##.R......P..............#
########################################################..##
#.....................................B...............##..##
#.....................................................##..##
#...w.....L...........w...........w.......L.....w.....##..##
#.............#######.................................##..##
#......#######........................................##..##
#......#######...................##.......................##
#.@..#########..........P.....V..##......R..V.....R.......##
############################################################
```

Okuma anahtarı: A satır 22-28 (zemin üst yüzü satır 29), B satır 14-20 (zemin satır 21), C satır 6-12 (zemin satır 13), arena x41-58 satır 1-12. A→B şaftı x56-57 (satır 21-28), B→C şaftı x1-2 (satır 6-20). Kapı x40 satır 11-12.

Opsiyonel kısayol notu (YOL ROLU YOK, yalnızca onaylanırsa): koordinatör, bir i-frame roll önerisi bildirdi (64 px / 0.22 s, bekleme 0.55 s, havada 1 kez, hız çarpanıyla ölçeklenir, taban 0.7 → ≥ ~45 px). Hiçbir zorunlu zıplama/boşluk roll'a dayanmaz (tablo §4.1 roll'suz). Roll gelirse açacağı OPSİYONEL kısayol: A x14-20 raf yürüyüşü ile x24 Turşu arasında düşmeden geçiş (kullanılmasa da kapalı değil), B'de Askı (x26-33) ucundan 1 tile boşluklu atlayış, boss raf #1→#2 boşluğu (x49) aynı seviyeden roll ile geçiş. Gizli içerik (kasıtlı) önerisi: ek olarak hiçbir gizli oda roll'a bağlı DEĞİL.

### 4.1 Erişilebilirlik kanıtı (en kötü durum)

Varsayım: sürtünmesiz çıkış hızı `v0 = sqrt(2·1100·40) = 297 px/s`, çıkış süresi 0.27 s (jumpEff = 0.6, yerçekimi 1100, düşüş çarpanı 1.6). 49 px/s yatay hız, hava süresi (aynı yükseklik) 0.48 s → 23.5 px. Duvar sıçraması: dikey 0.95·v0 → 36 px tepe, yatay itme 170 px/s, kilit 0.16 s.

| # | Konum | Gereken | Kanıt (en kötü durum) | Marj |
|---|---|---|---|---|
| 1 | A kutu x5-6 | +16 px | 40 ≥ 16 | 24 px |
| 2 | A Kavanoz Dağı x7-13 (kutu tepesinden) | +32 px | 40 ≥ 32 | 8 px |
| 3 | A Dağ → Raf yürüyüşü x14-20 | +16 px | 40 ≥ 16 | 24 px |
| 4 | A kova x33-34 | +32 px | 40 ≥ 32 | 8 px |
| 5 | A şaft girişi x54-55 satır 27-28 | 32 px geçit, Torun 14 px, Kambur 10 px | 14 < 32 | 18 px |
| 6 | A→B şaft (x56-57, 2 tile = 32 px iç genişlik, 128 px yükseliş) | 128 px (zemin 464 → 336) | Zıplama 40 + 4 duvar sıçraması × ≥24.7 px = 138.8 (en kötü: itme hız çarpanına bağlıysa 59 px/s, 0.37 s geçiş, tepe 36 − düşüş 11.4 = 24.7; itme sabitse 27-35 px) | ≈ 10 px (≥ 1 ek sıçrama serbest) |
| 7 | B kutu x34-35 | +32 px | 40 ≥ 32 | 8 px |
| 8 | B kambur kiriş tepesi (n) x26-33 | +16 px (yukarı), −16 (aşağı) | 40 ≥ 16 | 24 px |
| 9 | B Askı (opsiyonel) kutu tepesinden x26-33 | +32 px (kutu 304 → askı 272) | 40 ≥ 32 | 8 px |
| 10 | B→C şaft girişi x3 satır 19-20 | 32 px geçit | 14 < 32 | 18 px |
| 11 | B→C şaft (x1-2, 32 px iç genişlik, 128 px) | 128 px (336 → 208, C zemin üst yüzü) | 40 + 4×24.7 = 138.8 (sabit itmede 27+ ) | ≈ 10 px |
| 12 | C c1 x13-14 | +32 px | 40 ≥ 32 | 8 px |
| 13 | C c2 x15-16 (c1 tepesinden) | +32 px | 40 ≥ 32 | 8 px |
| 14 | C yürüyüş x15-25 | düz | — | — |
| 15 | C Alembik Altı (x17-25), tavan 48 px | 14 px gövde | 14 < 48; Balçık 12 px zıplar +30 → 42 < 48 | 6 px |
| 16 | Kapı x40 satır 11-12 | 32 px geçit | 14 < 32 | 18 px |
| 17 | Arena kenar kutu x43-44 | +32 px | 40 ≥ 32 | 8 px |
| 18 | Arena raf #1 x45-48 (kutu tepesinden) | +32 px | 40 ≥ 32 | 8 px |
| 19 | Arena raf #1 → #2 boşluk x49 | 16 px yatay, aynı yükseklik | 23.5 ≥ 16 | 7.5 px |
| 20 | Çıkış merdiveni x53-54, x55, x56-57, x58 | 32 / 32 / 32 / 16 px | 40 ≥ her adım | 8 / 8 / 8 / 24 px |
| 21 | Raf altı geçit (boss 48 px) | raf altı açıklık 48 px (satır 9 alt kenar 160, zemin 208) | boss collider ≤ 44 px olmalı (bkz. §8 S2) | 4 px |

Zıplamasız hiçbir zorunlu düşüş yok; zorunlu aşağı atlayışlar (Dağ → zemin 48 px, C raf sonu → zemin 64 px) hasarsızdır varsayımıyla (bkz. §7 #3).

## 5. Karşılaşma planı

Sayılar doc §7.1 ile birebir: A: Turşu 1 · fare 2 · raf 1 · sirke 2. B: Balçık 2 · Turşu 2 · fare 2 · raf 2 · kambur geçidi 1. C: Turşu 2 · Balçık 1 · fare 3 · raf 3 · fener 1.

### A (zorluk 1-6)
| Düşman | x | Neden |
|---|---|---|
| Turşu #1 | x24 (devriye 21-27) | Tek başına. Oyuncu raf yürüyüşünden (dikey fark 64 > görüş 48) uyandırmadan gözlemleyebilir; mermiyle (2 vuruş) veya Ters C. Patlama yarıçapı 40 px: raf yürüyüşü güvenli. |
| Şişe rafı | x38 (satır 22) | Düşmansız. Telegrafı (sallanma + 0.7 s gölge) güvenli öğren. |
| Fare #1, #2 | x41, x50 | Açık alan (x35-53), windup 0.25 s görünür. |
| Sirke | x30, x44 | Kayma dersi; fareden ÖNCE (x30) düşman olmadan, sonra x44 fare yanında. |

### B (zorluk 3-8)
| Düşman | x | Neden |
|---|---|---|
| Turşu #1 + Raf #1 | x44 / x41 | Birleşim dersi: raf Turşu'dan 3 tile uzak, oyuncu Turşu'yu raf menzilinden (160 px) çıkarıp öldürmeli. |
| Fare #1 | x37 | Açık salonda; kaçacak yer var. |
| Balçık #1 | x24 | AÇIK alan (x20-25, tavan 7 tile): parçaları yapışkandan çek. |
| Raf #2 + Fare #2 | x22 / x20 | Balçık ile birlikte: sticky + zehir + fare etkisi = EN FAZLA 3 durum. |
| Balçık #2 | x15 (koridor x12-19) | DAR yerde: 48 px yükseklik; doc "dar koridorda değil açıkta öldür" dersinin tersi, oyuncu dışarı çekmeli. |
| Turşu #2 | x10 (devriye 7-13) | şaft önü, fener x6: ıslanma sonrası "son sınav". |
| Gizli geçit (Kambur) | x26-33, `oo` x29-30 | Ay Işığı hüzmesi (x30) ipucu. |

### C (zorluk 5-9)
| Düşman | x | Neden |
|---|---|---|
| Turşu #1 | x20, raf üstü (devriye 17-23) | Raf yürüyüşünde dar: Turşu + dik zıplama zor; mermi/yaylı kaçış. |
| Balçık | x19 (Alembik Altı) | Opsiyonel oyuk; oyuncu dışarıdan çekebilir. |
| Fare #1-3 | x23 (Alembik Altı), x28, x34 | Kapıya doğru yoğunlaşma. |
| Turşu #2 | x31 | Fare #2'nin 3 tile yanında: patlama düşmana da 22 vurur (öğretici fırsat). |
| Raf #1-3 | x14, x31, x37 (satır 6) | Alembik Bacası'nın altında raf yok (zıplama alanı). |

Boss arenası (x41-58, iç 288 px): kapı cebi x41-42 (kenar kutusu x43-44, +32); Raf #1 x45-48 ve Raf #2 x50-52 satır 9 (üst yüz 144, zeminden +64); gaz fazında iç alan x45-54'e (160 px) daralır, her iki raf güvenli bölgede kalır. Boss başlangıcı K x49 (zemin). Sağdaki gizli merdiven (x53-58) boss ölünce katılaşır ve faz 2'de gaz bölgesindedir (oyuncu zaten orada ölüm bölgesinde değil).

## 6. Yön bulma ve erişilebilirlik

| Konu | Önem | Yerleşimin yanıtı |
|---|---|---|
| Karanlıkta zemin/yüzey şekli okunamıyor | BLOCKING | Yüzey kenar ışığı (§2.4) + dünya ışıkları (pencere hüzmesi, kavanoz parıltısı) |
| Tek renge dayalı ayrım (sirke/zehir/fener) | BLOCKING | Sirke: yatay dalgalı şerit + kabarcık; zehir: yuvarlak buhar tomurcukları + X işareti, mor-yeşil kenar; fener: alev ikonu + titreşim |
| 3'ten fazla eş zamanlı durum | BLOCKING | En kötü kombinasyon (B x20-25): yapışkan + zehir + fare etkisi = 3; sirke birikintisi A'da, Balçık yok (A'da sirke, B'de yapışkan) |
| Wall jump push hız çarpanına bağlıysa şaft kırılır | BLOCKING | Şaft iç genişliği 2 tile; 59 px/s'de bile net +24.7 px/sıçrama |
| Telegraf okunurluğu | BLOCKING | Raf dikey görüş hattı serbest: B1 x41 altında Askı yok; C raflarında altı açık; telegraf karanlığın üstünde |
| Karakter küçük | RECOMMENDED | Kamera 26.7×15 → ~22×12.5 tile önerisi (görüş 160 px = 10 tile yarı genişlik 11 tile: sığar). Doc değişikliği §7 #4 |
| Şaft ortasında nefes | RECOMMENDED | A şaftı sağ duvar (x58) ortasında 1×2 oyuk; B→C şaftı sol duvar oyuğu yok (kısa) |
| Her ana geçit için şekil işareti | RECOMMENDED | Kapılar kavanoz kapağı, şaft üstü ışık sütunu, çıkış fenerli merdiven |
| Telegraf sesi (görsel dışı) | RECOMMENDED | Raf sallanma = ahşap gıcırtısı; Fuse = artan tik; Fare windup = ince çığlık |
| Sirke/zehir ayrı desen modu | NICE TO HAVE | Seçenek: renk körü modu: zehir etrafında çerçeve |
| Işık titreşimini azaltma | NICE TO HAVE | Fener flicker kapatma seçeneği |

## 7. Programcı için uygulama listesi

1. Harita: `FloorMaps.Kiler` dizisini §4'teki bloğa değiştir (30 satır, 60 sütun). Legend değişikliği yok; ancak `x` artık çok hücreli yığın (satır 6-12). Ayrıştırıcı `x` hücrelerinin sayısını sınırlamıyorsa değişiklik gerekmez; kontrol et. Satır 4-5'te (x16-24) tavan boşluğu "Alembik Bacası" (kapalı ayrışma testi).
2. Yeni dekor/prop (FloorDefinition içinde `props[]`, harita karakteri eklenmez): 

| Prop | Konum (x,satır) | Boyut px | Yer tutucu |
|---|---|---|---|
| Terlik | (10,25) | 10×6 | pembe terlik silueti |
| Kavanoz Dağı kavanozları | x5-13 | 16×16 | üst üste yığılmış kavanoz karoları |
| Sarımsak Perdesi | x35-41, satır 22-23 | 8×24 ×6 | asılı örgüler |
| Ay Işığı hüzmesi | (30,15) | 32×96 koni | soluk mavi-beyaz |
| Fıçı Sırası | x12-19 satır 18-20 | 16×16 | çemberli fıçılar |
| Alembik Bacası | x16-24 satır 4-8 | 144×80 | mor parıltılı cam boru |
| Kavanoz Kapısı | x40 satır 6-12 | 16×112 | dev kapak çerçevesi |
| Tabela/etiket/defter (12 detay, §3) | tablo konumları | 12×16 | okunur: E tuşuyla veya yakınlıkla 2 sn tooltip |

3. Işıklar (FloorDefinition `lights[]`):

| Işık | Konum (x,satır) | Yarıçap px | Renk | Flicker |
|---|---|---|---|---|
| Fener A1 | (10,24) | 64 | #E8A33C | ±8%, 6-9 Hz gürültü |
| Fener A2 | (42,24) | 64 | #E8A33C | aynı |
| Fener B1 | (53,16) | 64 | #D9A441 | aynı |
| Fener B2 | (6,16) | 64 | #D9A441 | aynı |
| Fener C | (38,8) | 64 | #9A70E0 (fener ama soğuk) | ±5% |
| Pencere hüzmesi ×4 | A (4,24)(22,24)(34,24)(48,24) | koni 48 px | #7A9CC8 | yok |
| Pencere hüzmesi B | (30,15) | koni 32×96 | #9FB8D8 | yok |
| Sirke fıçı parıltısı ×2 | B (50,19) (13,19) | 40 | #9BB43C | yavaş darbe 0.5 Hz |
| Kavanoz parıltısı ×6 | C raf/tezgâh | 40 | #8A5CD6 | yavaş darbe |
| Alembik parıltısı | C (20,6) | 72 | #A97AF0 | 0.7 Hz darbe |

4. Gölge kesiciler: katı tile'lardan otomatik; fener ışığı geometride şekillenir (disk değil).
5. FloorDefinition'da (kodda DEĞİL): ortam parlaklığı 15%, kenar ışığı 35%, oyuncu ışığı 96 px, fener yarıçapı 64 px, raf tetik 160 px / 4-7 s / telegraf 0.7 s, tüm yukarıdaki `lights[]`/`props[]`/metin anahtarları, düşman başlangıç noktaları (haritadan türetilir), koni parametreleri.
6. Test (öneri): `tests/unit/levels/KilerReachabilityTests`: jumpEff=0.6, hız=49, itme sabit/ölçekli iki mod: zıplama/duvar sıçraması grafı üzerinde başlangıçtan 'X'e ulaşılabilirlik (A→B, B→C şaft sıçrama sayısı ≤ 6), kutu yükseklikleri ≤ 32.

Doküman değişikliği GEREKENLER (sessizce geçersiz kılınmadı):
- #1 `unity-slice.md` §7.1: B→C geçişi "kırık raf merdiveni x0-5" yerine 2 tile genişliğinde ikinci wall-jump şaftı (x1-2); A şaftı 4 tile (x55-58) yerine 2 tile (x56-57).
- #2 §7.1: C tavanında Alembik Bacası (satır 4-5, x16-24); C'de tezgâh/raf yürüyüşü (+64 px).
- #3 §7.3 veya §3: "düşme hasarı yok" açıkça yazılmalı (zorunlu aşağı atlayışlar var).
- #4 Kamera: 26.7×15 yerine ~22×12.5 tile önerisi (karakter boyutu).
- #5 §7.3: dokunulmaz %15 ortam + "yüzey kenar ışığı" notu.
- #6 §7.1 zamanlama: "ilk tehlike 30-60 s" oturum süresine göre mi, kata girişe göre mi netleştirilmeli.
- #7 §7.4: boss alanı iç 288 px (x41-58); doc 320×224 duvarlar dahil; gaz daralması 160 px'e iner (192 değil). Raf konumu satır 9 (doc "y 9") korundu ama ulaşılabilirlik için kenar kutusu eklendi.
- #8 Yeni bir `x` çok-hücre kuralı (merdiven).

## 8. Açık sorular (maks 5)

1. B→C geçişi ikinci wall-jump şaftı olsun mu, yoksa orijinal "kırık raf merdiveni" korunup yükseklik ve satır bandları değiştirilsin mi? Öneri: ikinci şaft (kanıtlandı, beceri tekrarı, kısa).
2. Wall-jump yatay itmesi hız çarpanıyla (örn. %35) ölçekleniyor mu? Öneri: sabit tutun (170 px/s); ölçekleniyorsa şaft 2 tile'dan dar yapılamaz, kısaltılmalı.
3. Boss collider raf altında (48 px) nasıl davranıyor? Öneri: collider yüksekliği 44 px, görsel 48 px; olmuyorsa raflar satır 8'e çıkarılır ve kenar kutusu 2 basamak olur.
4. Düşme hasarı olmadığını onaylıyor musunuz (64 px'e kadar zorunlu inişler)? Öneri: evet, düşme hasarı yok.
5. Kamera yakınlaştırması (~22×12.5 tile) ve yüzey kenar ışığı kabul mü? Öneri: evet, ikisi birlikte; ortam %15 aynı kalır.

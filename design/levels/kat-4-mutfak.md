# Kat 4: Cadının Mutfağı (Mutfak) — Seviye Yerleşimi

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/kat-4-mutfak/layout.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi).

Durum: taslak v1 (2026-12-05). Kanon: `design/narrative/story.md` (Kat 4), `design/unity-slice.md` §3, §8. Brief: 2026-12-05 kullanıcı geri bildirimi (daha büyük, daha kolay, yaratıkların yarısı).

## 1. Niyet ve duygusal yay

- Duygu: "sıcak, kokulu, telaşlı bir mutfağa geldim; yemek kokusu beni yönlendiriyor." Kat 1 dar ve kapalıydı (zikzak, raflar, dar bacalar); Mutfak tek, geniş, düz bir salon: ışık, buhar ve ses nereye gidileceğini söyler.
- Yay: sakin giriş (37 tile düşmansız) → öğretici ikili (biber, oklava) → buhar dersi → kapak baskısı → dinlenme → ikinci ikili → antre (21 tile sakin) → boss.
- Kat 1'den farkı: dikey yok, zikzak yok, zemin engeli yok; tek koridor, serbest yükseklik ≥ 10 tile, tek tehlike dersi (buhar). Düşman: 6 (Kat 1'in yaklaşık yarısı).
- Doruk: antrede kazanın kaynama sesi büyür ve kapının altından mor buhar sızar; yön her an bellidir.

## 2. Boyut, rota ve yön bulma

- Harita: 128 x 20 tile (2048 x 320 px). Ham yürüyüş ~15 sn (140 px/s); keşif, savaş ve boss dahil yeni oyuncu için 6-8 dk.
- Rota tek ve soldan sağa. Başlangıç salonu yüksek zeminli (zemin satırı 12). x25-30 arasında 6 basamaklı (her biri 16 px) merdiven alçak büyük salona iner (zemin satırı 18). Alçak salon x31-103 (antre x88-103), kapı x104, arena x105-126.
- Kritik yol: @ x9 → merdiven x25-30 (aşağı) → düz yürüyüş x31-103 → kapı x104 → arena → boss ölünce x123-126 merdiven → X.
- İsteğe bağlı: tek dead-end "Baharat Kilerciği" (başlangıcın batısı, x1-4): `oo` orb deposu; girişte 1 tile'lık sıcak sac (T), üstünden atlanır. Kritik yol dışı, ödül odur.

| İpucu | Dil | Konum |
|---|---|---|
| Fener (L) | sıcak turuncu ışık, ~20-25 tile arayla | x12, x33, x55, x74, x98 |
| Işık eğimi | zeminde sıcak ışık sağa doğru koyulaşır | tüm salon |
| Tabela "Servis" oku | ahşap ok, hep sağı gösterir (çatal yok, yalnız doğrular) | x20, x36, x62, x86 |
| Buhar/duman akışı | hep sağa, kapıya doğru akar | tüm salon |
| Pencere (w) | pişen yemek ışığı, sağa gittikçe parlak | satır 5, ~10 tile arayla |
| Boss kapısı | yuvarlak kazan kapısı, altında mor parıltı; tavan engelsiz olduğundan uzaktan görünür | x104 |
| Ses | kaynama/fokurtu sağdan gelir, x60'tan sonra yükselir | x60-104 |
| Tehlike uyarısı | buhar deliği önünde ıslık sesi + sarı şerit | x57-61 |

Zemine hiçbir engel (sandık, basamak, raf, su birikintisi, dar boru) konmaz; asılı kapkaçak rafları yalnız tavanda (satır 2-3).

## 3. Harita

```
################################################################################################################################
################################################################################################################################
#.......................................####.......................####.................####............########################
#.......................................####.......................####.................####............########################
#.......................................................................................................########################
#..w............w....w..............w.......w.......w........w.........w..............w........w........########################
#.......................................................................................................#......................#
#.......................................................................................................#......................#
#.............................................U...............................U.........................#.......w.......w......#
#.......................................................................................................#......................#
#.......................................................................................................#......................#
#.oo.....@..L...........................................................................................#....................XX#
#####T###################....................................................................................................XX#
##########################...................................................................................................XX#
###########################..................................................................................................Xx#
############################.................................................................................................xx#
#############################................................................................................##........##...xxx#
##############################...L....A................L...SS...Z....A....L.......Z...............L.........####....K.####.xxxx#
################################################################################################################################
################################################################################################################################
```

Okuma anahtarı: satır 0 üstte, 1 karakter = 1 tile (16 px). x = sütun (0 = sol duvar).
- Satır 11-12'de başlangıç: `@` x9, `L` x12; `oo` x2-3 orb deposu; `T` x5 satır 12 (sıcak sac, zemin yerine).
- Merdiven x25-30 (satır 13-18, `#` basamak dolgusu), alçak salon zemini satır 18.
- Alçak salon satır 17: `L` x33, `A` x38, `U` x46 (satır 8, havada), `L` x55, `SS` x59-60, `Z` x64, `A` x69, `L` x74, `U` x78 (satır 8), `Z` x82, `L` x98.
- Tavandaki `####` (satır 2-3) asılı kapkaçak rafları: x40-43, x67-70, x88-91.
- Kapı x104 (satır 12-17 boşluk, satır 0-11 duvar). Arena x105-126, satır 6-17.
- Arena tezgahları: satır 17 x108-111 ve x118-121; satır 16 x109-110 ve x119-120. `K` x116. `x` basamaklar x123-126 (boss ölünce katı). `X` x125-126 satır 11-14.

### Legend extension (Kat 4'e özel yeni karakterler)

| Char | Anlam | Not |
|---|---|---|
| `U` | Uçan Oklava (uçan oklava) | satır 8'de havada başlar |
| `A` | Alevli Biber | yerde yürür, geçtiği yere ateş lekesi bırakır |
| `Z` | Tencere Kapağı (fırlatılan kapak/tava) | yerde durur, kıvılcımlı atış |
| `S` | Buhar deliği (periyodik, 2 tile `SS`) | zemin seviyesi, satır 17 |
| `T` | Sıcak sac (kızgın ocak plakası, 1 tile) | zemin yerine, satır 12; yalnız isteğe bağlı kilerde |

Mevcut: `#` `.` `x` `X` `@` `L` `K` `w` `o`. (Haritada Kat 1'e özgü `n`, `P`, `R`, `J`, `V`, `B` kullanılmaz.)

## 4. Erişilebilirlik kanıtı

Kritik yol, en kötü durum: 49 px/s, atlama 40 px, yuvarlanma/duvar atlaması gerekmez.

| Aralık (x) | Zemin satırı | Fark | Serbest yükseklik | Gerekli boşluk | Kanıt |
|---|---|---|---|---|---|
| 9 → 24 | 12 | 0 | satır 2-11 = 10 tile | yok | düz yürüyüş |
| 24 → 25 | 12 → 13 | 1 tile aşağı (16 px) | ≥ 10 | yok | aşağı adım |
| 25 → 30 | 13 → 18 | her adım 1 tile aşağı (16 px) | satır 2 → zemin = 11-16 tile | yok | 6 basamak, atlama gerekmez |
| 30 → 103 | 18 | 0 | satır 2-17 = 16 tile (asılı raf altında satır 4-17 = 14) | yok | düz; tek tehlike `SS` x59-60 (aşağıda) |
| x59-60 buhar | 18 | 0 | 16 | 0 | zemin kesintisizdir; buhar 1.5 sn açık / 3 sn kapalı, 2 tile geçiş 49 px/s'de 0.65 sn: kapalı pencerede geçilir (kritik dersi) |
| 103 → 104 → 105 | 18 | 0 | kapı boşluğu satır 12-17 = 6 tile | yok | kapı eşiği düz |
| 105 → 122 | 18 | 0 | arena satır 6-17 = 12 tile | yok | düz zemin; tezgahlar isteğe bağlı |
| 123 → 126 (boss sonrası) | 17 → 14 üst | her adım 1 tile yukarı (16 px) | ≥ 6 | yok | 4 basamak, 16 px adım |

- Gerekli boşluk (gap) sayısı: 0. Duvar atlaması: 0. Yuvarlanma: 0. Dikey çıkış: yalnız boss sonrası 4 basamak (x123-126).
- Alçak salonda basamak yoktur; yalnız x24-30 inişi vardır.
- En kötü ham yürüyüş süresi (49 px/s): x9 → x104 ≈ 95 tile x 16 / 49 ≈ 31 sn.

## 5. Karşılaşma planı

| # | Düşman | x (satır) | Neden / ne öğretir |
|---|---|---|---|
| 1 | Alevli Biber `A` | 38 (17) | Tek başına, ilk düşman, 37 tile sakinlikten sonra. Öğretir: ateş lekesi hasar verir, üstünden yürüme; öldür ya da çevresinden dolan (salon geniş). |
| 2 | Uçan Oklava `U` | 46 (8) | Tek uçan düşman. Öğretir: yukarıdan gelen düz hat saldırı; önce hazırlık sallanması, sonra dalış. |
| — | Buhar deliği `SS` (tehlike) | 59-60 | Tek yol dersi: ıslık = kapanma zamanı bekle, sonra geç. Fener (x55) hemen öncesinde dinlenme noktası. |
| 3 | Tencere Kapağı `Z` | 64 (17) | Öğretir: düz fırlatılan kapak, atıştan önce geri çekilme; kıvılcım çarpmada. |
| 4 | Alevli Biber `A` | 69 (17) | Kapak + biber: ilk kombinasyon (ateş lekesi + atış). Tek yeni fikir yok, öğrendiklerini birleştirir. |
| — | Fener x74 | 74 | Dinlenme. |
| 5 | Uçan Oklava `U` | 78 (8) | İkinci uçan dalış, bu kez kapak (x82) ile birlikte yere bakmayı karıştırır. |
| 6 | Tencere Kapağı `Z` | 82 (17) | Son düşman; sonrasında 21 tile sakin (x83-103), fener x98. |

TOPLAM: 6 normal düşman (Alevli Biber 2, Uçan Oklava 2, Tencere Kapağı 2) + boss. Tehlike: 2 haritada (`SS` kritik yolda ders; `T` isteğe bağlı kilerde). Ateş lekeleri düşmana bağlı dinamik üretimdir ve sayıma girmez.
Sakin bölümler: x1-37 (başlangıç, 2 fener), x83-103 (antre). Dinlenme noktaları: fener x12, x33, x55, x74, x98.
Yoğunluk eğrisi (0-10): x0-37: 1 → x38-46: 4 → x47-58: 2 → x59-60: 4 (buhar) → x64-69: 6 → x70-77: 3 → x78-82: 6 → x83-103: 1 → boss 9.

## 6. Boss odası: Fokurdayan Baba

- Boyut: iç alan x105-126 (22 tile) x satır 6-17 (12 tile); zemin düz, satır 18. Kamera boss görünümü (22 x 12.5) tam sığar.
- Kapı: x104. Torun tamamen içeri girince (x ≥ 106) kapanır; yalnızca boss ölünce açılır, ardından `x` basamakları katılaşır ve `X` çıkışı açılır (x125-126).
- Antre (x88-103): düşmansız, fener x98, kapı önünde 6 tile'lık boşluk; kazanın sesi/mor buhar yükselir.
- Baba başlangıçta x116'dadır (merkez). Saldırı repertuvarı (kaynama baloncuğu, çorba fışkırtma, malzeme fırlatma, mor çorba dökme) boss GDD'sinde; burada yalnız mekan kuralları.
- Tezgahlar (isteğe bağlı): satır 17'de 4 tile'lık alçak tezgah x108-111 ve x118-121, üstünde 2 tile'lık üst raf (satır 16). Adımlar 16 + 16 = 32 px.
- Çorba havuzları sızdırmaz oda içinde şöyle işler:
  - En fazla 2 havuz aynı anda; her biri 3 tile genişlik, 6 sn sonra buharlaşıp kaybolur (birikmez, oda dolmaz).
  - Yalnız zemin satırı 17'de, x107-122 arasında doğar. Kapı eşiği (x105-106), merdiven alanı (x123-126) ve tezgahların üstü havuzsuzdur; yani çıkış ve kapı hiçbir zaman engellenmez.
  - Tezgahlar havuzdan kaçış noktasıdır; zeminde her zaman ≥ 8 tile havuzsuz şerit kalır.
  - Boss ölünce tüm havuzlar anında söner.
- Sığınak: yok; dinlenme için yalnız antrede fener var (boss sırasında yok).

## 7. Görsel yön, props ve ışıklar

- Referans: `Tiles/4.kat.jpg` (zemin/duvar), `Props/prosp.jpg` (kazan, ocak), `Enemies/Enemies.jpg` ve `Bosses/Bsses.jpg` Kat 4 blokları. Palet: kızıl-turuncu sıcak ışık, soğuk duvar fayansı, boss yaklaştıkça mor buhar.
- Arka plan props (engel değil, yalnız dekor): ocaklar, asılı tavalar/kepçeler (tavan, satır 2-3), baharat rafları, kaynayan küçük kazanlar; hepsi zemin çizgisinin arkasında.
- Işık: fenerler turuncu; pencereler (satır 5) sağa doğru parlaklaşır; kapı altında mor parıltı.
- Kilerde (x1-4): sıcak sac turuncu parıldar; orb deposu ışıkla işaretli.
- Ses (audio-director ile): x1-37 sakin mutfak uğultusu; x59 ıslık + buhar; x60+ kaynama yükselir; antre müzik kısılır; kapı kapanınca boss teması.

## 8. Açık sorular

1. `SS` buhar periyodu (1.5 sn açık / 3 sn kapalı) oyun testinde fazla kolay mı, yoksa en kötü hızda (49 px/s) hâlâ sıkı mı?
2. Tek isteğe bağlı oda yeterli mi, yoksa ikinci bir dead-end (ör. antrede bir alkov) eklensin mi? (İsteğe bağlı üst raflar kritik koridoru ≥ 6 tile bırakacak biçimde yerleştirilemedi.)
3. Boss havuz süresi (6 sn) ve eşzamanlı sayı (2) boss GDD'sindeki sayılarla uyumlu mu?
4. `Z` düşmanı kapağı mı atıyor yoksa tava mı? Sanat hangisini gösteriyor, animasyona göre menzil ayarlanacak.
5. Merdiven (x25-30) başlangıç salonunu çok mu kısa tutuyor? Başlangıç salonu 24 tile, hedef ilk düşmana ~37 tile sakin.

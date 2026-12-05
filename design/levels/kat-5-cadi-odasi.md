# Kat 5: Uykusuz Cadı (Çatı Katı, Cadının Yatak Odası): Yerleşim

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/kat-5-cadi-odasi/layout.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi).

Durum: taslak v1 (2026-12-05). Kaynaklar: design/narrative/story.md (Kat 5, Kapanış sahnesi), design/unity-slice.md §3 ve §8, FloorMaps.cs açıklama bloğu. Kanon değiştirilmedi; kanonda olmayan her metin "Provisional" etiketlidir (bkz. §8). Görsel dosyalar (Bsses.jpg, prosp.jpg) bu taslakta incelenmedi; §7 brif'e dayanır, art-director doğrulamalı.

## 1. Niyet ve duygusal yay

- Son kat sessiz bir ev gibi hissettirir: savaş yok denecek kadar az, "uykusuz birinin odası" var. Oyuncu kendi yorgunluğunu cadınınkiyle eşleştirir.
- Yay: **Uyku** (giriş, loş ve sıcak) -> **Miras dosyaları** (koridorda atalara dağıtılmış "zoraki miras" kayıtları: zorla mirasın ortaya çıkışı) -> **Ocak başı** (sıcaklık, iyileşme, son nefes) -> **Kapı** ("Rahatsız Etmeyin") -> boss -> yatak başında muska iadesi.
- Boss'a giden yol kalabalık değil, ağırlaşan bir sessizlik: 3 yaratık, uzun sakin aralıklar. Gerilim düşmandan değil, her fenerde biraz daha yaklaşan kapıdan gelir.
- Bitişte kule düşman olarak bırakılmaz: Cadı yatağa yığılır, oyun doğrudan kanondaki kapanış sahnesine akar.

## 2. Boyut, rota ve yön bulma

- Harita **110 x 20 tile** (1760 x 320 px). Tek yön: soldan sağa. Zemin tamamen düz (zemin üst yüzeyi row 17'nin üstü); rotada basamak, boşluk, kutu, su birikintisi yok. Tek sapma x1-9 arasındaki sola çıkmaz oda (başlangıcın arkası).
- Serbest yükseklikler: Salon A (x1-21) 14 tile; Koridor B (x22-59) 11 tile; Ön oda (x60-85) 14 tile; kapı boşluğu 6 tile; arena 12 tile. Hepsi >= 6.
- Süre: yalnız yürüyüş ~11 s (140 px/s), en kötü durumda ~33 s. 5-7 dk şöyle dolar: yürüyüş + 5 okunabilir prop notu (~2 dk, isteğe bağlı duraklar) + boss (~3-4 dk). Süreyi boss ve hikaye taşır (bkz. §8, soru 1).
- Fenerler 22-23 tile arayla: x10, x32, x55, x78. Boss kapısı (x86) ön odanın sonunda, aralığından sıcak ışık sızar; Koridor B'nin çıkışından (x60) itibaren görünür.

| İpucu | Nerede | Ne söyler |
|---|---|---|
| Uçuşan yastık tüyleri | Tüm rota, hep sağa süzülür | "Akış kapıya doğru" |
| Terlik izleri (sağa bakan, soluk) | Zemin, her 6-8 tile | Rota çizgisi |
| Fenerler (amber gece lambası, L) | x10, x32, x55, x78 | Güvenli nokta, ışık sağa taşar |
| Pencere/ay ışığı (w) | x18, x38, x50, x64; arena x92, x104 | Mavi ışık soldan düşer, gölgeler sağa uzar |
| Tabela (S) | x15 (çatal), x83 (kapı) | x15: sola "Yatak altı (çıkmaz)", sağa "Yatak odası"; x83: "Rahatsız Etmeyin" |
| Müzik kutusu melodisi | Sağa gittikçe yükselir | Ses yönü = hedef |
| Boss kapısı (D) | Dev gardırop kapısı, aralıktan sıcak ışık | Hedef |

Hiçbir şey düz yürümeyi engellemez; yaratıklar yolu kapatmaz (Yastık havada, Hayalet ve Terlik zeminde ama geçilebilir, yol 11+ tile yüksek).

## 3. Harita

110 x 20 tile, satır 0 üstte, sütun 0 solda. Zemin: row 17-19 dolu. Başlangıç (12,16).

```
##############################################################################################################
##############################################################################################################
##############################################################################################################
#.....................######################################..........................########################
#.....................######################################..........................########################
#.....................######################################..........................#......................#
#.....................................................................................#......................#
#.................w...................w...........w.............w.....................#.....w...........w....#
#.....................................................................................#......................#
#.........L.....................L......................L......................L.......#....................XX#
#.....................................................................................#....................XX#
#.....................................................................................D....................xx#
#.............................................Y.......................................D...................xxx#
#.....................................................................................D..................xxxx#
#.....................................................................................D.................xxxxx#
#.....................................................................................D....###...###...xxxxxx#
#.o.........@..S............G.....................................T.............F..S..D.........K.....xxxxxxx#
##############################################################################################################
##############################################################################################################
##############################################################################################################
```

**Legend extension** (FloorMaps.cs'deki ortak harflere ek):

| Harf | Anlam |
|---|---|
| D | Boss kapısı boşluğu: x86, row 11-16 (6 tile). Yürünebilir; Torun tamamen içeri girince mühürlenir, boss ölünce açılır |
| S | Tabela (dekor/okunur, çarpışma yok) |
| F | Şömine ve sıcak süt sehpası: iyileştirme kaynağı (etkileşimli, çarpışma yok) |
| Y | Uçan Yastık (havada, spawn row 12) |
| T | Canlı Ev Terliği (zeminde) |
| G | Uykulu Hayalet (zeminde süzülür) |

Mevcut harfler: # katı, . boş, x boss ölünce katılaşan basamak, X kapanış tetikleyicisi (sonraki kata çıkış DEĞİL), @ başlangıç, L fener, K boss, w pencere, o gizli orb deposu.

**Okuma anahtarı**
- x1-9: Yatak altı (çıkmaz), 'o' (2,16). Başlangıçtan sola yürünür, geri dönülür.
- x12-21: Salon A, başlangıç ve fener x10. x22-59: Koridor B (alçak tavan, rows 0-5 dolu). x60-85: Ön oda (yüksek tavan), fener x78, şömine x80, kapı tabelası x83.
- x86: boss kapısı. x87-108: arena (22 x 12, rows 5-16). Arena rafları x91-93 ve x97-99, yalnız row 15 (havada; altı yürünür, üstü zeminden 32 px). Basamaklar (x) x102-108: row 16'dan 11'e her sütunda 1 tile yükselir; X tetikleyicisi x107-108, rows 9-10 (yatağın üstü).
- Boss ölmeden basamak hücreleri boş hava: arena düz zemindir.

## 4. Erişilebilirlik kanıtı

En kötü durum: 49 px/s, zıplama 40 px, kalkan/yuvarlanma ve duvar zıplaması KULLANILMAZ.

| # | Bölüm | Koşul | Kanıt |
|---|---|---|---|
| 1 | Başlangıç (12,16) -> x85 | Düz zemin, row 17 dolu, x1-108 kesintisiz | Boşluk 0, basamak 0; zıplama gerekmez |
| 2 | Salon A / Koridor B / Ön oda | Serbest yükseklik 14 / 11 / 14 tile | >= 6 tile |
| 3 | Salon A -> Koridor B geçişi (x21-22) | Tavan row 2'den row 5'e iner | Serbest yükseklik 14 -> 11, zemin aynı |
| 4 | Kapı boşluğu x86 rows 11-16 | 6 tile serbest, zemin sürekli | Torun 14 px boyunda, geçilir |
| 5 | Arena x87-101 | Düz zemin; platformlar isteğe bağlı | 32 px platform <= 40 px zıplama |
| 6 | Boss sonrası x102-108 | Her adım 16 px yükselir | 16 px <= 40 px zıplama; yatay 1 tile adım |
| 7 | X (107-108, rows 9-10) | Üst basamak row 11 | Basamak üstünden yürüyerek girilir |
| 8 | Çıkmaz oda x1-9 | Sola düz yürüyüş | Zorunlu değil; ek engel yok |
| 9 | Boşluklar | Hiç yok | Gerekli boşluk 0 (sınır: <= 1) |
| 10 | Duvar zıplaması / yuvarlanma | Rotada gerekmez | Yalnız boss kaçınma aracı (isteğe bağlı) |

## 5. Karşılaşma planı

Hikaye kanonunda 3 yaratık türü var (Yastık, Terlik, Hayalet); her biri yalnız bir kez, önceki katlardan yaratık geri dönüştürülmedi (art sheet'te yok).

| Konum | Tür | Zorluk | Davranış (seviye terimleriyle) | Sakin payı |
|---|---|---|---|---|
| x28, row 16 (Koridor B girişi) | Uykulu Hayalet (G) | Düşük | x24-32 arasında süzülür; 4 tile yakınında esneme dalgası: 1.5 s yavaşlatma, hasar yok (Provisional). Yan geçilir, yola çıkmaz | Önünde x12-26 sakin |
| x46, row 12 (Koridor B ortası) | Uçan Yastık (Y) | Düşük | x42-50 arası yavaş sinüs süzülüşü, row 10-13. Az hasar, sert geri itme; arkasında boşluk yok, itme duvara/zemine çarpar | Önünde x33-41, ardında x51-65 sakin |
| x66, row 16 (Ön oda girişi) | Canlı Ev Terliği (T) | Orta | Oyuncu 8 tile içindeyse 3 s'de bir tek bumerang atar (12 tile menzil, geri döner). x70'ten sonra ateş etmez | Ardında x70-85 tamamen sakin |

| Toplam | Sayı |
|---|---|
| Sıradan düşman | 3 (hedef <= 4) |
| Tehlike | 1: Rüya Sisi, x50-58, hasarsız illüzyon (sahte düşman silüetleri, dokununca kaybolur) |
| Boss | 1 (Uykusuz Cadı) |
| Çalar saat, yerçekimi değişimi | Rota dışında kullanılmaz; yerçekimi yalnız boss faz 2'de |

Sakin aralıklar: x1-26, x33-41, x51-65 (sis hariç), x70-85. Rotanın ~%75'inde hiçbir şey saldırmaz.

Hikaye notları (Provisional, prop olarak, çarpışmasız, yaklaşınca okunur; en çok 120 karakter): x6 Yatak altı: cadının "Uykusuzluk Defteri". x20 Salon A aile portreleri. x40 Koridor B: "Miras Dosyası" askısında torunlara göre etiketli paketler. x56 Fener yanı: sandık. x80 Şömine: terlik ve yastık, sıcak süt.

## 6. Boss odası ve final geçişi

- **Ön oda (x70-85):** düşman yok, fener x78, şömine F x80 (sıcak süt: kanona uygun "ocak başı"). İyileştirme: canı doldurur; her giriş denemesinde yenilenir, aynı denemede 1 kez (Provisional, bkz. §8, soru 3). Yatak odası kapısı: x86.
- **Kapı (D):** x86, rows 11-16. Torun hitbox'ı tamamen x87 ve sonrasındayken kapı kapanır ve mühürlenir; kamera 12.5 x 22 görünüme geçer. Boss ölünce açılır (geri dönüş ön odaya).
- **Arena:** x87-108, rows 5-16 = 22 x 12 tile, düz zemin (row 17 üstü). İsteğe bağlı raflar x91-93 ve x97-99, row 15 (havada, 32 px; altından yürünür, çıkış basamaklarına yol açık). Tavan row 4'te biter. Boss yerleşimi (96,16).
- **Cadı (kanon ve unity-slice §8 ile uyumlu):** Faz 1 mahmur: yavaş, geniş alanlı yastık ve terlik atışları (kaçış payı için kapıya doğru 9 tile boş zemin). Canı yarıya inince kahve içer (kısa kesinti): Faz 2 hızlanır, yerçekimini değiştirir, miraslara göre özel örüntü tetikler. Yeşil ve mor büyü yalnız faz 2'de. Yenilince "defeated" hali yatağa yığılır.
- **Yerçekimi uyarısı:** tavan dümdüz row 5 sınırında olduğundan ters yerçekimi yerine "uyku ağırlığı" (hafif/ağır düşüş) önerilir, bkz. §8 soru 2.
- **Final geçişi (kapanış sahnesi):** (1) Boss HP 0: boss ölüm olayı, kapı açılır, 'x' hücreleri katılaşır (x102-108), Cadı yatakta yığılı sprite'a geçer. (2) Torun basamaklardan X bölgesine (x107-108, rows 9-10) yürüyünce oyuncu girdisi kilitlenir; Torun muskayı uzatır (kanondaki sahneye bağlanan otomatik geçiş). (3) Normal "kat çıkışı", ölüm çarkı, Dede'nin ölüm sonrası repliği ve sonraki kat yüklemesi ATLANIR; `X` bu katta "ClosingScene" tetikleyicisidir. (4) Kanon sırası: yatak odası diyaloğu (muska iadesi, lanet kalkar, yan etkiler buharlaşır) -> kule çöker -> tarla ve Dede (kamp sandalyesi, çay, dedektör) -> KÜT ve ekran kararır. Sahne Unity'de ayrı bir sahne/zaman çizelgesi olarak yüklenir; bittiğinde oyun ana menüye/kredilere döner (Provisional, bkz. §8). Uygulama gameplay-programmer'a devredilir.

## 7. Görsel yön, props ve ışıklar

- Palet: lacivert/mor gece, amber fener, açık krem yastık tüyleri; yıldızlı pijama motifi duvar kağıdında. Öncekilerden daha sıcak, daha az "tehlikeli".
- Props (prosp.jpg'den, art-director onayıyla): kitaplık x20 ve x40 (sırt dekoru, çarpışmasız); sandıklar x56 ve x6 (kapalı, açılmaz, miras temalı); şömine, yastık ve terlik x80; dev yatak arena arka planı sağ uçta (x100-108). Hiçbiri yürüme düzlemine çıkmaz.
- Işık: her fener amber daire; kapıdan çıkan sarı şerit x60'tan itibaren görünür; arenada pencerelerden mavi ay ışığı, faz 2'de yeşil ve mor büyü ışığı. Boss kapısı en parlak nokta.
- Ses (audio-director): Salon A müzik kutusu tek enstrüman; Koridor B'de eklenen sesler; ön odada şömine çıtırtısı ve melodi durur; kapı mühürlenince boss teması. Faz 2'de kahve sonrası tempo yükselir; yenilince tek nota ve sessizlik, sonra kapanış sahnesi müziği.

## 8. Açık sorular

1. Yürüyüş ~1 dk, 5-7 dk hedefi hikaye ve boss ile doluyor. Kat 1'in "yarı yaratık, daha büyük, daha kolay" kuralına uygun, ama süreyi uzatmak için 4-5 isteğe bağlı prop durağı yeterli mi, yoksa x30-60 arasını daha da mı genişletelim?
2. Faz 2 yerçekimi değişimi: tam ters mi (tavan zemin olur) yoksa "uyku ağırlığı" (düşüş hızı/zıplama değişimi) mi? Öneri: ikincisi, 40 px zıplama ile tam terslik riskli.
3. Şömine iyileştirmesi: tam can mı, kısmi mi, denemede kaç kez?
4. Kapanış sahnesinden sonra ne olur: kredi/ana menü mü, yoksa Diriliş Ocağı'na dönüş mü? (story.md "Açık kararlar" ile kontrol edilmeli.)
5. "Zoraki mirasın ortaya çıkışı" metinleri: narrative-director'dan kanona uygun 5 kısa not (<=120 karakter) gerekli; şu an yalnız yerleşim ve konumlar belirli.

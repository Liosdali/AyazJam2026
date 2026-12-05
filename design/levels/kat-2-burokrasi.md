# Kat 2: Lanet Bürokrasi ve Arşiv — Yerleşim

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/kat-2-burokrasi/layout.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi).

> Durum: TASLAK (level-designer, 2026-12-05). Kanon: `design/narrative/story.md` (Mühürdar), `design/unity-slice.md` §8. Kat 1 geri bildirimi uygulandı: büyük, kolay gezilir, yarı yarıya az yaratık.

## 1. Niyet ve duygusal yay

- Kat 1 sıkışık, zikzaklı ve tuzak doluydu. Kat 2 tek bir uzun, geniş "kuyruk koridorudur": oyuncu sıraya girmiş gibi sağa doğru ilerler, hiç kaybolmaz.
- Yay: tedirgin merak (boş bekleme holü) → ilk kağıt kesikleri (Uçan Dosya) → Kantin'de nefes → Zımba/Mürekkep ile "sıra sende" baskısı → sessiz ante oda → Mühürdar'ın kalkan bulmacası.
- Kat 1 "bul ve kaç" idi; Kat 2 "sırayı bekle, doğru zamanda vur" hissi verir: düşmanlar yavaş ve okunaklı, tek ders bir tavan mührü.
- Süre: yeni oyuncu için ~6-7 dk (geçiş ~2.5 dk, savaşlar ~1.5 dk, boss ~2.5-3 dk).

## 2. Boyut, rota ve yön bulma

- Harita: **128 x 20 karo** (2048 x 320 px). Tek yönlü soldan sağa rota. Ana koridor serbest yükseklik 12-14 karo (≥6 kuralı rahat aşılır).
- Zemin: x1-36 satır 18 üstü (ayakta durma satırı 17); x37-39 bir basamak (16 px); x40+ kalıcı zemin (ayakta satır 15). Toplam iki adet 16 px basamak, zorunlu zıplama boşluğu yok, zorunlu çukur yok.
- Zorunlu rota: @ (x9) → sağa → boss kapısı (x105, satır 10-15) → arena (x106-126) → çıkış merdiveni.
- İsteğe bağlı: solda "Eski Dosya Rafı" terası (x1-22, satır 11 üstü), 32 px basamaklarla çıkılır, çıkmaz sokak; üstünde `o` gizli taş ve 1 adet Sıra Şeridi.

| Mesafe (x) | İşaret | Ne söyler |
|---|---|---|
| 9 -> 105 | Sıcak turuncu masa lambası ışığı sağ tarafta yoğunlaşır | "Işığa doğru yürü" |
| ~10, 33, 57, 80, 100 | Fener `L` (20-25 karo aralık) | Dinlenme/kayıt noktası, yön teyidi |
| 16, 36, 54, 82, 101 | Tabela `T`: sağa bakan kırmızı ok + sıra numarası ("SIRA: 1..5") | Çatallarda ve her büyük bölümde yön |
| tüm koridor | Zemindeki kırmızı kuyruk halısı sağa uzanır | Zemin çizgisi hep sağa |
| 60-100 | Uzakta büyük mühürlü kapı silueti (arka plan, parallax) | Boss kapısı uzaktan görünür |
| 75-104 | Kapıdan sızan kırmızı mühür ışığı ve ses (tok damga sesi) | Yaklaşınca güçlenir |
| engeller | Yok: koridorda sandık, raf, su birikintisi, dar kuyu yok | Düz yürüme hiç engellenmez |

## 3. Harita

Gerçek ölçek: 1 karakter = 1 karo (16 px), satır 0 üstte, her satır tam 128 karakter, 20 satır.

```
################################################################################################################################
################################################################################################################################
################################################################################################################################
################################################################################################################################
#..............................................M.........................................................#...................XX#
#........................................................................................................#...................XX#
#...................w.......................w...................w.......................w................#........w..........XX#
#........................................................................................................#...................XX#
#........................................................................................................#....................x#
#........................................................................................................#...................xx#
#.............QQ.....o......................................................................................................xxx#
#......################....................................................................................................xxxx#
#....##...................F....F.............................................F............................................xxxxx#
#....##..................................................................................................................xxxxxx#
#..####..................................................L......................L...................L........###..###...xxxxxxx#
#..####...............................................T....Z.......Z.....I........T..................T.....N....K....N.xxxxxxxx#
#######....L.....................L......########################################################################################
#######..@......T...................T###########################################################################################
################################################################################################################################
################################################################################################################################
```

### Gösterge anahtarı (legend extension)

Mevcut: `#` katı, `.` boş, `x` boss ölünce katılaşan basamak, `X` çıkış, `@` başlangıç, `L` fener, `K` boss (masa), `w` pencere, `o` gizli taş.

| Yeni karakter | Anlamı |
|---|---|
| `F` | Uçan Dosya (uçan, kağıt kesiği + kısa kanama) |
| `Z` | Zımba Böceği (yerde, 1 sn yerinde kilit) |
| `I` | Mürekkep Kalemi (yerde, mürekkep ile görüşü karartır) |
| `M` | Tavan mührü tehlikesi (tavandan düşer, x46-48 üç karo genişliğinde alan; tek zorunlu ders) |
| `Q` | Sıra Şeridi (isteğe bağlı terasta 2 karo, yavaşça geri iten bant) |
| `N` | "Sıra Numarası" butonu (boss odası, zeminde) |
| `T` | Yön tabelası (sağa ok; dekor, engel değil) |

Okuma: satır 4-9 boş tavan altı alanı; satır 10-15 gezinti bandı; zemin üstü satır 15 (x40+) veya 17 (x1-36). Kapı x105: satır 4-9 duvar, satır 10-15 geçit (kapanınca mühürlenir). `x` merdiveni arenada x119-126, yükseklik 1..8 karo; `X` çıkışı x125-126 satır 4-7.

## 4. Erişilebilirlik kanıtı

Hesap en kötü durumda: zıplama 40 px (2.5 karo), hız 49 px/s. Duvar zıplaması ve yuvarlanma gerekmez.

| Aralık | Engel | Gereken | Kanıt |
|---|---|---|---|
| x9-36 | Düz zemin | yürüme | Çukur/engel yok |
| x37 | 16 px basamak | zıplama 16 px | 16 ≤ 40 |
| x40 | 16 px basamak | zıplama 16 px | 16 ≤ 40 |
| x40-104 | Düz zemin | yürüme | Boşluk yok; serbest yükseklik satır 4-15 (12 karo) |
| x46-48 | `M` tavan mührü | zamanlama | Tek ders; mühür 2.0 sn önceden titrer, düşüş sonrası 1.5 sn yerde bekler, 3 karo geniş: 49 px/s ile bile 48 px'i 1 sn'de geçilir, bekleme penceresi yeterli |
| x105 | Kapı | yürüme | 6 karo yüksek, 1 karo geniş |
| x106-126 | Arena zemini | yürüme | Düz |
| x119-126 | Çıkış merdiveni | 8 basamak x 16 px | Basamak ≤16 px ≤ 40 zıplama |
| Zorunlu boşluk | — | yok | 0 adet (kural ≤1 karo) |
| Terasa çıkış (isteğe bağlı) | x1-2 üst satır 16, x3-4 üst 14, x5-6 üst 12, raf üst 11 | 32 px, 32 px, 32 px, 16 px | Hepsi ≤ 40 |

Teras altı serbest yükseklik: satır 12-17 = 6 karo (≥6). Boss kapısı 6 karo.

## 5. Karşılaşma planı

Düşman toplamı: **6 normal** (+ boss). Kat 1'in yaklaşık yarısı. Tehlike toplamı: **2** (tavan mührü zorunlu 1, Sıra Şeridi isteğe bağlı 1; sınır ≤3).

| # | Düşman | x | Neden / ne öğretir |
|---|---|---|---|
| 1 | Uçan Dosya `F` | 26 | İlk düşman: yaklaşınca vur, kağıt kesiği kanatır |
| 2 | Uçan Dosya `F` | 31 | Aynı ders pekiştirilir (iki dosya, 5 karo arayla) |
| 3 | Zımba Böceği `Z` | 59 | Yanına yaklaşma, kilit 1 sn; uzaktan veya zamanla vur |
| 4 | Zımba Böceği `Z` | 67 | 8 karo sonra tekrar: ritim öğren, art arda kilitlenme yok (arası açık) |
| 5 | Mürekkep Kalemi `I` | 73 | Mürekkep görüşü karartır; sakin kal, ışığa/tabelaya doğru yürümeye devam |
| 6 | Uçan Dosya `F` | 77 | Mürekkep + dosya: öğrenilen üç dersin küçük sınavı (kapıdan önce son) |

Sakin bölümler: x1-22 (22 karo, fener x11), x34-58 (25 karo, fener x33/x57, tavan mührü dersi x47), x78-104 (27 karo, fener x80 ve ante oda feneri x100).
Zorunlu yolda düşmanlar yalnız yerde veya orta yükseklikte; hiçbiri yoldan çekilmeyi gerektirmez. Düşmanları atlayıp geçmek mümkündür (rota geniş).

## 6. Boss odası: Mühürdar

- Ayrı mühürlü oda: x106-126 (21 karo) x satır 4-15 (12 karo), düz zemin. Kapı x105: Torun tamamen içeri girince (x ≥ 106) kapanır; boss ölünce açılır, ardından `x` basamakları katılaşır ve `X` çıkışı açılır.
- Ante oda x78-104: fener x80 ve x100, tabela x101, düşman yok.
- Mühürdar masası `K` (x112) ortada oturur. Saldırılar: Damga vuruşu (masayı çevreleyen yer darbesi), Kağıt fırlatma (düz hat), Kalkan etkinleştirme.
- **Kalkan mekaniği (kanon uyumlu):** Mühürdar başlangıçta hasar almaz. Sol köşe x107 ve sağ köşe x117 zemindeki iki `N` "Sıra Numarası" butonu. Torun üzerine basarsa buton yanar; iki butonun da 6 sn içinde yanması kalkanı 8 sn düşürür (boss bu sürede sersemler, hasar alır). Sonra kalkan geri gelir, butonlar sıfırlanır.
- Tepeden dev mühürler (tavan sabit, gölge işareti 1 sn önce) arenanın yarısına düşer; gölge işaretli alan dışı güvenlidir. İki alçak raf x109-111 ve x114-116 (32 px) mühür gölgesinden korunma ve buton geçişi sağlar; zorunlu değildir.
- Sıra: 3 kalkan döngüsü boss'u öldürür (değerler veriye taşınır, kodda sabitlenmez).
- Sıkışma yok: iki buton da zeminde, raflar atlanabilir, kapı kapandıktan sonra `x` basamakları boss ölene kadar boştur.

## 7. Görsel yön, props ve ışıklar

- Arka plan: `Tiles/2.kat.jpg` (solgun bej, yeşil lamba ışığı, mühürler). Koridor boyunca kırmızı kuyruk halısı ve sıra numarası panoları.
- Props (`Props/prosp.jpg`): evrak masaları, arşiv rafları (arka plan, engel değil), Bürokrasi Kantini (x34-58 arası dinlenme alanı), sıra makinesi yön tabelaları.
- Işık: sıcak lambalar fener noktalarında; boss kapısı çevresinde kırmızı mühür parıltısı. Mühür düşmeden önce kırmızı gölge.
- Ses: x0-30 tok sessizlik + damga sesi uzaktan; kantinde hafif vıvıltı; x75+ damga ritmi yaklaşır; boss odasında davul tipi damga temposu.

## 8. Açık sorular

1. Kalkan düşme süresi ve buton zaman penceresi (6 sn / 8 sn) playtest ile ayarlansın mı?
2. Tavan mührü (`M`) dersi Kantin içinde mi kalsın, yoksa Kantin'den önceye mi alınsın?
3. İsteğe bağlı terasta ek ödül gerekli mi, yoksa yalnız `o` taşı yeter mi?
4. Mürekkep Kalemi yerde zıplayan mı, sabit mi? (davranış ai-programmer ile netleşir)
5. Çıkış merdiveni 8 basamak; yoksa tek kat daha alçak tavan (daha kısa merdiven) mı tercih edilir?

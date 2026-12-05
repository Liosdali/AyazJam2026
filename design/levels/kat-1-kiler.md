# Kat 1: Kiler ve İksir Deposu, Yerleşim v3 (uzun, okunur, yarı sayıda düşman)

> **Onaylı seviye tasarımı (2026-12-05).** Kullanıcı geri bildirimi: daha büyük, hareketi kolay katlar, yaklaşık yarı sayıda yaratık, net yön. Taslak: `production/levels/kat-1-kiler/layout-v3.md`. Harita bloğu makineyle doğrulandı: satır uzunlukları eşit; başlangıçtan boss'a ve boss sonrası çıkışa yalnız 1 tile basamakla, boşluk zıplamadan ulaşılır. Oyuna işlenmedi (kod değişmedi). Bu sürüm (v3) önceki 60×30 zikzak tasarımın yerini alır; eskisi git geçmişinde (039eaae).

> Durum: Taslak (level-designer), 2026-12-05. Kaynak: kullanıcı geri bildirimi (2026-12-05, final), `design/unity-slice.md` §3, §7, `design/levels/kat-1-kiler.md`.
> `layout.md` ve `design/levels/*` değişmedi; bu belge v3 önerisidir, onaylanınca eski yerleşimin yerini alır.

## 1. Niyet ve duygusal yay

Torun kileri tek nefeste soldan sağa yürür: önce sakin ve merak dolu (ışık seni ileri çağırır), sonra tek tek öğretilen küçük tehditler, sonunda antrede "büyük bir şey bekliyor" gerginliği.
Oyuncu hiçbir anda "nereye gidiyorum?" ya da "bu sandık niye burada?" diye sormaz: yolda engel yok, yalnız yürünecek zemin, 8 düşman ve 3 tehlike var.
Yay: merak (x8-15) → ilk dişlenme (x16) → ritim (x36-59) → sınav (x79-104) → nefes + kapı (x105-115) → boss.

## 2. Boyut, rota ve yön bulma

- Harita: 140 × 20 tile (2240 × 320 px). Tek rota, tek yön: x8'de başla, x137'de çık. Zemin seviyeleri: z16 (salon 1), rampa yukarı x25-30, plato z13 (salon 2), rampa aşağı x65-70, z16 (salon 3, antre, boss). "z" = zemin üst satırı (solid'in başladığı satır).
- Üç salon tek rota üzerinde: **Kavanoz Rafları** x1-30 (tanıtım), **Turşu Mahzeni** x31-70 (plato), **İksir Tezgâhı** x71-114 (sınav + antre).
- Serbest hava yüksekliği: salon 1 ve 3: 14 tile (satır 2-15); plato: 11 tile (satır 2-12); boss odası 12 tile (satır 4-15).
- Süre: yürüyüş 16-30 s (140 px/s; en kötü 49 px/s'de ~46 s), 8 düşman ~2-3 dk, ilk kez oynayan için okuma, ölüm/yeniden deneme ve boss ~2-3 dk: toplam 6-8 dk.
- Batı koy (x1-7): başlangıcın arkası, çıkmaz bonus (tek `o`). Okla işaretli değil; yalnız geriye bakana ödül.
- Üst yürüyüş yolu bilerek yok: koridor ≥6 tile serbest kalırken ≤32 px zıplamayla çıkılan yan platform, yürüme yolunu kapatmadan kurulamıyor (bkz. §8, soru 2).

### Yön bulma (ipucu dili)

| İpucu | Anlamı | Nerede |
|---|---|---|
| Fener (sıcak sarı, tavandan sarkar) | "Rota burada, güvendesin": düşmansız dinlenme noktası | x6, 24, 44, 64, 86, 108 (aralık 18-22 tile) |
| Fener ışık konisi sağa eğik | İlerleme yönü | tüm fenerler |
| Tebeşir oklu tahta tabela (sağa ok) | Yön onayı; çatal yok ama tereddütte rehber | x30, x70, x100 |
| Raflar/kavanozlar sağa doğru sıklaşır, arka plan perspektifi sağa çeker | Derinlik rotayı sağa çeker | salon 1 ve 3 |
| Boss kapısı yeşil-mor titrek ışık sızdırır, ~18 tile uzaktan görünür | "Hedef bu" | x115, satır 10-15 |
| Zeminde ıslak parıltılı düz tahta şerit | Zemin güvenli ve yürünebilir | tüm rota |
| Batı koy: karanlık, tek küçük fener, tabela yok | "Burası çıkmaz" | x1-7 |
| Pencere `w` (demir parmaklık, mavi-gri ışık) | Yalnız ışık/dekor, asla yol değil | satır 4 |

Kural: yürüme yolunda sandık, basamak, sütun, kürsü, delik yok. Tek yükseklik değişimi 3 rampa; her adım 1 tile (16 px), 2 tile genişliğinde.

## 3. Harita

140 sütun × 20 satır, 1 karakter = 1 tile, satır 0 üstte. **Yetkili kaynak aşağıdaki seyrek tarif tablosudur (§3.1); blok metin onun elle çizilmiş halidir ve uzunluğu makineyle doğrulanıp tariften yeniden üretilmelidir** (araç kısıtı: kabuk yok, sütun sayımı elle).

```
############################################################################################################################################
############################################################################################################################################
#.............................................B....................................................................#########################
#.....L.................L...................L...................L.....................L.....................L......#########################
#...............w.........................w...............................w.....................w..................#......................##
#..................................................................................................................#......................##
#..................................................................................................................#......................##
#..................................................................................................................#......................##
#..................................................................................................................#......................##
#..................................................................................................................#......................##
#..................................................................................................................G......................##
#..................................................................................................................G.....................X##
#...................................P...VVV.............P..P.......................................................G.....................X##
#............................####################################..................................................G.....................x##
#..........................########################################................................................G.####........####...xx##
#.o.....@.......R........############################################..........R..R.......VVV.........J.R..........G.........K.........xxx##
############################################################################################################################################
############################################################################################################################################
############################################################################################################################################
############################################################################################################################################
```

### 3.1 Seyrek tarif (sütun = x, 0 tabanlı; her satırın geri kalanı `.`)

Genel: tüm satırlarda x0 `#`. Satır 0-1: 0-139 tamamı `#`. Satır 2-3: x115-139 `#` (boss tavanı satır 0-3). Satır 4-15: x115 kapı sütunu (aşağıda), x138-139 `#`. Satır 16-19: 0-139 tamamı `#`.

| Satır | Katı `#` aralıkları (x0 ve genel kurallar dışında) | Nesneler |
|---|---|---|
| 2 | - | B x46 |
| 3 | - | L x6, 24, 44, 64, 86, 108 |
| 4 | x115 | w x16, 42, 74, 96 |
| 5-9 | x115 | - |
| 10 | - | G x115 |
| 11 | - | G x115; X x137 |
| 12 | - | G x115; X x137; P x36, 56, 59; V x40-42 |
| 13 | x29-64 | G x115; x (basamak) x137 |
| 14 | x27-66, x117-120, x129-132 | G x115; x (basamak) x136-137 |
| 15 | x25-68 | o x2; @ x8; R x16, 79, 82, 104; J x102; V x90-92; G x115; K x125; x (basamak) x135-137 |

Satır 13'te x29-64, satır 14'te x27-66, satır 15'te x25-68 katıdır (üç rampa adımı: satır 15 yukarı çıkış x25-28 ve iniş x67-68 basamakları satır 15'te biter; satır 14 x27-28 / x65-66; satır 13 x29-30 / x60-64'ten plato). Katılık yalnız bu aralıklardır; arena kenar duvarları yukarıdaki genel kuraldadır.

### 3.2 Okuma anahtarı

`#` katı · `.` boş · `@` başlangıç x8 · `o` gizli orb x2 (batı koy) · `L` fener · `w` pencere · `B` şişe rafı (tavanın altında) · `V` sirke birikintisi · `P`/`R`/`J` düşman (ayakta durduğu satır) · `K` boss · `x` boss ölünce katılaşan çıkış basamağı · `X` çıkış bölgesi · `G` boss kapısı (yeni).

**Legend extension**

| Karakter | Anlamı | Not |
|---|---|---|
| `G` | Boss kapısı aralığı (x115, satır 10-15, 6 tile). Başlangıçta boş geçilebilir; Torun gövdesiyle tamamen içeri geçince katı olur, boss ölünce açılır | `FloorDefinition.bossDoor` verisi. Hub'daki `D` (kule kapısı) ile çakışmamak için `G` seçildi |

Harita 140 × 20; zemin üst satırı: x1-24 satır 16; x25-26 satır 15; x27-28 satır 14; x29-64 satır 13 (x29-30 dahil); x65-66 satır 14; x67-68 satır 15; x69-114 satır 16; arena zemini satır 16. Arena iç x116-137 (22), satır 4-15 (12).

## 4. Erişilebilirlik kanıtı

En kötü durum: zıplama 40 px, hız 49 px/s, kambur, duvar zıplaması ve yuvarlanma gerekmez.

| Geçiş | Ölçü | Sonuç |
|---|---|---|
| x1-24 düz | 0 px | geçilir |
| Rampa yukarı x25-30 | 3 basamak × 16 px, her biri 2 tile geniş | 16 ≤ 40, yürüyerek çıkılır |
| Plato x31-64 | düz, hava 11 tile | geçilir |
| Rampa aşağı x65-70 | 3 basamak × 16 px aşağı | düşüş 16 px, hasarsız |
| x71-114 düz | 0 px | geçilir |
| Zorunlu boşluk | yok (0 tile) | ≤1 sınırı sağlanır |
| Kapı G x115 | açıklık 6 tile (96 px) ≥ 14 px; eşik zemin düz, basamak yok | geçilir |
| Arena zemini | düz, satır 16 | geçilir |
| Raf 1 (x117-120) ve raf 2 (x129-132) | zemin → raf 32 px (satır 14) | 32 ≤ 40, isteğe bağlı |
| Çıkış basamakları x135-137 (boss ölünce) | 16, 32, 48 px yükselen basamaklar 1 tile adımlı, X satır 11-12 | yürüyerek çıkılır |
| Batı koy x1-7 | düz | isteğe bağlı |
| Kambur geçit, dar boru, duvar zıplaması | yok | sağlanır |

## 5. Karşılaşma planı

| # | Düşman | x | Neden (tek ders) |
|---|---|---|---|
| A | R | 16 | Fare: kuyruk dikilir (windup), sonra atılır; tek düşmanla ritim öğren |
| B | P | 36 | Turşu: yaklaşınca şişer; uzaktan 2 mermi ya da geri çekil |
| C1, C2 | P, P | 56, 59 | Patlama komşuyu da vurur: birini Ters C ile ötekinin üstüne savur |
| D1, D2 | R, R | 79, 82 | İki fare art arda: windup'ları ayrı oku, aynı anda gelmezler |
| E1, E2 | J, R | 102, 104 | Sınav: Balçık'ı açık alanda vur, parçaları yapışkan zeminden çek, fare gelirse windup'ı oku |

TOPLAM: 8 düşman (R 4, P 3, J 1) + boss. Aralar (son düşman → sonraki ilk): 16→36 = 20, 36→56 = 20, 59→79 = 20, 82→102 = 20 tile; her aralıkta fener. Antre x105-114 ve kapıya kadar 11 tile düşmansız.
Tehlike TOPLAM: 3 (V x40-42, B x46, V x90-92). Orb: 1 (`o` x2).

## 6. Boss odası

- Ayrı, mühürlü oda: kapı G x115 (satır 10-15). Antre x105-114: fener x108, tabela x100, düşman yok, kapıdan sızan yeşil-mor ışık. Eşiği aşınca kamera geniş açıya (22 × 12.5) geçer.
- Arena: iç 22 × 12 tile (x116-137, satır 4-15), zemin düz (satır 16). İki isteğe bağlı raf: x117-120 ve x129-132, satır 14 (zeminden 32 px, boss 44 px altından geçemez, yani uç duvar işlevi görür).
- Boss `K` x125 satır 15 (kapıdan 10 tile). Faz 2 sarımsak buharı iki yandan 64 px (4 tile) daraltır: x120 ve x133'te durur, raflar gazın içinde kalır, saklanma işe yaramaz.
- Çıkış: `x` basamakları x135-137 boss ölünce katılaşır (1, 2, 3 tile yükseklik), `X` x137 satır 11-12. Kapı da o an açılır.

## 7. Görsel yön, props ve ışıklar

- Arka plan `1.kat.jpg`: mavi-gri tuğla, demir parmaklıklı pencere, raflar-kavanozlar, kemerler, fıçılar. Props `prosp.jpg`: yalnız arka plan katmanında (zeminde engel olarak değil).
- Fener ışığı sıcak sarı, tek ışık kaynağı; Torun etrafı yarıçap 96 px; kapı yeşil-mor. Salon 1: kavanoz rafları; salon 2: fıçı ve turşu fıçısı sıraları; salon 3: iksir tezgâhı, kırık şişeler (arka planda).
- Müzik: x1-30 sakin, düşman yaklaşınca tempo artar, fenerde eski haline döner; antre: tek sürekli nota; kapı kapanınca boss teması.

## 8. Açık sorular

1. 6-8 dk hedefi için 140 × 20 boyutu yeterli mi, yoksa ilk oynayanlar için uzunluk (yürüyüş ~30 s) fazla kısa mı?
2. Üst yürüyüş yolu bilerek yok (koridor ≥6 tile kuralı ile ≤32 px zıplama birlikte yan platformu engelliyor); isteğe bağlı bonus için yan oda (ayrı çatal) istenir mi?
3. Raflar boss'un yürüme yolunu kısıtlıyor (44 px boss altından geçemez); `big_ferment` AI'ına raf "duvar" olarak mı tanımlansın?
4. E karşılaşmasında Balçık + Fare "tek ders" ilkesini zorluyor; Fare yerine ikinci bir Balçık ya da sadece Balçık tercih edilir mi (toplam 7)?
5. Kapı karakteri `G` kabul mi (hub'da `D` kule kapısı)?

# İstenmeyen Miras: Unity Dilimi (Slice 1) Tasarım Kaydı

> Kaynaklar: `design/narrative/story.md` (canon), `design/game-brief.md`, tarayıcı prototipi
> `prototypes/istenmeyen-miras/config.js` + `index.html` (computeStats, resolveDeath, updateEnemies).
> Durum: Slice 1 için uygulanabilir tasarım. Diyalog ve notlar story.md'den kelimesi kelimesine;
> 120 karakteri aşan satırlar iki balona bölünür, kelimeler değişmez.
> Birimler: mesafe px (1 tile = 16 px; Unity'de PPU 16, yani 1 unit = 1 tile), süre saniye, hız px/s.
> Her sayı bir tabloda veya listede; hepsi ScriptableObject alanına taşınır, kodda sabit yazılmaz.

## 1. Overview

Torun, Dede'nin cadının mezarından yürüttüğü beş taşlı muska yüzünden lanetlenmiştir. Köyün
ortasında (Dede'nin tarlasında) yükselen yamuk kuleye tırmanıp muskayı çatı katındaki Uykusuz Cadı'ya
iade etmek zorundadır. Her ölümde muskanın bir taşı çatlar; cadının kusurlu büyüsü (Vasiyet Ruleti)
Torun'a rastgele bir "Zoraki Aile Yadigarı" yapıştırır (buff + debuff + görsel iz) ve Torun kulenin
dibindeki Diriliş Ocağı'nda, Dede'nin semaverinin yanında dirilir. Beşinci taş da kırılırsa Torun
"kulenin kadrolu iskeleti" olur. Yandan görünümlü aksiyon-platformer, mizahi köy masalı tonunda
piksel art. Bu dosya ilk Unity dilimini tanımlar: başlık → açılış → Ocak hub'ı → Kat 1 Kiler + boss
Büyük Fermente → Kat 2 merdiveni ("devamı gelecek"), artı ölüm döngüsünün tamamı.

### 1.1 Kesinleşen kararlar (story.md "Açık kararlar" tablosunu kapatır)

| # | Karar |
|---|---|
| 1 | Kahraman tek kişi: Torun. 5 hak = muskadaki 5 taş. HUD taş gösterir, kafatası değil. Son ölüm = "kadrolu iskelet" Game Over. Önceki ölümler düşülen yerde işaret bırakır: "2. denemede burada düştün". |
| 2 | Miras = cadının kusurlu büyüsü. Her ölümde Vasiyet Ruleti (ad korunur) yadigar dilimleri üzerinde döner, biri yapışır; miraslar üst üste biner. Sonuç önce seeded RNG ile seçilir, çark yalnız animasyon. Dilimler ölüm sebebine bağlı yadigarlara ağırlıklı. Kemik Sunakları kaldırıldı. Run başında bir Dede yadigarı verilir. |
| 3 | Kule = 5 temalı kat (Kiler, Bürokrasi ve Arşiv, Teraryum, Mutfak, Yatak Odası), zikzak tırmanma hissi korunur, her kat kendi boss'uyla biter. Final boss Uykusuz Cadı; muskayı iade etmek kazandırır ve kapanış sahnesini oynatır. |
| 4 | Ton: mizahi köy masalı, piksel art. Hub: kulenin dibinde Diriliş Ocağı; Dede, semaver, her ölümden sonra replik. Ölüm ekranında cadının notları. |
| 5 | Bu dilimde dükkan ve para yok. |

## 2. Core loop

| Döngü | Süre | İçerik |
|---|---|---|
| Mikro | ~30 s | Zıpla / duvardan zıpla, Ters C ile savur, büyü mermisiyle uzaktan temizle, kaygan sirkeden ve düşen şişeden kaç. |
| Mezo | 3-8 dk | Kat bölümlerini geç → boss → merdiven. Ya da öl → not → çark → yeni yadigar → Ocak'ta Dede → kat başından yeni bir oyun tarzıyla tekrar. |
| Makro | run (dilimde 10-25 dk) | 5 taş biter ya da kat temizlenir. Torun "yamalı bohça" olur; her yeni beden hem daha tuhaf hem farklı oynanır. |

Tasarım sorusu (brief'ten): Kaybetmek yeni bir oynama biçimi kazandırıyor mu? Kill condition aynen
geçerli: üç ölümden sonra Torun yalnız "daha zayıf" hissettiriyorsa, "daha tuhaf" değilse tasarım çalışmıyor.

## 3. Player kit (prototip config.js değerleri)

Torun hitbox: 10 × 14 px. Kontroller: A/D yürü · W/Space zıpla (duvara yapışıkken wall jump) ·
sol tık fare yönüne Ters C · sağ tık fare yönüne büyü mermisi · E etkileşim (Dede, kapı) · Tab basılı
yadigar envanteri · Esc sahne atla / duraklat.

| Alan | Değer | Aralık | Not |
|---|---|---|---|
| hpBase | 100 | 20-300 | |
| hpRegen | 1.5 /s | 0-10 | |
| speedBase | 140 px/s | 60-260 | |
| accelGround / accelAir | 1800 / 1100 px/s² | 400-4000 / 200-4000 | |
| gravity | 1100 px/s² | 400-2500 | |
| fallGravMult | 1.6 | 1-3 | düşüş yükselişten hızlı |
| maxFall | 520 px/s | 200-900 | |
| jumpHeight | 66 px | 30-120 | tam basılı |
| jumpCut | 0.45 | 0.1-1 | tuş bırakılınca dikey hız çarpanı |
| coyote / jumpBuffer | 0.10 / 0.12 s | 0-0.3 | |
| wallSlide | 70 px/s | 0-300 | |
| wallJumpUp / wallJumpPush / wallJumpLock | 0.95 × jumpV / 170 px/s / 0.16 s | | |
| invuln | 0.8 s | 0.1-2 | hasar sonrası |
| meleeDmg / meleeRange / meleeArc | 22 / 34 px / ±75° | | Ters C, fare yönü |
| meleeCooldown / meleeKnock | 0.34 s / 230 px/s | | |
| boltDmg / boltSpeed / boltCooldown | 12 / 320 px/s / 0.28 s | | |
| manaMax / manaCost / manaRegen | 100 / 25 / 15 /s | | |
| genDecay | 0.00 | 0-0.3 | yeni varsayılan, bkz. 4.4 |
| statFloor | 0.35 | 0.1-1 | Adalet Kuralı: can/hasar/hız çarpanı tabanı |
| jumpFloor | 0.6 | 0.3-1 | Adalet Kuralı: jumpEff tabanı |

Stat hesabı (prototipteki computeStats ile aynı): `m = {hp,dmg,spd,jump,grav,mana,regen} = 1`;
her yadigarın `mod(m)` çarpanları uygulanır; `d = (1-genDecay)^(deaths)`; `m.hp,m.dmg,m.spd *= d`;
sonra `max(…, statFloor)`; `jumpEff = max(m.jump / m.grav, jumpFloor)`;
`jumpV = sqrt(2 · gravity · m.grav · jumpHeight · jumpEff)`. Geçici efektler (fare, yapışkan zemin)
de aynı tabanlardan geçer. Double jump kalıntısı bu dilimde yok.

**Küreler:** küçük düşman ölünce seeded RNG ile düşürür. heal orb: %30, +15 can. mana orb: %30, +25 mana.
Boss faz geçişinde 2 heal + 2 mana orb. Kürenin ömrü 12 s, toplama yarıçapı 10 px.

## 4. Death & resurrection

### 4.1 Çözümleme sırası (kesin)

1. Can ≤ 0: oyun durur (hitstop 0.25 s). `cause` (DeathCause), `floorId`, ölüm konumu kaydedilir.
2. `deathCount += 1`, `stones = 5 - deathCount`. Ölüm işareti konumda kalıcı olarak yaratılır.
3. `stones == 0` → Game Over: cadının "Son ölüm" notu, iskelet ekranı, "Yeniden başla" (yeni seed değil, `seed+run`). Bitti.
4. Cadının notu ekranı (4.3 seçim kuralı). Taş çatlama animasyonu (0.8 s). Tıkla / 2.5 s.
5. Vasiyet Ruleti: dilimler kurulur (4.2), sonuç RNG ile seçilir, çark `wheelSpin` süresince döner ve seçilen dilimde durur. Kart: ad, buff, debuff, tooltip, "Yeni miras eklendiğinde" notu.
6. Yadigar listeye eklenir, stat yeniden hesaplanır (tabanlar uygulanır), görsel iz sprite katmanı açılır.
7. Sahne Diriliş Ocağı'na geçer. Can ve mana dolu. Dede replikleri (4.3).
8. Kule kapısı (E) Torun'u ulaşılan en yüksek katın başına götürür. Kat düşmanları ve boss sıfırlanır; ölüm işaretleri kalır.

Rulet asla Game Over tetiklemez; Game Over yalnız 3. adımda olur (Adalet Kuralı). Hiçbir yadigar ölüm
şartı taşımaz (prototipteki Çatlak Omurga / Çürüyen İlik tipi kurallar kaldırıldı).

### 4.2 Çark dilimleri

| Alan | Değer | Not |
|---|---|---|
| wheelSliceCount | 6 | `min(6, sahip olunmayan yadigar sayısı)` |
| linkedWeight | 3 | ölüm sebebine bağlı yadigarın ağırlığı |
| unlinkedWeight | 1 | |
| wheelSpin | 3.6 s | ease-out |
| wheelTurns | 4 | tam tur + seçilen dilim |
| wheelJitter | ±0.3 dilim | iğne dilim ortasına tam oturmaz |

Algoritma: aday havuz = sahip olunmayan 9'dan kalanlar. Ağırlığa göre iadesiz 6 dilim çekilir. Sonuç,
dilimler içinden aynı ağırlıklarla seçilir. Bağlı yadigar sayısı 0 ise hepsi eşit. Örnek: Bite ile ölüm,
Dedenin İnadı sahipliği → havuz 8; bağlılar Yapışkan Dil, Parlayan Gözler, Titreme (3×3=9), diğer 5 (5×1)
→ dilimde kalırsa bağlı bir yadigarın seçilme olasılığı yaklaşık 9/14 ≈ %64. Havuz boşalırsa (dilimde
olmaz: en fazla 4 çark) çark atlanır. Animasyon tıklamayla 0.5 s'ye hızlanır; sonuç değişmez.

**Stacking:** yadigarlar birikir, tekrar yok. Çarpanlar çarpımsal; tabanlar en sonda. Aynı kaynağa iki
yadigar etki ederse (ör. küre itme + küre çekme) toplam vektör uygulanır (4.4 etkileşimler).

### 4.3 Not ve replik seçimi

**Cadı notu** (ilk eşleşen): stones==0 → "Son ölüm" · stones==1 → "Son hakka kalınca" · deathCount==1
→ "İlk ölüm" · seeded %25 → "Dede göndermesi" · aksi → kat notu (Kat 1: Kiler). Çark kartında her zaman
"Yeni miras eklendiğinde" notu.

**Dede** (Ocak'ta, sırayla, her balon 120 karakterle bölünür):
1. stones==1 → "Son hakka" diyaloğu (Dede/Torun/Dede). Aksi halde, o kattaki ilk ölümse → kat diyaloğu (Kat 1: Turşu Golemi diyaloğu).
2. Yeni yadigarın Dede repliği (bölüm 5).
3. Çarktan gelen yadigar sayısı ≥ 3 ve bu run'da gösterilmediyse → "3 veya daha fazla miras" repliği (4. ve 5. deneme).

Atlama: E sonraki balon, Esc hepsini geçer. Replik görülürken Torun yürüyebilir.

### 4.4 Adalet Kuralı ve genDecay

- `statFloor 0.35` (can, hasar, hız) ve `jumpFloor 0.6` her stat hesabında ve her geçici efektte uygulanır.
- Wall jump hiçbir yadigarla kapanmaz; Kat 1'deki her zorunlu yükseklik `jumpFloor`'daki zıplama + wall jump ile geçilir.
- `genDecay` 0: aynı Torun dirildiği için ölüm başına sabit zayıflama yok; bedel yadigar debufflarıdır. Knob korunur.

## 5. Heirlooms (Zoraki Aile Yadigarları)

DeathCause enum: `Poison` (zehir bulutu, sarımsak buharı) · `Explosion` (Patlayan Turşu) · `Bite`
(İksirli Fare) · `Sticky` (Reçel Balçığı ve parçaları) · `Crush` (düşen şişe, boss ezmesi) · `Splash`
(fırlatılan sirke). Görsel izler 16×24 Torun sprite'ına ayrı katman olarak eklenir (birkaç piksel).

| id | Ad | Buff (yeni oynanış) | Debuff | Bağlı sebepler | Görsel iz |
|---|---|---|---|---|---|
| `sirkeli_kan` | Sirkeli Kan (Sarımsak Kokusu) | Poison hasarı 0; zehir bulutunun ve buharın içinden geçilir. İçindeyken Ters C +%30 hasar. | Küreler Torun'dan 30 px/s ile uzaklaşır (koku iter). | Poison, Splash | Başın üstünde 3 piksellik yeşil koku dalgası |
| `yapiskan_dil` | Yapışkan Dil | Büyü mermisi yerine dil: 112 px, 10 mana. Duvara/tavana değerse Torun 300 px/s ile oraya çekilir; küçük düşmana değerse düşman Torun'a çekilir (4 hasar). | Uzak menzilli hasar yok (dil 4 hasar); dil 0.5 s cooldown. | Sticky, Bite | Ağız kenarından sarkan 2 pembe piksel |
| `burokratik_sabir` | Bürokratik Sabır | 1.0 s hareketsiz durunca "mühür" dolar: sonraki Ters C ×2.5 hasar, zırha ×2. | Duraktan kalkışta 0.15 s gecikme; accelGround ×0.6. | Crush, Sticky | Yanakta kırmızı mühür izi (2×2) |
| `alevli_nefes` | Mide Yanması (Alevli Nefes) | Büyü mermisi 48 px alev konisine döner (±25°, 0.3 s, 18 hasar), yapışkan zemini ve sirke birikintisini yakıp siler. | Her 8 s istemsiz hıçkırık: 0.2 s öne alev, Torun durur, −10 mana. | Poison, Explosion | Ağızdan çıkan turuncu kıvılcım pikseli |
| `dedenin_inadi` | Dedenin İnadı (İksir İçmeme) | Can < %10 iken hasar ×1.6. | Heal küresi alınamaz (üstünden geçer). | Crush | Dedenin kasketi (başta 5 piksel kahverengi) |
| `parlayan_gozler` | Parlayan Gözler | Işık yarıçapı ×2 (96 → 192 px); şişe gölgesi 0.4 s erken; düşman can çubukları görünür. | Düşman görüş menzili ×1.5; fareler hiç boşta kalmaz, hep saldırır. | Bite, Explosion | Gözlerde 1 piksel sarı parıltı + hafif hale |
| `kambur` | Eğik Duruş / Kambur | Hitbox 10×10; 12 px yüksek "kambur geçitlerinden" geçilir. Yukarıdan gelen hasar ×0.3 (şişe sekip düşer). | jumpHeight ×0.8 (tabana tabi). | Crush, Splash | Sırtta 3 piksellik tümsek |
| `altin_miknatisi` | Altın Mıknatısı (Ganimet Çekme) | Heal/mana küreleri 96 px içinden 180 px/s ile çekilir; küre düşme şansı %30 → %45. | Düşman mermileri (sirke, cam) Torun'a 25°/s döner (hafif güdümlü). | Explosion, Splash | Cepte 2 piksel sarı ışıltı |
| `titreme` | Aşırı Hız / Titreme (Kahve Etkisi) | speed ×1.25, meleeCooldown ×0.7. | Nişan sapması ±12° (Ters C ve mermi); 1.5 s boşta kalınca istemsiz 24 px zıplama. | Bite, Poison | Sprite kenarında 1 piksel titreşen çizgi |

Etkileşimler: Sirkeli Kan + Altın Mıknatısı → net çekim 150 px/s. Dedenin İnadı + Altın Mıknatısı →
heal küreleri çekilir ama alınamaz (yanından akar). Yapışkan Dil + Alevli Nefes → sağ tık dil, alev
konisi Q tuşuna geçer (manaCost 25). Q yalnız bu kombinasyonda etkin.

| id | Dede repliği (story.md) | Tooltip (≤90) |
|---|---|---|
| `sirkeli_kan` | "Öf be oğlum, sarımsak kokusundan semaverin ateşi sönecek! İki adım ötede dur da çayımın tadı kaçmasın." | Zehir işlemez, bulutta daha sert vurursun. Ama küreler kokundan kaçar. |
| `yapiskan_dil` | "Sakın o dille benim şekerliğe uzanayım deme! Zaten kurbağa gibi bakıyorsun, sinirlerim bozuluyor." | Sağ tık dil: duvara yapışıp çekil ya da düşmanı çek. Büyün yok. |
| `burokratik_sabir` | "Adım atmadan önce niye dilekçe yazar gibi bekliyorsun evladım? Hızlan biraz, devlet memuru mu oldun başımıza!" | 1 sn dur, mühürle: sonraki vuruş 2.5 kat. Harekete geç kalkarsın. |
| `alevli_nefes` | "Ağzından kıvılcım çıkıyor aslanım, gel şu semaverin altını bir üfle de közler canlansın. Bari bir işe yarasın." | Büyün alev konisi, reçel ve sirkeyi yakar. 8 sn'de bir hıçkırırsın. |
| `dedenin_inadi` | "Hah, işte benim kanım! İksirmiş, şurupmuş boş işler... Bizim sülalede doktora gideni ayıplarlar." | Canın %10 altındayken çok sert vurursun. Can küresi almazsın. |
| `parlayan_gozler` | "Maşallah traktör farı gibi parlıyorsun; akşam köyde elektrikler kesilirse seni bahçeye dikeriz." | Karanlıkta iki kat görürsün, tuzakları erken fark edersin. Herkes de seni. |
| `kambur` | "Şimdiden belin bükülmüş evladım, senin yaşında ben sırtımda iki çuval buğdayla bayır çıkardım. Gençlik bitmiş." | Alçak geçitlerden geçer, tepeden gelene dayanırsın. Daha az zıplarsın. |
| `altin_miknatisi` | "Bak cebin şıngırdamaya başlamış, yukarıda hazine bulursan yarısı benim. Fikir babası benim sonuçta." | Küreler sana koşar ve daha sık düşer. Düşman mermileri de sana kayar. |
| `titreme` | "Yerinde duramıyorsun oğlum, başım döndü! Çay içsen bu kadar çarpıntı yapmazdı, ne içirdiler sana yukarıda?" | Hızlı koşar, hızlı vurursun. Elin titrer, durunca zıplarsın. |

Başlangıç yadigarı: `startingHeirlooms = [dedenin_inadi]` (dilimde sabit, onboarding tekrarlanabilir
olsun diye). Kart ilk dakikada açılır, tek tuşla kabul edilir, Dede repliği Ocak'ta oynar.

## 6. Hub: Diriliş Ocağı

Tek ekran (40×12 tile), kamera sabit. Sol: köy ve tarla arka planı; orta: Dede kamp sandalyesinde,
semaver, ocak (diriliş noktası, mor köz efekti); sağ: kule kapısı (E). Dede'ye E ile tekrar
konuşulursa son yadigar repliği tekrar oynar. Ölüm sayısı arttıkça arka plandaki kule silüetinde
çatlak taş sayısı görünür (HUD ile aynı veri). İlk girişte Dede'nin açılış sahnesinin son repliği
("Vay be, tam da tarlanın ortasına dikti kuleyi...") burada oynar.

## 7. Floor 1: Kiler ve İksir Deposu

### 7.1 Yerleşim (60 × 30 tile, zikzak)

| Bölüm | Tile alanı (x, y; y aşağı) | Yön | İçerik | Geçiş |
|---|---|---|---|---|
| A: Kavanoz Rafları | x 0-59, y 22-29 | sol → sağ | Zıplama dersi (0-15), ilk Patlayan Turşu x≈22, 2 sabit sirke birikintisi, 1 küflü şişe rafı, 2 fare | Sağda duvar şaftı (x 54-59, y 14-29) wall jump ile |
| B: Turşu Mahzeni | x 0-59, y 14-21 | sağ → sol | Reçel Balçığı ×2, Turşu ×2, fare ×2, şişe rafı ×2, 1 kambur geçidi (gizli küre zulası) | Solda kırık raf merdiveni (x 0-5, y 6-21) |
| C: İksir Tezgâhı | x 0-39, y 6-13 | sol → sağ | En karanlık bölüm, Turşu ×2, Balçık ×1, fare ×3, şişe rafı ×3, kat feneri (görsel kontrol noktası değil) | Kavanoz kapısı, boss arenasına |
| Boss arenası | x 40-59, y 0-13 (320×224 px) | | Düz zemin + 2 yükseltilmiş raf (y 9), duvarlar wall-jump'lanabilir | Boss ölünce sağ üstte merdiven (x 56-59, y 1-4) |

Pencerelerden dış dünya (tarla, köy) alçalarak görünür. Hedef süreler: ilk tehlike (Turşu) 30-60 s,
A bölümü 1.5 dk, kat + boss yeni oyuncu için 6-9 dk, ilk ölüm ~2 dk (A sonu / B başı).

### 7.2 Küçük düşmanlar

| Alan | Patlayan Turşu `pickle_bomber` | İksirli Fare `potion_rat` | Reçel Balçığı `jam_slime` | Reçel Parçası `jam_blob` |
|---|---|---|---|---|
| hp | 20 | 12 | 50 | 15 |
| boyut px | 10×14 | 12×6 | 16×12 | 8×6 |
| devriye / takip hızı | 40 / 110 | 60 / 170 | 25 (zıplama) | 40 |
| görüş (yatay / dikey) | 160 / 48 | 200 / 48 | 120 / 64 | 120 / 64 |
| hasar | 22 patlama | 8 ısırık + mikro efekt | 12 temas | 6 temas |
| knockback (x / y) | 260 / -180 | 150 / -100 | 200 / -140 | 120 / -80 |
| ölüm sebebi | Explosion | Bite | Sticky | Sticky |

**Patlayan Turşu** state machine:
`Patrol` (ev noktasından ±48 px, uçta ya da duvarda döner) → görünce `Chase` (110 px/s) → mesafe ≤ 28 px
→ `Fuse` 0.6 s (şişer, 3 kez yanıp söner, durur) → `Explode` (yarıçap 40 px, 22 hasar, 1.0 s sonra
48 px'lik sirke birikintisi 6 s). Fuse'da Ters C yerse geri savrulur ve indiği yerde patlar.
Fuse'dan önce oyuncu öldürürse patlamaz, sadece birikinti bırakır. Karşı hamle: 2 mermiyle uzaktan
öldür ya da fuse'da savurup başka düşmanların yanına at (patlama düşmanlara da 22 vurur).

**İksirli Fare**: `Scurry` (60 px/s, 0.8-1.6 s'de bir seeded yön) → görünce `Windup` 0.25 s (kuyruk
diker) → `Dash` 260 px/s, 0.35 s → temas: ısırık + `Retreat` 0.8 s (120 px/s geri) → `Cooldown` 1.2 s →
`Windup`. Mikro efekt 3 s, seeded eşit olasılık: hızlanma speed ×1.3 · yavaşlama speed ×0.7 ·
küçülme ölçek 0.6, hasar ×0.7, hitbox 6×9. Efektler üst üste binmez, yenisi eskisini yeniler. Karşı
hamle: windup'ı gör, Ters C tek vuruşta öldürür (22 > 12), geniş yay dash'i karşılar.

**Reçel Balçığı**: `Idle` → görünce `Hop` her 1.6 s'de oyuncuya doğru 60 px yatay / 30 px yukarı zıplar.
Temasta 12 hasar. Ölüm: iki `jam_blob` (±80 px/s yana fırlar) ve 64 px'lik yapışkan zemin 8 s:
speed ×0.5, jump ×0.7 (tabanlara tabi). Parçalar bölünmez, yürüyerek takip eder. Karşı hamle: hop
havadayken mermi; dar koridorda değil açık alanda öldür, parçaları yapışkanın dışına çek.

### 7.3 Çevre tehlikeleri

| Tehlike | Değerler | Sebep |
|---|---|---|
| Sirke birikintisi (sabit ya da dinamik) | Hasar yok. Zeminde accelGround ×0.25, durma ×0.15, hız tavanı ×1.15. Dinamik ömür 6 s. Görsel: parlak yeşil-sarı şerit. | (ölüm yok) |
| Küflü şişe rafı | Oyuncu 160 px yatay içindeyken seeded 4-7 s'de bir şişe düşürür. Telegraf: raf sallanır + yerde gölge 0.7 s. Çarpma 15 hasar (Crush), sonra zehir bulutu yarıçap 32 px, 3 s, 0.5 s'de bir 5 hasar (Poison). Tek seferde raf başına 1 şişe. | Crush / Poison |
| Loş kiler | Torun çevresi ışık yarıçapı 96 px; dışarısı %15 parlaklık. Fenerler 64 px. Telegraflar (gölge, turşu yanıp sönmesi, boss işaretleri) karanlığın üstünde çizilir. | (ölüm yok) |

### 7.4 Boss: Büyük Fermente (Turşu Golemi) `big_ferment`

| Alan | Değer |
|---|---|
| hp | 600 |
| boyut | 40 × 48 px (2.5 × 3 tile) |
| Kavanoz zırhı | 180 zırh puanı. Zırh varken her vuruş zırhtan tam hasar düşer, boss hp'sine ×0.2 geçer. Mermi zırha ×0.5. |
| Zırh kırılınca | 2.0 s sendeleme (hiç saldırmaz), sonra hasar ×1.0. Zırh geri gelmez. |
| Temas hasarı | 10 (Crush) |
| Yürüme | 30 px/s, oyuncuya doğru |

| Saldırı | Faz | Telegraf | Etki | Cooldown |
|---|---|---|---|---|
| Sirke Fırlatma | 1, 2 | 0.6 s kol kalkar | 3 sirke topu yay çizerek, oyuncu x'ine ±40 px dağılım, her biri 12 hasar (Splash), düştüğü yerde 32 px birikinti 6 s | 3.5 s |
| Kavanoz Ezme | 1, 2 | 0.8 s havaya zıplar, yerde gölge oyuncu x'ini izler (son 0.3 s kilitli) | İnişte 48 px yarıçap 25 hasar (Crush) + iki yana 140 px/s zemin dalgası, 10 hasar, 12 px yüksek (zıplanır) | 6.0 s |
| Kapak Açma (faz geçişi) | 1 → 2 | hp ≤ 300: 1.5 s hasar almaz, kapak açılır | 2 heal + 2 mana küre saçar | bir kez |
| Sarımsak Buharı | 2 | sürekli | Arena iki yandan 64'er px daralır (3 s'de); buhar içinde 12 hasar/s (Poison). Arena 320 → 192 px. | kalıcı |
| Sarımsak Püskürtme | 2 | 0.9 s kapak titrer, koni yönü işaretlenir | 96 px koni ±30°, 18 hasar (Poison) | 5.0 s |

Faz 2'de tüm cooldownlar ×0.8. Saldırı seçimi: ikisi de hazırsa seeded eşit. Hedef dövüş süresi
60-90 s; ölçüm: Ters C ~65 DPS, zırh ~9 vuruş, isabet payı %35 → hp kısmı ~30 s.
Ölüm: kavanoz çatlar, turşu suyu akar; 1.5 s sonra merdiven açılır.

**Boss odası kuralı (karar 2026-12-05, tüm katlar için):** Her katın boss odası ayrıdır.
Oyuncunun gövdesi kapı aralığının tamamen içine geçince kapı kapanır (katı olur) ve boss
ölene kadar açılmaz; boss ölünce kapı ve çıkış açılır, oyuncu sonraki kata (ya da dilim
sonuna) geçer. Ölüm çarka gider ve kat yeniden kurulur, yani kapı kilitli başlamaz. Kapı
aralığı `FloorDefinition.bossDoor` (tile) verisidir. Kamera normal odalarda yakındır
(~10 tile yüksekliğinde, karakterler büyük görünür); boss odasına girince tüm arenayı
gösteren geniş açıya geçer (~12.5 tile). Çarpışma kutuları ve harita bu kameradan etkilenmez.
Not: yeni Kiler haritasında arena iç genişliği 288 px, gaz fazında 160 px'e daralır
(yukarıdaki 320 → 192 değerleri duvarlar dahil eski ölçüdür), bkz. `design/levels/kat-1-kiler.md`.

### 7.5 Dilim sonu

Merdivene E: "Kat 2: Lanet Bürokrasi ve Arşiv — devamı gelecek" ekranı, kalan taş ve toplanan
yadigarlarla özet, "Başlığa dön". Kapanış sahnesi bu dilimde oynamaz.

## 8. Floors 2-5 (later)

- **Kat 2, Bürokrasi ve Arşiv (later):** Uçan Dosya (kağıt kesiği, kısa kanama), Mürekkep Kalemi (görüşü karartan mürekkep), Zımba Böceği (1 s yerinde kilit). Sıra Şeritleri + tavan mühürleri, devrilen raflar, evrak rüzgârı. Boss Mühürdar: hasar almaz kalkan, köşedeki "Sıra Numarası" butonlarıyla düşer, tepeden dev mühürler.
- **Kat 3, Teraryum (later):** Depresif Kurbağa (kaygan gözyaşı birikintisi), Bacaklı Saksı (diken, toprağa gömülür), Küskün Süpürge (tuzaklara iter). Yosunlu zemin, etobur sarmaşık, polen çiçekleri. Boss Prenses Bekleyen: dille çekip "öpücük", su birikintisinden şok dalgası.
- **Kat 4, Mutfak (later):** Uçan Oklava (sert geri itme), Alevli Acı Biber (4 s alev havuzu), Tencere Kapağı (önden sektirir). Alev ızgaraları, buhar boruları, doğrama satırları. Boss Fokurdayan Baba: şok dalgası zıplaması, kırmızı/yeşil malzeme yağmuru, düşük canda kaynar çorba zemini.
- **Kat 5, Yatak Odası (later):** Uçan Yastık (boşluğa iter), Canlı Ev Terliği (bumerang), Uykulu Hayalet (esneme dalgası, yavaşlatır). Değişen yerçekimi, rüya sisi illüzyonları, çalar saat (düşmanlar 5 s hızlı). Final boss Uykusuz Cadı: faz 1 mahmur geniş saldırılar; yarıda kahve, faz 2 hızlanma, yerçekimi değişimi, Torun'un yadigarlarına göre örüntü. Muskayı iade etmek kazandırır, kapanış sahnesi oynar.

Yeni DeathCause değerleri (Bleed, Ink, Pin, Knockout, Burn, Gravity…) bu katlarla eklenir ve
yadigarların `linkedCauses` listeleri genişler.

## 9. Sahneler ve HUD

- **Başlık:** oyun adı, "Başla", "Ses", "Çıkış". Seed menüde gösterilmez, debug'da girilir.
- **Açılış:** story.md "Açılış sahnesi" 10-12 metin paneli (arka plan görseli + konuşma balonu), satırlar aynen. E sonraki, Esc tüm sahneyi atlar. Son replik Ocak'ta oynar. Ardından başlangıç yadigarı kartı.
- **HUD:** sol üst 5 muska taşı (sağlam / çatlak sprite'ı), can ve mana çubuğu, yadigar ikonları satırı; Tab basılıyken envanter, hover'da tooltip. Kat adı girişte 2 s banner.
- **Ölüm işareti:** küçük çatlak taş + yazı "N. denemede burada düştün", 48 px içinde görünür.
- **Game Over:** Torun iskelet sprite'ı süpürgeyle, cadının son notu, "Yeniden başla" / "Başlık".

## 10. Unity data model (ScriptableObjects)

Her görsel alan `Sprite` ya da `AnimationClip` referansıdır; kullanıcı kendi çizimini kod değişmeden
takar. Boş referans = placeholder sprite.

| SO | Alanlar |
|---|---|
| `PlayerTuning` | Bölüm 3 tablosundaki her alan; `hitboxSize`, `invuln`, `orbPickupRadius`; görsel: `idleClip, runClip, jumpClip, fallClip, wallSlideClip, meleeClip, castClip, hurtClip, deathClip, skeletonSprite` |
| `RunRules` | `maxStones 5, genDecay, statFloor, jumpFloor, seed, startingHeirlooms[], healOrbChance 0.30, healOrbAmount 15, manaOrbChance 0.30, manaOrbAmount 25, orbLifetime 12, dedeRefNoteChance 0.25, stackLineThreshold 3, deathMarkerShowRadius 48`; görsel: `stoneIntactSprite, stoneCrackedSprite, stoneCrackClip, deathMarkerSprite, healOrbSprite, manaOrbSprite` |
| `WheelTuning` | `sliceCount 6, linkedWeight 3, unlinkedWeight 1, spinDuration 3.6, turns 4, jitter 0.3, fastForwardDuration 0.5`; görsel: `wheelSprite, pointerSprite, sliceColors[]`, ses `tickClip` |
| `HeirloomDefinition` | `id, displayName, buffText, debuffText, tooltip (≤90), linkedCauses[] (DeathCause), modifiers (hp, dmg, spd, jump, grav, mana, regen, meleeCooldown, accelGround), behaviourFlags (enum: PoisonImmune, TongueBolt, StillCharge, FlameCone, LowHpRage, NoHealPickup, WideLight, Hunch, OrbMagnet, Tremor…), params (sayısal alanlar: oranlar, süreler, menziller bölüm 5'teki gibi), dedeBark (DialogueLine), unique`; görsel: `iconSprite, markOverlaySprite, markOverlayClip, cardArt` |
| `EnemyDefinition` | `id, displayName, hp, size, patrolSpeed, chaseSpeed, sightX, sightY, damage, knockback, deathCause, states[] (StateTiming: name, duration, speed, range), onDeath (SpawnEnemy id+count, Hazard id+size+lifetime, orb drop), microEffects[]`; görsel: `idle/move/windup/attack/hurt/deathClip, telegraphSprite` |
| `BossDefinition` | `EnemyDefinition` alanları + `armor 180, armorDamageTaken 0.2, armorBoltMult 0.5, staggerDuration 2.0, phaseThreshold 0.5, phase2CooldownMult 0.8, transitionInvuln 1.5, attacks[] (AttackDefinition)`; görsel: `armoredClip, brokenClip, lidOpenClip, defeatClip` |
| `AttackDefinition` | `id, phases[], telegraph, damage, cooldown, radius/coneAngle/range, projectileCount, spread, projectileSpeed, hazardSpawn, deathCause`; görsel: `telegraphSprite, attackClip, projectileSprite, vfxClip` |
| `HazardDefinition` | `id, damage, tickInterval, radius/size, lifetime, accelMult, decelMult, speedCapMult, speedMult, jumpMult, triggerRange, intervalMin, intervalMax, telegraph, deathCause`; görsel: `sprite, telegraphSprite, activeClip` |
| `FloorDefinition` | `floorIndex, displayName, sizeTiles (60×30), sceneRef/tilemapPrefab, sections[] (rect, direction, spawns), bossArena rect, bossDefinition, lightRadius 96, ambientBrightness 0.15, lanternRadius 64, witchNote (DialogueLine), dedeDialogue (DialogueSet), sliceEnd bool`; görsel: `backgroundSprite, windowBackdropSprite, bannerSprite` |
| `DialogueSet` | `id, lines[] (DialogueLine: speaker enum Dede/Torun/Cadı/Anlatıcı, text ≤120 / bölünmüş, stageDirection, portraitSprite, panelArt Sprite)`; setler: `opening, floorDeath[1..5], lastStone, stackLine, closing` |
| `WitchNotes` | `firstDeath, floorNotes[5], newHeirloom, dedeRef, lastStone, gameOver` (DialogueLine); görsel: `noteBackgroundSprite, sealSprite` |
| `MicroEffectDefinition` | `id, duration 3, speedMult, scale, damageMult, hitboxSize`; görsel: `iconSprite, tintColor` |

`DeathCause` enum: `Poison, Explosion, Bite, Sticky, Crush, Splash` (dilimde). Tüm RNG tek
`SeededRandom` servisinden (seed `RunRules.seed`), `UnityEngine.Random` kullanılmaz.

## 11. Acceptance criteria (Slice 1)

**Fonksiyonel (otomatik test edilebilir):**
1. Aynı seed ve aynı ölüm sebebi dizisiyle çark her seferinde aynı yadigarları verir.
2. Çark sonucu animasyon başlamadan belirlenir; animasyon hızlandırılsa da sonuç değişmez; iğne seçilen dilimde durur.
3. Dilim sayısı `min(6, kalan)`; sahip olunan yadigar dilime girmez; bağlı yadigar 10.000 simülasyonda beklenen oranın ±2 puanı içinde seçilir.
4. Her yadigar kombinasyonunda (2^9 alt küme) can/hasar/hız çarpanı ≥ 0.35 ve jumpEff ≥ 0.6.
5. 5. ölüm Game Over'a gider ve "Son ölüm" notunu gösterir; 1-4. ölümler asla Game Over olmaz.
6. Not seçimi 4.3'teki önceliğe uyar (ilk ölüm, son hak, %25 Dede, kat notu).
7. Dede sırası: son hak > kat diyaloğu (katta ilk ölüm) > yadigar repliği > yığın repliği (çarktan ≥3, run'da bir kez).
8. Ölüm işaretleri doğru deneme numarasıyla düşülen yerde kalır, kat sıfırlansa da silinmez.
9. Dedenin İnadı varken heal küresi alınamaz; can < %10'da hasar ×1.6 uygulanır.
10. Her düşman ve boss değeri SO'dan okunur; değer değiştirip oynatınca davranış değişir (kodda sabit yok).
11. Bir sprite referansı değiştirildiğinde kod derlenmeden yeni görsel görünür.

**Deneyimsel (playtest, en az 5 yeni oyuncu):**
12. İlk tehlike 30-60. saniyede, ilk ölüm 1.5-3. dakikada (medyan ~2 dk).
13. Oyuncuların çoğu ikinci yadigardan sonra "nasıl oynadığım değişti" der (kill condition'ın tersi).
14. Hiçbir ölüm "görmedim" diye anlatılmaz: her tehlikenin telegrafı karanlıkta okunur.
15. Boss dövüşü 60-90 s sürer; oyuncular zırh mekaniğini ikinci denemede anlar.
16. Dede ve cadı replikleri gülümsetir; Esc ile atlama oranı ilk 3 ölümde %50'nin altında.

**Kanıt:** UI ve görsel her ekran için `production/qa/evidence/` altında saklanan ekran görüntüsü.

## 12. Out of scope (bu dilim)

- Kat 2-5 içerikleri, Mühürdar ve sonrası boss'lar, Uykusuz Cadı, kapanış sahnesinin oynanması.
- Dükkan, para, satıcılar (Altın Mıknatısı yalnız küre çeker).
- Kemik Sunakları, seçmeli lanetler, prototipin 6 kemik laneti ve ek debuff havuzu.
- Double jump kalıntısı, kat ortası kontrol noktası.
- Run'lar arası kalıcı ilerleme, kayıt/yükleme (run tek oturum).
- Lokalizasyon (metinler SO'da, sonra eklenir), gamepad yeniden atama, erişilebilirlik ayarları menüsü.
- Final art ve ses: placeholder; referans alanları hazır.

# Test Cases: Kat 1 "Kiler ve İksir Deposu" (revize harita)

Kaynak: `production/levels/kat-1-kiler/layout.md` (§4 harita, §4.1 kanıt tablosu, §5 karşılaşmalar), `design/unity-slice.md` §3, §7. Kapsam: yalnız Kat 1. Komşu alanlar: Hub (Diriliş Ocağı) ve Kat 2 için `design/levels` belgesi YOK; bunlarla ilgili geçiş davranışları UNRESOLVED işaretlidir.

Karar özeti (kullanıcı onaylı): B→C ikinci 2 tile wall-jump şaftı; A şaftı 2 tile; wall-jump itmesi SABİT 170 px/s (hız çarpanı yok); boss collider 44 px (görsel 48); raflar satır 9; düşme hasarı YOK; kamera ~22×12.5 tile + tile-üstü rim ışığı. Dodge roll (Sol Shift, 64 px / 0.22 s, havada zıplama başına 1, i-frame) uygulandı: ZORUNLU yollar roll'a bağlı olmamalı.

Test altyapısı: EditMode testleri `Assets/_Project/Tests/EditMode/Gameplay/` (örn. `TileWorldTests.cs`, `RollCollisionTests.cs`). Etiketler: **[AUTO]** = EditMode, metin haritası + `TileWorld` çarpışması; **[PLAY]** = oynanış testi (kanıt: `production/qa/evidence/`); **[BOTH]** = otomatik kısım + oynanış doğrulaması.

## 0. Sabitler (testlerde veri olarak okunur, koda gömülmez)

| Sembol | Değer | Kaynak |
|---|---|---|
| Karo | 16 px | harita |
| Torun gövde | 10×14 px | doc §3 |
| Kambur gövde | 10×10 px, 12 px tünel | doc |
| jumpHeight en kötü | 66 × 0.6 = ~40 px (jumpEff tabanı 0.6) | doc §3 |
| Yatay hız en kötü | 140 × 0.35 = 49 px/s | doc §3 (statFloor 0.35) |
| Wall jump | dikey 0.95·jumpV, itme 170 px/s sabit, kilit 0.16 s | doc §3 + Player.cs |
| Roll | 64 px / 0.22 s, bekleme 0.55 s, havada 1 | bildirilen; hız ölçeği taban 0.7 (≥ ~45 px) |
| Yapışkan zemin | hız ×0.5, zıplama ×0.7, tabanlara tabi | doc §7.2 |
| Boss collider | 44 px yüksek, 40 px geniş | karar (3) |

## 1. Otomatik: harita bütünlüğü (EditMode)

| ID | Test | Beklenen | Etiket |
|---|---|---|---|
| MAP-01 | `Kiler` 30 satır, her satır tam 60 karakter | geçer | AUTO |
| MAP-02 | Yalnız izinli karakterler (`#.nxXPRJVBLKow@`); geçersiz karakter yok | geçer | AUTO |
| MAP-03 | Sayımlar: `@`=1, `K`=1; A: P=1 R=2 B=1 V=2; B: P=2 J=2 R=2 B=2 `n`=8 `oo`=2; C: P=2 J=1 R=3 B=3; L=5 | eşit (doc §7.1 + 1 fazla fener, layout §0) | AUTO |
| MAP-04 | Dış çerçeve tam katı (satır 0, satır 29, sütun 0 ve 59 hariç `x`/`X` bölgeleri) | geçer | AUTO |
| MAP-05 | `B` rafları yalnız üstü katı olan hücrede (tavana asılı) | geçer | AUTO |
| MAP-06 | Her `P/R/J/V/K/@` hücresinin altı katı (zemin) | geçer | AUTO |
| MAP-07 | `x` hücreleri başlangıçta katı DEĞİL, `SolidAfterBoss` durumunda katı | iki durumda doğru | AUTO |
| MAP-08 | `x` kümesi bir merdiven olarak sürekli: üst yüzler 176→144→112→96 (adım ≤32 px) ve `X` bölgesine (x56-58, satır 1-5) ulaşır | geçer | AUTO |
| MAP-09 | `n` kirişi: üst 4 px katı, altı 12 px geçit; `oo` yalnız geçidin içinde | geçer | AUTO |
| MAP-10 | Şaft iç genişliği: A x56-57 ve B→C x1-2 tam 2 tile (32 px) | geçer | AUTO |
| MAP-11 | Boş sol kenar/sağ kenar kaçış açıklığı yok (dışarı çıkış mümkün değil) | geçer | AUTO |

## 2. Otomatik: erişilebilirlik (ana test kaçak: zorunlu yol roll'suz)

Yöntem: `TileWorld` çarpışması + sembolik oyuncu grafı (gövde, kafa boşluğu, tavan çarpması dahil). Düğümler: duran konumlar; kenarlar: yürü / zıpla (yükseklik h ≤ 40) / duvar sıçraması / düş. Yatay menzil v ≤ 49 px/s. İki mod koşturulur: (a) roll KAPALI (zorunlu yol), (b) roll AÇIK (yalnız opsiyonel kısayol raporu).

| ID | Test | Beklenen | Marj | Etiket |
|---|---|---|---|---|
| REACH-01 | `@` → `X` (boss ölü: `x` katı) ulaşılabilir, roll KAPALI, h=40, v=49 | ulaşılır | — | AUTO |
| REACH-02 | Aynı, Kambur gövde (10×10) ile | ulaşılır (daha az engel, gizli geçit açılır) | — | AUTO |
| REACH-03 | Aynı, yapışkan zeminde (v×0.5 → ~25 px/s, h×0.7 ama taban 0.6) | her adım hâlâ geçer; ulaşılmazsa yalnız o adım listelenir | — | AUTO |
| REACH-04 | A: kutu x5-6 (+16), Dağ x7-13 (+32 kutu tepesinden), raf yürüyüşü x14-20 (+16), kova x33-34 (+32) | tümü ≤40 | 24/8/24/8 px | AUTO |
| REACH-05 | A→B şaftı: ≤6 duvar sıçramasıyla 128 px; sabit itme (27-35 px/sıçrama; 24.7 en kötü senaryo) | ulaşılır, ≥ 4 sıçrama gerek | ≈10 px | AUTO |
| REACH-06 | B: kutu x34-35 (+32), kiriş üstü (+16, −16 iniş), askı (+32, opsiyonel) | geçer; askı OPSİYONEL (yol dışı) | 8/24/8 | AUTO |
| REACH-07 | B→C şaftı: aynı kanıt; son sıçrama C zemin üst yüzü (y=208) üstüne iner | ulaşılır | ≈10 px | AUTO |
| REACH-08 | C: c1 +32, c2 +32 (c1 tepesinden), raf yürüyüşü x15-25, iniş 64 px (düşme hasarı yok) | geçer | 8 px | AUTO |
| REACH-09 | Alembik Altı (x17-25): tavan 48 px, Balçık zıpla 30 → 42 px, çıkış x26 açık | girilip çıkılır | 6 px | AUTO |
| REACH-10 | Kapı x40 satır 11-12 (32 px), Torun 14 px | geçer | 18 px | AUTO |
| REACH-11 | Arena: kenar kutusu x43-44 (+32), raf #1 (+32), boşluk x49 (16 px, aynı seviye, h=40, v=49: 23.5 px) | hepsi geçer | 8/8/7.5 | AUTO |
| REACH-12 | Boss sonrası merdiven 32/32/32/16 px; X bölgesinde standing y≤96 | geçer | 8/8/8/24 | AUTO |
| REACH-13 | Tüm zorunlu yatay boşluklar ≤16 px; zorunlu çukur yok | geçer | — | AUTO |
| REACH-14 | Roll AÇIK modunda KAPALI modun ulaştığı küme ⊂ ulaştığı küme; fark kümesi raporlanır (opsiyonel kısayol/gizli) | rapor | — | AUTO |
| REACH-15 | Roll olmadan hiçbir `o` zulası, `X`, `K` ya da C girişi kaybolmaz | geçer | — | AUTO |
| REACH-16 | Geri dönüş ağı: A→B→C yolunun her düğümünden `@` ve ilerleme kapısına yol var (kilitlenme yok; bkz. SOFT-*) | geçer | — | AUTO |

Hata biçimi: her başarısız kenar `bölüm/x,satır/gereken px/marj` olarak yazılır (layout §4.1 numaralarıyla).

## 3. Kritik yol (oynanış)

| ID | Senaryo | Geçme ölçütü | Etiket |
|---|---|---|---|
| CP-01 | Hub → kapı → Kat 1 başlangıç `@` x2; banner 2 sn "Kiler ve İksir Deposu" | banner görünür, giriş akıcı | PLAY |
| CP-02 | A: kutu → Kavanoz Dağı → raf yürüyüşü; yeni oyuncu ipucu almadan 25 sn içinde tepeye çıkar | ≥ 4/5 test oyuncusu | PLAY |
| CP-03 | A: Turşu #1 raf yürüyüşünden uyanmaz (dikey 64 > 48), mermi/Ters C ile öldürülür | tehlike ilk 60 sn içinde, hasarsız çözüm mümkün | PLAY |
| CP-04 | A: tek başına şişe rafı telegrafı (sallanma + gölge 0.7 s) algılanır; çarpma 15, zehir 32 px | oyuncu kaçar veya anlar | PLAY |
| CP-05 | A sonu: 2 fare, sirke #2, A şaftı | sürekli geçilebilir; şaft ortası oyuğu kullanılabilir | PLAY |
| CP-06 | B giriş nişi: fener x53, düşman sight dışında (Turşu 192 px) | nefes 10 sn | PLAY |
| CP-07 | B: Turşu #1 + raf #1 (x44 / x41) | oyuncu kombinasyonu çözer; yaygın ölüm noktası | PLAY |
| CP-08 | B: fare, kambur tüneli, ay ışığı hüzmesi; Kambur olmayan oyuncu üstten geçer | geçer | PLAY |
| CP-09 | B: Balçık açık alanda + raf #2 + fare (3 durum) | HUD durumları ≤3 | PLAY |
| CP-10 | B: Balçık dar koridorda (x12-19) | çözüm mümkün (dışarı çek veya mermi) | PLAY |
| CP-11 | B→C şaftı (x1-2) | wall jump ile ≤ 12 sn | PLAY |
| CP-12 | C: tezgâh yürüyüşü, Turşu #1 raf üstünde, Alembik Altı opsiyonel | yol net; Alembik Bacası yön verir | PLAY |
| CP-13 | C sonu: kapı önü x36-39 fener, nefes | boss öncesi düşman yok | PLAY |
| CP-14 | Boss: faz 1 → faz 2 (kapak açma) → ölüm → merdiven → Kat 2 ekranı | tüm geçişler hatasız | PLAY |

## 4. Sınır ve kenar durumları

### 4.1 En kötü durum oyuncusu

| ID | Durum | Beklenen | Etiket |
|---|---|---|---|
| EDGE-01 | Tam yadigar cezası: jumpEff=0.6, hız 49 px/s, tüm kata ilerle | tümü tamamlanabilir (REACH testleri) | BOTH |
| EDGE-02 | Aynı + yapışkan zemin içinde zıplama gereken yer yok (x24 Balçık, açık alan, çevresi düz) | yapışkan alanından kaçış, zorunlu zıplama yok | AUTO (yapışkan = 64 px; yakında kutu/duvar yok) |
| EDGE-03 | Kambur (10×10): tünel x26-33, `oo` zulası; tavan alçak koridor, Alembik Altı | gezer, takılmaz, gövde 10 px < 12 px geçit | AUTO |
| EDGE-04 | Kambur wall-jump şaftlarında: 10 px gövde 32 px şaftta | hâlâ tırmanır (itme sabit) | AUTO |
| EDGE-05 | Roll KULLANILMADAN oyun bitirilebilir | REACH-01 | AUTO |
| EDGE-06 | Roll KULLANILARAK zorunlu geçişin kolaylaşması (daha kısa yol) serbest, zorunlu yol dışı gizli bölge açılmaz | REACH-14: yeni kapı/odada kilidi yok | AUTO |
| EDGE-07 | Roll havada 1 kez; şaftta rolle duvara girme, roll sonrası duvar sıçraması | şaft tırmanışı bozulmaz (roll sırasında duvar teması kaydı) | PLAY |
| EDGE-08 | Roll ile 16 px boşluk (arena raf boşluğu x49) roll YOK olarak da geçilir | geçilir | AUTO |
| EDGE-09 | Roll i-frame ile kaçma: bottle gölgesi, Fuse patlaması, boss Ezme; i-frame sırasında hasar yok | hasar sayılmaz | PLAY |
| EDGE-10 | Roll ile tavan/duvar içine girme, kapı (32 px) veya Alembik Altı (48 px) | gövde sıkışmaz; roll mesafesi katı hücrede biter | AUTO (RollCollisionTests genişlet) |
| EDGE-11 | Roll ile X bölgesi/merdiven atlayarak boss alanına erken girme | mümkünse kapatılmış: sequence break testi SB-* | AUTO |

### 4.2 Sequence break (sıra atlama)

| ID | Deneme | Beklenen | Etiket |
|---|---|---|---|
| SB-01 | A'dan duvarlarla B'ye girmeden C'ye çıkma (şaft dışı tırmanma) | kapalı: hiçbir x'te zemin dışı duvar sıçraması zinciri 32 px genişlik dışında yok | AUTO |
| SB-02 | Kapı (x40) atlayarak boss alanına C dışından giriş | yalnız kapı; arena duvarı x40 satır 6-10 katı | AUTO |
| SB-03 | Boss öldürmeden `X`'e ulaşma (`x` katı olmadan) | ulaşılamaz | AUTO |
| SB-04 | Boss öldürmeden raf #2 üstünden `x` bölgesine sıçrama (x55-58, satır 6-12) | `x` katı değil; raf #2 sonrası boşluk ≥ 2 tile (x53-54) boşta | AUTO |
| SB-05 | B kambur tüneline Kambur olmadan girme (12 px geçit, Torun 14 px) | giremez | AUTO |
| SB-06 | Askı (opsiyonel) tavan kenarından C'ye atlama | mümkün değil (tavan satır 13 katı, delik yalnız x1-2) | AUTO |
| SB-07 | C Alembik Bacası (satır 4-5) açıklığından dışarı çıkış | kapalı: üstte satır 3 katı | AUTO |
| SB-08 | Raf üstünden tavan hücresine çıkış | tavan her yerde katı | AUTO |

### 4.3 Kilitlenme (softlock) — her test: "oyuncu yaşıyor ve çıkış yolu var mı?"

| ID | Konum | Beklenen | Etiket |
|---|---|---|---|
| SOFT-01 | A şaftından düşünce | A tabanında kalır; tekrar tırmanılır; zemin açık | AUTO |
| SOFT-02 | A şaft girişi (32 px geçit) Balçık yapışkanıyla tıkanır | A'da Balçık YOK; sirke sabit; tıkanmaz | AUTO |
| SOFT-03 | B→C şaftı tabanı (x1-2) | düştüğünde B zeminine döner; geçit açık | AUTO |
| SOFT-04 | Alembik Altı dead-end: Balçık parçaları + yapışkan 64 px ağzı tıkar | çıkış x26 açık; yapışkan 8 sn geçer; tıkanma geçici | PLAY |
| SOFT-05 | Kapı x40 önünde yapışkan/sirke birikimi | geçilebilir (hız ×0.5 ile 8 sn) | PLAY |
| SOFT-06 | Boss alanında kenar kutusu x43-44 arkasına sıkışma (cep x41-42) | boss ulaşamaz ama oyuncu çıkabilir; gaz fazında cep öldürücü → oyuncu çıkmalı | PLAY |
| SOFT-07 | Raf #1/#2 üstünde faz 2 gazı (x45-48 ve x50-52 güvenli) | raflar güvenli bölgede; iniş mümkün | AUTO + PLAY |
| SOFT-08 | Boss ölünce `x` katılaşırken oyuncu hücre içindeyse | oyuncu dışarı itilir veya hücreler yalnız boş hücrelerde katılaşır | AUTO |
| SOFT-09 | Kambur geçidinde (tünel) dövüş: Turşu patlama sırasında dar yer | çıkış var; ölüm normal | PLAY |
| SOFT-10 | Roll sırasında duvara/kapıya sıkışma | gövde iç içe geçmez (EDGE-10) | AUTO |

## 5. Şaftlarda ölüm

| ID | Durum | Beklenen | Etiket |
|---|---|---|---|
| DEATH-SHAFT-01 | A şaftında ölüm (yalnızca düşman/zehir kaynaklı; şaftta düşman yok) | A şaftında ölüm kaynağı yok; yalnız fare saldırısı şaft girişinde olabilir | PLAY |
| DEATH-SHAFT-02 | B→C şaftında ölüm (yok kaynak): Balçık/zehir şaftta yok | şaftta tehlike yok (harita) | AUTO (şaft hücrelerinde düşman/raf yok) |
| DEATH-SHAFT-03 | Şaft girişinden hemen önce ölüm (A x50 fare, B x10 Turşu) | ölüm → Ocak, çatlak taş, "N. denemede burada düştün" işareti ölüm noktasında | PLAY |
| DEATH-SHAFT-04 | Şaft içinde yalnız zamanlama hatasıyla düşme | düşme hasarı yok; yeniden denenir | PLAY |
| DEATH-SHAFT-05 | Şaft içinde ölüm işareti ihtiyacı: işaret konumu geçerli hücre mi (şaft boşluğu, 48 px yarıçap) | işaret şaft duvarına gömülmez | AUTO (işaret konumu boş hücreye kenetlenir) |

## 6. Ölüm işaretleri ve yeniden giriş

| ID | Durum | Beklenen | Etiket |
|---|---|---|---|
| MARK-01 | Her ölümde çatlak taş + "N. denemede burada düştün" yazısı 48 px içinde görünür | görünür; karanlıkta okunur (telegraf katmanı) | PLAY |
| MARK-02 | İşaret konumu katı hücreye düşerse en yakın boş hücreye taşınır | geçerli hücre | AUTO |
| MARK-03 | İşaretler yeniden girişte (aynı koşu) kalır; yeni koşuda sıfırlanır | doc §9/§4'e göre | PLAY (UNRESOLVED: koşu arası kalıcılık belgelenmemiş) |
| MARK-04 | Üst üste bindirme: 5 ölüm aynı noktada | işaret okunur kalır (sayı artar) | PLAY |
| MARK-05 | Ölüm sonrası Kat 1'e yeniden girişte düşmanlar yeniden doğar mı? | doc §4'e göre sıfırlama; tam harita yeniden yüklenir | PLAY (UNRESOLVED: doc'ta "kat durumu" belirsiz; sor) |
| MARK-06 | Yeniden girişte `x` merdiveni katı değil (boss yeniden canlı) | katı değil | AUTO |
| MARK-07 | Boss ölümünden sonra çıkış merdiveni: ölme/yeniden başlama sonrası durum | UNRESOLVED (boss ölü kalır mı?) | PLAY |
| MARK-08 | Yeniden girişte `o` zulası tekrar toplanabilir mi | UNRESOLVED (doc'ta yok) | PLAY |
| MARK-09 | Yeniden girişte kutular/raf zamanlayıcıları sıfır (seeded RNG) | aynı seed aynı raf sırası (doc seeded) | AUTO |

## 7. Boss gaz fazı (44 px collider, raflar satır 9)

| ID | Test | Beklenen | Etiket |
|---|---|---|---|
| BOSS-01 | Boss collider 44 px: raf altından (clearance 48) geçer, takılmaz | geçer, 4 px marj | AUTO |
| BOSS-02 | Boss kenar kutusu x43-44 önünde (+32, boss 44 px: kutuyu aşamaz) durur; cep x41-42 boss ulaşamaz | boss kutu yüzünde durur; cepte hasar kaynağı: sirke topu, ezme gölgesi | PLAY |
| BOSS-03 | Boss spawn K x49 raf boşluğu altında; raf #1 ve #2 uç noktaları | boss spawn'da çarpışmaz | AUTO |
| BOSS-04 | Kavanoz Ezme (zıplama 0.8 s): tavan arena satır 0 (üst boş hücre 12 tile); raf altına inme | zıplama tavana çarpmaz | AUTO |
| BOSS-05 | Gaz daralması 64 px/yan, 3 s: x41-44 ve x55-58 zehirli; iç güvenli x45-54 (160 px) | güvenli bölge raf #1 (x45-48) ve #2 (x50-52) içerir | AUTO |
| BOSS-06 | Raf üstünde iken gaz başlar: oyuncu x45-48 / x50-52 üstünde güvenli | hasar yok (gaz yalnız dış 64 px) | PLAY |
| BOSS-07 | Kenar kutusu ve cep gazdadır: cepte kalan oyuncu 12 hasar/s alır | çıkış gaz öncesi verilir (faz 2 kapak 1.5 s uyarı) | PLAY |
| BOSS-08 | Ezme gölgesi raf üstü oyuncuyu takip eder; iniş 48 px yarıçap raf yüksekliğine (64 px) ulaşır mı? | raf üstünde Ezme etkisi UNRESOLVED (dikey etki alanı doc'ta yok) | PLAY |
| BOSS-09 | Zemin dalgası 12 px: raf boşluğunda ve kutuda zıplanır/dolanır | dalga katı hücreyi izler; kutuda söner | PLAY |
| BOSS-10 | Boss sendeleme (zırh kırıldı) 2 s: boss collider raf altında takılırsa | takılmaz (BOSS-01) | AUTO |
| BOSS-11 | Faz geçişi hp ≤ 300: 1.5 s hasar yok, 2 heal + 2 mana küre saçar; küre hücreleri katı mı | küre boş hücrede doğar | AUTO |
| BOSS-12 | Boss ölünce `x` katılaşır (1.5 s sonra); boss collider içerideyse | boss yok edilmiş: sorun yok | AUTO |
| BOSS-13 | Roll ile boss içinden geçiş: i-frame sırasında temas hasarı (10) yok | doğru | PLAY |
| BOSS-14 | Raf #1 → #2 boşluk x49: roll olmadan atlanır, boss altından geçerken | geçilir | PLAY |
| BOSS-15 | Kapak açılırken gaz ve kapak: arena genişliği 288 → 160 (doc 320 → 192 farkı) | sayılar 160 px; doc güncellemesi gerek | AUTO (doc farkı: UNRESOLVED) |

## 8. Düşman ve tehlike yerleşimi

| ID | Test | Beklenen | Etiket |
|---|---|---|---|
| ENC-01 | Turşu #1 (A x24): raf yürüyüşünden dikey 64 px > görüş 48 → uyanmaz | uyanmaz | AUTO (görüş sınırı + harita) |
| ENC-02 | Giriş nişinde (B x50-58) ve şaft çıkışında hiçbir düşman görüş içinde değil | 0 düşman | AUTO |
| ENC-03 | C iniş (x3-8) hiçbir düşman görüş içinde değil (fare 200 px) | 0 düşman | AUTO |
| ENC-04 | Her rafın altındaki zemin görünür (raf ile zemin arasında katı hücre yok): B1 x41, B2 x22, C x14/x31/x37, A x38 | boş | AUTO |
| ENC-05 | Raf tetik yarıçapı (160 px) arrival ve nefes noktalarını kapsamaz | kapsamaz | AUTO |
| ENC-06 | Eş zamanlı durum (yapışkan, zehir, fare etkisi, sirke) en kötü yerde ≤3 | ≤3 | PLAY |
| ENC-07 | Balçık parçaları yapışkan dışına çekilebilir (açık alan x20-25) | mümkün | PLAY |
| ENC-08 | Patlayan Turşu patlama yarıçapı 40 px, raf yürüyüşü ve kutu etkisi | beklendiği gibi | PLAY |
| ENC-09 | Düşman başlangıç hücreleri yalnız zemin üstünde (spawn gövde sığar: fare 12×6, Balçık 16×12) | sığar | AUTO |
| ENC-10 | Alembik Altı (48 px): Balçık 12 px + zıplama 30 → 42 < 48; fare, Turşu gövde sığar | sığar | AUTO |

## 9. Görsel ve okunabilirlik (erişilebilirlik)

| ID | Test | Beklenen | Kanıt | Etiket |
|---|---|---|---|---|
| VIS-01 | Karanlıkta zemin ve raf silueti tile-üstü rim ışığı ile okunur | rim görünür %35 | ekran görüntüsü | PLAY |
| VIS-02 | Fener ışığı disk değil geometri ile şekillenir (A x10, B x53) | görünür | ekran görüntüsü | PLAY |
| VIS-03 | Telegraf (raf gölgesi, Fuse yanıp sönme, boss kol) karanlığın üstünde | görünür | ekran görüntüsü | PLAY |
| VIS-04 | Sirke ve zehir renk körü simülasyonunda (protanopi/deuteranopi) ayırt edilir (desen, şekil) | ayırt edilir | ekran görüntüsü | PLAY |
| VIS-05 | Karakter kamera ~22×12.5 tile'da okunur; Turşu görüş 160 px (10 tile) ve raf telegrafı kadraja sığar | sığar | ekran görüntüsü | PLAY |
| VIS-06 | Şaft ve kapı yön ipuçları (ışık sütunu, fener, kavanoz kapağı) ilk bakışta okunur | okunur | PLAY (5 oyuncu) | PLAY |
| VIS-07 | Flicker azaltma seçeneği (NICE TO HAVE) | UNRESOLVED (seçenek yok) | — | PLAY |

## 10. Oynanış testi kontrol listesi (tester)

Ortam: taze koşu, yadigar kartı kabul, yeni oyuncu (kata ilk kez giren). Kayıt: video + ekran görüntüleri `production/qa/evidence/kat1/`.

Süre ölçümleri (kat girişinden itibaren, Hub/açılış hariç; ayrıca toplam oturum süresi):

| Ölçüm | Hedef | Geçme | Not |
|---|---|---|---|
| Kat girişi → ilk Turşu görünürlüğü (x24) | ~3-10 s (x24 = 368 px) | ≤ 15 s | doc "30-60 s" toplam oturum süresine göre okunmalı; UNRESOLVED |
| Oturum başı (açılış + hub + kat) → ilk tehlike | 30-60 s | ≤ 60 s | |
| A bölümü bitişi (şaft tepesi) | ~1.5 dk | 1.0-2.5 dk | |
| İlk ölüm (toplam oyun) | ~2 dk | 1.5-3.5 dk (ölen oyuncuların medyanı) | beklenen yer: B x38-49 Turşu+raf kombinasyonu |
| B bölümü | 2-3 dk | ≤ 4.5 dk | |
| C bölümü | ~2 dk | ≤ 3.5 dk | |
| Boss | 60-90 s etkin dövüş | ≤ 4 dk deneme dahil | |
| Kat + boss (yeni oyuncu) | 6-9 dk | ≤ 12 dk, medyan 6-9 | |
| Wall jump şaftı | ≤ 12 s | ≤ 25 s | her iki şaft |

Gözlemlenecekler (kayıt):
- [ ] Oyuncu Kavanoz Dağı'nı ipucusuz tırmanıyor mu?
- [ ] İlk Turşu'yu nasıl çözdü: mermi / Ters C / kaçma / öldü?
- [ ] Şişe rafı telegrafını fark etti mi (ilk çarpmadan önce)?
- [ ] A şaftında kaç deneme / düşme?
- [ ] İlk ölüm nerede ve neden (hedef: B Turşu+raf)?
- [ ] Ölüm işaretini ve Dede repliğini okudu mu?
- [ ] Ay ışığı hüzmesi ve kambur geçidi fark edildi mi (Kambur olmayan oyuncu "içeride bir şey var" diyor mu)?
- [ ] Balçık dar koridorda: çözüm stratejisi?
- [ ] B→C şaftı ikinci beceri tekrarı olarak sıkıcı mı, öğretici mi?
- [ ] C: Alembik Bacası yön gösterdi mi; Alembik Altı'na girenlerin oranı
- [ ] Nefes noktalarında (B x50-58, B fener x6, C x36-39, A şaft oyuğu) oyuncu dinlenebildi mi?
- [ ] Boss: raf kullanımı, gaz fazında ölüm nedeni, cep kampı
- [ ] Çıkış merdiveni: bulundu mu; Kat 2 ekranı
- [ ] Rahatsızlık / "haksız" hissedilen yerler (yadigar cezasıyla en kötü durum dahil: bir test koşusu jumpEff 0.6, hız ×0.35 ile)

Roll ile ek koşu: aynı kat, oyuncu roll kullanır; yeni kısayol/atlama bulursa kaydet (Teknik bulgu REACH-14 ile karşılaştır).

## 11. Kat kabul ölçütleri (acceptance criteria)

Kat 1 "bitmiş" sayılır ancak:

1. MAP-01..MAP-11 ve REACH-01..REACH-16 otomatik testleri geçer (EditMode, CI); en kötü durum (h=40, v=49) ve Kambur dahil; roll KAPALI zorunlu yol ulaşılabilir.
2. Hiçbir zorunlu zıplama, boşluk veya şaft roll'a bağlı değil (REACH-01/EDGE-05).
3. SOFT-01..SOFT-10: hiçbir kilitlenme; SB-01..SB-08: sıra atlama kapalı (opsiyonel kısayollar belgelenmiş).
4. Boss: BOSS-01..BOSS-15 geçer; gaz fazı 160 px güvenli bölgesinde raf üstü güvenli; collider 44 px raf altında takılmaz.
5. Oynanış testi: ≥5 yeni oyuncu; kat+boss medyan 6-9 dk (≤12 dk üst sınır); ilk ölüm medyan 1.5-3.5 dk; tehlike ≤ 60 s toplam; hiçbir bölümde oyuncuların >%30'u 5 dk'dan fazla takılmıyor.
6. Görsel/erişilebilirlik: VIS-01..VIS-06 ekran görüntüleri `production/qa/evidence/` içinde; sirke/zehir renk körü simülasyonunda ayırt ediliyor; en fazla 3 eşzamanlı durum.
7. Ölüm işaretleri ve yeniden giriş (MARK-*) doc kararlarına uygun; UNRESOLVED maddeler kapatılmış.
8. Çıkış merdiveni → "Kat 2: Lanet Bürokrasi ve Arşiv — devamı gelecek" ekranı çalışır (Kat 2 UNRESOLVED: tasarım belgesi yok).

## 12. UNRESOLVED (belge yok veya karar yok)

- Hub (Diriliş Ocağı) ve Kat 2 için `design/levels` belgesi yok: giriş/çıkış geçiş testleri yalnız mevcut `unity-slice.md` §6/§7.5'e dayanır.
- Yeniden giriş davranışı: düşman respawn, `o` zulası tekrar toplanabilirliği, boss ölü kalıcılığı, ölüm işaretlerinin koşular arası kalıcılığı (MARK-03/05/07/08).
- Ezme'nin raf üstü dikey etki alanı (BOSS-08).
- Arena genişliği doc 320 px / gaz sonu 192 px ile uyuşmuyor (iç 288 → 160): doc güncellemesi gerek (BOSS-15).
- "İlk tehlike 30-60 s" tanımı: oturum süresi mi, kat girişi mi?
- Roll kamera/ses/girdi gecikmesi gibi roll'a özgü kenarlar roll tasarımına ait; burada yalnız zorunlu yoldan bağımsızlık test edilir.

## 13. Otomasyon planı (önerilen dosyalar)

| Test dosyası | İçerik |
|---|---|
| `Assets/_Project/Tests/EditMode/Gameplay/KilerMapTests.cs` | MAP-01..MAP-11 |
| `Assets/_Project/Tests/EditMode/Gameplay/KilerReachabilityTests.cs` | REACH-01..REACH-16, SB-*, SOFT-01/02/03/07/08, EDGE-02..06, EDGE-08, EDGE-10 (jumpEff=0.6, v=49, h=40, Kambur ve roll kapalı/açık parametreli) |
| `Assets/_Project/Tests/EditMode/Gameplay/KilerEncounterLayoutTests.cs` | ENC-01..05, ENC-09..10, BOSS-01/03/04/05/10/11/12, DEATH-SHAFT-02/05, MARK-02/06/09 |
| `production/qa/evidence/kat1/` | PLAY kanıtları (video, ekran görüntüleri) |

Kurallar: veriler (jumpEff tabanı, 49 px/s, collider 44 px, wallJumpPush) config'den okunur, test içinde sabit yazılmaz; testler deterministik (seeded RNG); roll parametreli dev modu (açık/kapalı) bağımsız çalışır.

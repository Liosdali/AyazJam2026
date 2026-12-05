# Dinamik Akış (Dynamic Flow): Tasarım Taslağı (Faz 1, kod yok)

> Not: `workflow=minimal` seviyesinde GDD zorunlu değildir; bu belge isteğe bağlı bir tasarım kaydıdır ve
> `design/unity-slice.md` §3, §7 ile uyumludur. Onaylanırsa özet `design/game-brief.md` / slice kaydına taşınır.
> Kapsam: yalnız oyuncu hissi ve koşu akışı. Floor 1 harita değişiklikleri kapsam dışı (level designer işi).
> Referans kuralı: hızlı akıcı aksiyon-roguelite türünün HİSSİ (tepkisel kontrol, giriş tamponu, iptal pencereleri,
> i-frame kaçınma, okunur telegraf, hit-stop, öldürme ivmesi, kısa döngü). Hiçbir isim, silah, bölüm, eşya veya sanat
> öğesi kopyalanmaz; her şey Torun, Ters C, büyü mermisi, muska, Dede, turşu/fare/balçık/Büyük Fermente evreninde kalır.

## 1. Summary

Oyun bugün temkinli ve yavaş: düşmanlar uzun bekler, oyuncunun kaçınma aracı yok, vuruşlar "ağırlıksız", ölüm sonrası
akış (not + çark + Dede) her seferinde aynı süreyi yer. Taslak iki katman önerir.

- **A) An-be-an akış:** Sıyrılma (i-frame takla), giriş tamponu + iptal pencereleri, 3 vuruşluk Ters C zinciri,
  hit-stop/sarsıntı, öldürme ivmesi (Tier 1); savuşturma, kenar yardımı (Tier 2); düşman/boss tempo ayarı ve seri
  bonusları (Tier 2-3).
- **B) Koşu akışı:** ölüm sonrası akışı hızlandırma ve tekrar görülenleri atlama; hikaye satırları kaybolmaz (Tier 1-2).
- **İlk dilim (tek oturum):** Sıyrılma + melee/roll/zıplama tamponu ve iptali + hit-stop/sarsıntı + öldürme mana iadesi +
  ölüm akışında hızlandırma/atlama. Düşman tempo değişikliği Sıyrılma oynanıp onaylandıktan SONRA.

## 2. Overview ve Player Fantasy

**Overview.** Torun'un araç setine bir kaçınma hamlesi, tamponlu girişler, kısa bir vuruş zinciri ve vuruş geri bildirimi
eklenir; böylece "bekle, vur, bekle" ritmi "oku, sıyrıl, vur, devam et" ritmine döner. Yadigar yığma (buff+debuff)
sistemi ve Adalet Kuralı tabanları aynen korunur; yeni sayılar bu tabanlarla birlikte çalışacak şekilde ayarlanır.

**Player Fantasy.** Torun hâlâ bir kasaba kahramanı değil, mirasçı bir inatçı; ama artık eli ayağına dolaşmıyor.
Turşunun fitilini görür görmez bir sıyrılmayla altından kayar, dönüp Ters C'yi üç kez art arda savurur, son vuruşta
düşman uçar, ekran bir an donar ve mana yerine döner. Düşman her saldırıda fırsat sunar, oyuncu her fırsatı bir
sonrakine bağlar; ölünce de ocağa dönüş hızlı olduğundan "bir daha" demek tek tuş uzaklıkta. Komik köy masalı tonu
bozulmaz: sıyrılma animasyonu kasten beceriksiz-ama-etkili bir "kıç üstü kayma" olabilir.

## 3. Detailed Design

### 3.1 Öncelik sıralaması

| Tier | Öğe | Etki/Efor | Dokunulan dosyalar (isim) |
|---|---|---|---|
| 1 | A1 Sıyrılma (roll, i-frame) | en yüksek / orta | Player.cs, PlayerTuning.cs, Level (hit-stop için), giriş sarmalayıcı (`L.Input`) ve InputActions |
| 1 | A2 Giriş tamponu + iptal pencereleri | yüksek / düşük | Player.cs, PlayerTuning.cs |
| 1 | A3 Hit-stop + sarsıntı + knockback ayarı | yüksek / düşük | Level, Player.cs, Enemies.cs, BossFerment.cs, kamera betiği, PlayerTuning.cs |
| 1 | A4 Öldürme ivmesi (mana iadesi, roll bekleme iadesi) | orta / düşük | Enemies.cs (Die), Player.cs, PlayerTuning.cs |
| 1 | B1 Ölüm akışı hızlandırma / atlama | yüksek / düşük-orta | ölüm akışı UI betikleri, GameSession, RunState (görülen satır kaydı) |
| 2 | A5 3 vuruşluk Ters C zinciri + bitirici | yüksek / orta | Player.cs, PlayerTuning.cs |
| 2 | A6 Savuşturma (parry) + ödül | orta-yüksek / orta | Player.cs (Hurt imzası), Enemies.cs, BossFerment.cs, EnemyDefinition.cs |
| 2 | A7 Düşman tempo ayarı | yüksek / düşük (yalnız veri) | EnemyDefinition asset'leri (state süreleri), boss asset'i |
| 2 | A8 Kenar yardımı (köşe düzeltme, kenar yakalama) | orta / düşük | Player.cs, Body (Move), PlayerTuning.cs |
| 3 | A9 Boss "açık kalma" penceresi, seri (kill streak) bonusu | düşük-orta / orta | BossFerment.cs, Player.cs |
| 3 | B2 Kısayol/checkpoint kuralları, tempo hedef ölçümü | orta / harita bağımlı | Level/RunState (harita işaretleri level designer'dan) |

### 3.2 A1 Sıyrılma (roll)

Elde ne değişir: Shift (yeniden atanabilir `Roll` aksiyonu) ile Torun bakış/yürüme yönünde kısa, hızlı bir kayma
yapar; kısa süre dokunulmazdır. Maliyet mana değil BEKLEME süresidir (mana zaten mermiyle yarışıyor, yadigar
tabanlarıyla çakışmasın).

- Süre `rollDuration` 0.22 s; i-frame `rollIFrameStart` 0.02 s'den `rollIFrameDur` 0.16 s boyunca; sonunda 0.04 s toparlanma.
- Mesafe `rollDistance` 64 px (zıplama 66 px yüksekliğiyle aynı büyüklük: öğrenmesi kolay). Bekleme `rollCooldown` 0.55 s.
- Yön: yatay girdi varsa o, yoksa `Facing`. Havada da yapılabilir, ama bir kez (yere/duvara değince sıfırlanır).
  Havada dikey hız roll boyunca 0, bitince yerçekimi devam eder (kayma hissi, uçma değil).
- i-frame ayrı bir sayaç (`_rollInv`) olarak tutulur, `_invuln` (hasar sonrası 0.8 s) ile birleşmez; `Hurt` ikisine de
  bakar. DOT (zehir bulutu, buhar) i-frame'i YOK sayar: ortam tehlikeleri adil kalsın, roll ile zehirden "geçilemez".
  Çarpma, temas, patlama, mermi, dalga, boss darbeleri i-frame'e takılır.
- Roll sırasında melee/mermi yok (kayma bitince tampon devreder). Roll bitişinde yatay hız `rollExitSpeedMult` × Speed.
- Duvara çarparsa durur (Move çözer). Roll kaymayı duvar kaydırma/duvar zıplamasına çevirmez.
- **Mükemmel sıyrılma:** i-frame sırasında bir saldırı isabet edecekken engellenirse (`Hurt` içinde, DOT hariç) ödül:
  `perfectDodgeMana` mana, roll bekleme iadesi `perfectDodgeCdRefund`, kısa hit-stop. Aynı kaynaktan tekrar ödül
  `perfectDodgeICD` içinde verilmez (temas eden düşmanın içinden tekrar tekrar kayarak mana kasılamaz).
- Olay: `GameSession.PerfectDodge` C# event'i (UI/ses/VFX dinler; Gameplay UI'ya referans vermez).

**Yadigar etkileşimi (A1):**

| Yadigar davranışı | Karar |
|---|---|
| Speed çarpanı (Adalet tabanı 0.35) | Roll mesafesi hız çarpanıyla ölçeklenir ama alt sınır `rollDistFloor` 0.7: yavaşlatan yadigar roll'u öldürmez; i-frame ölçeklenmez |
| Sticky/sirke zemin, mikro efekt | Roll hızı ivmeden bağımsız ve zemin çarpanını yalnız Speed oranı üzerinden alır (yukarıdaki formül) |
| Yapışkan Dil (TongueBolt) | Roll, `_pulling` çekişini iptal eder (kaçış aracı). Dil çekişi roll bekleme sayacına dokunmaz |
| Durgun yükleme (StillCharge) | Roll `_still` sayacını sıfırlar ama dolu `_charged` korunur (ödül yitmez). Roll ile "dur-yüklen-vur" ritmi doğal olarak bölünür: bu BİLİNÇLİ denge, yük tasarımının riskini azaltır |
| Kambur (Hunch) | Küçük hitbox roll'da da geçerli; roll ile ek küçülme yok. Üstten gelen ×0.3 kuralı i-frame'den bağımsız |
| Alevli Nefes / Mide Yanması hıçkırığı | Hıçkırık h=0 kilidi roll'u engellemez (roll kilit kırıcı: debuff'a karşı oyun içi çare). Roll alevi iptal etmez |
| Bürokratik Sabır (StartDelay) | Gecikme yalnız yürüyüş başlangıcına uygulanır, roll'a değil; ancak roll bitince girdi basılıysa yeniden başlama gecikmesi YOK (roll yürümeyi başlatmış sayılır). Bu debuff'ı hafifletir; açık soru değil, kabul edilen risk, playtestte izlenir |
| Boş zıplama (IdleHop) | Roll `_idle` sayacını sıfırlar |
| Düşük-can öfkesi (LowHpRage) | Hasar çarpanı değişmez; roll can düşükken hayatta kalma aracı olduğundan rage bölgesinde kalmayı kolaylaştırır: izlenecek risk |
| Küre mıknatısı/itici | Roll etkilenmez; öldürme mana iadesi KÜRE DEĞİL doğrudan mana olduğundan itici yadigarı cezalandırmaz |
| Ağız dolusu hedefleme sapması (AimJitter) | Etkilenmez (roll'da nişan yok) |

### 3.3 A2 Giriş tamponu ve iptal pencereleri

Bugün yalnız zıplamada tampon var (0.12 s). Eklenenler:

- `meleeBuffer` 0.12 s: Ters C bekleme/kilitteyken basılırsa, serbest kalınca otomatik çalışır. `rollBuffer` 0.12 s aynı mantık.
- Roll, melee toparlanmasını `meleeCancelFrom` (vuruştan 0.08 s sonra) iptal edebilir; vuruşun etki kısmı kesilmez.
- Zıplama zaten kilitsiz: melee'den zıplamaya iptal serbest ve ek şey gerekmez. Roll'dan zıplama: `rollJumpCancelFrom`
  0.10 s'den sonra tamponlu zıplama roll'u keser (roll i-frame'inin bir kısmı harcanır; düzenli "roll-jump" çok güçlü
  olmasın diye i-frame zıplamayla biter).
- Tampon sayaçları GERÇEK dt ile azalır (hit-stop sırasında yenmemeli).

### 3.4 A3 Hit-stop, sarsıntı, knockback

Saf geri bildirim; hasar sayılarına dokunmaz.

| Olay | Hit-stop | Kamera sarsıntısı (px, süre) |
|---|---|---|
| Ters C isabeti (küçük düşman) | 0.04 s | 1 px, 0.06 s |
| Zincir bitiricisi / yüklü vuruş | 0.07 s | 2 px, 0.10 s |
| Boss isabeti | 0.05 s | 1 px, 0.06 s |
| Küçük düşman ölümü | +0.03 s (üst sınıra tabi) | 1 px |
| Torun hasar alır | 0.06 s | 2 px, 0.12 s |
| Boss Kavanoz Ezme inişi | yok | 3 px, 0.20 s |
| Torun ölümü | mevcut 0.25 s | 0 |

- Hit-stop genel üst sınır `hitStopCap` 0.12 s; gameplay dt'si 0'a iner (fizik, düşman, projectile, zamanlayıcılar),
  görsel parlama ve tampon sayaçları ilerler.
- Sarsıntı tam piksel ofseti ve DETERMİNİSTİK desenli olur (sabit tablo/sin tabanlı; `UnityEngine.Random` yok,
  RunState RNG'si de kullanılmaz). Erişilebilirlik: `screenShakeScale` ayarı 0-1.
- Knockback: `meleeKnock` 230 korunur; bitirici ×1.6. Sendeleme (`Stun`) 0.2 s kalır.

### 3.5 A4 Öldürme ivmesi

- Küçük düşman ölümünde `killManaRefund` 8 mana (boss zırh kırılışında `armorBreakMana` 25).
- Her öldürme roll beklemesini `killRollCdRefund` 0.25 s kısaltır.
- Küre düşme olasılıkları (%30/%30) değişmez; küre bırakma hızlanması yerine anlık mana kullanılır (mıknatıs/itici
  çakışmasından kaçınmak için, bkz. 3.2 tablo).
- Seri sayacı (Tier 3): 3 s içinde 3+ öldürme sonrası 4 s boyunca Ters C bekleme ×0.9.

### 3.6 A5 Üç vuruşluk Ters C zinciri

Her basış zincirin bir basamağıdır; zincir penceresi bir önceki vuruşun beklemesi bittikten sonra `comboWindow` 0.45 s.

| Basamak | Hasar çarpanı | Bekleme (s) | Menzil çarpanı | Knock çarpanı |
|---|---|---|---|---|
| 1 | 1.0 | 0.30 | 1.0 | 1.0 |
| 2 | 1.0 | 0.30 | 1.0 | 1.0 |
| 3 bitirici | 1.4 | 0.45 | 1.25 | 1.6 |

- DPS: eski 22/0.34 = 64.7; yeni 22·(1+1+1.4)/(0.30+0.30+0.45) = 74.8/1.05 = 71.2, yani +%10. Boss hedefi 60-90 s korunur
  (hp kısmı yaklaşık 3 s kısalır); çözülmesi gereken şey boss süresi değil, elde "ritim" hissi.
- Zincir pencere dolunca ya da hasar alınca 1. basamağa döner. Roll zinciri sıfırlamaz ama pencere sayacı akmaya devam eder.
- Bekleme değerleri `Stats.MeleeCooldown / meleeCooldown` oranıyla ölçeklenir (yadigar etkisi aynen geçer).
- **Yüklü vuruş (StillCharge) çakışması:** çarpanlar ÇARPILMAZ; `max(stillChargeDamageMult, comboDmgMult[step])` alınır.
  Yoksa 3. basamakla yük hasarı patlar, Adalet Kuralı'nın ruhu bozulur.
- Mermi/dil/alev zincirden bağımsızdır; Yapışkan Dil mermiyi değiştirir, Ters C'ye dokunmaz.

### 3.7 A6 Savuşturma (parry)

- Ters C basışının ilk `parryWindow` 0.10 s'si "savuşturma penceresi"dir. Bu pencerede `parryable` işaretli bir saldırı
  Torun'a değecekse: hasar 0, düşman `parryStagger` 0.8 s sendeler (boss'ta sendeleme yok, zırha
  `parryBossArmorMult` ×2 değerinde vuruş sayılır), ödül `parryMana` 25 mana + melee beklemesi sıfırlanır (hemen karşı vuruş).
- Savuşturulabilir: Fare ısırık dash'i, Balçık hop teması, boss sirke topları (Tier 3: geri yansıtma). Savuşturulamaz:
  Turşu patlaması (alan), Kavanoz Ezme, buhar/püskürtme (poison zaten DOT).
- `Hurt` imzasına `bool parryable` eklenir (varsayılan false), saldırı kaynakları işaretler.
- Spam riski: melee zaten 0.34 s beklemeli; pencere kapsama oranı 0.10/0.34 = %29. Yalnız "taze" (tamponsuz) basış
  pencere açar ve zincirin 2./3. basamağı açmaz. Playtestte spam görülürse `parryWindow` 0.07'ye iner.

### 3.8 A7 Düşman tempo ayarı (yalnız veri, roll onaylandıktan sonra)

Okunabilirlik tabanı: küçük düşman telegrafı ≥ 0.25 s, boss telegrafı ≥ 0.5 s. Telegraf süreleri DEĞİŞMEZ (Fuse 0.6,
Windup 0.25), boşta kalma kısalır:

| Düşman | Alan | Eski | Yeni |
|---|---|---|---|
| İksirli Fare | Retreat / Cooldown | 0.8 / 1.2 s | 0.5 / 0.8 s |
| Reçel Balçığı | Hop aralığı | 1.6 s | 1.2 s |
| Patlayan Turşu | Chase hız | 110 px/s | 120 px/s (fuse 0.6 s aynı) |
| Büyük Fermente | Sirke Fırlatma cooldown / telegraf | 3.5 s / 0.6 s | 2.6 s / 0.5 s |
| Büyük Fermente | Kavanoz Ezme cooldown / telegraf | 6.0 s / 0.8 s | 4.5 s / 0.8 s |

Boss: hp 600, zırh 180 ve hasarlar değişmez; sadece kafa karıştırmayan boşluk azalır. Faz 2 ×0.8 kuralı korunur. Not:
bu değişiklik tek başına zorluğu artırır; yalnız Sıyrılma ile birlikte yayına alınır.

### 3.9 A8 Kenar yardımı (Tier 2)

- Başı tavan köşesine çarparsa `cornerCorrect` 4 px yatay ittirme (zıplama kaybolmaz).
- İniş kenarında `ledgeSnap` 3 px'e kadar yuvarlama. `coyote` 0.10 s aynen (veri alanı zaten ayarlanabilir).
- Duvar zıplama tamponu zıplama tamponuyla aynı, ek alan yok.

### 3.10 A9 Boss açık kalma penceresi (Tier 3)

Kavanoz Ezme iniş sonrası `bossOpenWindow` 0.8 s "kavanoz sıkıştı" durumu: bu sürede zırh darbeleri ×1.25. Telegraf
oyuncuyu doğru yere çağırır, ödül doğrudan yakın dövüşe akar.

### 3.11 B1 Koşu akışı: ölüm sonrası hızlandırma

Hedef: kontrol dönene kadar, GÖRÜLMÜŞ içerikle ≤ 8 s, ilk kez görülen içerikle ≤ 20 s.

- Not metni: otomatik hızlı yazma `deathTextSpeedMult` 3×; Space/Enter basılı tutma "tut-ve-atla" (`holdToSkip` 0.5 s).
- Çark: dönüş süresi ilk ölümde tam, sonraki ölümlerde `wheelSpinMult` 0.4× (sonuç AYNI seeded RNG ile önceden belirlenir,
  yalnız animasyon kısalır; çözümleme sırası §4.1 değişmez).
- Dede diyaloğu: Esc zaten atlar. Ek: "Hızlı ilerle" tuşu (Space) satırı bitirir/sonrakine geçer.
- **Hikaye satırları kaybolmaz:** her satır `seenLines` listesine (RunState/kayıt) yazılır; atlanan satır "Cadı Defteri"/günlük
  menüsünde okunur kalır. İlk kez görülen ve `story:true` işaretli satırlar atlanamaz ama hızlandırılabilir
  (hızlı yazma). Görülmüş satırlar tek tuşla geçilir. Aynı ölüm sebebi tekrarında tekrarlayan not otomatik kısa varyanta düşer.
- "Hemen yeniden dene" kısa yolu: not/çark/Dede bittikten sonra ocakta E ile kapı; ocakta bekleme animasyonu yok.
- Gameplay UI'ya referans vermez: ölüm akışı `GameSession` event'lerini dinler.

### 3.12 B2 Checkpoint/respawn ve tempo hedefleri (Tier 3)

- Slice'ta bölüm içi checkpoint YOK: her ölüm çarkı beslediği için döngünün parasıdır (5 ölüm = 5 muska taşı). Kural,
  tasarımı bozmayan tek istisna olarak, level designer'ın yerleştireceği opsiyonel `checkpointId` işaretini RunState'te
  taşımak; harita kararları bu belgenin dışında.
- Tempo hedefleri (floor başına): ilk tehlike 30-60 s, ilk ölüm ~2 dk (korunur), floor+boss yeni oyuncu 4-6 dk
  (bugün 6-9 dk). Ölçüm playtest günlüğüyle, otomatik ölçüm yok.

## 4. Formulas

Değişkenler: `S` = `_stats.Speed` (yadigar+geçici, Adalet tabanından geçmiş), `S0` = `speedBase`, `dt` gerçek, `dtG` oyun
dt'si.

- `distMult = clamp(S / S0, rollDistFloor, 1)`
- `rollSpeed = rollDistance · distMult / rollDuration` (varsayılan 64 / 0.22 ≈ 291 px/s)
- `iFrame(t) = rollIFrameStart ≤ t < rollIFrameStart + rollIFrameDur`
- `rollCdEff = max(rollCdMin, rollCooldown − killRollCdRefund·kills − perfectDodgeCdRefund·perfects)`; refund kalan
  bekleme sayacından düşülür, sayaç 0'ın altına inmez; `rollCdMin` 0.25 s.
- `meleeCdStep[n] = comboCd[n] · (Stats.MeleeCooldown / meleeCooldown)`
- `meleeDmg[n] = meleeDmg · OutMult() · max(comboDmgMult[n], chargedMult)` (`chargedMult = 1` yük yoksa)
- `armorDmg[n] = armorBase · max(comboDmgMult[n], chargedArmorMult)`
- `hitStopTotal = min(hitStopCap, Σ olay hit-stop'ları)`; `dtG = (hitStopRemaining > 0) ? 0 : dt`
- `parry ⇔ swingAge < parryWindow ∧ parryable ∧ ¬dot ∧ swing taze`
- `deathFlowTime = Σ (line.dur / textSpeedMult) · (seen ? 0 : 1)·…` (UI içinde; mantık testinde yalnız atlanabilirlik
  kuralı: `skippable = seen ∨ ¬story`).

## 5. Edge Cases

- Roll i-frame sırasında `_invuln` zaten aktifse: ikisi de koruma; perfect dodge ödülü yalnız roll i-frame'inin
  gerçekten engellediği vuruşta (hasar sonrası dokunulmazlıkta verilmez).
- DOT (zehir/buhar): i-frame engellemez, perfect dodge sayılmaz.
- Roll bir duvara/tavana girerse: Move sınırlar; roll erken biter, bekleme tam başlar.
- Roll sırasında ölüm (düşme/ezilme/DOT): ölüm akışı normal; i-frame uçurum ölümünü engellemez.
- Havada roll sonrası duvara değme: hak yenilenir; duvar kayarken roll yapılırsa duvardan uzağa kayar.
- Hit-stop sırasında ölme/diyalog: ölüm hit-stop'u mevcut 0.25 s'tir, üst üste binmez; pause/UI zaman ölçeği bağımsız.
- Tampondaki melee roll/zıplama ile çakışırsa: en son basılan kazanır, öncekiler silinir (tek tampon slotu).
- Hasar alınca zincir/roll tamponu sıfırlanır (kontrol kilidi `wallJumpLock` mantığı korunur).
- Hub (`L.IsHub`): roll serbest, melee/mermi mevcut kuralla kapalı, hit-stop yok.
- Mikro efekt "küçülme" (hitbox 6×9, hasar ×0.7): roll mesafesi değişmez; hasar çarpanı zincirde `OutMult` ile çarpılır.
- Yadigarlar nedeniyle `Speed` tabanda (0.35): `distMult` tabanı 0.7 → roll en az 44.8 px; zıplama tabanı 0.6 ile uyumlu.
- Perfect dodge kasılması: `perfectDodgeICD` 0.6 s.
- Ölüm akışı: oyuncu ilk satırı atlamaya çalışırsa `story:true` satır hızlanır ama atlanmaz; seenLines yazımı satır
  BAŞLADIĞINDA yapılır (çökme olursa kaybolmaz).
- Determinizm: yeni sistemlerde RNG kullanılmaz (roll, zincir, parry, hit-stop kesin). Çark animasyonu kısalsa da sonuç
  RunState RNG'sinden önceden gelir; tekrar oynatma aynı sonucu verir.

## 6. Dependencies

- `Player.cs` (durum makinesi: Normal, Rolling, Pulling, Dead; geçiş tablosu aşağıda), `PlayerTuning.cs`, `Body` (Move),
  `Level` (hit-stop, kamera sarsıntısı, `Burst`), `Enemies.cs` (Hurt/Die, parry sendeleme), `BossFerment.cs`
  (hit-stop, parry zırh, A9), `EnemyDefinition.cs` (state süreleri, `parryable` bayrağı gerekirse StateTiming'e `bool`),
  `GameSession` (PerfectDodge, Parry, HitStop, RunDeath event'leri), `RunState`/kayıt (seenLines), giriş katmanı
  (Roll aksiyonu, rebindable), ölüm akışı UI (yalnız event dinler), `HeirloomRules`/`Stats()` (tabanlar).
- Level designer: Floor 1 haritası paralel yeniden yazılıyor. Roll mesafesi (64 px) ve zıplama 66 px'i dar
  koridor/boşluk tasarımını etkiler; harita yazarına "roll 64 px, havada bir kez" bilgisi verilmeli.
- Yeni dosya yok; `docs/engine-reference` Unity 6.3 notlarına karşı input action API'si doğrulanmalı (kod fazında).

**Oyuncu durum geçişleri (özet):** Normal → Rolling (Roll basıldı ∧ rollCd ≤ 0 ∧ (Grounded ∨ airRolls>0)); Rolling → Normal
(süre bitti ∨ duvar çarpması ∨ ölüm→Dead); Pulling → Rolling (iptal); Rolling ↛ Pulling (roll sırasında dil kapalı);
herhangi → Dead (Hp ≤ 0).

## 7. Tuning Knobs (PlayerTuning / EnemyDefinition alanları ve güvenli aralıklar)

| Alan | Varsayılan | Güvenli aralık | Risk |
|---|---|---|---|
| rollDistance | 64 px | 48-90 | >90 dar odaları atlatır, harita tasarımını bozar |
| rollDuration | 0.22 s | 0.15-0.30 | kısaltılırsa hız tavanı artar |
| rollIFrameStart / rollIFrameDur | 0.02 / 0.16 s | 0-0.06 / 0.08-0.20 | >0.20 bosslarda dokunulmazlık spamı |
| rollCooldown / rollCdMin | 0.55 / 0.25 s | 0.35-1.0 / 0.15-0.4 | <0.35 sürekli i-frame |
| rollDistFloor | 0.7 | 0.5-1.0 | Adalet Kuralı ile birlikte okunur |
| rollExitSpeedMult | 0.6 | 0-1 | |
| perfectDodgeMana / CdRefund / ICD | 15 / 0.30 s / 0.6 s | 0-30 / 0-0.5 / 0.3-1.0 | mana kasılma |
| meleeBuffer / rollBuffer | 0.12 s | 0-0.2 | >0.2 istenmeyen vuruşlar |
| meleeCancelFrom / rollJumpCancelFrom | 0.08 / 0.10 s | 0.04-0.15 | |
| comboDmgMult[3] | 1, 1, 1.4 | bitirici 1.2-1.6 | boss süresi |
| comboCd[3] | 0.30, 0.30, 0.45 s | 0.2-0.6 | |
| comboRangeMult / comboKnockMult (bitirici) | 1.25 / 1.6 | 1.0-1.5 / 1.0-2.0 | |
| comboWindow | 0.45 s | 0.25-0.7 | |
| hitStop (isabet/bitirici/hasar) | 0.04 / 0.07 / 0.06 s | 0-0.08 / 0-0.12 / 0-0.1 | >0.1 yapışkan his |
| hitStopCap | 0.12 s | 0.06-0.2 | |
| shakePx (hasar/bitirici/boss ezme) | 2 / 2 / 3 px | 0-4 | `screenShakeScale` 0-1 erişilebilirlik |
| killManaRefund / armorBreakMana | 8 / 25 | 0-15 / 0-40 | mermi spamı |
| killRollCdRefund | 0.25 s | 0-0.4 | |
| parryWindow / parryStagger / parryMana | 0.10 s / 0.8 s / 25 | 0.06-0.15 / 0.4-1.2 / 0-40 | spam |
| cornerCorrect / ledgeSnap | 4 / 3 px | 0-6 / 0-4 | |
| bossOpenWindow | 0.8 s | 0.4-1.2 | |
| Düşman state süreleri (EnemyDefinition.states) | §3.8 | telegraf ≥ 0.25 s (küçük), ≥ 0.5 s (boss) | tempo-roll bağımlı |
| deathTextSpeedMult / wheelSpinMult / holdToSkip | 3 / 0.4 / 0.5 s | 1-5 / 0.2-1 / 0.3-1 | |

## 8. Acceptance Criteria

**EditMode ile test edilebilir (mantık, görsel yok):**
1. Roll mesafesi/süresi formülü: `distMult` Speed çarpanı 0.35 ve 1.0 için `rollDistFloor` ile kenetlenir; rollSpeed doğru.
2. i-frame penceresi: pencere içinde `Hurt(non-dot)` false, dışında true; DOT her durumda geçer.
3. `_invuln` ve `_rollInv` bağımsızdır; perfect dodge ödülü yalnız roll i-frame'inin engellediği vuruşta ve `ICD` kuralıyla verilir.
4. Havada roll hakkı bir kere; yere/duvara değince yenilenir.
5. Roll bekleme: öldürme/perfect iadesi sayacı 0'ın altına düşürmez, `rollCdMin` korunur.
6. Tampon: bekleme sırasında basılan melee/roll serbest kalınca tam bir kez çalışır; hit-stop sırasında tampon süresi yenmez; son basış kazanır.
7. Zincir: basamak 1→2→3→1; pencere dolunca ve hasarda sıfırlanır; hasar/bekleme/menzil formüle uyar.
8. Yük çakışması: hasar `max` ile alınır, çarpılmaz; StillCharge'sız ve yüklü senaryolarda sayılar beklenen.
9. Yadigar tabanları: 9 yadigar kombinasyonu ve Adalet tabanı ile `rollDistance`, `meleeCooldown`, `DmgMult` hiçbir zaman tabanın altına inmez; Kambur ve Mikro hitbox ile roll Move'u hata vermez.
10. Hit-stop: toplam `hitStopCap`'i aşmaz, dtG=0 sırasında düşman/projectile ilerlemez, bitince devam eder.
11. Deterministik: aynı seed + girdi dizisi iki kez çalıştırılınca aynı Hp/Mana/öldürme sırası (RNG'ye dokunulmadı).
12. Savuşturma (Tier 2): parryable saldırı pencere içinde 0 hasar, pencere dışında normal hasar; `parryable=false` saldırı etkilenmez.
13. Ölüm akışı: `skippable = seen ∨ ¬story`; atlanan satır `seenLines`'a yazılır; aynı seed aynı çark sonucunu verir.

**Yalnız playtest (his):** roll'un "ağır/uçarcasına" hissi; hit-stop tatmin edici ve yapışkan değil; zincir ritmi; melee→roll
iptali ellerde doğal; telegraflar yeni tempoda hâlâ okunur; Floor 1 + boss yeni oyuncuda 4-6 dk; ilk tehlike 30-60 s, ilk ölüm
~2 dk; ölüm akışı hedef süreler (≤8 s / ≤20 s); komik ton korunuyor.

**Kanıt:** player-observable her hikaye için `production/qa/evidence/` altında tutulan ekran görüntüsü + EditMode testleri
`tests/unit/`'e karşılık gelen Unity test kökünde (engine'e göre `Assets/Tests/EditMode/`).

## 9. İlk dilim önerisi (tek oturum, Tier 1)

1. `PlayerTuning` alanları (roll, tampon, hit-stop, shake, kill refund) + varsayılanlar + güvenli aralık `[Range]`.
2. `Player`: Rolling durumu, `_rollInv`, air-roll hakkı, tamponlar, melee→roll iptali, perfect dodge + `GameSession` event'leri.
3. `Level`: hit-stop sayacı ve kamera sarsıntısı; `Enemies.Die`/`Hurt` ve `BossFerment.Hurt` olayları.
4. Öldürme mana iadesi ve roll cd iadesi.
5. Ölüm akışında hızlı yazma + görülmüş satırı tek tuşla atlama + `seenLines`.
6. EditMode testleri (1-6, 9-11, 13) ve bir oynanış ekran görüntüsü. A5-A9 ve düşman tempo ayarı sonraki dilimde.

## 10. Open questions for the user

1. **Roll maliyeti:** yalnız bekleme mi (önerim, mana değil), yoksa mana de harcasın mı? Öneri: yalnız bekleme; mana mermi/dil/alev ile yarışmasın ve düşük mana yadigarlarında roll kullanılamaz hale gelmesin.
2. **Havada roll:** bir kez izin verilsin mi? Öneri: evet, bir kez; platform/duvar akışını artırır, Adalet tabanında bile işler. Harita yazarı bilgilendirilir.
3. **İlk kez görülen hikaye satırları atlanabilsin mi?** Öneri: yalnız hızlandırılabilir, atlanamaz; görülmüşler tek tuşla geçilir ve günlükte okunur kalır.
4. **Düşman/boss tempo değişikliği ne zaman?** Öneri: Sıyrılma ilk dilimde yayınlanıp playtest edildikten sonra (aynı anda değil); çünkü iki değişkeni aynı anda ayarlamak zorluğun nedenini gizler.

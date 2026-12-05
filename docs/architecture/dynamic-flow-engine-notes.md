# Dinamik Akış — Unity motor doğrulaması (Faz 2, yalnız inceleme)

> İncelenen: `docs/architecture/dynamic-flow-sketch.md` §1-§4 (§5-§7 kapsam dışı).
> Motor: Unity 6000.3.30f1 (6.3 LTS; `VERSION.md` kurulu sürümle eşleşiyor). Paketler (`Packages/manifest.json`):
> `com.unity.inputsystem` 1.20.1, `com.unity.ugui` 2.0.0, URP 17.3.0. Cinemachine ve TextMeshPro paketi YOK.
> Referans: `deprecated-apis.md`, `breaking-changes.md`, `modules/input.md`, `modules/ui.md`, `plugins/cinemachine.md`.
> İncelemeci: unity-specialist. Kod değişikliği yapılmadı.

---

## 1. Yapı Unity için uygun mu?

**Karar: evet, yapı korunmalı.** Saf C# mantık sınıfları + tek `MonoBehaviour` (`GameplayDirector.Update`) tarafından
sürülen `Level.Tick` / `Player.Tick`, Unity'de "kendi zamanını sahiplenen oyun döngüsü" kalıbıdır. EditMode test
edilebilirlik ve RNG determinizmi için doğru seçim. Motor-yerli alternatiflerin tek tek değerlendirmesi:

| Konu | Motor-yerli seçenek | Karar | Gerekçe |
|---|---|---|---|
| Hit-stop | `Time.timeScale = 0` | **Tick atlama (taslaktaki) doğru** | `timeScale` küreseldir: `GameplayDirector` kamera yumuşatması (`Time.deltaTime`), `Player/Enemy/Boss` klip oynatımı (`Time.deltaTime`), ileride eklenecek her `deltaTime` kullanıcısı birlikte donar ve geri yüklemeyi unutmak kalıcı bir hata kaynağı olur. Ses `timeScale`'den etkilenmez, yani `timeScale` sesi de "dondurmaz"; avantajı yok. Oyun zaten kendi `dt`'sini tek kapıdan dağıtıyor; dondurmayı da o kapıda yapmak deterministik ve testlidir. Uyarı: aşağıdaki §3.4 (klip oynatımı `Time.deltaTime` kullanıyor) çözülmezse donma görsel olarak eksik kalır. |
| Ekran sarsıntısı | Cinemachine Impulse (`plugins/cinemachine.md` 186) | **El yapımı (taslaktaki) doğru** | Cinemachine kurulu değil; eklemek technical-director onayı gerektiren yeni bağımlılık. Impulse float gürültü üretir, kamera bugün `GameplayDirector.UpdateCamera`'da elle tam piksele yuvarlanıyor; Impulse ya yuvarlamayla kavga eder ya da alt-piksel titreme verir. Deterministik tam piksel tablo bu projede daha basit ve testli. |
| Pixel Perfect Camera (URP 2D) | `PixelPerfectCamera` bileşeni | **Bu dilimde ekleme** | Kamera zaten manuel tam piksel yuvarlıyor. Bileşeni eklemek ortografik boyutu ve yuvarlamayı yeniden sahiplenir, mevcut kamerayı değiştirir; dinamik akış kapsamı değil. Sarsıntı ofseti tamsayı piksel olduğu sürece sonuç aynı. |
| Tut-ve-atla | Input System `Hold` interaction | **El yapımı `HoldGate` doğru** | UI girdisi (`UIInput`) bugün `InputAction` değil doğrudan `Keyboard.current`/`Gamepad.current` okuyor; `Hold` için ayrı aksiyon + `performed` geri çağrısı gerekir, EditMode'da saf test edilemez ve `holdToSkip` ayarını runtime'da `InputAction` etkileşim dizgisine yazmayı gerektirir. `HoldGate` saf mantık, testli, `FlowTuning`'den beslenir. Şart: §3.3'teki "taze basış" kuralı. |
| Tamponlar | `InputAction.performed` geri çağrıları | **Yoklama (`WasPressedThisFrame`) doğru** | Geri çağrılar Input System güncellemesinde (Update başından önce) gelir; mevcut kod tamamen yoklama tabanlı, karışık model sıra hatası doğurur. Yoklama + `SampleInput` tek noktası yeterli. |
| Daktilo | TMP `maxVisibleCharacters` | **Bu dilimde legacy `Text` ile kal** (RECOMMENDED: ileride TMP) | `deprecated-apis.md` 29 `Text`'i TMP/UI Toolkit lehine eskimiş sayıyor ama ugui 2.0.0'da hâlâ var ve derleniyor; TMP geçişi tüm UI'yı ve fontu etkiler, kapsam dışı. Legacy `Text` için §3.5'teki saydam kuyruk yöntemi zorunlu. |

## 2. Eskimiş / değişmiş API kontrolü (6.3, Input System 1.20.1)

- `InputAction.WasPressedThisFrame()` / `IsPressed()` / `ReadValue<T>()`: eskimiş listesinde yok; projede derlenip
  çalışıyor. Referans dizini yalnız kontrol düzeyindeki `wasPressedThisFrame`'i örnekliyor ve Input System 1.11
  belgesine dayanıyor; 1.20.1'e özgü davranış referansta **doğrulanmamış**. Projedeki derleme kanıt olarak kabul.
  Davranış notu: "bu kare" Input System güncelleme döngüsüne göredir (varsayılan Dynamic Update); okuma `Update`
  içinde yapıldığı sürece doğru. `FixedUpdate`'e taşınmamalı.
- `new InputAction(...)` + `AddBinding` + `Enable/Disable/Dispose`: geçerli. Yeni `Roll` aksiyonu `GameInput`
  kurucusunda oluşturulup **Enable, Disable ve Dispose listelerinin üçüne de** eklenmeli (`GameInput.cs:42`);
  eksik `Dispose` Play Mode çıkışında "InputAction not disposed" sızıntısı/uyarısı verir.
- `InputSystemUIInputModule`: projede kullanılmıyor (uGUI tıklama yerine `UIInput` doğrudan cihaz okuyor). Bu dilim
  EventSystem eklemiyor; eklenirse `StandaloneInputModule` DEĞİL `InputSystemUIInputModule` kullanılmalı.
- `Time.unscaledDeltaTime`: geçerli, eskimiş değil (`UIController.cs:92` zaten kullanıyor). Ancak kenetlenmemiş;
  pencere odağı kaybı / yükleme sonrası tek karede çok büyük gelebilir (§3.6).
- `ScriptableObject` + `[Range]`, `[Header]`, `[Tooltip]`: değişmedi. `[Range]` yalnız Inspector kaydırıcısıdır;
  serileştirmede ve runtime'da değeri **kenetlemez**.
- `Application.targetFrameRate = 60` (`GameBootstrap.cs:20`): geçerli; ancak masaüstünde `QualitySettings.vSyncCount`
  > 0 iken yok sayılır (genel Unity davranışı; referans dizininde geçmiyor, **doğrulanmamış** işaretli).
- `FindFirstObjectByType` (`GameplayDirector.cs:44`): 6.x'te doğru isim (mevcut, değişmiyor).

## 3. Riskler

### 3.1 Yeni alanların mevcut `.asset` dosyalarında serileştirilmesi
- `PlayerTuning`, `WheelTuning`, yeni `FlowTuning`: Unity `ScriptableObject`'i önce oluşturur (alan başlatıcıları
  çalışır), sonra YAML'daki anahtarları üzerine yazar. YAML'da olmayan yeni alanlar başlatıcı değerini alır. Taslağın
  §0 iddiası **doğru**. Dosya, biri onu kirletip kaydedene kadar diskte eski kalır; bu sorun değil.
- `DialogueLine` (`[Serializable]` düz sınıf, liste elemanı): Unity bunları da kurucu ile oluşturur, başlatıcılar
  uygulanır. Taslağın "varsayılan `false` = story" seçimi başlatıcıya bile bağlı olmadığı için en sağlam yol.
- Risk 1: alan **yeniden adlandırılırsa** veri kaybolur. Taslak sonrası bir isim değişirse `[FormerlySerializedAs]`.
- Risk 2: `[Range]` kenetlemediği için elle düzenlenmiş veya eski bir asset `rollDuration = 0` taşıyabilir →
  `RollMath.RollSpeed` sıfıra böler. Bölen ve sayaç alanları mantık tarafında da kenetlenmeli.
- Risk 3: `GameDatabase.flowTuning == null` için `ScriptableObject.CreateInstance<FlowTuning>()` geri dönüşü
  çalışır ama sahipsiz nesnedir; `GameSession` ömrü boyunca bir kez oluşturulmalı (her kat değil).

### 3.2 Domain reload / statik durum
- Yeni sınıfların hiçbiri statik durum taşımıyor (`SeenLog` `GameSession` örneğinde, statik sınıflar saf fonksiyon).
  Domain reload kapalı Play Mode'da güvenli. Şart: `GameSession.PerfectDodge` gibi örnek event'lerine abone olan
  UI, `OnDestroy`'da çıkmalı (mevcut `FloorRequested` kalıbı gibi).
- `GameInput` örneği `GameplayDirector` ömründe; `Roll` eklenmesi yeni statik getirmiyor.

### 3.3 Girdi ve donma etkileşimi
- `Player.Tick` bugün `Jump`, `Melee`, `Bolt`, `Flame` basışlarını doğrudan okuyor (`Player.cs:156-177`). Taslak
  yalnız Jump/Melee/Roll'u tampona alıyor; **Bolt ve Flame basışları donma karesinde kaybolur**. Bunlar da
  `SampleInput`'ta "son Tick'ten beri basıldı" mandalına alınmalı ve Tick'te tüketilmeli.
- `HoldGate`: bir önceki balonu ilerletmek için basılı tutulan tuş (veya Hub'da zıplama için tutulan Space) yeni
  balon açıldığında hemen tutma süresini doldurur → istenmeden zincirleme atlama. Kapı yalnız balon göründükten
  SONRA başlayan basışı saymalı (önce bir "bırakıldı" görülmeli).
- Tampon sırası: aynı karede önce `Tick(dtReal)` sonra `Press` uygulanmalı; tersi pencereyi bir kare kısaltır.
- Faz `Playing/Hub` dışına çıkınca (`GameplayDirector.Update:74`) `Level.Tick` çağrılmaz; tamponlar ve hit-stop
  donmuş kalır ve faz geri gelince bayat basış tetiklenir. Faz değişiminde/`Build`'de temizlenmeli.

### 3.4 Klip oynatımı donmayı deliyor
- `Player.cs:394-397`, `Enemies.cs:119`, `BossFerment.cs:277` sprite kliplerini `UnityEngine.Time.deltaTime` ile
  ilerletiyor. Taslak §2 adım 5 donma karesinde "Sync'ler" çalıştırıyor → hit-stop sırasında animasyonlar akmaya
  devam eder, donma hissi kaybolur. Sync/klip yolu oyun `dtG`'sini (donukken 0) almalı. Bu `Grounded` sorunuyla
  karışmaz: yalnız görsel sayaçtır, `Move` çağırmaz.

### 3.5 Legacy `Text` + zengin metin + kısmi gösterim
- `text.Substring(0, n)` açık bir `<color=...>`/`<b>` etiketinin ortasından kesebilir; legacy `Text` bozuk etiketi
  düz metin olarak basar. Ayrıca kısa metin her karakterde yeniden satır kaydırır: kelime satır sonuna yazılırken
  bir alt satıra zıplar.
- Doğru yöntem: metnin TAMAMI her zaman yerleşir; görünmeyen kuyruk `<color=#RRGGBB00>…</color>` ile saydam yapılır
  ve `Visible` yalnız etiket DIŞI karakterleri sayar (etiketleri atlayan küçük bir tarayıcı; saf mantık, testli).
  Gövdedeki açık etiketler kuyruk etiketinden önce kapatılıp sonra yeniden açılmalı (iç içe sıra korunur).
- `Text.supportRichText` açık olmalı (varsayılan açık; runtime-built `Text` için açıkça set edilmesi önerilir).
- Allocation: dize yalnız `Visible` değiştiğinde yeniden kurulmalı (`StringBuilder` tekrar kullanımı), her kare değil.

### 3.6 Kare hızı bağımsızlığı (targetFrameRate 60 vs kilitsiz / vSync)
- Tamponlar (0.12 s) saniye tabanlı ve gerçek dt ile azaldığı için kare hızından bağımsız; 60 Hz'de ~7 kare, 144 Hz'de
  ~17 kare, aynı süre. Sorun yok.
- Hit-stop nicemleme: `HitStop.Advance` donukken tüm kareyi 0 döndürüyor. 60 Hz'de `hitStopKill 0.03` = 1.8 kare →
  kalan süre bir kare boyunca daha tam karayı yutar; donma 1 ya da 2 kare olur, faz bağımlı. 144 Hz'de aynı değer
  ~4 kare ve doğru. Çözüm: `Advance` kalan payı geri versin: `dtG = max(0, dtReal − Remaining)` (donma bittiği
  karede kalan süre simülasyona akar). Böylece toplam simülasyon zamanı kare hızından bağımsız olur.
- `maxDelta = 1/30` kenetlemesi: 30 fps altında oyun yavaşlar (mevcut, kabul). Hit-stop ve tamponlar da kenetli
  dt ile azalır; tutarlı. `UpdateCamera` kenetsiz `Time.deltaTime` alıyor; sarsıntı `Level.Tick`'te ilerlediği için
  bu fark sarsıntıyı etkilemez.
- UI `unscaledDeltaTime` kenetsiz: odak kaybı sonrası tek kare 1+ s olabilir → `HoldGate` kendiliğinden tetiklenir,
  `TextReveal` anında biter. UI dt'si de kenetlenmeli (ör. `min(unscaledDeltaTime, 0.1)`).
- `ScreenShake` deseni `floor(elapsed/shakeStep)` ile seçiliyor: aynı dt dizisinde deterministik; farklı kare
  hızlarında örneklenen desen adımları farklı olabilir. Görsel, kabul edilebilir; testler sabit dt dizisi kullanmalı.

### 3.7 Sarsıntı ofsetinin takılı kalması
- `Shake.Tick` yalnız `Level.Tick`'te ilerliyor ama `UpdateCamera` her kare çalışıyor. Faz `Playing` dışına geçtiği
  karede sarsıntı aktifse ofset o değerde takılı kalır. Faz `Playing/Hub` değilse ofset (0,0) olmalı veya
  `Shake.Clear()` çağrılmalı. Ofset `_camPx`'e geri yazılmamalı (yumuşatmayı kirletir), yalnız son konuma eklenmeli.

## 4. Taslağa gerekli değişiklikler

1. REQUIRED — `HitStop.Advance` donmanın bittiği karede kalan payı döndürsün: `dtG = max(0, dtReal − RemainingBefore)`; test: 60 Hz ve 144 Hz dizilerinde toplam dtG eşit.
2. REQUIRED — `SampleInput` Bolt ve Flame (ve gelecekteki her `WasPressedThisFrame`) basışlarını Tick'e kadar mandallasın; `Player.Tick` içinde doğrudan `WasPressedThisFrame` kalmasın.
3. REQUIRED — Donma karesinde Player/Enemy/Boss klip oynatımı `Time.deltaTime` yerine `dtG` (donukken 0) alsın; §2 adım 5'teki "Sync'ler" buna göre güncellensin.
4. REQUIRED — `HoldGate` yalnız balon göründükten sonra başlayan basışı saysın (önce bırakma görülmeli); `DeathFlowTests`'e "önceden basılı tuş atlamaz" vakası eklensin.
5. REQUIRED — `DialogueBubble` kısmi gösterimi `Substring` değil saydam-kuyruk yöntemiyle yapılsın; `Visible` etiket dışı karakter sayar, etiket tarayıcısı `TextReveal` yanında saf mantık olarak test edilsin.
6. REQUIRED — `GameInput.Roll` Enable, Disable ve Dispose listelerinin üçüne de eklensin.
7. REQUIRED — Faz `Playing/Hub` dışına çıkınca veya `Build`'de `ActionBuffer.Clear`, jump `_buffer = 0`, `HitStop.Clear`, `Shake.Clear` çağrılsın; `UpdateCamera` bu fazlarda sarsıntı ofseti eklemesin.
8. REQUIRED — `RollMath`/`RollState` bölen ve süre alanlarını mantık tarafında kenetlesin (`rollDuration`, `shakeStep` > ε); `[Range]` runtime'da kenetlemez.
9. RECOMMENDED — Tampon sırası belgelensin: aynı karede önce `Tick(dtReal)`, sonra `Press`.
10. RECOMMENDED — UI tarafındaki `unscaledDeltaTime` `TextReveal`/`HoldGate`'e verilmeden önce kenetlensin (ör. 0.1 s).
11. RECOMMENDED — `FlowTuning` geri dönüş örneği `GameSession` kurucusunda bir kez oluşturulsun ve paylaşılsın.
12. RECOMMENDED — Sarsıntı ofseti `_camPx`'e yazılmasın, yalnız yuvarlanmış son kamera konumuna eklensin (taslak §4 "kenetlemeden SONRA" ile uyumlu; açıkça yazılsın).
13. RECOMMENDED — Runtime-built `Text` bileşenlerinde `supportRichText = true` açıkça set edilsin.
14. RECOMMENDED — Cinemachine, PixelPerfectCamera ve TMP bu dilimde EKLENMESİN; TMP geçişi (`maxVisibleCharacters`) ayrı bir karar olarak technical-director'a gitsin.
15. RECOMMENDED — Input System 1.20.1 referans dizininde (`modules/input.md`, 1.11 kaynaklı) doğrulanmamış; `/setup-engine` ya da referans yenilemesinde güncellensin.

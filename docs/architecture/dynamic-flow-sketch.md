# Dinamik Akış — Tier 1 mimari taslağı (yalnız taslak, kod yok)

> Kaynak: `design/gdd/dynamic-flow.md` §3.2-3.5, §3.11, §4, §5, §7, §8, §9, §10.
> Kapsam: A1 Sıyrılma, A2 tamponlar + melee→roll iptali, A3 hit-stop + deterministik sarsıntı (+`screenShakeScale`),
> A4 öldürme ivmesi, B1 ölüm akışı hızlandırma / tut-ve-atla / görülen satırlar. A5-A9, B2 ve düşman tempo (A7) YOK.
> Motor: Unity 6000.3.30f1. Kod kökü `Assets/_Project/Scripts/`, test kökü `Assets/_Project/Tests/EditMode/`
> (mevcut `IstenmeyenMiras.Tests.EditMode` asmdef, `IstenmeyenMiras.Runtime`'a referans veriyor).
> Durum: onay bekliyor. Bu belge kodu okuyarak yazıldı; §6, GDD'nin gerçek kodla çeliştiği yerleri listeler.

---

## 0. Koddan çıkan, tasarımı etkileyen olgular (kısa)

- `Player` bir MonoBehaviour değil; `Body`'den türeyen düz C# sınıfı. `Level.Tick(dt)` → `Player.Tick(dt)`. Kamera ayrı betik
  değil, `GameplayDirector.UpdateCamera` içinde (tam piksele yuvarlıyor).
- `Body.Move(Vector2.zero)` `Grounded`'ı **false** yapar (`hy` false olduğu için). Yani hit-stop sırasında simülasyonu
  `dt = 0` ile çağırmak koyote/zemin durumunu bozar: dondurma "Tick'i atla" biçiminde olmalı, "dt=0 ile çağır" değil.
- Girdi `InputAction.WasPressedThisFrame()` ile `Player.Tick` içinde okunuyor. Hit-stop'ta Tick atlanırsa basışlar kaybolur:
  girdi örnekleme Tick'ten ayrılmalı ve gerçek dt ile her kare çalışmalı.
- Ters C anlık: isabet basış karesinde çözülüyor, `_meleeAnim` 0.15 s yalnız görsel, hareket kilidi yok. "Toparlanmayı
  iptal" edilecek bir kilit yok (bkz. §6).
- `Hurt(...)` kaynak kimliği almıyor; temas hasarı (`Enemy.ContactDamage`) her kare yeniden deneniyor.
- `PickleBomber` ölümü `Die()`'ı atlıyor (`Explode` → `S.Exploded` → `Dead = true`); `Hit` kimin vurduğunu taşımıyor.
- `DialogueLine`'da kimlik ve `story` bayrağı yok; metin bugün daktilo efekti olmadan ANINDA görünüyor
  (`DialogueBubble.Set`, `WheelScreen` notu). `HubOverlay` Esc ile bütün balonları atlıyor (ilk kez görülenler dahil).
- `RunState`, `GameSession.NewRun` ile (game over → yeniden başla) tamamen yenileniyor.
- Var olan `PlayerTuning.asset`'e yeni alan eklenince Unity eksik anahtarlar için C# alan başlatıcısındaki değeri
  kullanır; kullanıcı düzenlemeleri ezilmez. `DefaultDataGenerator` zaten "varsa dokunma" kuralıyla çalışıyor.
- Input: projede kullanılan `InputAction.WasPressedThisFrame/IsPressed/ReadValue`, `Keyboard.current.xKey.isPressed /
  wasPressedThisFrame` `docs/engine-reference/unity/deprecated-apis.md` ve `modules/input.md` ile uyumlu (eski `Input.*`
  yok). `InputAction.WasPressedThisFrame()` referans belgede ayrıca geçmiyor; projede zaten derlenip çalışıyor, yeni bir
  API kullanılmıyor. Rebind için `ApplyBindingOverride` / `PerformInteractiveRebinding` (`modules/input.md` 255) yeterli.

---

## 1. Sınıflar / yapılar

Saf mantık `Scripts/Runtime/Logic/` altında, namespace `IstenmeyenMiras`, MonoBehaviour yok, `UnityEngine.Random` yok,
yalnız `Mathf`/`Vector2` kullanır. Hepsi EditMode'da Level kurulmadan test edilir. Sayılar `PlayerTuning` /
`FlowTuning`'den gelir; sınıflar tuning referansını kurucuda alır (DI, singleton yok).

### 1.1 `RollState` (Logic/RollState.cs) — A1

Sıyrılmanın zaman çizelgesi, i-frame, bekleme, hava hakkı ve perfect-dodge ICD'si.

```csharp
public enum RollEndReason { Timeout, Wall, JumpCancel, Hurt, Death }

public sealed class RollState
{
    public RollState(PlayerTuning t);
    public bool IsRolling { get; }
    public float Elapsed { get; }                 // roll başından beri (s)
    public float Direction { get; }               // -1 / +1
    public float Speed { get; }                   // px/s, başlangıçta sabitlenir
    public bool StartedInAir { get; }             // havada başladıysa Vel.y = 0 tutulur
    public bool IFrameActive { get; }             // RollMath.IsIFrame(Elapsed, t)
    public bool CanJumpCancel { get; }            // Elapsed >= rollJumpCancelFrom
    public float CooldownRemaining { get; }
    public bool AirRollAvailable { get; }

    public bool CanStart(bool grounded);          // !IsRolling && CooldownRemaining <= 0 && (grounded || AirRollAvailable)
    public bool TryStart(float dir, bool grounded, float spdMult); // hava hakkını harcar, Speed = RollMath.RollSpeed(...)
    public void Tick(float dtGame);               // Elapsed, bekleme, ICD; süre dolunca End(Timeout)
    public void End(RollEndReason reason);        // bekleme roll BİTİNCE tam başlar (rollCooldown)
    public void ResetAirRoll();                   // yere / duvara değince
    public void Refund(float seconds);            // kalan beklemeden düşer; toplam bekleme rollCdMin altına inmez, 0 altına inmez
    public bool TryConsumePerfectDodge();         // ICD bitmişse true ve ICD'yi başlatır (perfectDodgeICD)
    public void Reset();                          // kat yeniden kurulunca
}
```

### 1.2 `RollMath` (Logic/RollMath.cs) — §4 formülleri

```csharp
public static class RollMath
{
    public static float DistMult(float spdMult, float floor);                 // clamp(spdMult, floor, 1)  (spdMult = S / S0 = PlayerStats.SpdMult × geçici)
    public static float RollSpeed(float distance, float duration, float distMult); // distance · distMult / duration
    public static bool IsIFrame(float t, float start, float dur);             // start <= t < start + dur
}
```

Not: `S/S0` için `PlayerStats.Speed / tuning.speedBase` kullanılır (zemin/sirke geçici çarpanları dahil, Adalet tabanından
geçmiş hâli). `speedCapMult 1.15` gibi >1 değerler 1'e kenetlenir.

### 1.3 `ActionBuffer` (Logic/ActionBuffer.cs) — A2

Tek yuvalı melee/roll tamponu. Gerçek dt ile azalır.

```csharp
public enum BufferedAction { None, Melee, Roll }

public sealed class ActionBuffer
{
    public BufferedAction Pending { get; }
    public float Remaining { get; }
    public void Press(BufferedAction a, float window);   // son basış kazanır, önceki silinir
    public void Tick(float dtReal);                      // Remaining -= dtReal; 0'da None
    public bool TryConsume(BufferedAction a);            // Pending == a ise tüketir (tam bir kez)
    public void Clear();                                 // hasar alınca
}
```

Zıplama tamponu (`_buffer`, `jumpBuffer`) ayrı kalır (bkz. §6 madde 6); yalnız azaltımı gerçek dt'ye taşınır.

### 1.4 `HitStop` (Logic/HitStop.cs) — A3

```csharp
public sealed class HitStop
{
    public HitStop(PlayerTuning t);           // cap = hitStopCap
    public float Remaining { get; }
    public bool Frozen => Remaining > 0f;
    public void Add(float seconds);           // Remaining = min(cap, Remaining + seconds)
    public float Advance(float dtReal);       // dtG = Frozen ? 0 : dtReal; sonra Remaining -= dtReal
    public void Clear();                      // Torun ölünce (ölümün 0.25 s'i ile üst üste binmez)
}
```

### 1.5 `ScreenShake` (Logic/ScreenShake.cs) — A3

Deterministik: sabit 8 yönlü desen tablosu, indeks `floor(elapsed / shakeStep)`, genlik doğrusal sönümlenir, sonuç tam
piksele yuvarlanır. RNG yok, zaman dışında girdi yok.

```csharp
public sealed class ScreenShake
{
    public ScreenShake(float stepSeconds);                 // PlayerTuning.shakeStep
    public void Add(float px, float duration);             // daha güçlü/uzun olan kazanır (toplanmaz)
    public void Tick(float dtReal);                        // hit-stop sırasında da ilerler (görsel)
    public Vector2Int Offset(float scale);                 // scale = screenShakeScale (0..1); 0 → (0,0)
    public void Clear();
}
```

### 1.6 `KillMomentum` (Logic/KillMomentum.cs) — A4

```csharp
public static class KillMomentum
{
    public static float ManaAfterKill(float mana, float manaMax, float refund);   // min(manaMax, mana + refund)
    public static void ApplyKill(RollState roll, PlayerTuning t);                 // roll.Refund(killRollCdRefund)
}
```

Küre olasılıkları değişmez; iade küre değil doğrudan mana (mıknatıs/itici ile çakışmaz).

### 1.7 `PlayerMotion` + `PlayerMotionRules` (Logic/PlayerMotion.cs) — açık geçiş tablosu

```csharp
public enum PlayerMotion { Normal, Rolling, Pulling, Dead }
public static class PlayerMotionRules
{
    public static bool Allowed(PlayerMotion from, PlayerMotion to);
}
```

| from \ to | Normal | Rolling | Pulling | Dead |
|---|---|---|---|---|
| Normal | — | evet (koşullar RollState.CanStart) | evet (dil duvara) | evet |
| Rolling | evet (Timeout/Wall/JumpCancel/Hurt) | — | **hayır** | evet |
| Pulling | evet (çekiş bitti/hasar) | evet (roll iptal eder) | — | evet |
| Dead | hayır | hayır | hayır | — |

`Player` bugünkü `_pulling` bool'u yerine `PlayerMotion _motion` alanını tutar ve her geçişi bu tabloyla doğrular.

### 1.8 B1 saf mantığı (Logic/DeathFlow.cs)

```csharp
public sealed class SeenLog                       // GameSession ömrü (NewRun'dan sağ çıkar), diske yazılmaz
{
    public bool IsSeen(DialogueLine line);        // referans eşitliği
    public void MarkSeen(DialogueLine line);      // satır BAŞLADIĞINDA çağrılır (§5)
    public int WheelSpinsShown { get; }
    public void MarkWheelShown();
}

public static class LineGate
{
    public static bool Skippable(bool seen, bool story);        // seen || !story
    public static bool IsStory(DialogueLine line);              // line != null && !line.skippableUnseen
}

public sealed class TextReveal                    // daktilo: görünür karakter sayısı
{
    public void Start(int length, float charsPerSecond);        // cps <= 0 → anında tam
    public void Tick(float dtUnscaled);
    public int Visible { get; }
    public bool Complete { get; }
    public void CompleteNow();
}

public sealed class HoldGate                      // tut-ve-atla
{
    public HoldGate(float holdSeconds);
    public bool Tick(bool held, float dtUnscaled);              // basılı süre >= holdSeconds olduğu karede bir kez true; bırakınca sıfırlanır
}

public enum BubbleCommand { None, RevealAll, Advance, SkipSeen }
public static class BubbleAdvance
{
    // Bir balon için girdiden komuta karar: ilk kez görülen story satırı hiçbir girdiyle atlanmaz, yalnız RevealAll/Advance.
    public static BubbleCommand Decide(bool revealComplete, bool skippable, bool confirm, bool skip, bool holdFired);
}

public static class WheelPacing
{
    public static float SpinDuration(float baseDuration, int wheelsShown, float laterMult); // wheelsShown == 0 ? base : base * laterMult
    public static float RevealCps(float baseCps, bool seen, float seenMult);                // seen ? base * seenMult : base
}
```

`BubbleAdvance.Decide` kuralları: reveal bitmemişse confirm/skip/hold → `RevealAll`; bitmişse confirm → `Advance`;
skip veya hold ve `skippable` → `SkipSeen` (art arda görülmüş balonları geçer, ilk görülmemiş story balonunda durur);
skip/hold ve `!skippable` → `None` (hızlandırma zaten yapıldı, atlama yok).

### 1.9 Veri

- `PlayerTuning` (mevcut) yeni alanlar — §3 tablosunda tam liste.
- `FlowTuning` (YENİ ScriptableObject, Data/FlowTuning.cs): `revealCharsPerSecond` 60, `deathTextSpeedMult` 3 [1-5],
  `holdToSkip` 0.5 [0.3-1], `wheelSpinMult` 0.4 [0.2-1], `screenShakeScale` 1 [0-1] (Erişilebilirlik başlığı).
- `GameDatabase.flowTuning` alanı. Null ise `GameSession`, `ScriptableObject.CreateInstance<FlowTuning>()` ile
  başlatıcı varsayılanlarını kullanır (sayı tek yerde: sınıf başlatıcıları).
- `DialogueLine.skippableUnseen` (bool, varsayılan false = story). Ters isimlendirme bilinçli: mevcut asset'lerde alan
  yoksa false gelir, yani bugünkü tüm satırlar "story" sayılır; başlatıcı davranışına güvenmeye gerek kalmaz.
- `Hit.FromPlayer` (bool) — öldürme kredisi.
- `WheelTuning.settleDuration` 0.7 (bugün `WheelScreen`'de sabit 0.7f; B1 hızlarıyla aynı yere taşınır).

### 1.10 Bağlantı noktaları (mevcut sınıflara eklenen üyeler)

```csharp
// GameSession
public SeenLog Seen { get; }                       // kurucuda bir kez; NewRun'da YENİLENMEZ
public FlowTuning Flow { get; }
public float ScreenShakeScale;                     // Flow.screenShakeScale ile başlar; ileride ayar menüsü yazar
public event Action<Vector2> PerfectDodge;         // UI/ses/VFX dinler
public void ReportPerfectDodge(Vector2 positionPx);

// Level
public readonly HitStop HitStop; public readonly ScreenShake Shake;
public void Feedback(float hitStop, float shakePx, float shakeDur); // Hub'da no-op (IsHub)

// Player
public void SampleInput(float dtReal);             // girdileri okur, tamponları gerçek dt ile azaltır
public void Tick(float dtGame);                    // mevcut; artık yalnız donmamış karelerde çağrılır
public void OnKill();                              // A4: mana + roll cd iadesi
public PlayerMotion Motion { get; }
public bool IsRolling { get; }

// GameInput
public readonly InputAction Roll;                  // <Keyboard>/leftShift, <Gamepad>/buttonEast

// UIInput
public static bool ConfirmHeld();                  // Space/Enter/gamepad South isPressed (E hariç: E kapı/etkileşim)
```

---

## 2. Veri akışı

```
Keyboard/Gamepad
   │ GameInput (InputAction: Move, Jump, Melee, Bolt, Flame, Interact, Roll*)
   ▼
GameplayDirector.Update  dtReal = min(Time.deltaTime, maxDelta)
   ▼
Level.Tick(dtReal)
   1. Player.SampleInput(dtReal)        ── Jump → _buffer; Melee/Roll → ActionBuffer.Press (tek yuva, son basış kazanır)
                                           ActionBuffer.Tick(dtReal), _buffer -= dtReal   (hit-stop'ta da)
   2. Shake.Tick(dtReal)
   3. dtG = HitStop.Advance(dtReal)
   4. Player.Dead ? → HitStop.Clear(); Player.Tick(dtReal) (0.25 s ölüm sayacı); Sync; return
   5. HitStop.Frozen ? → yalnız _fx.Tick(dtReal) (parlamalar ilerler) + Sync'ler; return   (Move çağrılmaz)
   6. Time += dtG; Player.Tick(dtG) → düşmanlar, boss, raflar, bölgeler, mermiler, küreler (hepsi dtG)
        Player.Tick içinde durum makinesi:
          Normal ─(Roll tüketildi ∧ CanStart ∧ meleeAge ≥ meleeCancelFrom)→ Rolling
          Rolling: Vel.x = Dir·Speed; havada başladıysa Vel.y = 0; Move; duvar → End(Wall);
                   CanJumpCancel ∧ jump tamponu ∧ (koyote ∨ duvar) → End(JumpCancel) + zıplama
                   bitiş: Vel.x = Dir·Speed·rollExitSpeedMult; tampondaki Melee çalışır
          Pulling ─(Roll)→ Rolling (çekiş iptal)
        Hurt(...) (non-DOT): _invuln > 0 → false (ödül yok)
                             roll.IFrameActive → roll.TryConsumePerfectDodge() ? (Mana += perfectDodgeMana,
                                 roll.Refund(perfectDodgeCdRefund), L.Feedback(hitStopPerfectDodge,0,0),
                                 Session.ReportPerfectDodge(Center)) ; return false
                             aksi: hasar, ActionBuffer.Clear(), roll.End(Hurt), L.Feedback(hitStopHurt, shakeHurtPx, shakeHurtDur)
   ▼                                        ▲
Enemy.Hurt (lethal ∧ hit.FromPlayer) ───────┘ L.Player.OnKill() → KillMomentum (mana +8, roll cd −0.25)
                                              L.Feedback(hitStopKill, shakeKillPx, shakeKillDur)
Player.Melee (bir vuruşta ≥1 hedef)        → L.Feedback(hitStopMelee|Heavy|Boss, …)
BossFerment.Hurt (zırh 0'a indi)           → L.Player.AddMana(armorBreakMana)
BossFerment.TickSlam (iniş)                → L.Feedback(0, shakeSlamPx, shakeSlamDur)
   ▼
GameplayDirector.UpdateCamera: tam piksel kamera + Shake.Offset(session.ScreenShakeScale)  (Vector2Int, px)
GameplayDirector.WriteSession: Hp/Mana (+ isteğe bağlı RollCd01, bkz. §4 not)
   ▼
GameSession (event'ler: PhaseChanged, PerfectDodge; alanlar: Seen, Flow, ScreenShakeScale)
   ▼
UI (yalnız okur / Request* çağırır):
   WheelScreen: not → TextReveal + BubbleAdvance (Seen), dönüş süresi WheelPacing.SpinDuration(…, Seen.WheelSpinsShown, wheelSpinMult)
   HubOverlay : Dede balonları → Present() anında Seen.MarkSeen; Esc/tut-ve-atla yalnız görülmüş balonlarda
   DialogueBubble: Visible karakter kadar metin gösterir
```

---

## 3. Dosya listesi (onaylanacak değişiklik seti)

### 3.1 OLUŞTURULACAK

| Dosya | Özet |
|---|---|
| `Assets/_Project/Scripts/Runtime/Logic/RollState.cs` | §1.1 roll zaman çizelgesi, i-frame, bekleme (bitişte başlar, `rollCdMin` korunur), hava hakkı, perfect-dodge ICD |
| `Assets/_Project/Scripts/Runtime/Logic/RollMath.cs` | §4 formülleri: `DistMult`, `RollSpeed`, `IsIFrame` |
| `Assets/_Project/Scripts/Runtime/Logic/ActionBuffer.cs` | Tek yuvalı melee/roll tamponu, gerçek dt |
| `Assets/_Project/Scripts/Runtime/Logic/HitStop.cs` | Üst sınırlı hit-stop sayacı, `Advance` → dtG |
| `Assets/_Project/Scripts/Runtime/Logic/ScreenShake.cs` | Sabit desen tablolu deterministik tam-piksel sarsıntı |
| `Assets/_Project/Scripts/Runtime/Logic/KillMomentum.cs` | Öldürme mana iadesi + roll bekleme iadesi |
| `Assets/_Project/Scripts/Runtime/Logic/PlayerMotion.cs` | `PlayerMotion` enum + açık geçiş tablosu |
| `Assets/_Project/Scripts/Runtime/Logic/DeathFlow.cs` | `SeenLog`, `LineGate`, `TextReveal`, `HoldGate`, `BubbleAdvance`, `WheelPacing` |
| `Assets/_Project/Scripts/Runtime/Data/FlowTuning.cs` | B1 hızları + `screenShakeScale` ScriptableObject (`[Range]` güvenli aralıklar) |
| `Assets/_Project/Tests/EditMode/RollStateTests.cs` | AC1-5: formül, i-frame penceresi, hava hakkı, bekleme/iade tabanı, ICD |
| `Assets/_Project/Tests/EditMode/ActionBufferTests.cs` | AC6: tam bir kez, son basış kazanır, Clear, gerçek dt |
| `Assets/_Project/Tests/EditMode/HitStopTests.cs` | AC10: üst sınır, dtG=0, bitince devam, Clear |
| `Assets/_Project/Tests/EditMode/ScreenShakeTests.cs` | Determinizm (aynı zaman dizisi → aynı ofset), scale 0 → 0, tam piksel, sönüm |
| `Assets/_Project/Tests/EditMode/KillMomentumTests.cs` | Mana tavanı, cd iadesi tabanı |
| `Assets/_Project/Tests/EditMode/PlayerMotionRulesTests.cs` | Geçiş tablosu (Rolling↛Pulling, Dead↛*) |
| `Assets/_Project/Tests/EditMode/RollHeirloomFloorTests.cs` | AC9: 9 yadigar + Adalet tabanı ile `DistMult ≥ rollDistFloor`, `MeleeCooldown`/`DmgMult` taban altına inmez |
| `Assets/_Project/Tests/EditMode/DeathFlowTests.cs` | AC13: `Skippable`, SeenLog, BubbleAdvance, TextReveal, HoldGate, WheelPacing |
| `Assets/_Project/Tests/EditMode/Gameplay/RollCollisionTests.cs` | AC9 ikinci yarı: `TileWorld.MoveX` ile roll yer değiştirmesi Kambur (hunchHitbox) / Mikro (6×9) / temel kutuda duvara girmeden durur |

(Unity her `.cs` için `.meta`'yı kendisi üretir; elle yazılmaz.)

### 3.2 DÜZENLENECEK

| Dosya | Özet |
|---|---|
| `Scripts/Runtime/Data/PlayerTuning.cs` | Yeni `[Header]` grupları + `[Range]`'li alanlar (aşağıdaki tablo) + `rollClip` (Görsel) |
| `Scripts/Runtime/Data/DialogueSet.cs` | `DialogueLine.skippableUnseen` (bool, tooltip: "İlk görülüşte de atlanabilir; varsayılan: hikaye satırı") |
| `Scripts/Runtime/Data/WheelTuning.cs` | `settleDuration` 0.7 (bugünkü sabit) |
| `Scripts/Runtime/Flow/GameDatabase.cs` | `public FlowTuning flowTuning;` |
| `Scripts/Runtime/Flow/GameSession.cs` | `Seen`, `Flow`, `ScreenShakeScale`, `PerfectDodge` event, `ReportPerfectDodge`; `Seen` NewRun'da korunur |
| `Scripts/Runtime/Gameplay/GameInput.cs` | `Roll` aksiyonu (leftShift, gamepad buttonEast); Enable/Disable/Dispose listeleri |
| `Scripts/Runtime/Gameplay/WorldObjects.cs` | `Hit.FromPlayer` alanı |
| `Scripts/Runtime/Gameplay/Player.cs` | `SampleInput`/`Tick(dtG)` ayrımı, `PlayerMotion`, `RollState`, `ActionBuffer`, `Hurt` i-frame + perfect dodge, `OnKill`, melee hit-stop/sarsıntı, yadigar kancaları (§4), `FromPlayer=true` tüm oyuncu vuruşlarında, roll görseli |
| `Scripts/Runtime/Gameplay/Level.cs` | `HitStop`, `Shake`, `Feedback(...)`; `Tick` sırası (§2 adım 1-6); ölümde `HitStop.Clear`; `HitEnemyAt` bolt vuruşu `FromPlayer=true`; `Explosion` `FromPlayer=false` |
| `Scripts/Runtime/Gameplay/Enemies.cs` | `Enemy.Hurt` öldürücü ∧ `FromPlayer` → `L.Player.OnKill()` + kill feedback (`CreditKill(Hit)` korumalı yardımcı); `PickleBomber.Hurt` fuse/launched dalında aynı kredi |
| `Scripts/Runtime/Gameplay/BossFerment.cs` | Zırh kırılınca `armorBreakMana`; `TickSlam` inişinde slam sarsıntısı. Boss isabet hit-stop'u Player.Melee'den verilir (tek kaynak) |
| `Scripts/Runtime/Gameplay/GameplayDirector.cs` | `UpdateCamera` sonuna `Shake.Offset(_session.ScreenShakeScale)` tam piksel ofseti |
| `Scripts/Runtime/UI/UIInput.cs` | `ConfirmHeld()` |
| `Scripts/Runtime/UI/DialogueBubble.cs` | `Set(b, hint, visibleChars)` / `SetVisible(int)`: TextReveal'in görünür kısmını basar (zengin metin etiketlerini bölmeden: etiketler `WithStage` sonrası değil, gövdeye uygulanır) |
| `Scripts/Runtime/UI/HubOverlay.cs` | Present'te `Seen.MarkSeen`; Tick: `TextReveal` + `HoldGate` + `BubbleAdvance`; Esc artık yalnız görülmüş (veya `skippableUnseen`) balonları atlar, kart davranışı aynı |
| `Scripts/Runtime/UI/WheelScreen.cs` | Not durumu TextReveal + BubbleAdvance; dönüş süresi `WheelPacing.SpinDuration`; Spin'e girerken `Seen.MarkWheelShown`; `settleDuration` WheelTuning'den |
| `Scripts/Editor/DefaultDataGenerator.cs` | `GetOrCreate<FlowTuning>($"{Root}/FlowTuning.asset", null)` (varsa dokunmaz) |
| `Scripts/Editor/Setup/SliceSetup.cs` | `CreateDatabase`: `if (db.flowTuning == null) db.flowTuning = Load<FlowTuning>(…)` |

Asset değişikliği: yeni `Assets/_Project/Data/FlowTuning.asset` (menü aracı üretir, elle yazılmaz). Mevcut
`PlayerTuning.asset`, `WheelTuning.asset`, `DialogueSet` asset'leri yeniden üretilmez: yeni alanlar başlatıcı
değerleriyle gelir (`skippableUnseen` için false = istenen). `EnemyDefinition` değişmez (A6/A7 kapsam dışı).

### 3.3 Yeni `PlayerTuning` alanları (varsayılan / `[Range]`)

| Başlık | Alan | Varsayılan | Range |
|---|---|---|---|
| Sıyrılma | `rollDistance` | 64 | 48-90 |
| | `rollDuration` | 0.22 | 0.15-0.30 |
| | `rollIFrameStart` / `rollIFrameDur` | 0.02 / 0.16 | 0-0.06 / 0.08-0.20 |
| | `rollCooldown` / `rollCdMin` | 0.55 / 0.25 | 0.35-1.0 / 0.15-0.4 |
| | `rollDistFloor` | 0.7 | 0.5-1.0 |
| | `rollExitSpeedMult` | 0.6 | 0-1 |
| | `perfectDodgeMana` / `perfectDodgeCdRefund` / `perfectDodgeICD` | 15 / 0.30 / 0.6 | 0-30 / 0-0.5 / 0.3-1.0 |
| | `hitStopPerfectDodge` | 0.04 (GDD "kısa"; §6 m.9) | 0-0.08 |
| Tampon | `meleeBuffer` / `rollBuffer` | 0.12 / 0.12 | 0-0.2 |
| | `meleeCancelFrom` / `rollJumpCancelFrom` | 0.08 / 0.10 | 0.04-0.15 |
| Hit-stop | `hitStopMelee` / `hitStopHeavy` / `hitStopBoss` / `hitStopKill` / `hitStopHurt` | 0.04 / 0.07 / 0.05 / 0.03 / 0.06 | 0-0.08 / 0-0.12 / 0-0.08 / 0-0.05 / 0-0.1 |
| | `hitStopCap` | 0.12 | 0.06-0.2 |
| Sarsıntı (px, s) | `shakeMeleePx/Dur` | 1 / 0.06 | 0-4 / 0-0.3 |
| | `shakeHeavyPx/Dur` | 2 / 0.10 | |
| | `shakeBossPx/Dur` | 1 / 0.06 | |
| | `shakeKillPx/Dur` | 1 / 0.06 (süre GDD'de yok; §6 m.9) | |
| | `shakeHurtPx/Dur` | 2 / 0.12 | |
| | `shakeSlamPx/Dur` | 3 / 0.20 | |
| | `shakeStep` | 0.033 (desen adımı) | 0.016-0.1 |
| Öldürme ivmesi | `killManaRefund` / `armorBreakMana` | 8 / 25 | 0-15 / 0-40 |
| | `killRollCdRefund` | 0.25 | 0-0.4 |
| Görsel | `rollClip` | null | — |

---

## 4. Entegrasyon riskleri ve yadigar kod yolları

**Genel riskler**
- `Level.Tick` sırası değişiyor: girdi örnekleme Tick'ten ayrılıyor. Risk: `Interact` (kapı/merdiven/Dede) bugün
  `TickMarkersAndPrompts` içinde `WasPressedThisFrame` ile okunuyor; donma karelerinde bu adım atlanırsa E kaybolur.
  Çözüm: `TickMarkersAndPrompts` donma karesinde de çalışır (simülasyon değil, okuma). Hub'da hit-stop zaten yok.
- `Body.Move(0)` `Grounded`'ı sıfırlıyor: donma "Tick'i atla" olarak uygulanmalı (§0). Bir yerde dt=0 ile Tick
  çağrılırsa koyote ve duvar algısı bozulur; test edilemez (MonoBehaviour gerektirir), kod incelemesinde kontrol.
- `Player.Tick` uzuyor; durum makinesi `PlayerMotion` ile açık tutulur, roll hareketi ayrı `TickRoll(dt)` yöntemi.
- Hasar sonrası `_controlLock` (wallJumpLock) roll'u engellemez (kaçış aracı); ama hasar anında tampon silinir.
- `Hurt` imzası DEĞİŞMEZ (parry Tier 2'de `parryable` ekleyecek). Bütün çağıranlar aynı kalır.
- Kamera: sarsıntı ofseti harita kenarı kenetlemesinden SONRA eklenir (kenarda da hissedilsin); 3 px'i aşmaz.
- HUD'da roll bekleme göstergesi bu dilimde yok. Oyuncu bekleme süresini yalnız hareketle öğrenir; playtest sonrası
  `GameSession.RollCd01` + HudView küçük bir ek olarak önerilir (listeye dahil değil).

**Yadigar yolları**

| Davranış | Mevcut kod | Değişiklik |
|---|---|---|
| TongueBolt (Yapışkan Dil) | `_pulling`, `TickPull` | `Motion == Pulling`; Roll tüketilirse `Pulling → Rolling` (çekiş iptal, `_pullTime` sıfır). Rolling'de Bolt/Tongue girdisi yok sayılır. Dil `_boltCd`'si roll beklemesine dokunmaz |
| StillCharge | `TickStill`: `_still` sayaç, `_charged` | Roll başlarken `_still = 0`, `_charged` korunur. Yüklü melee isabeti `hitStopHeavy`/`shakeHeavy` kullanır (zincir Tier 2'de aynı alanları kullanacak) |
| Hunch | `RefreshStats` hitbox, `Hurt` overhead ×0.3 | Değişmez. Roll `Move` küçük kutuyla çalışır (RollCollisionTests). Overhead çarpanı i-frame kontrolünden sonra, hasar yolunda kalır |
| LowHpRage | `OutMult()` | Değişmez; roll hasar çarpanına dokunmaz. Risk (GDD): roll ile rage bölgesinde kalmak kolaylaşır — playtest izler |
| OrbMagnet / OrbRepel | `Level.TickOrbs`, `DropOrbs` | Değişmez; kill iadesi doğrudan `AddMana`, küre değil. `DropOrbs` yine RNG'yi aynı sırada çağırır (determinizm korunur) |
| Tremor / AimJitter | `Jitter()` `L.Rng.Range` | Roll nişan almaz, `Jitter` çağrılmaz → RNG tüketim sırası değişmez. Ancak tamponlu melee artık "serbest kalınca" çalışır: aynı girdi dizisinde Jitter çağrısının olduğu KARE değişebilir; RNG çağrı SAYISI ve sırası girdiye bağlı kalır, determinizm bozulmaz |
| IdleHop | `TickIdleHop`: `_idle` | Roll başında `_idle = 0`; Rolling sırasında `TickIdleHop` sayaç biriktirmez (Grounded ∧ hareketsiz koşulu zaten sağlanmaz, ek olarak `Motion != Normal` → sıfırla) |
| Hiccup (Mide Yanması) | `_hiccupActive` → `h = 0`, `Vel.x = 0` | Rolling sırasında `Vel.x = 0` uygulanmaz (roll kilit kırıcı); hıçkırık saati dtG ile işlemeye ve alevi başlatmaya devam eder, roll alevi iptal etmez. Sıra: hıçkırık bloğu → roll hareketi (roll Vel.x'i son yazar) |
| StartDelay (Bürokratik Sabır) | `_startDelay`, `_wasMoving` | Roll gecikmeye tabi değil; roll bitişinde `h != 0` ise `_wasMoving = true`, `_startDelay = 0` (GDD kabul edilen risk) |
| FlameCone / Alevli Nefes | `TryFlame`, `TickFlame` | Rolling'de yeni alev başlatılmaz; süren alev devam eder |
| PoisonImmune | `Hurt` başında poison erken dönüş | Değişmez; DOT zaten i-frame'i yok sayar ve perfect dodge saymaz |
| Adalet tabanı (statFloor) | `StatCalculator` | `DistMult` `SpdMult` üzerinden okur, `rollDistFloor` ile ayrıca kenetler; `StatCalculator` değişmez |

**Ölüm akışı (B1)**
- `HubOverlay` bugün Esc ile tüm balonları siliyor; yeni kural bunu yalnız görülmüş balonlara kısıtlıyor → ilk ölümde
  Dede diyaloğu bugünkünden YAVAŞ olabilir (daktilo + atlanamaz). Hedef ≤ 20 s; 3 satır ≈ 300 karakter / 60 cps
  ≈ 5 s + okuma. Ölçüm playtest'te.
- Hub'da Space hem zıplama hem onay: tut-ve-atla sırasında Torun zıplar (bugün de Space onayı zıplatıyor). Hub
  zararsız, ama görsel olarak tuhaf; `ConfirmHeld` yalnız Enter + gamepad South ile sınırlanabilir (karar gerekli, §7).
- E hem balon ilerletme hem kapı (mevcut, kapsam dışı) — not.

---

## 5. Test planı (GDD §8 → EditMode)

Tümü `Assets/_Project/Tests/EditMode/`, mevcut `TestData` yardımcısıyla `PlayerTuning`/`RunRules` örnekleri;
sınır değeri testlerinde sayılar açık yazılır, diğerleri tuning alanlarından okunur.

| AC | Test (sınıf.metot) |
|---|---|
| 1 | `RollStateTests.DistMult_ClampsToFloor_AtSpeed035` (0.35 → 0.7), `DistMult_IsOne_AtFullSpeed`, `RollSpeed_Default_Is291` (64/0.22) |
| 2 | `RollStateTests.IFrame_InsideWindow_True`, `IFrame_BeforeStart_False`, `IFrame_AtEnd_False` (yarı açık aralık); DOT kuralı `Player.Hurt`'te: saf kısım `RollHurtRules.Blocks(dot, iFrame)` olarak RollState içinde static yardımcı → `Dot_NeverBlocked` |
| 3 | `RollStateTests.PerfectDodge_OnlyWhenInvulnInactive` (saf yardımcı `RollHurtRules.Resolve(invuln, iFrame, dot) → {Hit, BlockedByInvuln, BlockedByRoll}`), `PerfectDodge_ICD_SecondWithin06_Denied`, `PerfectDodge_AfterICD_Granted` |
| 4 | `RollStateTests.AirRoll_OncePerAirborne`, `AirRoll_ResetOnGround`, `AirRoll_ResetOnWall`, `GroundRoll_DoesNotConsumeAirRoll` |
| 5 | `RollStateTests.Refund_NeverBelowZero`, `Refund_RespectsRollCdMin_TotalCooldown`, `Cooldown_StartsAtRollEnd`, `WallEnd_StartsFullCooldown` |
| 6 | `ActionBufferTests.Buffered_FiresExactlyOnce`, `Expires_AfterWindow`, `LastPressWins`, `Clear_OnHurt`; `HitStopTests.Buffer_TicksWithRealDt_WhileFrozen` (ActionBuffer + HitStop birlikte) |
| 7-8 | Tier 2 (zincir) — bu dilimde yok |
| 9 | `RollHeirloomFloorTests.AllHeirlooms_RollDistance_NotBelowFloor` (9 preset + genDecay + Adalet), `MeleeCooldown_And_DmgMult_NotBelowStatFloor`; `RollCollisionTests.RollMove_StopsAtWall_ForBase/Hunch/Micro` |
| 10 | `HitStopTests.Sum_CappedAtHitStopCap`, `Advance_ReturnsZero_WhileFrozen`, `Advance_ReturnsDt_AfterExpire`, `Clear_Unfreezes` |
| 11 | `ScreenShakeTests.SameTimeline_SameOffsets`, `Scale0_IsZero`, `Offsets_AreWholePixels`; `RollStateTests.SameInputs_SameTimeline` (iki kez çalıştırma). Tam Hp/Mana/öldürme sırası replay'i Level + GameObject gerektirir → EditMode'da değil (bkz. CONCERNS) |
| 13 | `DeathFlowTests.Skippable_SeenOrNotStory`, `StoryUnseen_SkipDoesNotAdvance_OnlyReveals`, `SeenLine_SkipAdvances`, `MarkSeen_AtStart_PersistsAcrossNewRun` (GameSession ile, Db sahte), `Hold_FiresOnceAfterHoldSeconds`, `TextReveal_CpsZero_IsInstant`, `WheelPacing_FirstFull_LaterScaled`; aynı seed → aynı çark sonucu mevcut `WheelSpinnerTests` ile zaten kapsanıyor (animasyon süresi sonucu değiştirmez, `RotationAt` → `TotalRotation` testi eklenir) |
| — | `PlayerMotionRulesTests.Rolling_To_Pulling_Disallowed`, `Pulling_To_Rolling_Allowed`, `Dead_IsTerminal`; `KillMomentumTests.Mana_CappedAtMax`, `Kill_RefundsRollCooldown` |

Oynanış kanıtı: roll + hit-stop anının ekran görüntüsü ve ikinci ölümde hızlanmış çark/Dede ekranı
`production/qa/evidence/` altına (run-and-observe prosedürü).

---

## 6. GDD'nin gerçek kodla yanlış/imkânsız kaldığı yerler ve öneri

1. **Daktilo yok (§3.11 "hızlı yazma 3×").** Metin bugün anında çıkıyor; hızlandırılacak bir şey yok. Öneri: `TextReveal`
   eklenir (`revealCharsPerSecond` 60; görülmüş satırda ×`deathTextSpeedMult`). `revealCharsPerSecond = 0` bugünkü anında
   davranışa döner. Bu yeni bir görsel davranış: tasarımcı onayı gerekir.
2. **`story:true` ve satır kimliği yok.** `DialogueLine.skippableUnseen` (varsayılan false = hikaye) eklenir; görülme
   anahtarı nesne referansı (asset'ler oturum boyunca aynı örnek). Metin hash'i kullanılmaz (aynı metin iki yerde olabilir).
3. **`seenLines` RunState'te yaşarsa** game over → yeni koşuda sıfırlanır ve oyuncu aynı satırları tekrar atlayamaz.
   Karar: `SeenLog` `GameSession` ömrüdür (uygulama oturumu), NewRun'da korunur, diske yazılmaz (kayıt sistemi yok).
   "Cadı Defteri" menüsü yok; ama yalnız görülmüş satırlar atlanabildiği için hiçbir satır okunmadan kaybolmaz —
   GDD'nin güvencesi menü olmadan da sağlanıyor. Menü sonraki dilim.
4. **Tekrarlayan ölüm sebebinde "kısa varyant" not:** `WitchNotes`'ta kısa varyant verisi yok → bu dilimde yapılmaz.
5. **Melee→roll iptali (§3.3):** Ters C anlık, toparlanma kilidi yok. `meleeCancelFrom` "vuruştan sonra roll'un en erken
   başlayabileceği an" olarak yorumlanır; daha erken basılan roll tamponlanır (rollBuffer 0.12 ≥ 0.08 olduğundan kaybolmaz).
6. **Tek tampon yuvası zıplamayı da içerirse** (§5 "en son basılan kazanır") mevcut zıplama tamponu ve "zıpla+vur" aynı
   anda basışı bozulur. Öneri: tek yuva yalnız Melee/Roll; zıplama kendi `jumpBuffer`'ında kalır. Roll→zıplama iptali
   `rollJumpCancelFrom` kuralıyla ayrıca çözülür.
7. **"Aynı kaynaktan" perfect-dodge ICD:** `Hurt` kaynak bilmiyor. Öneri: ICD küresel (her kaynak için ortak 0.6 s) —
   daha sıkı, mana kasılmasını kesin engeller, imza değişmez. Kaynak bazlı istenirse Tier 2'de `parryable` ile birlikte
   `object source` parametresi eklenir.
8. **Öldürme kredisi:** `Hit`'te vuran bilgisi yok, `PickleBomber` `Die()`'ı atlıyor. Öneri: `Hit.FromPlayer`; kredi
   öldürücü vuruşta (`Enemy.Hurt` ve `PickleBomber.Hurt` fuse/launched dalı). Kendiliğinden patlayan turşu ve patlama
   zinciriyle ölenler kredi vermez. Reçel Balçığı'nın iki parçası ayrı öldürme sayılır (+16 mana) — tasarımcı bilgisine.
9. **Değeri verilmemiş düğmeler:** perfect-dodge hit-stop'u ("kısa") → `hitStopPerfectDodge` 0.04; öldürme sarsıntı
   süresi → 0.06. Tasarımcı onayı.
10. **Kamera betiği yok** (§3.1, §6 "kamera betiği"): sarsıntı `GameplayDirector.UpdateCamera`'ya girer.
11. **"Yeni dosya yok" (§6):** saf/test edilebilir ayrım ve FlowTuning yeni dosya ister (§3.1). Brief'in açık kuralı
    (saf sınıflar) bunu gerektiriyor.
12. **Roll bekleme başlangıcı:** GDD formülü belirsiz; §5 "duvar → bekleme tam başlar" ifadesiyle tutarlı olarak bekleme
    roll BİTİNCE başlar. i-frame görev oranı 0.16/(0.22+0.55) ≈ %21.
13. **`rollCdMin` ile iade:** "toplam bekleme ≥ rollCdMin" olarak uygulanır (bekleme başlangıcından geçen süre izlenir);
    iade kalan sayaçtan düşer, ne 0'ın ne de `rollCdMin − geçen`'in altına iner.
14. **Yerde roll'da yerçekimi:** GDD yalnız havada dikey hızı 0 tutuyor. Yerde başlayan roll yerçekimi alır (kenardan
    düşer, 64 px boşluğu "uçarak" geçmez); hava hakkını harcamaz. Harita yazarına: "yerde roll boşluğu aşmaz, havada roll
    yatay 64 px ve bir kez".
15. **AC11 tam replay:** Level/Player GameObject kurar; EditMode'da tam Hp/Mana/öldürme sırası replay'i bu dilimde yok.
    Saf sınıflar üzerinde iki-kez-çalıştırma testleri + yeni sistemlerde RNG çağrısı olmadığının kod incelemesi.
16. **Hit-stop ve `Level.Time`:** raf sallanma görseli `Level.Time` kullanıyor; `Time += dtG` ile donar (tutarlı).

---

## 7. Onay için açık sorular

1. TextReveal (daktilo) eklensin mi, varsayılan 60 cps? (Hayır ise ilk görülen satırlar bugünkü gibi anında, B1'in
   "hızlandırma" kısmı fiilen yok olur; yalnız atlama kuralı kalır.)
2. Perfect-dodge ICD küresel olsun mu (öneri), yoksa kaynak bazlı mı?
3. Tek tampon yuvası Melee/Roll ile sınırlı, zıplama ayrı kalsın mı (öneri)?
4. `ConfirmHeld` Space'i içersin mi? (Hub'da tut-ve-atla Torun'u zıplatır.)
5. `hitStopPerfectDodge` 0.04 ve `shakeKillDur` 0.06 varsayılanları uygun mu?

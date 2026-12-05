# Dinamik Akış Tier 1 — ses olayları

> Kaynak: `design/gdd/dynamic-flow.md` §3.2-3.5. Sound designer yerine gameplay-programmer yazdı; ses ekibi gözden geçirmeli.
> Bu dilimde ses kodu YOK: liste, olayların nerede tetiklendiğini ve karışım beklentisini sabitler.
> Gameplay UI'ya / sese referans vermez; ses ileride `GameSession` event'lerini dinler (bugün yalnız `PerfectDodge` var).

| Olay | Tetik (kod) | Öncelik | Karışım notu |
|---|---|---|---|
| `roll` | `Player.StartRoll` (roll başladı) | Orta | Kısa kumaş/ayak sürtme hışırtısı, ≤ 0.22 s. Sık çalar (0.55 s bekleme): 2-3 varyant, hafif pitch kayması tablodan (RNG yok). Ters C'nin altında kalmalı. |
| `perfect_dodge` | `GameSession.PerfectDodge` (Player.Hurt, roll i-frame engelledi, ICD dolmuş) | Yüksek | Parlak "ting" + hafif nefes. 0.04 s hit-stop ile aynı karede başlar; hit-stop sesi DONDURMAZ. ICD 0.6 s olduğundan üst üste binmez. Müziği 2-3 dB kısa süre bastırabilir (ducking). |
| `hitstop_hit` | `Player.Melee` isabet (`L.Feedback` hitStopMelee/Heavy/Boss) | Yüksek | Mevcut vuruş sesine ağırlık katmanı. Yüklü vuruş (heavy) ayrı, daha alçak/kalın varyant. Boss isabeti cam/kavanoz tınısı. Ses hit-stop başında, donma bitişini beklemez. |
| `kill` | `Enemy.CreditKill` (öldürücü oyuncu vuruşu) | Orta-yüksek | Kısa "pop" + mana pırıltısı (+8 mana). Aynı karede `hitstop_hit` ile çakışır: kill daha tiz bantta, vuruşun üstüne değil yanına otursun. Reçel Balçığı iki parça = iki kill. |
| `armour_break` | `BossFerment.Hurt` zırh 0 (oyuncu vuruşu, +25 mana) | Çok yüksek | Kavanoz çatlama/kırılma, boss sendeleme animasyonuyla aynı an. Diğer savaş seslerini 0.3 s kadar bastırabilir. Tek seferlik. |
| `slam` | `BossFerment.TickSlam` iniş (`L.Feedback(0, shakeSlamPx, shakeSlamDur)`) | Yüksek | Derin gümleme + kısa düşük frekans; 3 px / 0.2 s sarsıntıyla eş süre. Hit-stop yok. `screenShakeScale` 0 olsa da ses çalar (sarsıntının yerine geçen ipucu). |

Notlar
- Torun hasar alması (`hitStopHurt`, sarsıntı 2 px) mevcut hasar sesini kullanır; bu listeye eklenmedi.
- Hub'da hit-stop/sarsıntı yok (`Level.Feedback` no-op); `roll` hub'da da çalar.
- Event kancası: bugün yalnız `PerfectDodge` bir `GameSession` event'i. Diğerleri için ses entegrasyonu sırasında
  `GameSession`'a `Roll`, `Kill`, `ArmorBreak`, `Slam` event'leri önerilir (Flow sahibi onaylamalı; bu dilimde eklenmedi).

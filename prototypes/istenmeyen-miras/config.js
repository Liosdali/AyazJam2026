// PROTOTYPE - NOT FOR PRODUCTION
// Question: Zayıflayıp lanetlerle yeni mekanikler kazanmak bir sonraki iskeleti oynamayı istetiyor mu?
// Date: 2026-12-05
// Every tuning value lives here, each with value, min, max and step. The game reads them live
// through tune.<name> (index.html); the tweak panel, an add-on, writes them back here.
// Distances are world pixels (a tile is 16), times are seconds, speeds are px/s.
window.CONFIG = {
  seed: 1, // every gameplay random call reads rng(), seeded from this (or ?seed= in the address)
  volume: { value: 0.5, min: 0, max: 1, step: 0.05 },

  camLookUp: { value: 0.64, min: 0.4, max: 0.85, step: 0.01 }, // oyuncu ekranın bu oranında: büyükse yukarısı daha çok görünür

  // ---- Soy (lineage) ----
  maxGen: { value: 5, min: 1, max: 10, step: 1 },          // iskelet sayısı; sonuncusu ölünce soy biter
  genDecay: { value: 0.10, min: 0, max: 0.3, step: 0.01 },  // her ölümde can/hasar/hız düşüşü (oran)
  statFloor: { value: 0.35, min: 0.1, max: 1, step: 0.05 }, // Adalet Kuralı: can/hasar/hız bu çarpanın altına inmez
  jumpFloor: { value: 0.6, min: 0.3, max: 1, step: 0.05 },  // Adalet Kuralı: zıplama yüksekliği tabanı (bölüm geçilebilir kalsın)
  debuffSlice: { value: 1, min: 0, max: 1, step: 1 },       // 1: çarka ek debuff havuzundan bir dilim eklenir

  // ---- Oyuncu ----
  hpBase: { value: 100, min: 20, max: 300, step: 5 },
  hpRegen: { value: 1.5, min: 0, max: 10, step: 0.5 },      // can/sn
  speedBase: { value: 140, min: 60, max: 260, step: 5 },
  accelGround: { value: 1800, min: 400, max: 4000, step: 100 },
  accelAir: { value: 1100, min: 200, max: 4000, step: 100 },
  gravity: { value: 1100, min: 400, max: 2500, step: 50 },
  fallGravMult: { value: 1.6, min: 1, max: 3, step: 0.1 },  // düşerken yükselişten hızlı
  maxFall: { value: 520, min: 200, max: 900, step: 10 },
  jumpHeight: { value: 66, min: 30, max: 120, step: 2 },    // tam basılı zıplama yüksekliği (px)
  jumpCut: { value: 0.45, min: 0.1, max: 1, step: 0.05 },   // tuş bırakılınca yükselme hızı çarpanı
  coyote: { value: 0.1, min: 0, max: 0.3, step: 0.01 },
  jumpBuffer: { value: 0.12, min: 0, max: 0.3, step: 0.01 },
  wallSlide: { value: 70, min: 0, max: 300, step: 5 },      // duvarda kayma hızı
  wallJumpUp: { value: 0.95, min: 0.5, max: 1.5, step: 0.05 },
  wallJumpPush: { value: 170, min: 50, max: 400, step: 10 },
  wallJumpLock: { value: 0.16, min: 0, max: 0.5, step: 0.01 },
  doubleJumpMult: { value: 0.85, min: 0.4, max: 1.2, step: 0.05 },
  invuln: { value: 0.8, min: 0.1, max: 2, step: 0.05 },

  // ---- Dövüş ----
  meleeDmg: { value: 22, min: 1, max: 100, step: 1 },
  meleeRange: { value: 34, min: 10, max: 80, step: 1 },
  meleeArc: { value: 75, min: 20, max: 180, step: 5 },      // aim yönünün iki yanına derece
  meleeCooldown: { value: 0.34, min: 0.05, max: 1.5, step: 0.01 },
  meleeKnock: { value: 230, min: 0, max: 600, step: 10 },
  boltDmg: { value: 12, min: 1, max: 80, step: 1 },
  boltSpeed: { value: 320, min: 100, max: 700, step: 10 },
  boltCooldown: { value: 0.28, min: 0.05, max: 1.5, step: 0.01 },
  manaMax: { value: 100, min: 20, max: 300, step: 5 },
  manaCost: { value: 25, min: 0, max: 100, step: 1 },
  manaRegen: { value: 15, min: 0, max: 60, step: 1 },       // mana/sn

  // ---- Başlangıç mirasları (çarpanlar) ----
  inhArmorDmg: { value: 1.10, min: 0.5, max: 2, step: 0.05 },   // Kırık Zırh: hasar
  inhArmorSpeed: { value: 0.80, min: 0.3, max: 1.5, step: 0.05 }, // Kırık Zırh: hız
  inhPriestMana: { value: 1.40, min: 0.5, max: 3, step: 0.05 },  // Kör Rahip: mana yenilenmesi
  inhPriestHp: { value: 0.80, min: 0.3, max: 1.5, step: 0.05 },  // Kör Rahip: can
  inhRunnerSpeed: { value: 1.10, min: 0.5, max: 2, step: 0.05 }, // Kaçak Mezarcı: hız
  inhRunnerDmg: { value: 0.80, min: 0.3, max: 1.5, step: 0.05 }, // Kaçak Mezarcı: hasar
  inhWardenHp: { value: 1.15, min: 0.5, max: 2, step: 0.05 },    // Mezar Bekçisi: can
  inhWardenJump: { value: 0.80, min: 0.3, max: 1.5, step: 0.05 },// Mezar Bekçisi: zıplama

  // ---- Kemik lanetleri ----
  heavySpeed: { value: 0.70, min: 0.2, max: 1, step: 0.05 },     // Ağır Kemik: hız -%30
  heavyRecoil: { value: 330, min: 0, max: 800, step: 10 },       // geri tepme itkisi
  heavyManaGate: { value: 0.5, min: 0, max: 1, step: 0.05 },     // itki için gereken mana oranı
  spineHp: { value: 0.65, min: 0.2, max: 1, step: 0.05 },        // Çatlak Omurga: can -%35
  spineDrops: { value: 6, min: 1, max: 20, step: 1 },            // hasar alınca saçılan asit damlası
  spineDropDmg: { value: 26, min: 1, max: 100, step: 1 },
  fingerDmg: { value: 0.55, min: 0.1, max: 1, step: 0.05 },      // Titreyen Parmak: hasar -%45
  fingerBounces: { value: 3, min: 0, max: 8, step: 1 },
  fingerBounceMult: { value: 2, min: 1, max: 4, step: 0.1 },     // her sekmede hasar çarpanı (plandaki gibi 2x)
  ribJump: { value: 0.60, min: 0.2, max: 1, step: 0.05 },        // İçi Boş Kaburga: zıplama -%40
  ribGlideGrav: { value: 0.22, min: 0, max: 1, step: 0.02 },     // süzülürken yerçekimi çarpanı
  ribGlideFall: { value: 60, min: 10, max: 300, step: 5 },       // süzülürken en fazla düşüş hızı
  ribMistDps: { value: 22, min: 0, max: 100, step: 1 },          // zehirli sis hasarı/sn
  skullHeal: { value: 14, min: 0, max: 60, step: 1 },            // Ruh Emici: Ters C ile öldürmede can
  skullIdle: { value: 10, min: 2, max: 30, step: 1 },            // hasar vermeden geçen süre
  skullDrain: { value: 3, min: 0, max: 20, step: 0.5 },          // erime can/sn
  marrowAll: { value: 0.85, min: 0.3, max: 1, step: 0.05 },      // Çürüyen İlik: tüm statlar -%15
  marrowBlastDmg: { value: 30, min: 0, max: 120, step: 1 },
  marrowBlastR: { value: 44, min: 10, max: 120, step: 2 },
  marrowLimit: { value: 3, min: 2, max: 6, step: 1 },            // bu kadar lanetle ölürsen soy tükenir

  // ---- Vasiyet ruleti ek debuffları ----
  tremorDeg: { value: 12, min: 0, max: 45, step: 1 },
  leadGrav: { value: 1.4, min: 1, max: 2.5, step: 0.05 },
  restlessIdle: { value: 3, min: 1, max: 10, step: 0.5 },
  restlessDrain: { value: 4, min: 0, max: 20, step: 0.5 },
  mirrorEvery: { value: 15, min: 5, max: 60, step: 1 },
  mirrorFor: { value: 3, min: 1, max: 10, step: 0.5 },
  wheelSpin: { value: 3.6, min: 1, max: 8, step: 0.1 },          // çarkın dönme süresi
  wheelTurns: { value: 4, min: 1, max: 10, step: 1 },

  // ---- Düşmanlar ----
  ghoulHp: { value: 40, min: 5, max: 200, step: 5 },
  ghoulSpeed: { value: 55, min: 10, max: 200, step: 5 },
  ghoulSight: { value: 150, min: 40, max: 400, step: 10 },
  ghoulLunge: { value: 270, min: 50, max: 600, step: 10 },
  ghoulDmg: { value: 14, min: 1, max: 60, step: 1 },
  gargHp: { value: 45, min: 5, max: 200, step: 5 },
  gargRate: { value: 2.4, min: 0.5, max: 6, step: 0.1 },
  gargRange: { value: 260, min: 60, max: 500, step: 10 },
  gargDmg: { value: 14, min: 1, max: 60, step: 1 },
  knightHp: { value: 100, min: 10, max: 400, step: 5 },
  knightSpeed: { value: 34, min: 5, max: 150, step: 1 },
  knightDmg: { value: 22, min: 1, max: 80, step: 1 },
  knightFrontMult: { value: 0.25, min: 0, max: 1, step: 0.05 },  // önden Ters C hasarı (kalkan)
  totemHp: { value: 70, min: 10, max: 300, step: 5 },
  totemRate: { value: 4.5, min: 1, max: 12, step: 0.5 },
  totemMax: { value: 3, min: 1, max: 8, step: 1 },
  totemBlastDmg: { value: 30, min: 0, max: 100, step: 1 },
  skullHp: { value: 10, min: 1, max: 60, step: 1 },
  skullSpeed: { value: 58, min: 10, max: 200, step: 2 },
  skullDmg: { value: 10, min: 1, max: 40, step: 1 },

  // ---- Tuzaklar ----
  acidDps: { value: 38, min: 0, max: 150, step: 1 },
  barrierOn: { value: 2.0, min: 0.2, max: 6, step: 0.1 },
  barrierOff: { value: 1.4, min: 0.2, max: 6, step: 0.1 },
  barrierDmg: { value: 12, min: 0, max: 60, step: 1 },
  arrowDmg: { value: 18, min: 0, max: 80, step: 1 },
  arrowSpeed: { value: 360, min: 100, max: 800, step: 10 },
  maceDmg: { value: 30, min: 0, max: 100, step: 1 },
  pendulumDmg: { value: 24, min: 0, max: 100, step: 1 },
  pendulumPeriod: { value: 2.6, min: 0.8, max: 6, step: 0.1 },
  sawDmg: { value: 20, min: 0, max: 100, step: 1 },
  sawPeriod: { value: 3.0, min: 0.8, max: 8, step: 0.1 },
  trapKnock: { value: 280, min: 0, max: 700, step: 10 },
};

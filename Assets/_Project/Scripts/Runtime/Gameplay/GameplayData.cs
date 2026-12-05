using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Looks up every gameplay asset by id in <see cref="GameDatabase"/>. A missing asset logs a warning and is
    /// replaced by a runtime instance carrying the design defaults (design §3, §7.2-7.4), so the game still runs.
    /// </summary>
    public sealed class GameplayData
    {
        public PlayerTuning Tuning;
        public RunRules Rules;
        public EnemyDefinition Pickle, Rat, Slime, Blob;
        public BossDefinition Boss;
        public HazardDefinition Puddle, PoisonCloud, BottleShelf, StickyFloor, GarlicVapour;
        public AttackDefinition VinegarThrow, JarSlam, VapourAttack, GarlicSpray;
        public FloorDefinition Floor1;

        public static GameplayData Load(GameDatabase db)
        {
            var d = new GameplayData();
            d.Tuning = db.playerTuning != null ? db.playerTuning : Warn(ScriptableObject.CreateInstance<PlayerTuning>(), "PlayerTuning");
            d.Rules = db.runRules != null ? db.runRules : Warn(ScriptableObject.CreateInstance<RunRules>(), "RunRules");

            d.Puddle = Hazard(db, "vinegar_puddle", h => { h.size = new Vector2(48f, 4f); h.lifetime = 6f; h.accelMult = 0.25f; h.decelMult = 0.15f; h.speedCapMult = 1.15f; });
            d.PoisonCloud = Hazard(db, "poison_cloud", h => { h.radius = 32f; h.lifetime = 3f; h.damage = 5f; h.tickInterval = 0.5f; h.deathCause = DeathCause.Poison; });
            d.BottleShelf = Hazard(db, "mold_bottle_shelf", h =>
            {
                h.damage = 15f; h.triggerRange = 160f; h.intervalMin = 4f; h.intervalMax = 7f; h.telegraph = 0.7f; h.deathCause = DeathCause.Crush;
            });
            if (d.BottleShelf.spawnsOnImpact == null) d.BottleShelf.spawnsOnImpact = d.PoisonCloud;
            d.StickyFloor = Hazard(db, "sticky_floor", h => { h.size = new Vector2(64f, 4f); h.lifetime = 8f; h.speedMult = 0.5f; h.jumpMult = 0.7f; });
            d.GarlicVapour = Hazard(db, "garlic_vapour", h => { h.size = new Vector2(64f, 224f); h.damage = 12f; h.tickInterval = 1f; h.deathCause = DeathCause.Poison; });

            d.Blob = Enemy(db, "jam_blob", e =>
            {
                Set(e, "Reçel Parçası", 15, new Vector2(8, 6), 40, 40, 120, 64, 6, new Vector2(120, -80), DeathCause.Sticky);
                e.states = new[] { St("Follow", speed: 40f) };
            });
            d.Pickle = Enemy(db, "pickle_bomber", e =>
            {
                Set(e, "Patlayan Turşu", 20, new Vector2(10, 14), 40, 110, 160, 48, 22, new Vector2(260, -180), DeathCause.Explosion);
                e.states = new[] { St("Patrol", range: 48f, speed: 40f), St("Chase", speed: 110f, range: 28f), St("Fuse", duration: 0.6f), St("Explode", range: 40f, duration: 1.0f) };
                e.onDeath = new OnDeathEffect { hazard = d.Puddle, hazardSize = 48f, hazardLifetime = 6f };
            });
            d.Rat = Enemy(db, "potion_rat", e =>
            {
                Set(e, "İksirli Fare", 12, new Vector2(12, 6), 60, 170, 200, 48, 8, new Vector2(150, -100), DeathCause.Bite);
                e.states = new[]
                {
                    St("Scurry", duration: 0.8f, durationMax: 1.6f, speed: 60f), St("Windup", duration: 0.25f), St("Dash", duration: 0.35f, speed: 260f),
                    St("Retreat", duration: 0.8f, speed: 120f), St("Cooldown", duration: 1.2f),
                };
            });
            if (d.Rat.microEffects == null || d.Rat.microEffects.Length == 0)
            {
                var fast = ScriptableObject.CreateInstance<MicroEffectDefinition>(); fast.id = "fast"; fast.speedMult = 1.3f;
                var slow = ScriptableObject.CreateInstance<MicroEffectDefinition>(); slow.id = "slow"; slow.speedMult = 0.7f;
                var shrink = ScriptableObject.CreateInstance<MicroEffectDefinition>(); shrink.id = "shrink"; shrink.scale = 0.6f; shrink.damageMult = 0.7f; shrink.hitboxSize = new Vector2(6f, 9f);
                d.Rat.microEffects = new[] { fast, slow, shrink };
            }
            d.Slime = Enemy(db, "jam_slime", e =>
            {
                Set(e, "Reçel Balçığı", 50, new Vector2(16, 12), 25, 25, 120, 64, 12, new Vector2(200, -140), DeathCause.Sticky);
                e.states = new[] { St("Idle"), St("Hop", duration: 1.6f, range: 60f, speed: 30f) };
                e.onDeath = new OnDeathEffect { spawnEnemy = d.Blob, spawnCount = 2, spawnLaunchSpeed = 80f, hazard = d.StickyFloor, hazardSize = 64f, hazardLifetime = 8f };
            });

            d.Boss = null;
            if (db.bosses != null) foreach (var b in db.bosses) if (b != null && b.id == "big_ferment") d.Boss = b;
            if (d.Boss == null)
            {
                d.Boss = Warn(ScriptableObject.CreateInstance<BossDefinition>(), "big_ferment");
                d.Boss.id = "big_ferment";
                Set(d.Boss, "Büyük Fermente", 600, new Vector2(40, 48), 30, 30, 320, 224, 10, Vector2.zero, DeathCause.Crush);
                d.Boss.onDeath = new OnDeathEffect { dropsOrbs = false };
            }
            d.VinegarThrow = Attack(d.Boss, "vinegar_throw", a =>
            {
                a.phases = new[] { 1, 2 }; a.telegraph = 0.6f; a.damage = 12f; a.cooldown = 3.5f; a.projectileCount = 3; a.spread = 40f;
                a.hazardSpawn = d.Puddle; a.hazardSize = 32f; a.hazardLifetime = 6f; a.deathCause = DeathCause.Splash;
            });
            d.JarSlam = Attack(d.Boss, "jar_slam", a =>
            {
                a.phases = new[] { 1, 2 }; a.telegraph = 0.8f; a.telegraphLock = 0.3f; a.damage = 25f; a.radius = 48f; a.cooldown = 6f;
                a.secondaryDamage = 10f; a.secondarySpeed = 140f; a.secondaryHeight = 12f; a.deathCause = DeathCause.Crush;
            });
            d.VapourAttack = Attack(d.Boss, "garlic_vapour", a =>
            {
                a.phases = new[] { 2 }; a.telegraph = 3f; a.damage = 12f; a.range = 64f; a.hazardSpawn = d.GarlicVapour; a.deathCause = DeathCause.Poison;
            });
            d.GarlicSpray = Attack(d.Boss, "garlic_spray", a =>
            {
                a.phases = new[] { 2 }; a.telegraph = 0.9f; a.damage = 18f; a.range = 96f; a.coneAngle = 30f; a.cooldown = 5f; a.deathCause = DeathCause.Poison;
            });

            if (db.floors != null) foreach (var f in db.floors) if (f != null && f.floorIndex == 1) d.Floor1 = f;
            if (d.Floor1 == null)
            {
                d.Floor1 = Warn(ScriptableObject.CreateInstance<FloorDefinition>(), "floor1_kiler");
                d.Floor1.floorIndex = 1; d.Floor1.displayName = "Kiler ve İksir Deposu"; d.Floor1.sliceEnd = true;
                d.Floor1.bossArena = new RectInt(115, 0, 34, 18); d.Floor1.bossDefinition = d.Boss;
            }
            // Kiler map (design/levels/kat-1-kiler.md): the boss door is wall column x40, rows 11-12 (row 13 is the floor).
            // Fallback only when the asset has no value. View size 0 = FlowTuning.bossViewHeightTiles (12.5).
            if (d.Floor1.bossDoor.width <= 0 || d.Floor1.bossDoor.height <= 0) d.Floor1.bossDoor = new RectInt(115, 10, 1, 6);
            return d;
        }

        static T Warn<T>(T obj, string id) where T : Object
        {
            Debug.LogWarning($"[Gameplay] '{id}' not found in GameDatabase; using design defaults.");
            return obj;
        }

        static HazardDefinition Hazard(GameDatabase db, string id, System.Action<HazardDefinition> init)
        {
            if (db.hazards != null) foreach (var h in db.hazards) if (h != null && h.id == id) return h;
            var n = Warn(ScriptableObject.CreateInstance<HazardDefinition>(), id); n.id = id; init(n); return n;
        }

        static EnemyDefinition Enemy(GameDatabase db, string id, System.Action<EnemyDefinition> init)
        {
            if (db.enemies != null) foreach (var e in db.enemies) if (e != null && e.id == id && !(e is BossDefinition)) return e;
            var n = Warn(ScriptableObject.CreateInstance<EnemyDefinition>(), id); n.id = id; init(n); return n;
        }

        static AttackDefinition Attack(BossDefinition boss, string id, System.Action<AttackDefinition> init)
        {
            if (boss.attacks != null) foreach (var a in boss.attacks) if (a != null && a.id == id) return a;
            var n = Warn(ScriptableObject.CreateInstance<AttackDefinition>(), id); n.id = id; init(n); return n;
        }

        static void Set(EnemyDefinition e, string name, float hp, Vector2 size, float patrol, float chase, float sx, float sy, float dmg, Vector2 knock, DeathCause cause)
        {
            e.displayName = name; e.hp = hp; e.size = size; e.patrolSpeed = patrol; e.chaseSpeed = chase; e.sightX = sx; e.sightY = sy;
            e.damage = dmg; e.knockback = knock; e.deathCause = cause;
        }

        static StateTiming St(string name, float duration = 0f, float durationMax = 0f, float speed = 0f, float range = 0f) =>
            new StateTiming { name = name, duration = duration, durationMax = durationMax, speed = speed, range = range };

        /// <summary>A state's value or a design fallback when the state is missing.</summary>
        public static float Dur(EnemyDefinition e, string state, float fallback) { var s = e.GetState(state); return s != null && s.duration > 0f ? s.duration : fallback; }
        public static float DurMax(EnemyDefinition e, string state, float fallback) { var s = e.GetState(state); return s != null && s.durationMax > 0f ? s.durationMax : fallback; }
        public static float Spd(EnemyDefinition e, string state, float fallback) { var s = e.GetState(state); return s != null && s.speed > 0f ? s.speed : fallback; }
        public static float Rng(EnemyDefinition e, string state, float fallback) { var s = e.GetState(state); return s != null && s.range > 0f ? s.range : fallback; }
    }
}

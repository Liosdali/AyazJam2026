using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IstenmeyenMiras.Editor
{
    /// <summary>
    /// Menu tool that creates the slice's ScriptableObject assets under Assets/_Project/Data with the design numbers
    /// (design §3, §4.2, §5, §7). Existing assets are never overwritten, so it is safe to run again.
    /// Dialogue and witch-note text is left empty: fill it from design/narrative/story.md.
    /// </summary>
    public static class DefaultDataGenerator
    {
        private const string Root = "Assets/_Project/Data";

        /// <summary>Creates any missing default assets.</summary>
        [MenuItem("Tools/İstenmeyen Miras/Varsayılan veri varlıklarını oluştur")]
        public static void CreateAll()
        {
            var heirlooms = new List<HeirloomDefinition>();
            foreach (var p in HeirloomPresets.All)
                heirlooms.Add(GetOrCreate<HeirloomDefinition>($"{Root}/Heirlooms/{p.Id}.asset", h => HeirloomPresets.Apply(h, p)));

            GetOrCreate<PlayerTuning>($"{Root}/PlayerTuning.asset", null);
            GetOrCreate<WheelTuning>($"{Root}/WheelTuning.asset", null);
            GetOrCreate<FlowTuning>($"{Root}/FlowTuning.asset", null); // dynamic-flow §3.11; only created when missing
            GetOrCreate<RunRules>($"{Root}/RunRules.asset", r =>
            {
                r.heirloomPool = heirlooms.ToArray();
                r.startingHeirlooms = heirlooms.FindAll(h => h.id == HeirloomPresets.StartingHeirloomId).ToArray();
            });

            GetOrCreate<WitchNotes>($"{Root}/Dialogue/WitchNotes.asset", null);
            var opening = GetOrCreate<DialogueSet>($"{Root}/Dialogue/opening.asset", s => s.id = "opening");
            var lastStone = GetOrCreate<DialogueSet>($"{Root}/Dialogue/lastStone.asset", s => s.id = "lastStone");
            var stack = GetOrCreate<DialogueSet>($"{Root}/Dialogue/stackLine.asset", s => s.id = "stackLine");
            var closing = GetOrCreate<DialogueSet>($"{Root}/Dialogue/closing.asset", s => s.id = "closing");
            var floor1Dede = GetOrCreate<DialogueSet>($"{Root}/Dialogue/floorDeath1.asset", s => s.id = "floorDeath1");
            GetOrCreate<DialogueLibrary>($"{Root}/Dialogue/DialogueLibrary.asset", l =>
            {
                l.opening = opening; l.lastStone = lastStone; l.stackLine = stack; l.closing = closing;
            });

            // Hazards (§7.3, §7.2, §7.4)
            var puddle = GetOrCreate<HazardDefinition>($"{Root}/Floors/vinegar_puddle.asset", h =>
            {
                h.id = "vinegar_puddle"; h.size = new Vector2(48f, 4f); h.lifetime = 6f;
                h.accelMult = 0.25f; h.decelMult = 0.15f; h.speedCapMult = 1.15f;
            });
            var poisonCloud = GetOrCreate<HazardDefinition>($"{Root}/Floors/poison_cloud.asset", h =>
            {
                h.id = "poison_cloud"; h.radius = 32f; h.lifetime = 3f; h.damage = 5f; h.tickInterval = 0.5f; h.deathCause = DeathCause.Poison;
            });
            GetOrCreate<HazardDefinition>($"{Root}/Floors/mold_bottle_shelf.asset", h =>
            {
                h.id = "mold_bottle_shelf"; h.damage = 15f; h.triggerRange = 160f; h.intervalMin = 4f; h.intervalMax = 7f;
                h.telegraph = 0.7f; h.spawnsOnImpact = poisonCloud; h.deathCause = DeathCause.Crush;
            });
            var stickyFloor = GetOrCreate<HazardDefinition>($"{Root}/Floors/sticky_floor.asset", h =>
            {
                h.id = "sticky_floor"; h.size = new Vector2(64f, 4f); h.lifetime = 8f; h.speedMult = 0.5f; h.jumpMult = 0.7f;
                h.deathCause = DeathCause.Sticky;
            });
            var garlicVapour = GetOrCreate<HazardDefinition>($"{Root}/Floors/garlic_vapour.asset", h =>
            {
                h.id = "garlic_vapour"; h.size = new Vector2(64f, 224f); h.damage = 12f; h.tickInterval = 1f; h.deathCause = DeathCause.Poison;
            });

            // Micro effects (§7.2)
            var fast = GetOrCreate<MicroEffectDefinition>($"{Root}/Enemies/micro_fast.asset", m => { m.id = "fast"; m.speedMult = 1.3f; });
            var slow = GetOrCreate<MicroEffectDefinition>($"{Root}/Enemies/micro_slow.asset", m => { m.id = "slow"; m.speedMult = 0.7f; });
            var shrink = GetOrCreate<MicroEffectDefinition>($"{Root}/Enemies/micro_shrink.asset", m =>
            {
                m.id = "shrink"; m.scale = 0.6f; m.damageMult = 0.7f; m.hitboxSize = new Vector2(6f, 9f);
            });

            // Small enemies (§7.2)
            GetOrCreate<EnemyDefinition>($"{Root}/Enemies/pickle_bomber.asset", e =>
            {
                Enemy(e, "pickle_bomber", "Patlayan Turşu", 20, new Vector2(10, 14), 40, 110, 160, 48, 22, new Vector2(260, -180), DeathCause.Explosion);
                e.states = new[]
                {
                    State("Patrol", range: 48f, speed: 40f), State("Chase", speed: 110f, range: 28f),
                    State("Fuse", duration: 0.6f), State("Explode", range: 40f, duration: 1.0f),
                };
                e.onDeath = new OnDeathEffect { hazard = puddle, hazardSize = 48f, hazardLifetime = 6f };
            });
            GetOrCreate<EnemyDefinition>($"{Root}/Enemies/potion_rat.asset", e =>
            {
                Enemy(e, "potion_rat", "İksirli Fare", 12, new Vector2(12, 6), 60, 170, 200, 48, 8, new Vector2(150, -100), DeathCause.Bite);
                e.states = new[]
                {
                    State("Scurry", duration: 0.8f, durationMax: 1.6f, speed: 60f), State("Windup", duration: 0.25f),
                    State("Dash", duration: 0.35f, speed: 260f), State("Retreat", duration: 0.8f, speed: 120f), State("Cooldown", duration: 1.2f),
                };
                e.microEffects = new[] { fast, slow, shrink };
            });
            var blob = GetOrCreate<EnemyDefinition>($"{Root}/Enemies/jam_blob.asset", e =>
            {
                Enemy(e, "jam_blob", "Reçel Parçası", 15, new Vector2(6, 4), 40, 40, 120, 64, 6, new Vector2(120, -80), DeathCause.Sticky);
                e.visualScale = 0.5f; // tiny blobs
                e.states = new[] { State("Follow", speed: 40f) };
            });
            GetOrCreate<EnemyDefinition>($"{Root}/Enemies/jam_slime.asset", e =>
            {
                Enemy(e, "jam_slime", "Reçel Balçığı", 50, new Vector2(10, 7), 25, 25, 120, 64, 12, new Vector2(200, -140), DeathCause.Sticky);
                e.visualScale = 0.6f; // tiny slime
                e.states = new[] { State("Idle"), State("Hop", duration: 1.6f, range: 60f, speed: 30f) };
                e.onDeath = new OnDeathEffect
                {
                    spawnEnemy = blob, spawnCount = 2, spawnLaunchSpeed = 80f, hazard = stickyFloor, hazardSize = 64f, hazardLifetime = 8f,
                };
            });

            // Boss attacks and boss (§7.4)
            var vinegarBall = GetOrCreate<AttackDefinition>($"{Root}/Enemies/atk_vinegar_throw.asset", a =>
            {
                a.id = "vinegar_throw"; a.phases = new[] { 1, 2 }; a.telegraph = 0.6f; a.damage = 12f; a.cooldown = 3.5f;
                a.projectileCount = 3; a.spread = 40f; a.hazardSpawn = puddle; a.hazardSize = 32f; a.hazardLifetime = 6f; a.deathCause = DeathCause.Splash;
            });
            var slam = GetOrCreate<AttackDefinition>($"{Root}/Enemies/atk_jar_slam.asset", a =>
            {
                a.id = "jar_slam"; a.phases = new[] { 1, 2 }; a.telegraph = 0.8f; a.telegraphLock = 0.3f; a.damage = 25f; a.radius = 48f; a.cooldown = 6f;
                a.secondaryDamage = 10f; a.secondarySpeed = 140f; a.secondaryHeight = 12f; a.deathCause = DeathCause.Crush;
            });
            var vapour = GetOrCreate<AttackDefinition>($"{Root}/Enemies/atk_garlic_vapour.asset", a =>
            {
                a.id = "garlic_vapour"; a.phases = new[] { 2 }; a.telegraph = 3f; a.damage = 12f; a.range = 64f;
                a.hazardSpawn = garlicVapour; a.deathCause = DeathCause.Poison;
            });
            var spray = GetOrCreate<AttackDefinition>($"{Root}/Enemies/atk_garlic_spray.asset", a =>
            {
                a.id = "garlic_spray"; a.phases = new[] { 2 }; a.telegraph = 0.9f; a.damage = 18f; a.range = 96f; a.coneAngle = 30f; a.cooldown = 5f;
                a.deathCause = DeathCause.Poison;
            });
            var boss = GetOrCreate<BossDefinition>($"{Root}/Enemies/big_ferment.asset", b =>
            {
                Enemy(b, "big_ferment", "Büyük Fermente", 600, new Vector2(40, 44), 30, 30, 320, 224, 10, Vector2.zero, DeathCause.Crush);
                b.attacks = new[] { vinegarBall, slam, vapour, spray };
                b.onDeath = new OnDeathEffect { dropsOrbs = false };
            });

            GetOrCreate<FloorDefinition>($"{Root}/Floors/floor1_kiler.asset", f =>
            {
                f.floorIndex = 1; f.displayName = "Kiler ve İksir Deposu"; f.bossDefinition = boss; f.dedeDialogue = floor1Dede; f.sliceEnd = true;
                f.sections = new[]
                {
                    new FloorSection { name = "A: Kavanoz Rafları", rect = new RectInt(0, 22, 60, 8), direction = SectionDirection.LeftToRight },
                    new FloorSection { name = "B: Turşu Mahzeni", rect = new RectInt(0, 14, 60, 8), direction = SectionDirection.RightToLeft },
                    new FloorSection { name = "C: İksir Tezgâhı", rect = new RectInt(0, 6, 40, 8), direction = SectionDirection.LeftToRight },
                };
                f.bossArena = new RectInt(115, 0, 34, 18);
            });

            AssetDatabase.SaveAssets();
            Debug.Log("[İstenmeyen Miras] Varsayılan veri varlıkları hazır: " + Root);
        }

        private static void Enemy(EnemyDefinition e, string id, string name, float hp, Vector2 size, float patrol, float chase,
            float sightX, float sightY, float damage, Vector2 knock, DeathCause cause)
        {
            e.id = id; e.displayName = name; e.hp = hp; e.size = size; e.patrolSpeed = patrol; e.chaseSpeed = chase;
            e.sightX = sightX; e.sightY = sightY; e.damage = damage; e.knockback = knock; e.deathCause = cause;
        }

        private static StateTiming State(string name, float duration = 0f, float durationMax = 0f, float speed = 0f, float range = 0f) =>
            new StateTiming { name = name, duration = duration, durationMax = durationMax, speed = speed, range = range };

        private static T GetOrCreate<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

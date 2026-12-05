using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IstenmeyenMiras.EditorSetup
{
    /// <summary>
    /// Floors 2-5 as data: their enemies, hazards, bosses, attacks and floor definitions (maps in FloorMaps.cs, from
    /// tools/level-viewer/layouts.py; rosters from design/levels/kat-*.md). Every run rewrites the values, so this file
    /// is the source of truth for them. Called by <see cref="SliceSetup.Run"/>.
    /// Enemies and bosses take their frames from Enemies.jpg / Bsses.jpg (cut by SpriteSheetCutter); the ghost has none and borrows the slime's.
    /// </summary>
    public static class TowerContent
    {
        const string Root = "Assets/_Project/Data";
        const string Enemies = Root + "/Enemies", Floors = Root + "/Floors";

        public static void Run(GameDatabase db)
        {
            var rat = Load<EnemyDefinition>(Enemies + "/potion_rat.asset");
            var slime = Load<EnemyDefinition>(Enemies + "/jam_slime.asset");
            var pickle = Load<EnemyDefinition>(Enemies + "/pickle_bomber.asset");
            var puddle = Load<HazardDefinition>(Floors + "/vinegar_puddle.asset");
            var vapour = Load<HazardDefinition>(Floors + "/garlic_vapour.asset");

            // ---- hazards ----
            var stamp = Hazard("stamp_drop", h => { h.damage = 14f; h.triggerRange = 140f; h.intervalMin = 3f; h.intervalMax = 5f; h.telegraph = 0.7f; h.deathCause = DeathCause.Crush; });
            // pushSpeed: the belt drags whoever stands on it (todo-playtest-2026-12-05 6c); walking against it stays possible.
            var belt = Hazard("queue_belt", h => { h.size = new Vector2(48f, 4f); h.speedMult = 0.85f; h.pushSpeed = 40f; });
            var soupFlood = Hazard("soup_flood", h => { h.size = new Vector2(32f, 10f); h.damage = 10f; h.tickInterval = 0.5f; h.deathCause = DeathCause.Splash; });
            var moss = Hazard("slippery_moss", h => { h.size = new Vector2(16f, 4f); h.accelMult = 0.25f; h.decelMult = 0.15f; h.speedCapMult = 1.15f; });
            var vine = Hazard("carnivorous_vine", h => { h.size = new Vector2(16f, 10f); h.damage = 8f; h.tickInterval = 0.8f; h.deathCause = DeathCause.Bite; });
            var pollen = Hazard("pollen_flower", h => { h.size = new Vector2(24f, 16f); h.damage = 4f; h.tickInterval = 0.6f; h.deathCause = DeathCause.Poison; });
            var steam = Hazard("steam_vent", h => { h.size = new Vector2(16f, 24f); h.damage = 10f; h.tickInterval = 1f; h.deathCause = DeathCause.Splash; });
            var steamWall = Hazard("kitchen_steam_wall", h => { h.size = new Vector2(64f, 224f); h.damage = 12f; h.tickInterval = 1f; h.deathCause = DeathCause.Splash; });

            // ---- enemies (hp and damage climb a little per floor) ----
            var file = Enemy("flying_file", "Uçan Dosya", EnemyBehaviour.Flyer, 14, new Vector2(12, 8), 8, new Color(0.95f, 0.92f, 0.75f), slime,
                St("Hover", speed: 40f, range: 24f), St("Windup", duration: 0.55f), St("Swoop", duration: 0.8f, speed: 150f), St("Return", speed: 60f), St("Cooldown", duration: 1.4f));
            var staple = Enemy("staple_bug", "Zımba Böceği", EnemyBehaviour.Dasher, 16, new Vector2(12, 6), 9, new Color(0.6f, 0.7f, 1f), rat,
                St("Scurry", duration: 0.8f, durationMax: 1.6f, speed: 60f), St("Windup", duration: 0.3f), St("Dash", duration: 0.35f, speed: 260f), St("Retreat", duration: 0.8f, speed: 120f), St("Cooldown", duration: 1.2f));
            var pen = Enemy("ink_pen", "Mürekkep Kalemi", EnemyBehaviour.Shooter, 14, new Vector2(6, 16), 10, new Color(0.35f, 0.35f, 0.7f), pickle,
                St("Windup", duration: 0.6f), St("Shot", speed: 140f, range: 160f), St("Cooldown", duration: 1.8f));

            var frog = Enemy("sad_frog", "Üzgün Kurbağa", EnemyBehaviour.Hopper, 24, new Vector2(10, 8), 11, new Color(0.55f, 0.9f, 0.55f), slime,
                St("Idle"), St("Hop", duration: 1.4f, range: 70f, speed: 34f));
            frog.visualScale = 0.6f;
            var pot = Enemy("leg_pot", "Bacaklı Saksı", EnemyBehaviour.Walker, 22, new Vector2(12, 12), 11, new Color(0.85f, 0.5f, 0.3f), pickle,
                St("Patrol", speed: 35f), St("Chase", speed: 60f));
            var broom = Enemy("sulky_broom", "Küskün Süpürge", EnemyBehaviour.Dasher, 18, new Vector2(12, 6), 11, new Color(0.85f, 0.75f, 0.4f), rat,
                St("Scurry", duration: 0.8f, durationMax: 1.6f, speed: 60f), St("Windup", duration: 0.3f), St("Dash", duration: 0.4f, speed: 250f), St("Retreat", duration: 0.8f, speed: 120f), St("Cooldown", duration: 1.2f));

            var pin = Enemy("rolling_pin", "Uçan Oklava", EnemyBehaviour.Flyer, 18, new Vector2(16, 6), 12, new Color(0.85f, 0.7f, 0.5f), slime,
                St("Hover", speed: 45f, range: 28f), St("Windup", duration: 0.5f), St("Swoop", duration: 0.8f, speed: 170f), St("Return", speed: 70f), St("Cooldown", duration: 1.2f));
            var pepper = Enemy("fire_pepper", "Alevli Biber", EnemyBehaviour.Bomber, 18, new Vector2(8, 12), 22, new Color(1f, 0.45f, 0.3f), pickle,   // Explode 24: its fire_burst art is ~22 px wide (6b)
                St("Patrol", range: 48f, speed: 45f), St("Chase", speed: 115f, range: 28f), St("Fuse", duration: 0.6f), St("Explode", range: 24f, duration: 1f));
            pepper.onDeath = new OnDeathEffect { hazard = steam, hazardSize = 32f, hazardLifetime = 4f };
            var lid = Enemy("pot_lid", "Tencere Kapağı", EnemyBehaviour.Walker, 30, new Vector2(16, 6), 12, new Color(0.75f, 0.75f, 0.82f), rat,
                St("Patrol", speed: 50f), St("Chase", speed: 80f));

            var pillow = Enemy("flying_pillow", "Uçan Yastık", EnemyBehaviour.Flyer, 20, new Vector2(14, 10), 12, new Color(0.9f, 0.85f, 1f), slime,
                St("Hover", speed: 40f, range: 28f), St("Windup", duration: 0.5f), St("Swoop", duration: 0.8f, speed: 160f), St("Return", speed: 60f), St("Cooldown", duration: 1.2f));
            var slipper = Enemy("living_slipper", "Canlı Ev Terliği", EnemyBehaviour.Dasher, 18, new Vector2(12, 6), 12, new Color(0.95f, 0.6f, 0.7f), rat,
                St("Scurry", duration: 0.8f, durationMax: 1.6f, speed: 70f), St("Windup", duration: 0.28f), St("Dash", duration: 0.35f, speed: 280f), St("Retreat", duration: 0.8f, speed: 120f), St("Cooldown", duration: 1.1f));
            var ghost = Enemy("sleepy_ghost", "Uykulu Hayalet", EnemyBehaviour.Flyer, 26, new Vector2(12, 14), 14, new Color(0.8f, 0.9f, 1f, 0.8f), slime,
                St("Hover", speed: 30f, range: 32f), St("Windup", duration: 0.7f), St("Swoop", duration: 1f, speed: 130f), St("Return", speed: 50f), St("Cooldown", duration: 1.6f));

            // Own art from Enemies.jpg (floors 2-4) and the witch's pillows and slipper from Bsses.jpg (floor 5).
            // First frame named sets the scale (its height = hitbox × character scale); the ghost has no art and keeps the slime's.
            Art(file, "Enemies", "file_fly_01", new[] { "file_fly_01", "file_fly_02", "file_fly_03", "file_fly_04" }, 8f, windup: new[] { "file_fly_04" });
            Art(staple, "Enemies", "staple_walk_01", new[] { "staple_walk_01", "staple_walk_02", "staple_walk_03" }, 10f, windup: new[] { "staple_bite_01" }, attack: new[] { "staple_bite_01" });
            Art(pen, "Enemies", "pen_idle_02", new[] { "pen_idle_01", "pen_idle_02" }, 4f, windup: new[] { "pen_shoot_01", "pen_shoot_02" });
            Art(frog, "Enemies", "frog_idle_01", new[] { "frog_idle_01", "frog_idle_02" }, 3f, windup: new[] { "frog_splash_01" }, attack: new[] { "frog_jump_01" });
            Art(pot, "Enemies", "pot_walk_01", new[] { "pot_walk_01", "pot_walk_02" }, 6f, attack: new[] { "pot_attack_01" });
            Art(broom, "Enemies", "broom_dash_02", new[] { "broom_idle_01" }, 2f, windup: new[] { "broom_idle_01" }, attack: new[] { "broom_dash_01", "broom_dash_02" }, move: new[] { "broom_dash_01", "broom_dash_02" });
            Art(pin, "Enemies", "pin_fly_05", new[] { "pin_fly_05", "pin_fly_01", "pin_fly_02", "pin_fly_03", "pin_fly_04" }, 10f, windup: new[] { "pin_fly_03", "pin_fly_04" });
            Art(pepper, "Enemies", "pepper_idle_01", new[] { "pepper_idle_01" }, 2f, move: new[] { "pepper_walk_01" }, windup: new[] { "pepper_fire_01" }, death: new[] { "pepper_fx_01" });
            Art(lid, "Enemies", "lid_idle_01", new[] { "lid_idle_01" }, 2f, move: new[] { "lid_idle_01", "lid_fly_01" }, attack: new[] { "lid_strike_01" });
            Art(pillow, "Bosses", "pillow_fly_01", new[] { "pillow_fly_01", "pillow_fly_02", "pillow_fly_03" }, 5f);
            Art(slipper, "Bosses", "slipper_run_01", new[] { "slipper_run_01" }, 2f);
            ghost.visualScale = 1f;
            foreach (var e in new[] { file, pen, pot, pin, lid, pillow, ghost, broom, slipper, pepper, staple, frog }) EditorUtility.SetDirty(e);

            // ---- bosses: each has its own signature attacks and a room built for them (todo-playtest-2026-12-05 6e,
            //      rooms in tools/level-viewer/layouts.py ROOMS). Büyük Fermente keeps the original four (GameplayData). ----
            // Mühürdar: stamps rain on marked lanes (shelter under the low shelves), thrown belts drag Torun to him.
            var stamper = Boss("stamp_master", "Mühürdar", 700, 200, Color.white, new Vector2(52, 52), 1f,
                Atk("stamp_rain", AttackPattern.Rain, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.9f; a.damage = 20f; a.radius = 12f; a.projectileCount = 4; a.cooldown = 5f; a.deathCause = DeathCause.Crush; }),
                Atk("ink_throw", AttackPattern.Throw, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.7f; a.damage = 12f; a.cooldown = 4f; a.projectileCount = 3; a.spread = 48f; a.hazardSpawn = belt; a.hazardSize = 48f; a.hazardLifetime = 5f; a.deathCause = DeathCause.Splash; }),
                Atk("paper_gust", AttackPattern.Spray, a => { a.phases = new[] { 2 }; a.telegraph = 0.9f; a.damage = 16f; a.range = 110f; a.coneAngle = 25f; a.cooldown = 5f; a.deathCause = DeathCause.Crush; }));
            var princess = Boss("waiting_princess", "Prenses Bekleyen", 750, 160, Color.white, new Vector2(52, 40), 1f,
            // Prenses Bekleyen: a long low tongue across the room (stand on a lily pad, 2 tiles up, or jump it) and a leap
            // to the far side with ground waves.
                Atk("long_tongue", AttackPattern.Tongue, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.8f; a.damage = 16f; a.range = 400f; a.radius = 6f; a.secondaryHeight = 10f; /* 6..16 px up: the frog's mouth line */ a.projectileSpeed = 1400f; a.secondarySpeed = 160f; a.cooldown = 4f; a.deathCause = DeathCause.Bite; }),
                Atk("lily_leap", AttackPattern.Leap, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.9f; a.damage = 22f; a.radius = 40f; a.cooldown = 6f; a.secondaryDamage = 10f; a.secondarySpeed = 140f; a.secondaryHeight = 12f; a.deathCause = DeathCause.Splash; }),
                Atk("pond_throw", AttackPattern.Throw, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.7f; a.damage = 12f; a.cooldown = 3.5f; a.projectileCount = 4; a.spread = 56f; a.hazardSpawn = moss; a.hazardSize = 16f; a.hazardLifetime = 6f; a.deathCause = DeathCause.Splash; }));
            var cauldron = Boss("angry_cauldron", "Fokurdayan Baba", 820, 220, Color.white, new Vector2(48, 54), 1f,
                Atk("soup_throw", AttackPattern.Throw, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.6f; a.damage = 13f; a.cooldown = 3.2f; a.projectileCount = 4; a.spread = 56f; a.hazardSpawn = puddle; a.hazardSize = 32f; a.hazardLifetime = 5f; a.deathCause = DeathCause.Splash; }),
            // Fokurdayan Baba: the floor floods with boiling soup (get on a counter) and the lid flies at counter height
            // (get down, or jump it): the two push Torun opposite ways.
                Atk("soup_flood", AttackPattern.Flood, a => { a.phases = new[] { 1, 2 }; a.telegraph = 1.2f; a.secondaryHeight = 10f; a.hazardSpawn = soupFlood; a.hazardLifetime = 4f; a.cooldown = 9f; a.deathCause = DeathCause.Splash; }),
                Atk("lid_boomerang", AttackPattern.Boomerang, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.7f; a.damage = 16f; a.range = 300f; a.projectileSpeed = 380f; a.radius = 36f; a.secondaryHeight = 16f; a.cooldown = 4.5f; a.deathCause = DeathCause.Crush; }));
            var witch = Boss("sleepless_witch", "Uykusuz Cadı", 950, 240, Color.white, new Vector2(34, 60), 1f,
            // Uykusuz Cadı: pillows rain on marked lanes (shelter under the beds), she teleports away from Torun.
                Atk("pillow_rain", AttackPattern.Rain, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.8f; a.damage = 14f; a.radius = 9f; a.projectileCount = 5; a.cooldown = 4.5f; a.deathCause = DeathCause.Crush; }),
                Atk("witch_teleport", AttackPattern.Teleport, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.35f; a.cooldown = 6f; }),
                Atk("yawn_cone", AttackPattern.Spray, a => { a.phases = new[] { 1, 2 }; a.telegraph = 0.9f; a.damage = 18f; a.range = 110f; a.coneAngle = 28f; a.cooldown = 5f; a.deathCause = DeathCause.Poison; }),
                Atk("sleep_fog", AttackPattern.Vapour, a => { a.phases = new[] { 2 }; a.telegraph = 3f; a.damage = 12f; a.range = 64f; a.hazardSpawn = vapour; a.deathCause = DeathCause.Poison; }));

            BossArt(stamper, "muhurdar", idle: "muhurdar_toss_01", broken: new[] { "muhurdar_toss_01", "muhurdar_shield_01" }, attack: "muhurdar_slam_01", transition: "muhurdar_shield_01", defeat: "muhurdar_toss_01", fx: "muhurdar_fx_01");
            BossArt(princess, "prenses", idle: "prenses_idle_01", broken: new[] { "prenses_idle_01" }, attack: "prenses_tongue_01", transition: "prenses_jump_01", defeat: "prenses_idle_01", fx: "prenses_splash_01");
            BossArt(cauldron, "kazan", idle: "kazan_boil_01", broken: new[] { "kazan_spew_01", "kazan_boil_01" }, attack: "kazan_toss_01", transition: "kazan_pour_01", defeat: "kazan_pour_01", fx: null);
            BossArt(witch, "cadi", idle: "cadi_idle_01", broken: new[] { "cadi_caffein_01", "cadi_frantic_01" }, attack: "cadi_throw_01", transition: "cadi_coffee_01", defeat: "cadi_defeat_01", fx: null);

            // ---- floors: arenas and doors match layouts.py boss_room (door column, 6-tile doorway) ----
            // Each floor's own tile art (prototypes/tile-sprites): wall_* tiles seamlessly, floor_* is the 2-tile surface strip.
            Sprite FW(string k) => LoadSprite("Tiles/Floors/wall_" + k); Sprite FF(string k) => LoadSprite("Tiles/Floors/floor_" + k);
            Sprite T(string n) => LoadSprite("Tiles/Cut/" + n);
            Sprite P(string n) => LoadSprite("Props/Cut/" + n);
            var violet = new Color(0.8f, 0.7f, 1f);
            Floor(2, "floor2_burokrasi", "Lanet Bürokrasi ve Arşiv", new Vector2Int(139, 40), new RectInt(105, 0, 34, 18), new RectInt(105, 10, 1, 6), stamper,
                Color.white, FW("burokrasi"), FF("burokrasi"), 0.15f,
                new[] { Wall(T("bg_burokrasi_wall"), 0.8f, 128f, Color.white) }.Concat(Mid(T("bg_burokrasi_mid"), 0.35f, 64f, Color.white, 36, 28, 18)).ToArray(),
                new[] { D(P("prop_archive_shelves"), 14, 6), D(P("prop_paperwork_desk"), 24, 8), D(P("prop_bookcase"), 30, 8), D(P("prop_bureaucracy_canteen"), 36, 10) },
                G('F', file), G('Z', staple), G('I', pen), G('M', null, stamp), G('Q', null, belt), G('N'), G('T'));
            Floor(3, "floor3_teraryum", "Teraryum", new Vector2Int(140, 40), new RectInt(106, 10, 34, 19), new RectInt(106, 21, 1, 6), princess,
                Color.white, FW("teraryum"), FF("teraryum"), 0.18f,
                new[] { Wall(T("bg_teraryum_far"), 0.75f, 128f, new Color(0.9f, 1f, 0.9f)) }
                    .Concat(Mid(T("bg_teraryum_mid"), 0.35f, 56f, Color.white, 12, 16, 22, 36)).ToArray(), // bg_teraryum_wall left out: its glass panes are baked checkerboard
                new[] { D(P("prop_frog_course_barrier"), 22, 6), D(P("prop_pots_broken"), 16, 6), D(P("prop_grave_pit"), 40, 10) },
                G('F', frog), G('S', pot), G('U', broom), G('m', null, moss), G('y', null, vine), G('c', null, pollen));
            Floor(4, "floor4_mutfak", "Mutfak", new Vector2Int(138, 40), new RectInt(104, 21, 34, 19), new RectInt(104, 32, 1, 6), cauldron,
                Color.white, FW("mutfak"), FF("mutfak"), 0.18f,
                new[] { Wall(T("bg_mutfak_wall"), 0.8f, 128f, Color.white) }.Concat(Mid(T("bg_mutfak_mid"), 0.35f, 72f, Color.white, 10, 24, 38)).ToArray(),
                new[] { D(P("prop_cauldron"), 20, 6), D(P("prop_broken_jars"), 14, 5), D(P("prop_pots_broken"), 22, 6) },
                G('U', pin), G('A', pepper), G('Z', lid), G('S', null, steam));
            Floor(5, "floor5_cadi_odasi", "Uykusuz Cadının Yatak Odası", new Vector2Int(110, 40), new RectInt(0, 0, 34, 19), new RectInt(33, 11, 1, 6), witch,
                Color.white, FW("cadi"), FF("cadi"), 0.1f,
                new[] { Wall(T("bg_mutfak_wall"), 0.8f, 128f, violet) }.Concat(Mid(T("bg_mutfak_mid"), 0.35f, 72f, violet, 36, 17)).ToArray(), // the kitchen at night
                new[] { D(P("prop_bookcase"), 16, 5), D(P("prop_chest_closed"), 34, 8), D(P("prop_pots_broken"), 24, 8) },
                G('Y', pillow), G('T', slipper), G('G', ghost), G('F', null, null, true, P("prop_fireplace")), G('S'));

            // Kiler no longer ends the run: its stairs climb to floor 2. The witch's room ends it.
            var kiler = Load<FloorDefinition>(Floors + "/floor1_kiler.asset");
            if (kiler != null) { kiler.sliceEnd = false; EditorUtility.SetDirty(kiler); }

            Effects();

            db.floors = FindAll<FloorDefinition>();
            db.enemies = FindAll<EnemyDefinition>(e => !(e is BossDefinition));
            db.bosses = FindAll<BossDefinition>();
            db.hazards = FindAll<HazardDefinition>();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        static GlyphSpawn G(char c, EnemyDefinition e = null, HazardDefinition h = null, bool heal = false, Sprite prop = null) => new GlyphSpawn { glyph = c.ToString(), enemy = e, hazard = h, healPoint = heal, prop = prop };

        static DressingSpawn D(Sprite s, int every, int jitter) => new DressingSpawn { sprite = s, every = every, jitter = jitter };

        /// <summary>Backdrop tiled up the whole map height (one copy every <paramref name="heightPx"/>).</summary>
        static ParallaxLayer Wall(Sprite s, float scroll, float heightPx, Color tint) =>
            new ParallaxLayer { sprite = s, scroll = scroll, heightPx = heightPx, yOffsetPx = 0f, repeatYPx = heightPx, tint = tint };

        /// <summary>One copy of the strip standing on each floor surface (map row → y = (40 − row) × 16 px).</summary>
        static IEnumerable<ParallaxLayer> Mid(Sprite s, float scroll, float heightPx, Color tint, params int[] surfaceRows)
        {
            foreach (int r in surfaceRows)
                yield return new ParallaxLayer { sprite = s, scroll = scroll, heightPx = heightPx, yOffsetPx = (40 - r) * 16f, repeatYPx = 0f, tint = tint, grounded = true };
        }

        static StateTiming St(string name, float duration = 0f, float durationMax = 0f, float speed = 0f, float range = 0f) =>
            new StateTiming { name = name, duration = duration, durationMax = durationMax, speed = speed, range = range };

        static HazardDefinition Hazard(string id, Action<HazardDefinition> set)
        {
            var h = GetOrCreate<HazardDefinition>($"{Floors}/{id}.asset");
            h.id = id; set(h); EditorUtility.SetDirty(h);
            return h;
        }

        static EnemyDefinition Enemy(string id, string name, EnemyBehaviour b, float hp, Vector2 size, float damage, Color tint, EnemyDefinition clipsFrom, params StateTiming[] states)
        {
            var e = GetOrCreate<EnemyDefinition>($"{Enemies}/{id}.asset");
            e.id = id; e.displayName = name; e.behaviour = b; e.hp = hp; e.size = size; e.damage = damage; e.tint = tint;
            e.sightX = 160f; e.sightY = 80f; e.patrolSpeed = 40f; e.chaseSpeed = 80f;
            e.knockback = new Vector2(160f, -110f); e.deathCause = b == EnemyBehaviour.Bomber ? DeathCause.Explosion : DeathCause.Bite;
            e.states = states; e.onDeath = new OnDeathEffect { dropsOrbs = true };
            if (clipsFrom != null)
            {
                e.idleClip = clipsFrom.idleClip; e.moveClip = clipsFrom.moveClip; e.windupClip = clipsFrom.windupClip;
                e.attackClip = clipsFrom.attackClip; e.hurtClip = clipsFrom.hurtClip; e.deathClip = clipsFrom.deathClip;
            }
            EditorUtility.SetDirty(e);
            return e;
        }

        /// <summary>Imports an enemy's frames at one scale and builds its clips (Art/Animations/Tower/&lt;id&gt;_*.anim).</summary>
        static void Art(EnemyDefinition e, string folder, string scaleFrame, string[] idle, float fps,
            string[] move = null, string[] windup = null, string[] attack = null, string[] death = null)
        {
            string dir = folder + "/Cut/";
            float ppu = SliceSetup.Ppu(dir + scaleFrame, SliceSetup.CharacterVisualScale * e.size.y);
            Sprite[] F(string[] names)
            {
                if (names == null) return null;
                var list = new List<Sprite>();
                foreach (var n in names) { SliceSetup.ImportOne(dir + n, ppu, SliceSetup.BottomCentre); var s = LoadSprite(dir + n); if (s != null) list.Add(s); }
                return list.Count > 0 ? list.ToArray() : null;
            }
            var i = F(idle); if (i == null) { Debug.LogWarning("[TowerContent] no art for " + e.id); return; }
            e.idleClip = SliceSetup.Clip($"Tower/{e.id}_idle", fps, true, i);
            var m = F(move); e.moveClip = m != null ? SliceSetup.Clip($"Tower/{e.id}_move", 8f, true, m) : e.idleClip;
            var w = F(windup); e.windupClip = w != null ? SliceSetup.Clip($"Tower/{e.id}_windup", 8f, true, w) : e.idleClip;
            var a = F(attack); e.attackClip = a != null ? SliceSetup.Clip($"Tower/{e.id}_attack", 10f, true, a) : e.moveClip;
            var d = F(death); e.deathClip = d != null ? SliceSetup.Clip($"Tower/{e.id}_death", 8f, false, d) : null;
            e.hurtClip = null; e.tint = Color.white; e.visualScale = 1f;
        }

        /// <summary>Boss frames from Bsses.jpg at the boss's hitbox height; <paramref name="fx"/> marks where its attacks land.</summary>
        static void BossArt(BossDefinition b, string id, string idle, string[] broken, string attack, string transition, string defeat, string fx)
        {
            const string dir = "Bosses/Cut/";
            float ppu = SliceSetup.Ppu(dir + idle, b.size.y);
            Sprite S(string n) { if (n == null) return null; SliceSetup.ImportOne(dir + n, ppu, SliceSetup.BottomCentre); return LoadSprite(dir + n); }
            b.armoredClip = SliceSetup.Clip($"Tower/{id}_idle", 4f, true, S(idle));
            b.idleClip = b.armoredClip; b.moveClip = b.armoredClip;
            b.brokenClip = SliceSetup.Clip($"Tower/{id}_broken", 3f, true, broken.Select(S).ToArray());
            b.attackClip = SliceSetup.Clip($"Tower/{id}_attack", 6f, true, S(attack));
            b.windupClip = b.attackClip;
            b.lidOpenClip = SliceSetup.Clip($"Tower/{id}_transition", 4f, true, S(transition));
            b.defeatClip = SliceSetup.Clip($"Tower/{id}_defeat", 4f, false, S(defeat));
            b.deathClip = b.defeatClip;
            var fxClip = fx != null ? SliceSetup.Clip($"Tower/{id}_fx", 8f, false, S(fx)) : null;
            foreach (var a in b.attacks) { if (a == null) continue; a.attackClip = null; a.vfxClip = fxClip; EditorUtility.SetDirty(a); }
            EditorUtility.SetDirty(b);
        }

        // ---- effects (Art/Sprites/Fx, cut from fx1.jpg / fx2.jpg) ----

        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f), LeftMid = new Vector2(0f, 0.5f);

        /// <summary>
        /// Imports fx_&lt;name&gt;_01.. so the tallest frame is <paramref name="heightPx"/> game px and builds
        /// Art/Animations/Fx/&lt;name&gt;.anim (one-shot).
        /// </summary>
        static AnimationClip FxClip(string name, float heightPx, Vector2 pivot, float fps = 12f, bool loop = false, float widthPx = 0f)
        {
            var names = new List<string>();
            for (int i = 1; LoadTex($"Fx/Cut/fx_{name}_{i:00}") != null; i++) names.Add($"Fx/Cut/fx_{name}_{i:00}");
            if (names.Count == 0) { Debug.LogWarning("[TowerContent] no fx frames for " + name); return null; }
            float ppu = widthPx > 0f
                ? LoadTex(names[0]).width / (widthPx / 16f)                       // hazards: first frame spans the hazard's width
                : names.Max(n => SliceSetup.Ppu(n, heightPx / 1.15f));          // Ppu adds BodyToBox; effects want the raw height
            foreach (var n in names) SliceSetup.ImportOne(n, ppu, pivot);
            return SliceSetup.Clip("Fx/" + name, fps, loop, names.Select(LoadSprite).ToArray());
        }

        /// <summary>Floor hazard drawn by its own looping animation, sized to the hazard's width.</summary>
        static void HazardArt(string id, string fx, float fps)
        {
            var h = Load<HazardDefinition>($"{Floors}/{id}.asset");
            if (h == null) return;
            h.activeClip = FxClip(fx, 0f, SliceSetup.BottomCentre, fps, true, h.size.x > 0f ? h.size.x : 32f);
            h.sprite = LoadSprite($"Fx/Cut/fx_{fx}_01");
            EditorUtility.SetDirty(h);
        }

        static Texture2D LoadTex(string rel) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Sprites/{rel}.png");

        static void Vfx(string attackId, AnimationClip clip, Sprite projectile = null, Sprite body = null)
        {
            var a = Load<AttackDefinition>($"{Enemies}/atk_{attackId}.asset");
            if (a == null) { Debug.LogWarning("[TowerContent] no attack " + attackId); return; }
            a.vfxClip = clip; if (projectile != null) a.projectileSprite = projectile; if (body != null) a.bodySprite = body;
            EditorUtility.SetDirty(a);
        }

        static void EnemyFx(string id, AnimationClip attack = null, AnimationClip death = null, Sprite projectile = null)
        {
            var e = Load<EnemyDefinition>($"{Enemies}/{id}.asset");
            if (e == null) return;
            e.attackFxClip = attack; e.deathFxClip = death; e.projectileSprite = projectile;
            EditorUtility.SetDirty(e);
        }

        static void HazardFx(string id, AnimationClip clip)
        {
            var h = Load<HazardDefinition>($"{Floors}/{id}.asset");
            if (h == null) return;
            h.activeClip = clip; EditorUtility.SetDirty(h);
        }

        static void BossBreakFx(string id, AnimationClip clip)
        {
            var b = Load<BossDefinition>($"{Enemies}/{id}.asset");
            if (b == null) return;
            b.armorBreakFxClip = clip; EditorUtility.SetDirty(b);
        }

        /// <summary>Gives every boss attack, the enemies that have a matching effect, and the falling hazards their own effect.</summary>
        static void Effects()
        {
            var B = SliceSetup.BottomCentre;
            var potion = FxClip("potion_burst", 24f, B); var garlicPuff = FxClip("garlic_puff", 36f, Centre); var poison = FxClip("poison_cloud", 58f, B);   // 58: art spans the r32 cloud (todo-playtest-2026-12-05 6b)
            var ink = FxClip("ink_splash", 14f, Centre); var stampHit = FxClip("stamp_hit", 24f, B); var wave = FxClip("water_wave", 24f, B);
            var sweep = FxClip("sweep_wind", 22f, Centre); var fire = FxClip("fire_burst", 36f, B, 10f); var soup = FxClip("boiling_soup", 28f, B, 8f);
            var vinegar = FxClip("vinegar_splash", 24f, B); var jarGarlic = FxClip("jar_garlic", 40f, B, 8f); var stampShock = FxClip("stamp_shock", 40f, B);
            var shield = FxClip("shield_break", 56f, Centre); var tongue = FxClip("tongue_kiss", 24f, LeftMid); var waterShock = FxClip("water_shock", 32f, B);
            var purple = FxClip("purple_soup", 28f, B, 8f); var fireRing = FxClip("fire_ring", 20f, B); var ingredient = FxClip("ingredient_burst", 40f, B);
            var feather = FxClip("feather_slipper", 28f, Centre); var coffee = FxClip("coffee_bolt", 40f, Centre); var sleep = FxClip("sleep_wave", 56f, B, 10f);

            // Büyük Fermente
            Vfx("vinegar_throw", vinegar); Vfx("jar_slam", vinegar); Vfx("garlic_vapour", jarGarlic); Vfx("garlic_spray", garlicPuff);
            // Mühürdar
            Vfx("stamp_rain", stampHit, LoadSprite("Bosses/Cut/muhurdar_fx_01")); Vfx("ink_throw", ink, LoadSprite("Fx/Cut/fx_ink_splash_02")); Vfx("paper_gust", null);
            BossBreakFx("stamp_master", shield);
            // Prenses Bekleyen
            Vfx("lily_leap", waterShock); Vfx("pond_throw", wave, LoadSprite("Bosses/Cut/prenses_splash_01")); Vfx("long_tongue", null, LoadSprite("Bosses/Cut/frog_tongue_tip"), LoadSprite("Bosses/Cut/frog_tongue_body"));
            // Fokurdayan Baba
            Vfx("soup_throw", purple, LoadSprite("Fx/Cut/fx_purple_soup_04")); Vfx("soup_flood", soup); Vfx("lid_boomerang", null, LoadSprite("Enemies/Cut/lid_fly_01"));
            BossBreakFx("angry_cauldron", ingredient);
            // Uykusuz Cadı
            Vfx("pillow_rain", feather, LoadSprite("Bosses/Cut/pillow_fly_01")); Vfx("witch_teleport", null); Vfx("yawn_cone", coffee); Vfx("sleep_fog", sleep);
            BossBreakFx("sleepless_witch", coffee);

            // enemies
            EnemyFx("potion_rat", death: potion);
            EnemyFx("ink_pen", attack: ink, projectile: LoadSprite("Fx/Cut/fx_ink_splash_02"));
            EnemyFx("sulky_broom", attack: sweep);
            EnemyFx("sad_frog", death: wave);
            var pepper = Load<EnemyDefinition>($"{Enemies}/fire_pepper.asset");
            if (pepper != null && fire != null) { pepper.deathClip = fire; EditorUtility.SetDirty(pepper); } // its burst plays on the body (PickleBomber)

            // Torun: melee arc, sticky tongue, amulet bolt, heal; the stairs opening (fx4.jpg)
            var tuning = Load<PlayerTuning>(Root + "/PlayerTuning.asset");
            if (tuning != null)
            {
                tuning.meleeFxClip = FxClip("melee_arc", tuning.meleeRange * 1.4f, LeftMid, 20f);
                tuning.tongueFxClip = FxClip("sticky_tongue", 10f, LeftMid, 16f);
                var longest = Enumerable.Range(1, 4).Select(i => LoadSprite($"Fx/Cut/fx_sticky_tongue_{i:00}")).Where(t => t != null).ToList();
                tuning.tongueFxLengthPx = longest.Count > 0 ? longest.Max(t => t.bounds.size.x) * 16f : 0f;
                SliceSetup.ImportOne("Fx/Cut/fx_bolt_trail_01", 16f, new Vector2(0.85f, 0.5f)); // head at the bolt's position
                tuning.boltSprite = LoadSprite("Fx/Cut/fx_bolt_trail_01");
                tuning.boltHitFxClip = FxClip("bolt_hit", 20f, Centre, 8f);
                tuning.healFxClip = FxClip("heal", 36f, SliceSetup.BottomCentre, 10f);
                EditorUtility.SetDirty(tuning);
            }
            var rules = Load<RunRules>(Root + "/RunRules.asset");
            if (rules != null) { rules.stairsFxClip = FxClip("stairs_unlock", 48f, SliceSetup.BottomCentre, 8f); EditorUtility.SetDirty(rules); }

            // floor hazards with their own looping art (fx4.jpg)
            HazardArt("queue_belt", "queue_belt", 8f); HazardArt("slippery_moss", "slippery_moss", 4f); HazardArt("carnivorous_vine", "carnivorous_vine", 5f);
            HazardArt("pollen_flower", "pollen_flower", 5f); HazardArt("steam_vent", "steam_vent", 6f);

            // falling and lingering hazards
            HazardFx("mold_bottle_shelf", potion); HazardFx("stamp_drop", stampHit); HazardFx("poison_cloud", poison);
        }

        static AttackDefinition Atk(string id, AttackPattern pattern, Action<AttackDefinition> set)
        {
            var a = GetOrCreate<AttackDefinition>($"{Enemies}/atk_{id}.asset");
            a.id = id; a.pattern = pattern; set(a); EditorUtility.SetDirty(a);
            return a;
        }

        static BossDefinition Boss(string id, string name, float hp, float armor, Color tint, Vector2 size, float scale, params AttackDefinition[] attacks)
        {
            var b = GetOrCreate<BossDefinition>($"{Enemies}/{id}.asset");
            b.id = id; b.displayName = name; b.hp = hp; b.armor = armor; b.tint = tint; b.attacks = attacks;
            b.size = size; b.visualScale = scale;
            b.patrolSpeed = 30f; b.chaseSpeed = 30f; b.sightX = 320f; b.sightY = 224f; b.damage = 10f;
            b.deathCause = DeathCause.Crush; b.onDeath = new OnDeathEffect { dropsOrbs = false };
            EditorUtility.SetDirty(b);
            return b;
        }

        static void Floor(int index, string file, string name, Vector2Int size, RectInt arena, RectInt door, BossDefinition boss, Color tint,
            Sprite wall, Sprite floorArt, float ambient, ParallaxLayer[] layers, DressingSpawn[] dressing, params GlyphSpawn[] glyphs)
        {
            var f = GetOrCreate<FloorDefinition>($"{Floors}/{file}.asset");
            f.floorIndex = index; f.displayName = name; f.sizeTiles = size; f.bossArena = arena; f.bossDoor = door; f.bossViewHeightTiles = 17f;
            f.bossDefinition = boss; f.glyphs = glyphs; f.sliceEnd = index == 5;
            f.wallTileArt = wall; f.floorTileArt = floorArt; f.tileTint = tint;
            string key = file.Substring(file.IndexOf('_') + 1).Replace("_odasi", "");
            f.windowBackdropSprite = LoadSprite("Tiles/Windows/window_" + key);
            f.foundationSprite = LoadSprite("Tiles/Foundations/foundation_" + key);
            f.stepSprite = LoadSprite("Tiles/Stairs/step_" + key); f.stepTopSprite = LoadSprite("Tiles/Stairs/steptop_" + key);
            f.exitSprite = LoadSprite("Tiles/Stairs/exit_" + key);
            f.ambientBrightness = ambient;
            f.parallaxLayers = layers; f.dressing = dressing;
            EditorUtility.SetDirty(f);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        static Sprite LoadSprite(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Sprites/{rel}.png");

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static T[] FindAll<T>(Predicate<T> filter = null) where T : Object
        {
            var list = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root }))
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (a != null && (filter == null || filter(a)) && !list.Contains(a)) list.Add(a);
            }
            return list.ToArray();
        }
    }
}

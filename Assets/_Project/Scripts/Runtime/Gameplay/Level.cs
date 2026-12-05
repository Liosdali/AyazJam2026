using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// One built floor (hub = 0, Kiler = 1): tiles, player, enemies, boss, hazards, orbs, death markers, interactions.
    /// Rebuilt from scratch on every <see cref="GameSession.FloorRequested"/>, which resets enemies and the boss (design §4.1 step 8).
    /// </summary>
    public sealed class Level
    {
        public readonly GameSession Session;
        public readonly GameplayData Data;
        public readonly TileWorld Map;
        public readonly Transform Root;
        public readonly int FloorIndex;
        public readonly FloorDefinition Floor;
        public readonly GameInput Input;
        public readonly Camera Cam;
        public float Time;
        /// <summary>A3 hit-stop (design/gdd/dynamic-flow.md §3.4); gameplay dt is 0 while frozen.</summary>
        public readonly HitStop HitStop;
        /// <summary>A3 deterministic whole-pixel camera shake, read by GameplayDirector.</summary>
        public readonly ScreenShake Shake;
        /// <summary>Gameplay dt of the current frame (0 during hit-stop). Clip playback uses it.</summary>
        public float GameDt { get; private set; }

        public Player Player;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        readonly List<Enemy> _pendingEnemies = new List<Enemy>();
        public BossFerment Boss;
        public readonly List<HazardZone> Zones = new List<HazardZone>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<Orb> Orbs = new List<Orb>();
        readonly List<BottleShelf> _shelves = new List<BottleShelf>();
        readonly List<Fx> _fx = new List<Fx>();
        readonly List<(Vector2 pos, TextMesh text)> _markers = new List<(Vector2, TextMesh)>();
        public readonly List<Vector2> Lanterns = new List<Vector2>();

        public Rect ArenaPx;
        public bool StairsOpen;
        Rect _exitPx, _doorPx, _dedePx;
        bool _hasExit, _hasDoor, _hasDede;
        TextMesh _prompt;
        SpriteRenderer _stairs;
        Tilemap _front;
        Tilemap _edges;
        Tile _edgeTile;
        internal FloorLighting Lighting { get; private set; }
        Tile _stepTile;

        public SeededRandom Rng => Session.Run.Random;
        public IReadOnlyList<HeirloomDefinition> Owned => Session.Run.OwnedHeirlooms;
        public bool IsHub => FloorIndex == 0;

        /// <summary>True if an owned heirloom has the flag (design §5).</summary>
        public bool Has(HeirloomBehaviour f) => HeirloomRules.Any(Owned, f);

        /// <summary>Params of the first owned heirloom with the flag; defaults otherwise.</summary>
        public HeirloomParams P(HeirloomBehaviour f)
        {
            var o = Owned;
            if (o != null) for (int i = 0; i < o.Count; i++) if (o[i] != null && o[i].Has(f)) return o[i].parameters ?? new HeirloomParams();
            return Defaults;
        }
        static readonly HeirloomParams Defaults = new HeirloomParams();

        public Level(GameSession session, GameplayData data, int floorIndex, Transform parent, GameInput input, Camera cam)
        {
            Session = session; Data = data; FloorIndex = floorIndex; Input = input; Cam = cam;
            HitStop = new HitStop(data.Tuning); Shake = new ScreenShake(data.Tuning.shakeStep);
            Floor = floorIndex == 1 ? data.Floor1 : null;
            var rows = FloorMaps.ForFloor(floorIndex) ?? FloorMaps.Kiler;
            Map = new TileWorld(rows);
            Root = new GameObject(floorIndex == 0 ? "Floor0_Hub" : "Floor" + floorIndex).transform;
            Root.SetParent(parent, false);
            ArenaPx = Map.TileRectToWorld(Floor != null && Floor.bossArena.width > 0 ? Floor.bossArena : new RectInt(40, 0, 20, 14));
            BuildTiles();
            BuildObjects();
            if (Floor != null)
            {
                BuildProps();
                if (Floor.lights != null && Floor.lights.Length > 0)
                    Lighting = new FloorLighting(this, Resources.Load<Shader>("FloorLighting"));
            }
            BuildMarkers();
            _prompt = Vis.Text(Root, "", Vector2.zero, 6f, new Color(1f, 0.95f, 0.75f));
        }

        // ---------------- build ----------------

        void BuildTiles()
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(Root, false);
            gridGo.AddComponent<Grid>();
            var back = MakeTilemap(gridGo.transform, "Back", Order.BackTile);
            _front = MakeTilemap(gridGo.transform, "Front", Order.Tile);
            if (Floor != null && Floor.edgeBrightness > 0)
            {
                _edges = MakeTilemap(gridGo.transform, "SurfaceEdges", Order.Darkness + 1);
                _edges.color = new Color(Floor.edgeBrightness, Floor.edgeBrightness, Floor.edgeBrightness, 1f);
                _edgeTile = MakeTile(PlaceholderArt.Pattern("surfaceEdge", new[] { "wwwwwwwwwwwwwwww",
                    ".", ".", ".", ".", ".", ".", ".", ".", ".", ".", ".", ".", ".", ".", "." }, Vector2.zero));
                RefreshEdges();
            }
            var solid = new Tile[3]; var bg = new Tile[3];
            for (int i = 0; i < 3; i++) { solid[i] = MakeTile(PlaceholderArt.Brick(i, false)); bg[i] = MakeTile(PlaceholderArt.Brick(i, true)); }
            var beam = MakeTile(PlaceholderArt.Beam); var window = MakeTile(Vis.Pick(Floor != null ? Floor.windowBackdropSprite : null, PlaceholderArt.Window()));
            _stepTile = MakeTile(PlaceholderArt.Step);
            for (int row = 0; row < Map.Height; row++)
                for (int x = 0; x < Map.Width; x++)
                {
                    char c = Map.At(x, row);
                    var cell = new Vector3Int(x, Map.Height - 1 - row, 0);
                    int v = (x * 7 + row * 13) % 3;
                    back.SetTile(cell, c == 'w' ? window : bg[v]);
                    if (c == '#') _front.SetTile(cell, solid[v]);
                    else if (TileWorld.IsBeam(c)) _front.SetTile(cell, beam);
                }
            if (Floor != null && Floor.backgroundSprite != null)
                Vis.Sprite(Root, "Background", Floor.backgroundSprite, Order.Backdrop, new Vector2(Map.WidthPx * 0.5f, Map.HeightPx * 0.5f));
        }

        static Tilemap MakeTilemap(Transform grid, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            tm.tileAnchor = Vector3.zero;
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            if (Vis.SpriteMaterial != null) r.sharedMaterial = Vis.SpriteMaterial;
            return tm;
        }

        static Tile MakeTile(Sprite s) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = s; t.colliderType = Tile.ColliderType.None; return t; }

        void RefreshEdges()
        {
            if (_edges == null) return;
            for (int row = 1; row < Map.Height; row++)
            for (int x = 0; x < Map.Width; x++)
            {
                bool exposed = Map.IsSolidChar(Map.At(x, row)) && !Map.IsSolidChar(Map.At(x, row - 1));
                _edges.SetTile(new Vector3Int(x, Map.Height - 1 - row, 0), exposed ? _edgeTile : null);
            }
        }

        void BuildProps()
        {
            foreach (var prop in Floor.props)
            {
                if (prop == null) continue;
                var pos = Map.TileBottom(prop.tile.x, prop.tile.y);
                var sprite = prop.sprite != null ? prop.sprite : PlaceholderArt.FloorDecoration(prop.shape);
                var sr = Vis.Sprite(Root, prop.key, sprite, Order.Prop, pos);
                if (prop.sizePixels.x > 0 && prop.sizePixels.y > 0)
                    sr.transform.localScale = new Vector3(prop.sizePixels.x / (TileWorld.Tile * sprite.bounds.size.x),
                        prop.sizePixels.y / (TileWorld.Tile * sprite.bounds.size.y), 1f);
                if (prop.shape == PropShape.Calendar && prop.sprite == null)
                {
                    var caption = Vis.Text(Root, "UYKU", pos + Vector2.up * 4f, 3f, new Color(0.18f, 0.12f, 0.12f));
                    caption.GetComponent<MeshRenderer>().sortingOrder = Order.Prop + 1;
                    var strike = Vis.Sprite(Root, "TakvimÇizgisi", PlaceholderArt.White, Order.Prop + 2, pos + Vector2.up * 6f);
                    strike.color = new Color(0.5f, 0.15f, 0.15f);
                    strike.transform.localScale = new Vector3(10, 1, 1);
                    strike.transform.rotation = Quaternion.Euler(0, 0, 12);
                }
                if (prop.followsShelf && _shelves.Count > 0)
                {
                    var nearest = _shelves[0].Visual;
                    foreach (var shelf in _shelves)
                        if ((shelf.Visual.position - sr.transform.position).sqrMagnitude < (nearest.position - sr.transform.position).sqrMagnitude)
                            nearest = shelf.Visual;
                    sr.transform.SetParent(nearest, true);
                }
            }
        }

        void BuildObjects()
        {
            Vector2 start = new Vector2(Map.WidthPx * 0.5f, 32f);
            for (int row = 0; row < Map.Height; row++)
                for (int x = 0; x < Map.Width; x++)
                {
                    var bottom = Map.TileBottom(x, row);
                    switch (Map.At(x, row))
                    {
                        case '@': start = bottom; break;
                        case 'P': AddEnemy(new PickleBomber(this, Data.Pickle, bottom)); break;
                        case 'R': AddEnemy(new PotionRat(this, Data.Rat, bottom)); break;
                        case 'J': AddEnemy(new JamSlime(this, Data.Slime, bottom)); break;
                        case 'V': SpawnZone(Data.Puddle, bottom, Data.Puddle.size.x > 0f ? Data.Puddle.size.x : 48f, 0f); break;
                        case 'B': _shelves.Add(new BottleShelf(this, Data.BottleShelf, bottom + new Vector2(0f, TileWorld.Tile))); break;
                        case 'L': AddLantern(Map.TileCenter(x, row)); break;
                        case 'K': Boss = new BossFerment(this, Data, bottom); break;
                        case 'o':
                            // The paired stash markers hold one heal orb followed by one mana orb.
                            SpawnOrb(Map.At(x - 1, row) != 'o', bottom, Vector2.zero).Life = float.MaxValue;
                            break;
                        case 'X': _exitPx = _hasExit ? Rect.MinMaxRect(Mathf.Min(_exitPx.xMin, bottom.x - 8f), Mathf.Min(_exitPx.yMin, bottom.y), Mathf.Max(_exitPx.xMax, bottom.x + 8f), Mathf.Max(_exitPx.yMax, bottom.y + 16f)) : new Rect(bottom.x - 8f, bottom.y, 16f, 16f); _hasExit = true; break;
                        case 'H':
                            Vis.Sprite(Root, "Hearth", PlaceholderArt.Hearth, Order.Prop, bottom);
                            AddLantern(bottom + new Vector2(0f, 8f));
                            break;
                        case 's': Vis.Sprite(Root, "Samovar", PlaceholderArt.Samovar, Order.Prop, bottom); break;
                        case 'C':
                            Vis.Sprite(Root, "Dede", PlaceholderArt.Dede, Order.Prop, bottom);
                            _dedePx = new Rect(bottom.x - 16f, bottom.y, 32f, 24f); _hasDede = true; break;
                        case 'D':
                            Vis.Sprite(Root, "TowerDoor", PlaceholderArt.Door(), Order.Prop, bottom);
                            _doorPx = new Rect(bottom.x - 16f, bottom.y, 32f, 48f); _hasDoor = true; break;
                    }
                }
            // Extra spawns placed in the FloorDefinition sections (data-driven additions to the text map).
            if (Floor != null && Floor.sections != null)
                foreach (var sec in Floor.sections)
                {
                    if (sec?.spawns == null) continue;
                    foreach (var sp in sec.spawns)
                    {
                        if (sp == null) continue;
                        var b = Map.TileBottom(sp.tile.x, sp.tile.y);
                        if (sp.enemy != null) AddEnemy(Enemy.Create(this, sp.enemy, b));
                        if (sp.hazard != null)
                        {
                            if (sp.hazard.triggerRange > 0f) _shelves.Add(new BottleShelf(this, sp.hazard, b + new Vector2(0f, 16f)));
                            else SpawnZone(sp.hazard, b, sp.hazard.size.x > 0f ? sp.hazard.size.x : 48f, 0f);
                        }
                    }
                }
            Player = new Player(this, start);
        }

        void AddLantern(Vector2 c)
        {
            Lanterns.Add(c);
            Vis.Sprite(Root, "Lantern", PlaceholderArt.Lantern, Order.Lantern, c);
            if (Floor != null && Floor.lights != null && Floor.lights.Length > 0) return;
            float r = Floor != null && Floor.lanternRadius > 0f ? Floor.lanternRadius : 64f;
            var glow = Vis.Sprite(Root, "LanternGlow", PlaceholderArt.Circle("glow", 32, new Color(1f, 0.75f, 0.35f, 0.22f), true), Order.Lantern, c);
            glow.transform.localScale = Vector3.one * (r / 32f);
        }

        void BuildMarkers()
        {
            foreach (var m in Session.Run.GetMarkersForFloor(FloorIndex))
            {
                Vis.Sprite(Root, "DeathMarker", Vis.Pick(Data.Rules.deathMarkerSprite, PlaceholderArt.DeathMarker), Order.Prop, m.Position);
                var t = Vis.Text(Root, m.Attempt + ". denemede burada düştün", m.Position + new Vector2(0f, 12f), 5f, new Color(0.85f, 0.85f, 0.9f));
                t.gameObject.SetActive(false);
                _markers.Add((m.Position, t));
            }
        }

        // ---------------- spawning helpers ----------------

        public void AddEnemy(Enemy e) { if (e != null) _pendingEnemies.Add(e); }

        /// <summary>Puddle / sticky floor centred on <paramref name="bottom"/>; lifetime 0 = permanent.</summary>
        public HazardZone SpawnZone(HazardDefinition def, Vector2 bottom, float width, float lifetime)
        {
            if (def == null) return null;
            bool sticky = def.speedMult < 1f || def.jumpMult < 1f;
            var z = new HazardZone
            {
                Def = def, Kind = sticky ? ZoneKind.Sticky : ZoneKind.Puddle, Rect = new Rect(bottom.x - width * 0.5f, bottom.y, width, Mathf.Max(3f, def.size.y)),
                Life = lifetime, Permanent = lifetime <= 0f,
            };
            z.Sr = Vis.Sprite(Root, z.Kind.ToString(), Vis.Pick(def.sprite, sticky ? PlaceholderArt.Sticky((int)width) : PlaceholderArt.Puddle((int)width)), Order.Hazard, bottom);
            Zones.Add(z);
            return z;
        }

        /// <summary>Poison cloud (design §7.3) sitting on the ground at <paramref name="bottom"/>.</summary>
        public void SpawnCloud(HazardDefinition def, Vector2 bottom)
        {
            float r = def.radius > 0f ? def.radius : 32f;
            var z = new HazardZone { Def = def, Kind = ZoneKind.Cloud, Radius = r, CenterPx = bottom + new Vector2(0f, r * 0.5f), Life = def.lifetime > 0f ? def.lifetime : 3f };
            z.Sr = Vis.Sprite(Root, "PoisonCloud", Vis.Pick(def.sprite, PlaceholderArt.PoisonCloud((int)r)), Order.Telegraph, z.CenterPx);
            Zones.Add(z);
        }

        public Orb SpawnOrb(bool heal, Vector2 pos, Vector2 vel) { var o = new Orb(this, heal, pos, vel); Orbs.Add(o); return o; }

        /// <summary>Small-enemy orb drop with seeded chances (design §3; Altın Mıknatısı raises them, §5).</summary>
        public void DropOrbs(Vector2 pos)
        {
            var rules = Data.Rules;
            bool magnet = Has(HeirloomBehaviour.OrbMagnet);
            float heal = magnet ? P(HeirloomBehaviour.OrbMagnet).orbDropChance : rules.healOrbChance;
            float mana = magnet ? P(HeirloomBehaviour.OrbMagnet).orbDropChance : rules.manaOrbChance;
            if (Rng.Chance(heal)) SpawnOrb(true, pos, new Vector2(Rng.Range(-40f, 40f), 120f));
            if (Rng.Chance(mana)) SpawnOrb(false, pos, new Vector2(Rng.Range(-40f, 40f), 120f));
        }

        /// <summary>Circular explosion: hurts Torun and every enemy/boss except the source (design §7.2 Turşu).</summary>
        public void Explosion(Vector2 center, float radius, float damage, DeathCause cause, Vector2 knock, Enemy source)
        {
            Burst(PlaceholderArt.Ring(Mathf.Max(4, (int)radius)), center, 0.3f, new Color(1f, 0.8f, 0.3f));
            if (Player != null && CircleBox(center, radius, Player.Box)) Player.Hurt(damage, cause, center, knock, false);
            foreach (var e in Enemies)
                if (e != source && !e.Dead && CircleBox(center, radius, e.Box))
                    e.Hurt(new Hit { Damage = damage, ArmorDamage = damage, Kind = HitKind.Explosion, Dir = (e.Center - center).normalized, Knock = Mathf.Abs(knock.x) });
            if (Boss != null && !Boss.Dead && CircleBox(center, radius, Boss.Box))
                Boss.Hurt(new Hit { Damage = damage, ArmorDamage = damage, Kind = HitKind.Explosion, Dir = Vector2.zero });
        }

        public static bool CircleBox(Vector2 c, float r, Rect b)
        {
            var p = new Vector2(Mathf.Clamp(c.x, b.xMin, b.xMax), Mathf.Clamp(c.y, b.yMin, b.yMax));
            return (p - c).sqrMagnitude <= r * r;
        }

        /// <summary>True if <paramref name="target"/> lies in a cone from <paramref name="origin"/>.</summary>
        public static bool InCone(Vector2 origin, Vector2 dir, float range, float halfDeg, Rect target)
        {
            var p = new Vector2(Mathf.Clamp(origin.x, target.xMin, target.xMax), Mathf.Clamp(origin.y, target.yMin, target.yMax));
            var c = target.center;
            foreach (var q in new[] { p, c })
            {
                var d = q - origin;
                if (d.sqrMagnitude > range * range) continue;
                if (d.sqrMagnitude < 1f || Vector2.Angle(dir, d) <= halfDeg) return true;
            }
            return false;
        }

        /// <summary>Fading one-shot visual above the darkness.</summary>
        public Fx Burst(Sprite s, Vector2 pos, float life, Color col, float rotDeg = 0f, int order = Order.Telegraph)
        {
            var sr = Vis.Sprite(Root, "Fx", s, order, pos);
            sr.color = col; sr.transform.rotation = Quaternion.Euler(0f, 0f, rotDeg);
            var fx = new Fx { Sr = sr, Life = life, MaxLife = life };
            _fx.Add(fx);
            return fx;
        }

        /// <summary>Called by the boss on death: steps become solid, stairs appear (design §7.4 "1.5 s sonra merdiven açılır").</summary>
        public void OpenStairs()
        {
            StairsOpen = true; Map.HiddenStepsSolid = true;
            RefreshEdges();
            Lighting?.Bake();
            for (int row = 0; row < Map.Height; row++)
                for (int x = 0; x < Map.Width; x++)
                    if (Map.At(x, row) == 'x') _front.SetTile(new Vector3Int(x, Map.Height - 1 - row, 0), _stepTile);
            if (_hasExit) _stairs = Vis.Sprite(Root, "Stairs", PlaceholderArt.Stairs(), Order.Prop, new Vector2(_exitPx.center.x, _exitPx.yMin));
            Session.ReportToast("Merdiven açıldı");
        }

        // ---------------- tick ----------------

        /// <summary>
        /// Hit-stop / shake request (design/gdd/dynamic-flow.md §3.4). Hit-stop adds up to hitStopCap, shake keeps the
        /// stronger one. No-op in the hub.
        /// </summary>
        public void Feedback(float hitStop, float shakePx, float shakeDur)
        {
            if (IsHub) return;
            HitStop.Add(hitStop);
            Shake.Add(shakePx, shakeDur);
        }

        /// <summary>Clears hit-stop, shake and Torun's input buffers (phase left Playing/Hub; engine notes REQUIRED 7).</summary>
        public void ClearFeel()
        {
            HitStop.Clear(); Shake.Clear();
            Player?.ClearInputBuffers();
        }

        /// <summary>
        /// Frame order (design/gdd/dynamic-flow.md §3.3-3.4, sketch §2): sample input with real dt, advance shake, advance
        /// hit-stop → gameplay dt. Frozen frames skip the simulation (Move is never called with dt = 0, which would clear
        /// Grounded) but still run visuals, prompts and the interact key.
        /// </summary>
        public void Tick(float dt)
        {
            float dtReal = Mathf.Min(dt, Data.Tuning.maxRealDelta);
            Player.SampleInput(dtReal);
            Shake.Tick(dtReal);
            float dtG = HitStop.Advance(dtReal);
            if (Player.Dead)
            {
                HitStop.Clear(); // the 0.25 s death hitstop does not stack with A3 hit-stop (GDD §5)
                GameDt = dtReal;
                Player.Tick(dtReal); Player.Sync(); return;
            }
            if (dtG <= 0f)
            {
                GameDt = 0f;
                for (int i = _fx.Count - 1; i >= 0; i--) if (!_fx[i].Tick(dtReal)) _fx.RemoveAt(i);
                TickMarkersAndPrompts();
                SyncAll();
                return;
            }
            GameDt = dtG;
            Time += dtG;
            Player.Tick(dtG);
            if (Player.Dead) { Player.Sync(); return; } // hitstop until the death is reported
            if (_pendingEnemies.Count > 0) { Enemies.AddRange(_pendingEnemies); _pendingEnemies.Clear(); }
            for (int i = 0; i < Enemies.Count; i++) if (!Enemies[i].Dead) Enemies[i].Tick(dtG);
            Boss?.Tick(dtG);
            foreach (var s in _shelves) s.Tick(dtG);
            TickZones(dtG);
            TickProjectiles(dtG);
            TickOrbs(dtG);
            for (int i = _fx.Count - 1; i >= 0; i--) if (!_fx[i].Tick(dtG)) _fx.RemoveAt(i);
            Enemies.RemoveAll(e => { if (e.Dead) { e.Destroy(); return true; } return false; });
            if (_pendingEnemies.Count > 0) { Enemies.AddRange(_pendingEnemies); _pendingEnemies.Clear(); }
            TickMarkersAndPrompts();
            SyncAll();
        }

        void SyncAll()
        {
            Player.Sync();
            foreach (var e in Enemies) e.Sync();
            Boss?.Sync();
            foreach (var o in Orbs) o.Sync();
        }

        void TickZones(float dt)
        {
            var p = Player;
            bool poisonImmune = Has(HeirloomBehaviour.PoisonImmune);
            for (int i = Zones.Count - 1; i >= 0; i--)
            {
                var z = Zones[i];
                if (z.Dead) { Zones.RemoveAt(i); continue; }
                if (!z.Permanent)
                {
                    z.Life -= dt;
                    if (z.Sr != null && z.Life < 1f) { var c = z.Sr.color; c.a = Mathf.Clamp01(z.Life); z.Sr.color = c; }
                    if (z.Life <= 0f) { z.Destroy(); Zones.RemoveAt(i); continue; }
                }
                if (z.Def.damage <= 0f || p == null || p.Dead) continue;
                if (z.Overlaps(p.Box))
                {
                    z.TickTimer -= dt;
                    if (z.TickTimer <= 0f)
                    {
                        z.TickTimer = z.Def.tickInterval > 0f ? z.Def.tickInterval : 1f;
                        if (!(poisonImmune && z.Def.deathCause == DeathCause.Poison)) p.Hurt(z.Def.damage, z.Def.deathCause, p.Center, Vector2.zero, false, true);
                    }
                }
                else z.TickTimer = 0f;
            }
        }

        void TickProjectiles(float dt)
        {
            var p = Player;
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var pr = Projectiles[i];
                if (pr.Dead) { Projectiles.RemoveAt(i); continue; }
                pr.Life -= dt;
                if (pr.Life <= 0f) { pr.Destroy(); continue; }
                if (pr.Kind == ProjKind.Wave)
                {
                    float dir = Mathf.Sign(pr.Vel.x);
                    pr.Pos.x += pr.Vel.x * dt;
                    if (Map.IsSolidPoint(pr.Pos + new Vector2(dir * 4f, 4f)) || !Map.IsSolidPoint(pr.Pos + new Vector2(0f, -2f))) { pr.Destroy(); continue; }
                    if (p != null && new Rect(pr.Pos.x - 4f, pr.Pos.y, 8f, pr.Height).Overlaps(p.Box))
                        p.Hurt(pr.Damage, pr.Cause, pr.Pos, new Vector2(120f, -120f), false);
                }
                else
                {
                    if (pr.Gravity) pr.Vel.y -= Data.Tuning.gravity * dt;
                    if (pr.Kind == ProjKind.Vinegar && p != null && Has(HeirloomBehaviour.HomingEnemyProjectiles))
                    {
                        float turn = P(HeirloomBehaviour.HomingEnemyProjectiles).projectileHoming * dt;
                        float cur = Mathf.Atan2(pr.Vel.y, pr.Vel.x) * Mathf.Rad2Deg;
                        var to = p.Center - pr.Pos;
                        float want = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
                        float ang = Mathf.MoveTowardsAngle(cur, want, turn) * Mathf.Deg2Rad;
                        pr.Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * pr.Vel.magnitude;
                    }
                    var next = pr.Pos + pr.Vel * dt;
                    if (pr.Kind == ProjKind.Bolt && HitEnemyAt(pr, next)) { pr.Destroy(); continue; }
                    if (pr.Kind == ProjKind.Vinegar && p != null && !p.Dead && CircleBox(next, pr.Radius, p.Box))
                    {
                        p.Hurt(pr.Damage, pr.Cause, pr.Pos, new Vector2(80f, -60f), pr.Vel.y < 0f);
                        pr.Destroy(); continue;
                    }
                    if (Map.IsSolidPoint(next))
                    {
                        if (pr.Kind == ProjKind.Vinegar && pr.Attack != null && pr.Attack.hazardSpawn != null && pr.Vel.y < 0f)
                            SpawnZone(pr.Attack.hazardSpawn, new Vector2(next.x, Mathf.Floor(next.y / 16f) * 16f + 16f), pr.Attack.hazardSize > 0f ? pr.Attack.hazardSize : 32f, pr.Attack.hazardLifetime > 0f ? pr.Attack.hazardLifetime : 6f);
                        Burst(PlaceholderArt.Ring(4), pr.Pos, 0.15f, Color.white);
                        pr.Destroy(); continue;
                    }
                    pr.Pos = next;
                }
                if (pr.Sr != null) pr.Sr.transform.position = Vis.ToWorld(pr.Pos);
            }
        }

        bool HitEnemyAt(Projectile pr, Vector2 at)
        {
            var hit = new Hit { Damage = pr.Damage, ArmorDamage = pr.Damage, Kind = HitKind.Bolt, Dir = pr.Vel.normalized, Knock = 40f, FromPlayer = true };
            foreach (var e in Enemies)
                if (!e.Dead && CircleBox(at, pr.Radius, e.Box)) { e.Hurt(hit); return true; }
            if (Boss != null && !Boss.Dead && Boss.Active && CircleBox(at, pr.Radius, Boss.Box)) { Boss.Hurt(hit); return true; }
            return false;
        }

        void TickOrbs(float dt)
        {
            var p = Player;
            bool magnet = Has(HeirloomBehaviour.OrbMagnet), repel = Has(HeirloomBehaviour.OrbRepel), canHeal = HeirloomRules.CanPickupHealOrb(Owned);
            var mp = P(HeirloomBehaviour.OrbMagnet); var rp = P(HeirloomBehaviour.OrbRepel);
            for (int i = Orbs.Count - 1; i >= 0; i--)
            {
                var o = Orbs[i];
                o.Life -= dt;
                if (o.Life <= 0f) { o.Destroy(); Orbs.RemoveAt(i); continue; }
                if (o.Sr != null && o.Life < 3f) o.Sr.enabled = Mathf.Repeat(o.Life * 6f, 1f) > 0.3f;
                var to = p.Center - o.Center; float dist = to.magnitude; var dir = dist > 0.01f ? to / dist : Vector2.zero;
                var drift = Vector2.zero;
                // Sirkeli Kan + Altın Mıknatısı: 180 - 30 = 150 px/s net (design §5 interactions).
                if (magnet && dist <= mp.magnetRadius) drift += dir * mp.magnetSpeed;
                if (repel && dist <= rp.magnetRadius) drift -= dir * rp.orbRepelSpeed;
                if (drift != Vector2.zero) { o.Vel = Vector2.zero; o.Move(drift * dt); }
                else { o.Vel.x = Mathf.MoveTowards(o.Vel.x, 0f, 200f * dt); o.Fall(dt, Data.Tuning.gravity, 1f, Data.Tuning.maxFall); }
                if (dist <= Data.Tuning.orbPickupRadius + 3f)
                {
                    if (o.Heal && !canHeal) continue; // Dedenin İnadı: heal orbs pass by
                    if (o.Heal) p.Heal(Data.Rules.healOrbAmount); else p.AddMana(Data.Rules.manaOrbAmount);
                    Burst(PlaceholderArt.Ring(6), o.Center, 0.2f, o.Heal ? new Color(1f, 0.4f, 0.4f) : new Color(0.4f, 0.6f, 1f));
                    o.Destroy(); Orbs.RemoveAt(i);
                }
            }
        }

        void TickMarkersAndPrompts()
        {
            var p = Player;
            float r = Data.Rules.deathMarkerShowRadius > 0f ? Data.Rules.deathMarkerShowRadius : 48f;
            foreach (var m in _markers)
                if (m.text != null) m.text.gameObject.SetActive((m.pos - p.Pos).sqrMagnitude <= r * r);

            string prompt = null; Vector2 at = Vector2.zero;
            var box = p.Box;
            bool interact = Input.Interact.WasPressedThisFrame() && !p.Dead;
            if (_hasDoor && box.Overlaps(_doorPx))
            {
                prompt = "E: Kuleye gir"; at = new Vector2(_doorPx.center.x, _doorPx.yMax + 2f);
                if (interact) { Session.RequestEnterTower(); return; }
            }
            else if (_hasDede && box.Overlaps(_dedePx))
            {
                prompt = "E: Dede"; at = new Vector2(_dedePx.center.x, _dedePx.yMax + 6f);
                if (interact)
                {
                    var o = Owned;
                    string line = null;
                    for (int i = o.Count - 1; i >= 0 && line == null; i--) if (o[i] != null && o[i].dedeBark != null && !string.IsNullOrEmpty(o[i].dedeBark.text)) line = o[i].dedeBark.text;
                    if (line != null) Session.ReportToast(line);
                }
            }
            else if (_hasExit && StairsOpen && box.Overlaps(_exitPx))
            {
                prompt = "E: Merdiven"; at = new Vector2(_exitPx.center.x, _exitPx.yMax + 2f);
                if (interact) { Session.ReportSliceEnd(); return; }
            }
            if (_prompt != null)
            {
                if (prompt == null && Floor != null && !p.Dead)
                {
                    FloorProp nearest = null;
                    float best = 32f * 32f;
                    foreach (var prop in Floor.props)
                    {
                        if (prop == null || string.IsNullOrEmpty(prop.text)) continue;
                        var point = Map.TileCenter(prop.tile.x, prop.tile.y);
                        float distance = (point - p.Center).sqrMagnitude;
                        if (distance >= best) continue;
                        nearest = prop; at = point; best = distance;
                    }
                    if (nearest != null)
                    {
                        prompt = "E: Oku"; at += Vector2.up * 8f;
                        if (interact) Session.ReportToast(nearest.text);
                    }
                }
                _prompt.gameObject.SetActive(prompt != null);
                if (prompt != null) { _prompt.text = prompt; _prompt.transform.position = Vis.ToWorld(at); }
            }
        }

        public void Destroy() { Lighting?.Destroy(); Boss?.ClearSessionBar(); if (Root != null) Object.Destroy(Root.gameObject); }
    }
}

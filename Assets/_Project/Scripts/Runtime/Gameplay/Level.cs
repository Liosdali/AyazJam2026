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
        /// <summary>
        /// Tile collision. Replaced by a rebuilt copy when the boss door seals / opens (the door tiles become '#'), so always
        /// read it through the level instead of caching it.
        /// </summary>
        public TileWorld Map { get; private set; }
        public readonly Transform Root;
        public readonly int FloorIndex;
        public readonly FloorDefinition Floor;
        /// <summary>Visual data for this level: <see cref="Floor"/>, or the hub's floorIndex 0 definition (may be null).</summary>
        public readonly FloorDefinition Art;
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

        public Rect ArenaPx;
        /// <summary>Boss-room seal (user decision B). Disabled when the floor has no <c>bossDoor</c>.</summary>
        public readonly ArenaSeal Seal;
        /// <summary>World-px rect of the boss doorway; only valid when <see cref="HasSeal"/>.</summary>
        public Rect SealDoorPx { get; private set; }
        /// <summary>The floor defines a boss doorway.</summary>
        public bool HasSeal { get; }
        string[] _rows;
        bool _mapSealed;
        SpriteRenderer _sealSr;
        public bool StairsOpen;
        Rect _exitPx, _doorPx, _dedePx;
        bool _hasExit, _hasDoor, _hasDede;
        TextMesh _prompt;
        SpriteRenderer _stairs;
        Tilemap _front;
        Tile _stepTile;
        readonly List<(SpriteRenderer sr, ParallaxLayer layer)> _parallax = new List<(SpriteRenderer, ParallaxLayer)>();
        readonly List<(ClipPlayer player, AnimationClip clip)> _ambient = new List<(ClipPlayer, AnimationClip)>();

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
            Floor = floorIndex == 1 ? data.Floor1 : floorIndex > 1 ? FindFloorArt(session, floorIndex) : null;
            Art = Floor != null ? Floor : FindFloorArt(session, floorIndex);
            _rows = FloorMaps.ForFloor(floorIndex) ?? FloorMaps.Kiler;
            Map = new TileWorld(_rows);
            HasSeal = Floor != null && Floor.bossDoor.width > 0 && Floor.bossDoor.height > 0;
            Seal = new ArenaSeal(HasSeal, Session.Flow != null ? Session.Flow.sealTweenSeconds : 0.3f);
            if (HasSeal) SealDoorPx = Map.TileRectToWorld(Floor.bossDoor);
            Root = new GameObject(floorIndex == 0 ? "Floor0_Hub" : "Floor" + floorIndex).transform;
            Root.SetParent(parent, false);
            ArenaPx = Map.TileRectToWorld(Floor != null && Floor.bossArena.width > 0 ? Floor.bossArena : new RectInt(115, 0, 34, 18));
            BuildTiles();
            BuildObjects();
            BuildMarkers();
            BuildSealVisual();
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
            var solid = new Tile[3]; var bg = new Tile[3];
            for (int i = 0; i < 3; i++) { solid[i] = MakeTile(PlaceholderArt.Brick(i, false)); bg[i] = MakeTile(PlaceholderArt.Brick(i, true)); }
            var beam = MakeTile(PlaceholderArt.Beam);
            _stepTile = MakeTile(PlaceholderArt.Step);
            // Art backdrop: parallax layers replace the brick back tiles (windows stay); the front tiles take the art tint.
            bool parallax = BuildParallax();
            if (Art != null) _front.color = Art.tileTint;
            for (int row = 0; row < Map.Height; row++)
                for (int x = 0; x < Map.Width; x++)
                {
                    char c = Map.At(x, row);
                    var cell = new Vector3Int(x, Map.Height - 1 - row, 0);
                    int v = (x * 7 + row * 13) % 3;
                    if (!parallax) back.SetTile(cell, bg[v]);   // 'w' windows removed (user request 2026-12-06)
                    if (c == '#') _front.SetTile(cell, ArtTile(x, row) ?? solid[v]);
                    else if (c == 'n') _front.SetTile(cell, beam);
                }
            if (!parallax && Floor != null && Floor.backgroundSprite != null)
                Vis.Sprite(Root, "Background", Floor.backgroundSprite, Order.Backdrop, new Vector2(Map.WidthPx * 0.5f, Map.HeightPx * 0.5f));
        }

        readonly Dictionary<(Sprite, int, int), Tile> _artTiles = new Dictionary<(Sprite, int, int), Tile>();

        /// <summary>
        /// Front tile cut from the floor's own art: a 16×16 window of <see cref="FloorDefinition.wallTileArt"/> chosen by
        /// map position, so neighbours continue the picture; the top two tiles of a surface use the top strips of
        /// <see cref="FloorDefinition.floorTileArt"/>. Null when the floor has no tile art (placeholder bricks).
        /// </summary>
        /// <summary>Portrait drawn 32 px across, centred on the 'F' cell, with the jam's name above it (hub: the seal).</summary>
        void PlacePortrait(Sprite art, Vector2 centre)
        {
            const float size = 32f;
            var sr = Vis.Sprite(Root, "WallPortrait", art, Order.Prop, centre);
            Vis.FitHeight(sr, size);
            sr.transform.position = Vis.ToWorld(centre + Vis.CentreOffset(sr, size));
            // Vis.Text draws far smaller than its pxHeight (9 gave ~1.5 px on screen), so the caption asks for 40.
            Vis.Text(Root, UI.UIStrings.JamName, centre + new Vector2(0f, size * 0.5f + 2f), 40f, new Color(1f, 0.93f, 0.75f));
        }

        Tile ArtTile(int x, int row)
        {
            if (Art == null || Art.wallTileArt == null) return null;
            int depth = 0;
            while (depth < 2 && row - depth - 1 >= 0 && Map.At(x, row - depth - 1) == '#') depth++;
            var art = depth < 2 && Art.floorTileArt != null ? Art.floorTileArt : Art.wallTileArt;
            int T = (int)TileWorld.Tile;
            var r = art.textureRect;   // the sprite's pixels inside its texture (same as rect unless atlas-packed)
            int cols = Mathf.Max(1, (int)r.width / T), rows = Mathf.Max(1, (int)r.height / T);
            int cx = x % cols;
            int cy = art == Art.floorTileArt ? depth : row % rows;   // strips counted from the top
            var key = (art, cx, cy);
            if (_artTiles.TryGetValue(key, out var tile)) return tile;
            var crop = new Rect(r.x + cx * T, r.yMax - (cy + 1) * T, T, T);
            tile = MakeTile(Sprite.Create(art.texture, crop, Vector2.zero, T));
            _artTiles[key] = tile;
            return tile;
        }

        static FloorDefinition FindFloorArt(GameSession session, int index)
        {
            var floors = session != null && session.Db != null ? session.Db.floors : null;
            if (floors != null) foreach (var f in floors) if (f != null && f.floorIndex == index) return f;
            return null;
        }

        /// <summary>
        /// Builds one tiled SpriteRenderer per <see cref="ParallaxLayer"/> copy (one per zig-zag band). Each is wide enough
        /// to cover the map plus a view either side at any scroll; <see cref="UpdateParallax"/> moves them. False if none.
        /// </summary>
        bool BuildParallax()
        {
            if (Art == null || Art.parallaxLayers == null) return false;
            int built = 0;
            for (int i = 0; i < Art.parallaxLayers.Length; i++)
            {
                var layer = Art.parallaxLayers[i];
                if (layer == null || layer.sprite == null || layer.heightPx <= 0f) continue;
                var b = layer.sprite.bounds.size; // units at the sprite's PPU
                float scale = layer.heightPx / TileWorld.Tile / Mathf.Max(0.0001f, b.y);
                float widthUnits = (Map.WidthPx * 3f) / TileWorld.Tile / scale;
                float y = layer.yOffsetPx;
                do
                {
                    // Order: the first (far) layer, then the foundations (Backdrop + 1), then the rest above them.
                    var sr = Vis.Sprite(Root, "Parallax" + i, layer.sprite, Order.Backdrop + (i == 0 ? 0 : i + 1), new Vector2(Map.WidthPx * 0.5f, y));
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.tileMode = SpriteTileMode.Continuous;
                    sr.size = new Vector2(widthUnits, b.y);
                    sr.color = layer.tint;
                    sr.transform.localScale = new Vector3(scale, scale, 1f);
                    // The tiled rect is placed by the sprite pivot (setup imports backgrounds bottom-centre), so y is the bottom edge.
                    float pivotY = layer.sprite.pivot.y / Mathf.Max(1f, layer.sprite.rect.height);
                    sr.transform.position = Vis.ToWorld(new Vector2(Map.WidthPx * 0.5f, y + layer.heightPx * pivotY));
                    _parallax.Add((sr, layer));
                    if (layer.grounded) BuildFoundation(layer, y);
                    built++;
                    y += layer.repeatYPx;
                } while (layer.repeatYPx > 0f && y < Map.HeightPx);
            }
            return built > 0;
        }

        /// <summary>
        /// Ledge + darkened wall under a grounded furniture band whose bottom edge is at <paramref name="bottomPx"/>
        /// (todo-playtest-2026-12-05 item 1). The band spans the whole map at one height, so wherever the floor drops
        /// away the furniture would float; the foundation fills that gap and is hidden behind the front tiles elsewhere.
        /// It scrolls with its band, so the two never come apart.
        /// </summary>
        void BuildFoundation(ParallaxLayer layer, float bottomPx)
        {
            var art = Art != null ? Art.foundationSprite : null;
            if (art == null) return;
            var r = art.rect; var pv = art.pivot;
            var sr = Vis.Sprite(Root, "Foundation", art, Order.Backdrop + 1, Vector2.zero);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(Map.WidthPx * 3f / TileWorld.Tile, r.height / TileWorld.Tile);   // repeats across only
            sr.color = layer.tint;
            float centreY = bottomPx - r.height + pv.y;   // top edge on the band's bottom edge
            sr.transform.position = Vis.ToWorld(new Vector2(Map.WidthPx * 0.5f, centreY));
            _parallax.Add((sr, layer));
        }

        /// <summary>Scrolls the parallax layers for a camera centred at <paramref name="camWorld"/> (world units).</summary>
        public void UpdateParallax(Vector3 camWorld)
        {
            float mapMidX = Map.WidthPx * 0.5f / TileWorld.Tile;
            foreach (var (sr, layer) in _parallax)
            {
                if (sr == null) continue;
                var p = sr.transform.position;
                p.x = mapMidX + (camWorld.x - mapMidX) * layer.scroll;
                sr.transform.position = p;
            }
        }

        /// <summary>Door placeholder (or <see cref="FloorDefinition.bossDoorSprite"/>) standing in the doorway, scaled by the seal progress.</summary>
        void BuildSealVisual()
        {
            if (!HasSeal) return;
            var d = SealDoorPx;
            var fallback = PlaceholderArt.Box("boss_door_" + (int)d.width + "x" + (int)d.height, Mathf.Max(2, (int)d.width), Mathf.Max(2, (int)d.height),
                new Color(0.42f, 0.27f, 0.16f), new Color(0.78f, 0.62f, 0.2f), new Vector2(0.5f, 0f));
            _sealSr = Vis.Sprite(Root, "BossDoor", Vis.Pick(Floor.bossDoorSprite, fallback), Order.Prop + 1, new Vector2(d.center.x, d.yMin));
            _sealSr.enabled = false;
        }

        /// <summary>Makes the doorway tiles solid / passable by swapping in a rebuilt <see cref="TileWorld"/> (shared map rows are never mutated).</summary>
        void ApplySealSolid(bool solid)
        {
            if (!HasSeal || solid == _mapSealed) return;
            _mapSealed = solid;
            bool steps = Map.HiddenStepsSolid;
            var rows = _rows;
            if (solid)
            {
                rows = new string[_rows.Length];
                for (int i = 0; i < rows.Length; i++) rows[i] = _rows[i];
                var r = Floor.bossDoor;
                for (int row = r.y; row < r.y + r.height && row < rows.Length; row++)
                {
                    if (row < 0) continue;
                    var chars = rows[row].PadRight(r.x + r.width, '.').ToCharArray();
                    for (int x = Mathf.Max(0, r.x); x < r.x + r.width; x++) chars[x] = '#';
                    rows[row] = new string(chars);
                }
            }
            Map = new TileWorld(rows) { HiddenStepsSolid = steps };
        }

        /// <summary>
        /// Seal decision, run once per simulated frame after every body has moved (so a knockback or roll that ended in the
        /// doorway this frame defers the seal instead of trapping anyone). Never closes on a body that overlaps the doorway.
        /// </summary>
        void TickSeal(float dt)
        {
            if (!HasSeal) return;
            var p = Player;
            bool blocked = p.Box.Overlaps(SealDoorPx);
            for (int i = 0; i < Enemies.Count && !blocked; i++) if (!Enemies[i].Dead && Enemies[i].Box.Overlaps(SealDoorPx)) blocked = true;
            if (!blocked && Boss != null && !Boss.Dead && Boss.Box.Overlaps(SealDoorPx)) blocked = true;
            Seal.Tick(dt, new SealInput
            {
                PlayerFullyInside = !p.Dead && ArenaSeal.IsFullyInside(p.Box, SealDoorPx, ArenaPx),
                DoorBlocked = blocked,
                BossAlive = Boss != null && !Boss.Dead,
            });
            ApplySealSolid(Seal.IsSolid);
            if (_sealSr != null)
            {
                _sealSr.enabled = Seal.Progress > 0f;
                _sealSr.transform.localScale = new Vector3(1f, Seal.Progress, 1f);
            }
        }

        /// <summary>
        /// True while the camera should show the whole boss arena: Torun is past the doorway inside the arena and the boss
        /// lives (so it eases back when the arena is left or the door opens after the boss falls).
        /// </summary>
        public bool WantsBossView
        {
            get
            {
                if (Floor == null || Boss == null || Boss.Dead || Player == null) return false;
                var c = Player.Center;
                if (!ArenaPx.Contains(c)) return false;
                if (!HasSeal) return c.x >= ArenaPx.xMin + TileWorld.Tile;
                return ArenaPx.center.x > SealDoorPx.center.x ? c.x >= SealDoorPx.xMax : c.x <= SealDoorPx.xMin;
            }
        }

        /// <summary>Arena centre in world px (camera target while the boss view is on).</summary>
        public Vector2 ArenaCenterPx => ArenaPx.center;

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

        /// <summary>
        /// Floors 2-5: a map character means what the floor's <see cref="FloorDefinition.glyphs"/> say (the same letter is a
        /// different enemy on each floor). True when the glyph was handled (also a sign with nothing to spawn).
        /// </summary>
        bool SpawnGlyph(char ch, int x, int row, Vector2 bottom)
        {
            if (Floor == null || Floor.glyphs == null) return false;
            foreach (var g in Floor.glyphs)
            {
                if (g == null || string.IsNullOrEmpty(g.glyph) || g.glyph[0] != ch) continue;
                if (g.prop != null) Vis.Sprite(Root, "Prop", g.prop, Order.Prop, bottom);
                if (g.enemy != null) AddEnemy(Enemy.Create(this, g.enemy, bottom));
                if (g.hazard != null)
                {
                    if (g.hazard.triggerRange > 0f) _shelves.Add(new BottleShelf(this, g.hazard, bottom + new Vector2(0f, TileWorld.Tile)));
                    else SpawnZone(g.hazard, bottom, g.hazard.size.x > 0f ? g.hazard.size.x : 32f, 0f);
                }
                if (g.healPoint)
                {
                    SpawnOrb(true, bottom + new Vector2(-3f, 0f), Vector2.zero).Life = float.MaxValue;
                    SpawnOrb(false, bottom + new Vector2(3f, 0f), Vector2.zero).Life = float.MaxValue;
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Scatters <see cref="FloorDefinition.dressing"/> over flat ground: left to right, every <c>every ± jitter</c> tiles,
        /// on a spot where the tiles it covers are empty with solid under them. Seeded by floor and entry, so it never
        /// changes between runs and never touches the gameplay random stream. Skips the boss arena and the start.
        /// </summary>
        void BuildDressing(Vector2 start)
        {
            if (Floor == null || Floor.dressing == null) return;
            for (int i = 0; i < Floor.dressing.Length; i++)
            {
                var d = Floor.dressing[i];
                if (d == null || d.sprite == null) continue;
                var rng = new System.Random(FloorIndex * 7919 + i * 104729);
                int w = Mathf.Max(1, Mathf.CeilToInt(d.sprite.bounds.size.x));
                int next = d.every / 2 + rng.Next(0, Mathf.Max(1, d.jitter));
                for (int x = 1; x < Map.Width - w - 1; x++)
                {
                    if (x < next) continue;
                    for (int row = Map.Height - 2; row > 1; row--)
                    {
                        bool fits = true;
                        for (int k = 0; k < w && fits; k++) fits = Map.At(x + k, row) == '.' && Map.At(x + k, row + 1) == '#' && Map.At(x + k, row - 1) == '.';
                        if (!fits) continue;
                        var bottom = Map.TileBottom(x, row);
                        var at = new Vector2(bottom.x + w * 8f, bottom.y);
                        if (ArenaPx.Contains(at) || Vector2.Distance(at, start) < 40f) continue;
                        Vis.Sprite(Root, "Dressing", d.sprite, Order.Prop - 1, at);
                        break;
                    }
                    next = x + w + Mathf.Max(1, d.every + rng.Next(-d.jitter, d.jitter + 1));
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
                    char ch = Map.At(x, row);
                    if (FloorIndex > 1 && SpawnGlyph(ch, x, row, bottom)) continue;
                    switch (ch)
                    {
                        case '@': start = bottom; break;
                        case 'P': AddEnemy(new PickleBomber(this, Data.Pickle, bottom)); break;
                        case 'R': AddEnemy(new PotionRat(this, Data.Rat, bottom)); break;
                        case 'J': AddEnemy(new JamSlime(this, Data.Slime, bottom)); break;
                        case 'V': SpawnZone(Data.Puddle, bottom, Data.Puddle.size.x > 0f ? Data.Puddle.size.x : 48f, 0f); break;
                        case 'B': _shelves.Add(new BottleShelf(this, Data.BottleShelf, bottom + new Vector2(0f, TileWorld.Tile))); break;
                        case 'F':
                            if (Art != null && Art.wallPortraitSprite != null) PlacePortrait(Art.wallPortraitSprite, Map.TileCenter(x, row));
                            break;
                        case 'L': break;   // lanterns removed (user request 2026-12-05); old maps still carry the glyph
                        case 'K': Boss = new BossFerment(this, Data, bottom, Floor != null ? Floor.bossDefinition : null); break;
                        case 'o':
                            SpawnOrb(true, bottom + new Vector2(-3f, 0f), Vector2.zero).Life = float.MaxValue;
                            SpawnOrb(false, bottom + new Vector2(3f, 0f), Vector2.zero).Life = float.MaxValue;
                            break;
                        case 'X': _exitPx = _hasExit ? Rect.MinMaxRect(Mathf.Min(_exitPx.xMin, bottom.x - 8f), Mathf.Min(_exitPx.yMin, bottom.y), Mathf.Max(_exitPx.xMax, bottom.x + 8f), Mathf.Max(_exitPx.yMax, bottom.y + 16f)) : new Rect(bottom.x - 8f, bottom.y, 16f, 16f); _hasExit = true; break;
                        case 'H':
                            Vis.Sprite(Root, "Hearth", Vis.Pick(Art != null ? Art.hearthSprite : null, PlaceholderArt.Hearth), Order.Prop, bottom);
                            break;
                        case 's':
                            if (Art == null || Art.npcIdleClip == null) Vis.Sprite(Root, "Samovar", Vis.Pick(Art != null ? Art.samovarSprite : null, PlaceholderArt.Samovar), Order.Prop, bottom);
                            break;
                        case 'C':
                            var dede = Vis.Sprite(Root, "Dede", PlaceholderArt.Dede, Order.Prop, bottom);
                            if (Art != null && Art.npcIdleClip != null) _ambient.Add((new ClipPlayer(dede.gameObject), Art.npcIdleClip));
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
            BuildDressing(start);
            Player = new Player(this, start);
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
            if (def.pushSpeed > 0f)
            {
                // Belts in the boss room run towards the boss (or the arena centre before it exists); elsewhere to the right.
                float towards = Boss != null ? Boss.Pos.x : ArenaPx.center.x;
                z.PushDir = ArenaPx.Contains(bottom + new Vector2(0f, 1f)) && towards < bottom.x ? -1f : 1f;
                z.Sr.flipX = z.PushDir < 0f;   // the belt art's arrows point right
            }
            if (def.activeClip != null && def.activeClip.isLooping) z.Anim = new ClipPlayer(z.Sr.gameObject);
            // The art is drawn for def.size.x; stretch it to the zone's real width so it shows the area that acts (6b).
            if (def.sprite != null && def.size.x > 0f) z.Sr.transform.localScale = new Vector3(width / def.size.x, 1f, 1f);
            Zones.Add(z);
            return z;
        }

        /// <summary>Poison cloud (design §7.3) sitting on the ground at <paramref name="bottom"/>.</summary>
        public void SpawnCloud(HazardDefinition def, Vector2 bottom)
        {
            float r = def.radius > 0f ? def.radius : 32f;
            var z = new HazardZone { Def = def, Kind = ZoneKind.Cloud, Radius = r, CenterPx = bottom + new Vector2(0f, r * 0.5f), Life = def.lifetime > 0f ? def.lifetime : 3f };
            z.Sr = Vis.Sprite(Root, "PoisonCloud", Vis.Pick(def.sprite, PlaceholderArt.PoisonCloud((int)r)), Order.Telegraph, z.CenterPx);
            if (def.activeClip != null) { var c = z.Sr.color; c.a = 0.25f; z.Sr.color = c; PlayFx(def.activeClip, bottom, speed: def.activeClip.length / z.Life); } // the clip shows it; the faint circle keeps the hurt area readable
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

        public void HitSpark(Vector2 pos, Vector2 dir, bool bolt = false)
        {
            var sprite = PlaceholderArt.Pattern("hit_spark", new[] {
                "...w...", "w..w..w", ".w.w.w.", "..www..", "wwwwwww", "..www..", ".w.w.w.", "w..w..w", "...w..."
            }, new Vector2(0.5f, 0.5f));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Burst(sprite, pos, 0.24f, bolt ? new Color(0.8f, 0.6f, 1f) : new Color(1f, 0.85f, 0.45f), angle);
        }

        public void Shards(Vector2 pos, Vector2 size, Color color, int count = 10)
        {
            var sprite = PlaceholderArt.Pattern("shard", new[] { ".ww", "www", "ww." }, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) * 2f * Mathf.PI / count;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var fx = Burst(sprite, pos + Vector2.Scale(dir, size * 0.25f), 0.5f, color);
                fx.Velocity = Vector2.Scale(dir, size * 1.3f);
                fx.Spin = (i % 2 == 0 ? 1f : -1f) * 240f;
            }
        }

        public void EnemyDeath(Sprite sprite, AnimationClip clip, Vector2 pos, Vector2 size, float facing, float scale, Color tint)
        {
            var fx = Burst(sprite, pos, clip != null ? Mathf.Max(0.3f, clip.length) : 0.4f, tint, 0f, Order.Enemy);
            fx.Sr.transform.localScale = new Vector3(facing * scale, scale, 1f);
            if (clip != null) { fx.Clip = clip; fx.Anim = new ClipPlayer(fx.Sr.gameObject); fx.Anim.Play(clip, 0f); fx.Fade = false; }
            Shards(pos + Vector2.up * size.y * 0.5f, size, tint, 8);
        }

        public void PaperGust(Vector2 origin, Vector2 dir, float range, float halfAngle)
        {
            var paper = PlaceholderArt.Pattern("gust_paper", new[] { "wwwww", "wxxxw", "wwwww", "wwwww" }, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 12; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (i % 5) / 4f);
                var travel = Quaternion.Euler(0f, 0f, angle) * (Vector3)dir;
                var fx = Burst(paper, origin + (Vector2)travel * (range * (i / 5) * 0.12f), 0.65f, Color.white, angle);
                fx.Velocity = (Vector2)travel * (range * 1.15f);
                fx.Spin = (i % 2 == 0 ? 1f : -1f) * 200f;
            }
        }

        /// <summary>
        /// One-shot sprite animation (Art/Sprites/Fx) at <paramref name="px"/> (the clip's sprites carry their own pivot).
        /// <paramref name="speed"/> &lt; 1 stretches it (a cloud lasting its hazard's lifetime). Null clip: nothing.
        /// </summary>
        public Fx PlayFx(AnimationClip clip, Vector2 px, float rotDeg = 0f, bool flipX = false, float speed = 1f, int order = Order.Telegraph)
        {
            if (clip == null) return null;
            var sr = Vis.Sprite(Root, "Fx", null, order, px);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, rotDeg);
            if (flipX) sr.transform.localScale = new Vector3(-1f, 1f, 1f);
            float s = Mathf.Max(0.05f, speed);
            var fx = new Fx { Sr = sr, Clip = clip, Anim = new ClipPlayer(sr.gameObject), Speed = s, Life = clip.length / s, MaxLife = clip.length / s, Fade = false };
            fx.Anim.Play(clip, 0f);
            _fx.Add(fx);
            return fx;
        }

        /// <summary>
        /// Scales a playing effect so its first frame spans <paramref name="widthPx"/>, never taller than
        /// <paramref name="maxHeightPx"/>: the art then covers the hurt area it shows (todo-playtest-2026-12-05 6b).
        /// </summary>
        public static void FitFx(Fx fx, float widthPx, float maxHeightPx)
        {
            if (fx?.Sr == null || fx.Sr.sprite == null) return;
            var b = fx.Sr.sprite.bounds.size * TileWorld.Tile;
            if (b.x <= 0f || b.y <= 0f) return;
            float sx = widthPx / b.x, sy = Mathf.Min(sx, maxHeightPx / b.y);
            var s = fx.Sr.transform.localScale;
            fx.Sr.transform.localScale = new Vector3(Mathf.Sign(s.x) * sx, sy, 1f);
        }

        /// <summary>Called by the boss on death: steps become solid, stairs appear (design §7.4 "1.5 s sonra merdiven açılır").</summary>
        public void OpenStairs()
        {
            StairsOpen = true;
            // Steps turn solid at once: lift Torun out if he stands where one appears (todo-playtest-2026-12-05 3a).
            var unstick = Map.OpenHiddenSteps(Player != null ? Player.Box : Rect.zero);
            if (Player != null && unstick != Vector2.zero) { Player.Pos += unstick; if (unstick.y > 0f) Player.Vel.y = 0f; }
            QueueStepReveal();
        }

        /// <summary>QA only (GameplayDirector "-debugopenstairs"): Torun stands where the 3-high step column will rise, then the stairs open.</summary>
        public void DebugOpenStairsOnStep()
        {
            if (StairsOpen || Player == null) return;
            for (int x = 0; x < Map.Width; x++)
                for (int row = 0; row < Map.Height; row++)
                    if (Map.At(x, row) == 'x' && Map.At(x, row + 1) != 'x' && Map.At(x, row - 3) != 'x' && Map.At(x, row - 2) == 'x')
                    { Player.Pos = Map.TileBottom(x, row); Player.Vel = Vector2.zero; OpenStairs(); return; }
            OpenStairs();
        }

        // ---------------- stairs reveal (todo-playtest-2026-12-05 3b-3d) ----------------

        /// <summary>One step block rising into place: a sprite slides up and fades in, then the real tile is set.</summary>
        sealed class StepReveal { public Vector3Int Cell; public Vector2 Px; public Tile Tile; public Sprite Sprite; public float At; public SpriteRenderer Sr; public bool Base; }

        const float StepColumnGap = 0.12f, StepCellGap = 0.03f, StepRise = 0.09f, StepRisePx = 6f;
        readonly List<StepReveal> _stepReveals = new List<StepReveal>();
        float _revealT;
        SpriteRenderer _exitArrow, _exitGlow;

        /// <summary>
        /// Collision is already solid (<see cref="TileWorld.OpenHiddenSteps"/>); this only stages the look: columns rise
        /// shortest first, each bottom to top, with dust and a small shake; then the exit and its guide appear.
        /// </summary>
        void QueueStepReveal()
        {
            Sprite body = Art != null ? Art.stepSprite : null, top = Art != null && Art.stepTopSprite != null ? Art.stepTopSprite : body;
            Tile bodyTile = body != null ? MakeTile(body) : _stepTile, topTile = top != null ? MakeTile(top) : _stepTile;
            var cols = new List<(int x, int height, int bottomRow)>();
            for (int x = 0; x < Map.Width; x++)
            {
                int n = 0, bottom = -1;
                for (int row = 0; row < Map.Height; row++) if (Map.At(x, row) == 'x') { n++; bottom = Mathf.Max(bottom, row); }
                if (n > 0) cols.Add((x, n, bottom));
            }
            cols.Sort((a, b) => a.height != b.height ? a.height.CompareTo(b.height) : a.x.CompareTo(b.x));
            _revealT = 0f;
            for (int c = 0; c < cols.Count; c++)
            {
                var (x, height, bottomRow) = cols[c];
                for (int k = 0; k < height; k++)
                {
                    int row = bottomRow - k;
                    if (Map.At(x, row) != 'x') continue;
                    bool isTop = Map.At(x, row - 1) != 'x';
                    _stepReveals.Add(new StepReveal
                    {
                        Cell = new Vector3Int(x, Map.Height - 1 - row, 0), Px = Map.TileBottom(x, row) - new Vector2(TileWorld.Tile * 0.5f, 0f),
                        Tile = isTop ? topTile : bodyTile, Sprite = isTop ? top : body, At = c * StepColumnGap + k * StepCellGap, Base = k == 0,
                    });
                }
            }
            if (_stepReveals.Count == 0) FinishStairs();
        }

        void TickStepReveal(float dt)
        {
            if (_stepReveals.Count == 0) { TickExitGuide(); return; }
            _revealT += dt;
            for (int i = _stepReveals.Count - 1; i >= 0; i--)
            {
                var s = _stepReveals[i];
                if (_revealT < s.At) continue;
                if (s.Sr == null)
                {
                    if (s.Sprite == null) { _front.SetTile(s.Cell, s.Tile); _stepReveals.RemoveAt(i); continue; }
                    s.Sr = Vis.Sprite(Root, "StepRise", s.Sprite, Order.Tile + 1, s.Px);
                    s.Sr.transform.localScale = Vector3.one;
                    var piv = s.Sprite.pivot; s.Px += new Vector2(piv.x, piv.y);   // tile cells are drawn from their bottom-left
                    if (s.Base)
                    {
                        Feedback(0f, 1.5f, 0.08f);
                        for (int d = 0; d < 3; d++)
                        {
                            var fx = Burst(PlaceholderArt.Dust, s.Px + new Vector2((d - 1) * 6f, -piv.y + 1f), 0.35f, new Color(0.85f, 0.78f, 0.68f, 0.7f));
                            fx.Velocity = new Vector2((d - 1) * 20f, 10f);
                        }
                    }
                }
                float k = Mathf.Clamp01((_revealT - s.At) / StepRise);
                s.Sr.transform.position = Vis.ToWorld(s.Px - new Vector2(0f, StepRisePx * (1f - k)));
                s.Sr.color = new Color(1f, 1f, 1f, k);
                if (k >= 1f) { _front.SetTile(s.Cell, s.Tile); Object.Destroy(s.Sr.gameObject); _stepReveals.RemoveAt(i); }
            }
            if (_stepReveals.Count == 0) FinishStairs();
        }

        /// <summary>Exit stairwell, unlock effect and the bobbing guide arrow once the last step is in place.</summary>
        void FinishStairs()
        {
            Session.ReportToast("Merdiven açıldı");
            if (!_hasExit) return;
            var foot = new Vector2(_exitPx.center.x, _exitPx.yMin);
            PlayFx(Data.Rules.stairsFxClip, foot);
            var art = Art != null ? Art.exitSprite : null;
            if (art != null)
            {
                var r = art.rect; var pv = art.pivot;
                _stairs = Vis.Sprite(Root, "Exit", art, Order.Prop, foot + new Vector2(0f, pv.y));
                _stairs.flipX = _exitPx.center.x < ArenaPx.center.x;   // mirrored boss room: the stairwell climbs the other way
                _exitTopPx = foot.y + r.height;
            }
            else { _stairs = Vis.Sprite(Root, "Stairs", PlaceholderArt.Stairs(), Order.Prop, foot); _exitTopPx = foot.y + 80f; }
            _exitGlow = Vis.Sprite(Root, "ExitGlow", PlaceholderArt.Glow("exit_glow", 40, new Color(1f, 0.85f, 0.5f, 0.3f)), Order.Darkness + 1, foot + new Vector2(0f, 24f));
            _exitArrow = Vis.Sprite(Root, "ExitArrow", PlaceholderArt.ExitArrow, Order.Telegraph, foot);
            TickExitGuide();
        }

        float _exitTopPx;

        void TickExitGuide()
        {
            if (_exitArrow == null) return;
            float bob = Mathf.Abs(Mathf.Sin(Time * 4f)) * 4f;
            _exitArrow.transform.position = Vis.ToWorld(new Vector2(_exitPx.center.x, _exitTopPx + 4f + bob));
            if (_exitGlow != null) { var c = _exitGlow.color; c.a = 0.75f + 0.25f * Mathf.Sin(Time * 3f); _exitGlow.color = c; }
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
            TickSeal(dtG);
            foreach (var s in _shelves) s.Tick(dtG);
            TickZones(dtG);
            TickProjectiles(dtG);
            if (StairsOpen) TickStepReveal(dtG);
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
            foreach (var (player, clip) in _ambient) player.Play(clip, GameDt);
        }

        void TickZones(float dt)
        {
            var p = Player;
            bool poisonImmune = Has(HeirloomBehaviour.PoisonImmune);
            for (int i = Zones.Count - 1; i >= 0; i--)
            {
                var z = Zones[i];
                if (z.Dead) { Zones.RemoveAt(i); continue; }
                z.Anim?.Play(z.Def.activeClip, dt);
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
                    if (pr.Kind == ProjKind.Bolt && HitEnemyAt(pr, next)) { if (pr.HitFx != null) PlayFx(pr.HitFx, next); else HitSpark(next, pr.Vel, true); pr.Destroy(); continue; }
                    if (pr.Kind == ProjKind.Vinegar && p != null && !p.Dead && CircleBox(next, pr.Radius, p.Box))
                    {
                        PlayFx(pr.HitFx, pr.Pos);
                        p.Hurt(pr.Damage, pr.Cause, pr.Pos, new Vector2(80f, -60f), pr.Vel.y < 0f);
                        pr.Destroy(); continue;
                    }
                    if (Map.IsSolidPoint(next))
                    {
                        if (pr.Kind == ProjKind.Vinegar && pr.Attack != null && pr.Attack.hazardSpawn != null && pr.Vel.y < 0f)
                            SpawnZone(pr.Attack.hazardSpawn, new Vector2(next.x, Mathf.Floor(next.y / 16f) * 16f + 16f), pr.Attack.hazardSize > 0f ? pr.Attack.hazardSize : 32f, pr.Attack.hazardLifetime > 0f ? pr.Attack.hazardLifetime : 6f);
                        if (pr.Kind == ProjKind.Bolt)
                        {
                            var outside = pr.Pos; var inside = next;
                            if (!Map.IsSolidPoint(outside))
                                for (int step = 0; step < 8; step++)
                                {
                                    var mid = (outside + inside) * 0.5f;
                                    if (Map.IsSolidPoint(mid)) inside = mid; else outside = mid;
                                }
                            if (pr.HitFx != null) PlayFx(pr.HitFx, outside); else HitSpark(outside, pr.Vel, true);
                        }
                        else if (pr.HitFx != null) PlayFx(pr.HitFx, new Vector2(next.x, pr.Vel.y < 0f ? Mathf.Floor(next.y / 16f) * 16f + 16f : pr.Pos.y));
                        else Burst(PlaceholderArt.Ring(4), pr.Pos, 0.15f, Color.white);
                        pr.Destroy(); continue;
                    }
                    pr.Pos = next;
                }
                if (pr.Sr != null) pr.Sr.transform.position = Vis.ToWorld(pr.Pos + pr.SpriteOffset);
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
                    if (o.Heal) { var hf = PlayFx(Data.Tuning.healFxClip, p.Pos); if (hf != null) { hf.Follow = p; hf.Offset = new Vector2(0f, -p.Size.y * 0.5f); } }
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
                if (interact)
                {
                    // The top floor (or a floor marked as the end) ends the run; any other floor climbs to the next.
                    if (FloorIndex >= FloorMaps.TopFloor || (Floor != null && Floor.sliceEnd)) Session.ReportSliceEnd();
                    else Session.ReportFloorCleared(FloorIndex + 1);
                    return;
                }
            }
            if (_prompt != null)
            {
                _prompt.gameObject.SetActive(prompt != null);
                if (prompt != null) { _prompt.text = prompt; _prompt.transform.position = Vis.ToWorld(at); }
            }
        }

        public void Destroy() { Boss?.ClearSessionBar(); if (Root != null) Object.Destroy(Root.gameObject); }
    }
}

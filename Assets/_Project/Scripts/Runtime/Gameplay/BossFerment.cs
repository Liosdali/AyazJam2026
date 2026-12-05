using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Büyük Fermente, the pickle golem (design §7.4). Numbers from <see cref="BossDefinition"/> and its
    /// <see cref="AttackDefinition"/>s. State table:
    /// Dormant --Torun enters arena--> Walk.
    /// Walk --an attack is off cooldown (seeded equal pick among ready ones)--> Throw / Slam / Spray.
    /// Throw, Slam, Spray --done--> Walk.  Any --armour reaches 0--> Stagger --staggerDuration--> Walk.
    /// Any (phase 1) --hp ≤ phaseThreshold--> Transition (invulnerable, lid opens, orbs) --> Walk in phase 2 (vapour starts).
    /// Any --hp ≤ 0--> Dying --1.5 s--> Defeated (stairs open).
    /// </summary>
    public sealed class BossFerment : Body
    {
        enum S { Dormant, Walk, Throw, Slam, Spray, Stagger, Transition, Dying, Defeated }

        /// <summary>Visual-only tuning (not in the design tables): vinegar arc apex above the hand, slam jump height.</summary>
        public float throwArcHeight = 48f, slamLift = 80f, defeatDelay = 1.5f;
        static readonly Vector2 FallbackContactKnock = new Vector2(200f, -150f);

        readonly BossDefinition _def;
        readonly GameplayData _d;
        readonly ClipPlayer _clip;
        public float Hp, MaxHp, Armor, MaxArmor;
        public int Phase = 1;
        public bool Active;
        S _s = S.Dormant; float _t, _invuln, _lift; float _facing = -1f;
        readonly Dictionary<AttackDefinition, float> _cd = new Dictionary<AttackDefinition, float>();
        Vector2 _landing; SpriteRenderer _shadow, _tele;
        Vector2 _sprayDir;
        bool _vapourOn; float _vapourT; HazardZone _vapL, _vapR;
        readonly float _groundY;

        public BossFerment(Level l, GameplayData d, Vector2 pos)
        {
            L = l; _d = d; _def = d.Boss; Pos = pos; Size = _def.size;
            Hp = MaxHp = _def.hp; Armor = MaxArmor = _def.armor;
            _groundY = pos.y;
            InitVisual("BuyukFermente", PlaceholderArt.Golem(true, false), Order.Boss);
            _clip = new ClipPlayer(Go);
        }

        /// <summary>True when a hit would land (melee uses it to pick the boss hit-stop).</summary>
        public bool Hittable => Active && !Dead && _s != S.Dying && _s != S.Defeated && _invuln <= 0f && _lift < 8f;
        float CdMult => Phase >= 2 ? _def.phase2CooldownMult : 1f;
        Player P => L.Player;

        public void ClearSessionBar() { L.Session.BossName = null; }

        public void Hurt(Hit h)
        {
            if (!Hittable) return;
            if (Armor > 0f)
            {
                // Kavanoz zırhı: armour takes the hit (bolt ×armorBoltMult), hp gets ×armorDamageTaken.
                Armor -= h.ArmorDamage * (h.Kind == HitKind.Bolt ? _def.armorBoltMult : 1f);
                Hp -= h.Damage * _def.armorDamageTaken;
                if (Armor <= 0f)
                {
                    Armor = 0f; Enter(S.Stagger); L.Burst(PlaceholderArt.Ring(24), Center, 0.4f, new Color(0.7f, 0.9f, 1f));
                    if (h.FromPlayer && P != null && !P.Dead) P.AddMana(_d.Tuning.armorBreakMana); // A4 (design/gdd/dynamic-flow.md §3.5)
                }
            }
            else Hp -= h.Damage;
            L.Burst(PlaceholderArt.Ring(5), Center + new Vector2(h.Dir.x * -10f, 0f), 0.12f, Color.white);
            if (Hp <= 0f) { Hp = 0f; Enter(S.Dying); return; }
            if (Phase == 1 && Hp <= MaxHp * _def.phaseThreshold) Enter(S.Transition);
        }

        void Enter(S s)
        {
            ClearTelegraphs();
            _s = s; _lift = 0f;
            switch (s)
            {
                case S.Walk: break;
                case S.Throw: _t = _d.VinegarThrow.telegraph; break;
                case S.Slam:
                    _t = _d.JarSlam.telegraph;
                    _landing = SlamLanding(P.Pos.x);
                    _shadow = Vis.Sprite(L.Root, "SlamShadow", Vis.Pick(_d.JarSlam.telegraphSprite, PlaceholderArt.Shadow), Order.Telegraph, _landing);
                    _shadow.transform.localScale = new Vector3(_d.JarSlam.radius * 2f / 16f, 1f, 1f);
                    break;
                case S.Spray:
                    _t = _d.GarlicSpray.telegraph;
                    _sprayDir = (P.Center - Mouth).normalized;
                    _tele = Vis.Sprite(L.Root, "SprayTelegraph", Vis.Pick(_d.GarlicSpray.telegraphSprite, PlaceholderArt.Cone("spray_tel", Mathf.RoundToInt(_d.GarlicSpray.range), _d.GarlicSpray.coneAngle, new Color(0.8f, 0.95f, 0.5f, 0.35f))), Order.Telegraph, Mouth);
                    _tele.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_sprayDir.y, _sprayDir.x) * Mathf.Rad2Deg);
                    break;
                case S.Stagger: _t = _def.staggerDuration; break;
                case S.Transition:
                    _t = _def.transitionInvuln; _invuln = _def.transitionInvuln;
                    for (int i = 0; i < _def.transitionHealOrbs; i++) L.SpawnOrb(true, Mouth, new Vector2(L.Rng.Range(-120f, 120f), L.Rng.Range(120f, 220f)));
                    for (int i = 0; i < _def.transitionManaOrbs; i++) L.SpawnOrb(false, Mouth, new Vector2(L.Rng.Range(-120f, 120f), L.Rng.Range(120f, 220f)));
                    L.Session.ReportToast("Kapak açıldı!");
                    break;
                case S.Dying: _t = defeatDelay; break;
            }
        }

        Vector2 Mouth => Pos + new Vector2(0f, Size.y);

        void ClearTelegraphs()
        {
            if (_shadow != null) Object.Destroy(_shadow.gameObject); _shadow = null;
            if (_tele != null) Object.Destroy(_tele.gameObject); _tele = null;
        }

        public void Tick(float dt)
        {
            if (_s == S.Defeated) return;
            if (!Active)
            {
                Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
                if (P != null && P.Box.Overlaps(L.ArenaPx)) Active = true;
                if (!Active) return;
                foreach (var a in _def.attacks ?? new AttackDefinition[0]) if (a != null) _cd[a] = a.cooldown * 0.5f;
                foreach (var a in new[] { _d.VinegarThrow, _d.JarSlam, _d.GarlicSpray }) if (!_cd.ContainsKey(a)) _cd[a] = a.cooldown * 0.5f;
                Enter(S.Walk);
            }
            WriteBar();
            _invuln -= dt;
            var keys = new List<AttackDefinition>(_cd.Keys);
            foreach (var k in keys) _cd[k] -= dt;
            TickVapour(dt);

            switch (_s)
            {
                case S.Walk:
                    _facing = P.Pos.x >= Pos.x ? 1f : -1f;
                    Vel.x = Mathf.Abs(P.Pos.x - Pos.x) > 6f ? _facing * _def.patrolSpeed : 0f;
                    Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
                    ClampToArena();
                    ChooseAttack();
                    break;
                case S.Throw:
                    Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
                    _t -= dt;
                    if (_t <= 0f) { ThrowVinegar(); _cd[_d.VinegarThrow] = _d.VinegarThrow.cooldown * CdMult; Enter(S.Walk); }
                    break;
                case S.Slam: TickSlam(dt); break;
                case S.Spray:
                    _t -= dt;
                    if (_t <= 0f)
                    {
                        var a = _d.GarlicSpray;
                        L.Burst(PlaceholderArt.Cone("spray", Mathf.RoundToInt(a.range), a.coneAngle, new Color(0.85f, 1f, 0.5f, 0.85f)), Mouth, 0.35f, Color.white, Mathf.Atan2(_sprayDir.y, _sprayDir.x) * Mathf.Rad2Deg);
                        if (Level.InCone(Mouth, _sprayDir, a.range, a.coneAngle, P.Box)) P.Hurt(a.damage, a.deathCause, Mouth, new Vector2(120f, -80f), false);
                        _cd[a] = a.cooldown * CdMult; Enter(S.Walk);
                    }
                    break;
                case S.Stagger:
                case S.Transition:
                    Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
                    _t -= dt;
                    if (_t <= 0f)
                    {
                        if (_s == S.Transition) { Phase = 2; _vapourOn = true; _vapourT = 0f; }
                        Enter(S.Walk);
                    }
                    break;
                case S.Dying:
                    _t -= dt;
                    if (_t <= 0f) { _s = S.Defeated; Dead = true; ClearSessionBar(); RemoveVapour(); L.OpenStairs(); }
                    break;
            }

            if (_s != S.Dying && _lift < 8f && P != null && Box.Overlaps(P.Box))
                P.Hurt(_def.damage, _def.deathCause, Center, _def.knockback != Vector2.zero ? _def.knockback : FallbackContactKnock, false);
        }

        void WriteBar()
        {
            var s = L.Session;
            if (_s == S.Defeated) { s.BossName = null; return; }
            s.BossName = _def.displayName; s.BossHp = Hp; s.BossMaxHp = MaxHp; s.BossArmor = Armor; s.BossMaxArmor = MaxArmor;
        }

        void ChooseAttack()
        {
            var ready = new List<AttackDefinition>();
            foreach (var a in new[] { _d.VinegarThrow, _d.JarSlam, _d.GarlicSpray })
                if (a.UsableInPhase(Phase) && _cd.TryGetValue(a, out float c) && c <= 0f) ready.Add(a);
            if (ready.Count == 0) return;
            var pick = ready[L.Rng.Range(0, ready.Count)]; // "ikisi de hazırsa seeded eşit"
            Enter(pick == _d.VinegarThrow ? S.Throw : pick == _d.JarSlam ? S.Slam : S.Spray);
        }

        void ClampToArena()
        {
            float half = Size.x * 0.5f;
            float min = L.ArenaPx.xMin + TileWorld.Tile + half, max = L.ArenaPx.xMax - TileWorld.Tile - half;
            if (_vapourOn) { float w = VapourWidth; min += w; max -= w; if (min > max) min = max = L.ArenaPx.center.x; }
            Pos.x = Mathf.Clamp(Pos.x, min, max);
        }

        /// <summary>Sirke Fırlatma: projectileCount balls in an arc to Torun's x ± spread (seeded), puddle where they land.</summary>
        void ThrowVinegar()
        {
            var a = _d.VinegarThrow;
            float g = _d.Tuning.gravity;
            var from = Mouth + new Vector2(_facing * 10f, -4f);
            int n = Mathf.Max(1, a.projectileCount);
            for (int i = 0; i < n; i++)
            {
                float tx = P.Pos.x + L.Rng.Range(-a.spread, a.spread);
                float vy = Mathf.Sqrt(2f * g * throwArcHeight);
                float drop = from.y - P.Pos.y;
                float t = (vy + Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * g * drop))) / g;
                float vx = (tx - from.x) / Mathf.Max(0.2f, t);
                if (a.projectileSpeed > 0f) vx = Mathf.Clamp(vx, -a.projectileSpeed, a.projectileSpeed);
                var pr = new Projectile { Kind = ProjKind.Vinegar, Pos = from, Vel = new Vector2(vx, vy), Damage = a.damage, Cause = a.deathCause, Radius = 3f, Life = 5f, Gravity = true, Attack = a };
                pr.Sr = Vis.Sprite(L.Root, "Vinegar", Vis.Pick(a.projectileSprite, PlaceholderArt.VinegarBall), Order.Telegraph, pr.Pos);
                L.Projectiles.Add(pr);
            }
        }

        // Keep the strike underneath a shelf. At a crate lip, slide the footprint along the floor
        // if it still covers the target. In the narrow pocket the first landing that fits is on the crate.
        Vector2 SlamLanding(float targetX)
        {
            float half = Size.x * 0.5f;
            float min = L.ArenaPx.xMin + TileWorld.Tile + half;
            float max = L.ArenaPx.xMax - TileWorld.Tile - half;
            float x = Mathf.Clamp(targetX, min, max);
            for (float y = _groundY; y <= _groundY + slamLift; y += TileWorld.Tile)
            {
                for (int offset = 0; offset <= half; offset++)
                {
                    if (Fits(x + offset, y)) return new Vector2(x + offset, y);
                    if (offset > 0 && Fits(x - offset, y)) return new Vector2(x - offset, y);
                }
            }
            return Pos;

            bool Fits(float center, float bottom)
            {
                if (center < min || center > max) return false;
                var box = new Rect(center - half, bottom, Size.x, Size.y);
                if (L.Map.Overlaps(box)) return false;
                box.y -= 1f;
                return L.Map.Overlaps(box);
            }
        }

        /// <summary>Kavanoz Ezme: rises, shadow tracks Torun's x (locked for telegraphLock), lands: radius damage + two ground waves.</summary>
        void TickSlam(float dt)
        {
            var a = _d.JarSlam;
            _t -= dt;
            _lift = Mathf.MoveTowards(_lift, slamLift, slamLift / Mathf.Max(0.05f, a.telegraph * 0.3f) * dt);
            if (_t > a.telegraphLock) _landing = SlamLanding(P.Pos.x);
            if (_shadow != null)
            {
                _shadow.transform.position = Vis.ToWorld(_landing);
                _shadow.color = _t <= a.telegraphLock ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(1f, 1f, 1f, 0.8f);
            }
            Pos.x = Mathf.MoveTowards(Pos.x, _landing.x, 400f * dt);
            if (_t > 0f) return;
            Pos = _landing; _lift = 0f;
            var c = _landing;
            L.Burst(PlaceholderArt.Ring(Mathf.RoundToInt(a.radius)), c, 0.3f, new Color(1f, 0.85f, 0.5f));
            L.Feedback(0f, _d.Tuning.shakeSlamPx, _d.Tuning.shakeSlamDur); // slam landing shake, no hit-stop (design/gdd/dynamic-flow.md §3.4)
            if (Level.CircleBox(c, a.radius, P.Box)) P.Hurt(a.damage, a.deathCause, c, new Vector2(220f, -160f), true);
            for (int i = -1; i <= 1; i += 2)
            {
                var w = new Projectile { Kind = ProjKind.Wave, Pos = c + new Vector2(i * Size.x * 0.5f, 0f), Vel = new Vector2(i * a.secondarySpeed, 0f), Damage = a.secondaryDamage, Height = a.secondaryHeight, Cause = a.deathCause, Life = 5f };
                w.Sr = Vis.Sprite(L.Root, "Wave", PlaceholderArt.Shockwave, Order.Telegraph, w.Pos);
                w.Sr.transform.localScale = new Vector3(1f, a.secondaryHeight / 6f, 1f);
                L.Projectiles.Add(w);
            }
            _cd[a] = a.cooldown * CdMult;
            Enter(S.Walk);
        }

        float VapourWidth => _d.VapourAttack.range * Mathf.Clamp01(_vapourT / Mathf.Max(0.01f, _d.VapourAttack.telegraph));

        /// <summary>Sarımsak Buharı (phase 2): the arena narrows from both sides by range px over telegraph s; damage via the hazard asset.</summary>
        void TickVapour(float dt)
        {
            if (!_vapourOn) return;
            _vapourT += dt;
            var haz = _d.VapourAttack.hazardSpawn != null ? _d.VapourAttack.hazardSpawn : _d.GarlicVapour;
            if (_vapL == null)
            {
                _vapL = new HazardZone { Def = haz, Kind = ZoneKind.Vapour, Permanent = true };
                _vapR = new HazardZone { Def = haz, Kind = ZoneKind.Vapour, Permanent = true };
                _vapL.Sr = Vis.Sprite(L.Root, "VapourL", Vis.Pick(haz.sprite, PlaceholderArt.Vapour), Order.Telegraph, Vector2.zero);
                _vapR.Sr = Vis.Sprite(L.Root, "VapourR", Vis.Pick(haz.sprite, PlaceholderArt.Vapour), Order.Telegraph, Vector2.zero);
                L.Zones.Add(_vapL); L.Zones.Add(_vapR);
            }
            float w = VapourWidth, inner = TileWorld.Tile;
            var ar = L.ArenaPx;
            _vapL.Rect = new Rect(ar.xMin + inner, ar.yMin, w, ar.height);
            _vapR.Rect = new Rect(ar.xMax - inner - w, ar.yMin, w, ar.height);
            foreach (var z in new[] { _vapL, _vapR })
            {
                z.Sr.transform.position = Vis.ToWorld(z.Rect.position);
                z.Sr.transform.localScale = new Vector3(Mathf.Max(0.01f, z.Rect.width / 4f), z.Rect.height / 4f, 1f);
                var col = z.Sr.color; col.a = 0.6f + 0.15f * Mathf.Sin(L.Time * 4f); z.Sr.color = col;
            }
        }

        void RemoveVapour() { _vapourOn = false; _vapL?.Destroy(); _vapR?.Destroy(); _vapL = _vapR = null; }

        public override void Sync()
        {
            if (Go == null) return;
            Go.transform.position = Vis.ToWorld(new Vector2(Mathf.Round(Pos.x), Mathf.Round(Pos.y + _lift)));
            Go.transform.localScale = new Vector3(_facing, 1f, 1f);
            bool lidOpen = Phase >= 2 || _s == S.Transition;
            AnimationClip clip = _s == S.Dying || _s == S.Defeated ? _def.defeatClip : _s == S.Transition ? _def.lidOpenClip
                : _s == S.Throw || _s == S.Slam || _s == S.Spray ? _def.attackClip : Armor > 0f ? _def.armoredClip : _def.brokenClip;
            if (!_clip.Play(clip, L.GameDt) && Sr != null) Sr.sprite = PlaceholderArt.Golem(Armor > 0f, lidOpen);
            if (Sr == null) return;
            Color c = Color.white;
            if (_s == S.Throw) { Go.transform.rotation = Quaternion.Euler(0f, 0f, -_facing * 8f); c = new Color(1f, 1f, 0.6f); } // arm raised telegraph
            else if (_s == S.Spray) { Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 60f) * 3f); c = new Color(0.85f, 1f, 0.6f); } // lid shakes
            else if (_s == S.Stagger) Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 12f) * 6f);
            else Go.transform.rotation = Quaternion.identity;
            if (_invuln > 0f) c.a = 0.6f;
            if (_s == S.Dying || _s == S.Defeated) c = new Color(0.6f, 0.7f, 0.5f, 0.8f);
            Sr.color = c;
            Sr.sortingOrder = _s == S.Throw || _s == S.Spray || _s == S.Slam ? Order.Telegraph - 1 : Order.Boss;
        }
    }
}

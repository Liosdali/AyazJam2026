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
        SpriteRenderer _attackSr; ClipPlayer _attackClip;
        public float Hp, MaxHp, Armor, MaxArmor;
        public int Phase = 1;
        public bool Active;
        S _s = S.Dormant; float _t, _invuln, _lift; float _facing = -1f;
        readonly Dictionary<AttackDefinition, float> _cd = new Dictionary<AttackDefinition, float>();
        float _shadowX; SpriteRenderer _shadow, _tele;
        Vector2 _sprayDir;
        DangerZone _warn; readonly List<DangerZone> _marks = new List<DangerZone>(); float[] _throwX = new float[0];
        bool _vapourOn; float _vapourT; HazardZone _vapL, _vapR;
        readonly float _groundY;

        readonly AttackDefinition _throwA, _slamA, _sprayA, _vapA;

        /// <summary>Any floor's boss: <paramref name="def"/> (null = Büyük Fermente) names its attacks by <see cref="AttackPattern"/>.</summary>
        public BossFerment(Level l, GameplayData d, Vector2 pos, BossDefinition def = null)
        {
            L = l; _d = d; _def = def != null ? def : d.Boss; Pos = pos; Size = _def.size;
            if (_def == d.Boss) { _throwA = d.VinegarThrow; _slamA = d.JarSlam; _sprayA = d.GarlicSpray; _vapA = d.VapourAttack; }
            else
                foreach (var a in _def.attacks ?? new AttackDefinition[0])
                {
                    if (a == null) continue;
                    if (a.pattern == AttackPattern.Throw) _throwA = a;
                    else if (a.pattern == AttackPattern.Slam) _slamA = a;
                    else if (a.pattern == AttackPattern.Spray) _sprayA = a;
                    else if (a.pattern == AttackPattern.Vapour) _vapA = a;
                }
            Hp = MaxHp = _def.hp; Armor = MaxArmor = _def.armor;
            _groundY = pos.y;
            InitVisual(string.IsNullOrEmpty(_def.id) ? "Boss" : _def.id, PlaceholderArt.Golem(true, false), Order.Boss);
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
                    Armor = 0f; Enter(S.Stagger);
                    if (_def.armorBreakFxClip != null) L.PlayFx(_def.armorBreakFxClip, Center);
                    else L.Shards(Center, Size, _def.id == "waiting_princess" ? new Color(1f, 0.75f, 0.4f) : new Color(0.7f, 0.9f, 1f), 14);
                    if (h.FromPlayer && P != null && !P.Dead) P.AddMana(_d.Tuning.armorBreakMana); // A4 (design/gdd/dynamic-flow.md §3.5)
                }
            }
            else Hp -= h.Damage;
            if (h.Kind != HitKind.Bolt) L.HitSpark(Center - h.Dir.normalized * Size.x * 0.35f, h.Dir);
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
                case S.Throw:
                    _t = _throwA.telegraph;
                    PickThrowTargets();
                    break;
                case S.Slam: _t = _slamA.telegraph; _shadowX = P.Pos.x; _shadow = Vis.Sprite(L.Root, "SlamShadow", Vis.Pick(_slamA.telegraphSprite, PlaceholderArt.Shadow), Order.Telegraph, new Vector2(_shadowX, _groundY)); _shadow.transform.localScale = new Vector3(_slamA.radius * 2f / 16f, 1f, 1f);
                    _warn = new DangerZone(L, SlamRect(_shadowX), _slamA.telegraph, Mouth + new Vector2(0f, 8f)); break;
                case S.Spray:
                    _t = _sprayA.telegraph;
                    _sprayDir = (P.Center - Mouth).normalized;
                    _tele = Vis.Sprite(L.Root, "SprayTelegraph", Vis.Pick(_sprayA.telegraphSprite, PlaceholderArt.Cone("spray_tel", Mathf.RoundToInt(_sprayA.range), _sprayA.coneAngle, new Color(1f, 0.55f, 0.35f, 0.6f))), Order.Telegraph, Mouth);
                    _warn = new DangerZone(L, Rect.zero, _sprayA.telegraph, Mouth + new Vector2(0f, 8f));
                    _tele.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_sprayDir.y, _sprayDir.x) * Mathf.Rad2Deg);
                    break;
                case S.Stagger: _t = _def.staggerDuration; break;
                case S.Transition:
                    _t = _def.transitionInvuln; _invuln = _def.transitionInvuln;
                    for (int i = 0; i < _def.transitionHealOrbs; i++) L.SpawnOrb(true, Mouth, new Vector2(L.Rng.Range(-120f, 120f), L.Rng.Range(120f, 220f)));
                    for (int i = 0; i < _def.transitionManaOrbs; i++) L.SpawnOrb(false, Mouth, new Vector2(L.Rng.Range(-120f, 120f), L.Rng.Range(120f, 220f)));
                    L.Session.ReportToast(_def == _d.Boss ? "Kapak açıldı!" : _def.displayName + " öfkelendi!");
                    break;
                case S.Dying: _t = defeatDelay; break;
            }
        }

        Vector2 Mouth => Pos + new Vector2(0f, Size.y);

        void ClearTelegraphs()
        {
            if (_shadow != null) Object.Destroy(_shadow.gameObject); _shadow = null;
            if (_tele != null) Object.Destroy(_tele.gameObject); _tele = null;
            _warn?.Destroy(); _warn = null;
            foreach (var m in _marks) m.Destroy();
            _marks.Clear();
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
                foreach (var a in new[] { _throwA, _slamA, _sprayA }) if (a != null && !_cd.ContainsKey(a)) _cd[a] = a.cooldown * 0.5f;
                Enter(S.Walk);
            }
            WriteBar();
            _invuln -= dt;
            var keys = new List<AttackDefinition>(_cd.Keys);
            foreach (var k in keys) _cd[k] -= dt;
            TickVapour(dt);
            TickWarnings(dt);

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
                    if (_t <= 0f) { foreach (var m in _marks) DangerZone.Flash(L, new Rect(m.Rect.x, m.Rect.y, m.Rect.width, m.Rect.height)); ThrowVinegar(); _cd[_throwA] = _throwA.cooldown * CdMult; Enter(S.Walk); }
                    break;
                case S.Slam: TickSlam(dt); break;
                case S.Spray:
                    _t -= dt;
                    if (_t <= 0f)
                    {
                        var a = _sprayA;
                        L.Feedback(0f, 1f, 0.12f);
                        float ang = Mathf.Atan2(_sprayDir.y, _sprayDir.x) * Mathf.Rad2Deg;
                        if (a.vfxClip == null && a.id == "paper_gust") L.PaperGust(Mouth, _sprayDir, a.range, a.coneAngle);
                        else
                        {
                            // With its own effect the cone stays as a faint outline of the hurt area (green was Fermente's garlic).
                            L.Burst(PlaceholderArt.Cone("spray", Mathf.RoundToInt(a.range), a.coneAngle, new Color(0.85f, 1f, 0.5f, 0.85f)), Mouth, 0.35f, a.vfxClip != null ? new Color(1f, 1f, 1f, 0.3f) : Color.white, ang);
                            if (a.vfxClip != null) L.PlayFx(a.vfxClip, Mouth, _sprayDir.x < 0f ? ang - 180f : ang, _sprayDir.x < 0f);
                        }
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
                        if (_s == S.Transition) { Phase = 2; _vapourOn = _vapA != null; _vapourT = 0f; }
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
            foreach (var a in new[] { _throwA, _slamA, _sprayA })
                if (a != null && a.UsableInPhase(Phase) && _cd.TryGetValue(a, out float c) && c <= 0f) ready.Add(a);
            if (ready.Count == 0) return;
            var pick = ready[L.Rng.Range(0, ready.Count)]; // "ikisi de hazırsa seeded eşit"
            Enter(pick == _throwA ? S.Throw : pick == _slamA ? S.Slam : S.Spray);
        }

        void ClampToArena()
        {
            float half = Size.x * 0.5f;
            float min = L.ArenaPx.xMin + TileWorld.Tile + half, max = L.ArenaPx.xMax - TileWorld.Tile - half;
            if (_vapourOn) { float w = VapourWidth; min += w; max -= w; if (min > max) min = max = L.ArenaPx.center.x; }
            Pos.x = Mathf.Clamp(Pos.x, min, max);
        }

        Rect SlamRect(float x) { float r = _slamA.radius; return new Rect(x - r, _groundY, r * 2f, 8f); }

        /// <summary>Picks every vinegar ball's landing spot up front and marks it on the floor, so the throw can be read and dodged.</summary>
        void PickThrowTargets()
        {
            var a = _throwA;
            _throwX = new float[Mathf.Max(1, a.projectileCount)];
            for (int i = 0; i < _throwX.Length; i++)
            {
                _throwX[i] = Mathf.Clamp(P.Pos.x + L.Rng.Range(-a.spread, a.spread), L.ArenaPx.xMin + 24f, L.ArenaPx.xMax - 24f);
                _marks.Add(new DangerZone(L, new Rect(_throwX[i] - 8f, _groundY, 16f, 5f), a.telegraph, i == 0 ? Mouth + new Vector2(0f, 8f) : (Vector2?)null));
            }
        }

        void TickWarnings(float dt)
        {
            _warn?.Tick(dt);
            foreach (var m in _marks) m.Tick(dt);
            if (_tele != null)   // spray cone: ramps up and pulses, like the floor patches
            {
                float k = _sprayA.telegraph > 0f ? 1f - Mathf.Clamp01(_t / _sprayA.telegraph) : 1f;
                _tele.color = new Color(1f, 1f, 1f, (0.45f + 0.55f * k) * (0.8f + 0.2f * Mathf.Sin(L.Time * 16f)));
            }
        }

        /// <summary>Sirke Fırlatma: projectileCount balls in an arc to Torun's x ± spread (seeded), puddle where they land.</summary>
        void ThrowVinegar()
        {
            var a = _throwA;
            float g = _d.Tuning.gravity;
            var from = Mouth + new Vector2(_facing * 10f, -4f);
            int n = Mathf.Max(1, a.projectileCount);
            for (int i = 0; i < n; i++)
            {
                float tx = i < _throwX.Length ? _throwX[i] : P.Pos.x;
                float vy = Mathf.Sqrt(2f * g * throwArcHeight);
                float drop = from.y - P.Pos.y;
                float t = (vy + Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * g * drop))) / g;
                float vx = (tx - from.x) / Mathf.Max(0.2f, t);
                if (a.projectileSpeed > 0f) vx = Mathf.Clamp(vx, -a.projectileSpeed, a.projectileSpeed);
                var pr = new Projectile { Kind = ProjKind.Vinegar, Pos = from, Vel = new Vector2(vx, vy), Damage = a.damage, Cause = a.deathCause, Radius = 3f, Life = 5f, Gravity = true, Attack = a };
                pr.Sr = Vis.Sprite(L.Root, "Vinegar", Vis.Pick(a.projectileSprite, PlaceholderArt.VinegarBall), Order.Telegraph, pr.Pos);
                if (a.projectileSprite != null) Vis.FitHeight(pr.Sr, 10f);
                pr.HitFx = a.vfxClip;
                L.Projectiles.Add(pr);
            }
        }

        /// <summary>Kavanoz Ezme: rises, shadow tracks Torun's x (locked for telegraphLock), lands: radius damage + two ground waves.</summary>
        void TickSlam(float dt)
        {
            var a = _slamA;
            _t -= dt;
            _lift = Mathf.MoveTowards(_lift, slamLift, slamLift / Mathf.Max(0.05f, a.telegraph * 0.3f) * dt);
            if (_t > a.telegraphLock) _shadowX = Mathf.Clamp(P.Pos.x, L.ArenaPx.xMin + 16f + Size.x * 0.5f, L.ArenaPx.xMax - 16f - Size.x * 0.5f);
            if (_shadow != null)
            {
                _shadow.transform.position = Vis.ToWorld(new Vector2(_shadowX, _groundY));
                _warn?.SetRect(SlamRect(_shadowX));
                _shadow.color = _t <= a.telegraphLock ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(1f, 1f, 1f, 0.8f);
            }
            Pos.x = Mathf.MoveTowards(Pos.x, _shadowX, 400f * dt);
            if (_t > 0f) return;
            Pos.x = _shadowX; _lift = 0f;
            var c = new Vector2(_shadowX, _groundY);
            DangerZone.Flash(L, SlamRect(_shadowX));
            if (a.vfxClip != null) L.PlayFx(a.vfxClip, c);
            else L.Burst(PlaceholderArt.Ring(Mathf.RoundToInt(a.radius)), c, 0.3f, new Color(1f, 0.85f, 0.5f));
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

        float VapourWidth => _vapA.range * Mathf.Clamp01(_vapourT / Mathf.Max(0.01f, _vapA.telegraph));

        /// <summary>Sarımsak Buharı (phase 2): the arena narrows from both sides by range px over telegraph s; damage via the hazard asset.</summary>
        void TickVapour(float dt)
        {
            if (!_vapourOn) return;
            _vapourT += dt;
            var haz = _vapA.hazardSpawn != null ? _vapA.hazardSpawn : _d.GarlicVapour;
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
            if (_vapA.vfxClip != null && (_vapFxT -= dt) <= 0f)
            {
                // puffs along the closing edges so each boss's wall reads as its own (steam, sleep, garlic)
                _vapFxT = 0.45f;
                float y = ar.yMin + Mathf.Repeat(L.Time * 97f, ar.height * 0.6f);
                L.PlayFx(_vapA.vfxClip, new Vector2(ar.xMin + inner + w, y));
                L.PlayFx(_vapA.vfxClip, new Vector2(ar.xMax - inner - w, y), flipX: true);
            }
            _vapL.Rect = new Rect(ar.xMin + inner, ar.yMin, w, ar.height);
            _vapR.Rect = new Rect(ar.xMax - inner - w, ar.yMin, w, ar.height);
            foreach (var z in new[] { _vapL, _vapR })
            {
                z.Sr.transform.position = Vis.ToWorld(z.Rect.position);
                z.Sr.transform.localScale = new Vector3(Mathf.Max(0.01f, z.Rect.width / 4f), z.Rect.height / 4f, 1f);
                var col = z.Sr.color; col.a = 0.6f + 0.15f * Mathf.Sin(L.Time * 4f); z.Sr.color = col;
            }
        }

        float _vapFxT;

        void RemoveVapour() { _vapourOn = false; _vapL?.Destroy(); _vapR?.Destroy(); _vapL = _vapR = null; }

        /// <summary>The running attack's <see cref="AttackDefinition.attackClip"/> (e.g. vine slam) plays on a child beside the jar.</summary>
        void SyncAttackOverlay()
        {
            var a = _s == S.Throw ? _throwA : _s == S.Slam ? _slamA : _s == S.Spray ? _sprayA : null;
            var clip = a != null ? a.attackClip : null;
            if (clip == null) { if (_attackSr != null) _attackSr.enabled = false; return; }
            if (_attackSr == null)
            {
                _attackSr = Vis.Sprite(Go.transform, "AttackFx", null, Order.Telegraph - 1, Pos);
                _attackSr.transform.localPosition = new Vector3(Size.x * 0.6f / TileWorld.Tile, 0f, 0f); // facing side (parent scale.x flips it)
                _attackClip = new ClipPlayer(_attackSr.gameObject);
            }
            _attackSr.enabled = true;
            _attackClip.Play(clip, L.GameDt);
        }

        public override void Sync()
        {
            if (Go == null) return;
            Go.transform.position = Vis.ToWorld(new Vector2(Mathf.Round(Pos.x), Mathf.Round(Pos.y + _lift)));
            Go.transform.localScale = new Vector3(_facing * _def.visualScale, _def.visualScale, 1f);
            bool lidOpen = Phase >= 2 || _s == S.Transition;
            AnimationClip clip = _s == S.Dying || _s == S.Defeated ? _def.defeatClip : _s == S.Transition ? _def.lidOpenClip
                : (_s == S.Throw || _s == S.Slam || _s == S.Spray) && _def.attackClip != null ? _def.attackClip : Armor > 0f ? _def.armoredClip : _def.brokenClip;
            if (!_clip.Play(clip, L.GameDt) && Sr != null) Sr.sprite = PlaceholderArt.Golem(Armor > 0f, lidOpen);
            SyncAttackOverlay();
            if (Sr == null) return;
            Color c = _def.tint;
            // Every attack wind-up blinks the boss red (same warning language as the red floor patch).
            if (_s == S.Throw || _s == S.Slam || _s == S.Spray) c = Color.Lerp(_def.tint, new Color(1f, 0.4f, 0.35f), Mathf.PingPong(L.Time * 6f, 1f));
            if (_s == S.Throw) Go.transform.rotation = Quaternion.Euler(0f, 0f, -_facing * 8f); // arm raised telegraph
            else if (_s == S.Spray) Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 60f) * 3f); // lid shakes
            else if (_s == S.Stagger) Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 12f) * 6f);
            else Go.transform.rotation = Quaternion.identity;
            if (_invuln > 0f) c.a = 0.6f;
            if (_s == S.Dying || _s == S.Defeated) c = new Color(0.6f, 0.7f, 0.5f, 0.8f);
            Sr.color = c;
            Sr.sortingOrder = _s == S.Throw || _s == S.Spray || _s == S.Slam ? Order.Telegraph - 1 : Order.Boss;
        }
    }
}

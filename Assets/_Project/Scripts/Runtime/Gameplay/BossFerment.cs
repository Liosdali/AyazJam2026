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
    /// Any --hp ≤ 0--> Dying --1.5 s--> Defeated (stairs open) --defeatFadeSeconds--> gone (fades out, todo 6d).
    /// Per-boss signatures (todo-playtest-2026-12-05 6e, geometry in <see cref="BossMoves"/>), each Walk --ready--> X --done--> Walk:
    /// Rain (marked lanes, objects drop from the ceiling), Tongue (low band, pulls Torun in), Leap (slam on the far side),
    /// Flood (floor hazard for hazardLifetime s), Boomerang (lid out and back), Teleport (fade out, reappear away from Torun).
    /// </summary>
    public sealed class BossFerment : Body
    {
        enum S { Dormant, Walk, Throw, Slam, Spray, Stagger, Transition, Dying, Defeated, Rain, Tongue, Leap, Flood, Boomerang, Teleport }

        /// <summary>Visual-only tuning (not in the design tables): vinegar arc apex above the hand, slam jump height.</summary>
        public float throwArcHeight = 48f, slamLift = 80f, defeatDelay = 1.5f;
        /// <summary>Tongue held at full reach (s); rain objects reach the floor this long after the warning ends (s).</summary>
        public float tongueHold = 0.15f, rainFallTime = 0.3f;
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

        readonly AttackDefinition _throwA, _slamA, _sprayA, _vapA, _rainA, _tongueA, _leapA, _floodA, _boomA, _teleA;
        AttackDefinition _cur;                 // the attack running now (slam and leap share TickSlam)
        float _fadeT;                          // seconds since Defeated
        float _alpha = 1f;                     // teleport fade
        bool _moveHit, _teleported;            // tongue/boomerang landed once; teleport jumped
        float _moveT, _moveDir;                // time into the attack's active part; its direction
        float[] _rainX = new float[0], _rainLand = new float[0];
        SpriteRenderer _moveSr;                // tongue body (or placeholder bar) or boomerang lid
        SpriteRenderer _tipSr;                 // tongue tip
        readonly List<(DangerZone zone, float left)> _rainMarks = new List<(DangerZone, float)>(); // stay up until the drops land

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
                    else if (a.pattern == AttackPattern.Rain) _rainA = a;
                    else if (a.pattern == AttackPattern.Tongue) _tongueA = a;
                    else if (a.pattern == AttackPattern.Leap) _leapA = a;
                    else if (a.pattern == AttackPattern.Flood) _floodA = a;
                    else if (a.pattern == AttackPattern.Boomerang) _boomA = a;
                    else if (a.pattern == AttackPattern.Teleport) _teleA = a;
                }
            Hp = MaxHp = _def.hp; Armor = MaxArmor = _def.armor;
            _groundY = pos.y;
            InitVisual(string.IsNullOrEmpty(_def.id) ? "Boss" : _def.id, PlaceholderArt.Golem(true, false), Order.Boss);
            _clip = new ClipPlayer(Go);
        }

        /// <summary>True when a hit would land (melee uses it to pick the boss hit-stop).</summary>
        public bool Hittable => Active && !Dead && _s != S.Dying && _s != S.Defeated && _invuln <= 0f && _lift < 8f && _alpha > 0.5f;

        /// <summary>True once the defeated boss has faded out and its visuals are gone.</summary>
        public bool Gone => _s == S.Defeated && Go == null;

        AttackDefinition[] Moves => new[] { _throwA, _slamA, _sprayA, _rainA, _tongueA, _leapA, _floodA, _boomA, _teleA };
        bool Attacking => _s == S.Throw || _s == S.Slam || _s == S.Spray || _s == S.Rain || _s == S.Tongue || _s == S.Leap
                          || _s == S.Flood || _s == S.Boomerang || _s == S.Teleport;
        float Margin => Size.x * 0.5f + 8f;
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
                case S.Slam:
                case S.Leap:
                    _cur = s == S.Slam ? _slamA : _leapA;
                    _t = _cur.telegraph; _shadowX = s == S.Slam ? P.Pos.x : BossMoves.LeapX(Pos.x, L.ArenaPx, Margin);
                    _shadow = Vis.Sprite(L.Root, "SlamShadow", Vis.Pick(_cur.telegraphSprite, PlaceholderArt.Shadow), Order.Telegraph, new Vector2(_shadowX, _groundY)); _shadow.transform.localScale = new Vector3(_cur.radius * 2f / 16f, 1f, 1f);
                    _warn = new DangerZone(L, SlamRect(_shadowX), _cur.telegraph, Mouth + new Vector2(0f, 8f)); break;
                case S.Rain: _cur = _rainA; _t = _cur.telegraph; PickRainLanes(); break;
                case S.Tongue:
                    _cur = _tongueA; _t = _cur.telegraph; _moveT = 0f; _moveHit = false;
                    _facing = _moveDir = P.Pos.x >= Pos.x ? 1f : -1f;
                    _warn = new DangerZone(L, TongueRect(1f), _cur.telegraph, Mouth + new Vector2(0f, 8f)); break;
                case S.Flood:
                    _cur = _floodA; _t = _cur.telegraph;
                    _warn = new DangerZone(L, BossMoves.FloodRect(L.ArenaPx, _groundY, _cur.secondaryHeight), _cur.telegraph, Mouth + new Vector2(0f, 8f)); break;
                case S.Boomerang:
                    _cur = _boomA; _t = _cur.telegraph; _moveT = 0f; _moveHit = false;
                    _facing = _moveDir = P.Pos.x >= Pos.x ? 1f : -1f;
                    _warn = new DangerZone(L, BoomLane, _cur.telegraph, Mouth + new Vector2(0f, 8f)); break;
                case S.Teleport:
                    _cur = _teleA; _t = _cur.telegraph; _teleported = false; _invuln = _cur.telegraph * 2f;
                    L.Burst(PlaceholderArt.Ring(10), Center, 0.4f, new Color(0.8f, 0.6f, 1f)); break;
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
            if (_moveSr != null) Object.Destroy(_moveSr.gameObject); _moveSr = null;
            if (_tipSr != null) Object.Destroy(_tipSr.gameObject); _tipSr = null;
            _warn?.Destroy(); _warn = null;
            foreach (var m in _marks) m.Destroy();
            _marks.Clear();
        }

        public void Tick(float dt)
        {
            if (_s == S.Defeated) { TickFade(dt); return; }
            if (!Active)
            {
                Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
                if (P != null && P.Box.Overlaps(L.ArenaPx)) Active = true;
                if (!Active) return;
                foreach (var a in _def.attacks ?? new AttackDefinition[0]) if (a != null) _cd[a] = a.cooldown * 0.5f;
                foreach (var a in Moves) if (a != null && !_cd.ContainsKey(a)) _cd[a] = a.cooldown * 0.5f;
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
                case S.Slam: case S.Leap: TickSlam(dt); break;
                case S.Rain: TickRain(dt); break;
                case S.Tongue: TickTongue(dt); break;
                case S.Flood: TickFlood(dt); break;
                case S.Boomerang: TickBoomerang(dt); break;
                case S.Teleport: TickTeleport(dt); break;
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
                            if (a.vfxClip != null)
                                Level.FitFx(L.PlayFx(a.vfxClip, Mouth + _sprayDir * a.range * 0.5f, _sprayDir.x < 0f ? ang - 180f : ang, _sprayDir.x < 0f),
                                    a.range, 2f * a.range * Mathf.Tan(a.coneAngle * Mathf.Deg2Rad));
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
                    if (_t <= 0f)
                    {
                        _s = S.Defeated; Dead = true; ClearSessionBar(); RemoveVapour(); L.OpenStairs();
                        foreach (var (z, _) in _rainMarks) z.Destroy();
                        _rainMarks.Clear();
                    }
                    break;
            }

            if (_s != S.Dying && _lift < 8f && _alpha > 0.5f && P != null && Box.Overlaps(P.Box))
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
            foreach (var a in Moves)
                if (a != null && a.UsableInPhase(Phase) && _cd.TryGetValue(a, out float c) && c <= 0f) ready.Add(a);
            if (ready.Count == 0) return;
            var pick = ready[L.Rng.Range(0, ready.Count)]; // "ikisi de hazırsa seeded eşit"
            Enter(StateFor(pick));
        }

        S StateFor(AttackDefinition a) =>
            a == _throwA ? S.Throw : a == _slamA ? S.Slam : a == _sprayA ? S.Spray : a == _rainA ? S.Rain
            : a == _tongueA ? S.Tongue : a == _leapA ? S.Leap : a == _floodA ? S.Flood : a == _boomA ? S.Boomerang : S.Teleport;

        /// <summary>QA only (GameplayDirector "-debugbossattack i"): wakes the boss and starts its attack number i now.</summary>
        public void DebugStartAttack(int index)
        {
            var list = _def.attacks ?? new AttackDefinition[0];
            if (index < 0 || index >= list.Length || list[index] == null || System.Array.IndexOf(Moves, list[index]) < 0) return; // only attacks this boss runs
            if (!Active)
            {
                Active = true;
                foreach (var a in Moves) if (a != null) _cd[a] = a.cooldown;
            }
            Enter(StateFor(list[index]));
        }

        void ClampToArena()
        {
            float half = Size.x * 0.5f;
            float min = L.ArenaPx.xMin + TileWorld.Tile + half, max = L.ArenaPx.xMax - TileWorld.Tile - half;
            if (_vapourOn) { float w = VapourWidth; min += w; max -= w; if (min > max) min = max = L.ArenaPx.center.x; }
            Pos.x = Mathf.Clamp(Pos.x, min, max);
        }

        /// <summary>Slam hurt area = its warning: 2·radius wide, 0.6·radius high on the floor (6b: was a dome the 8 px warning hid).</summary>
        Rect SlamRect(float x) { float r = _cur.radius; return new Rect(x - r, _groundY, r * 2f, r * 0.6f); }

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
            for (int i = _rainMarks.Count - 1; i >= 0; i--)
            {
                var (z, left) = _rainMarks[i];
                z.Tick(dt); left -= dt;
                if (left <= 0f) { z.Destroy(); _rainMarks.RemoveAt(i); } else _rainMarks[i] = (z, left);
            }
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
                float drop = from.y - _groundY;   // lands on the floor mark even if Torun is mid-jump (6b)
                float t = (vy + Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * g * drop))) / g;
                float vx = (tx - from.x) / Mathf.Max(0.2f, t);
                if (a.projectileSpeed > 0f) vx = Mathf.Clamp(vx, -a.projectileSpeed, a.projectileSpeed);
                var pr = new Projectile { Kind = ProjKind.Vinegar, Pos = from, Vel = new Vector2(vx, vy), Damage = a.damage, Cause = a.deathCause, Radius = a.projectileSprite != null ? 5f : 3f, Life = 5f, Gravity = true, Attack = a };
                pr.Sr = Vis.Sprite(L.Root, "Vinegar", Vis.Pick(a.projectileSprite, PlaceholderArt.VinegarBall), Order.Telegraph, pr.Pos);
                if (a.projectileSprite != null) { Vis.FitHeight(pr.Sr, 10f); pr.SpriteOffset = Vis.CentreOffset(pr.Sr, 10f); }
                pr.HitFx = a.vfxClip;
                L.Projectiles.Add(pr);
            }
        }

        /// <summary>Kavanoz Ezme: rises, shadow tracks Torun's x (locked for telegraphLock), lands: radius damage + two ground waves.</summary>
        void TickSlam(float dt)
        {
            var a = _cur;
            _t -= dt;
            _lift = Mathf.MoveTowards(_lift, slamLift, slamLift / Mathf.Max(0.05f, a.telegraph * 0.3f) * dt);
            if (_s == S.Slam && _t > a.telegraphLock) _shadowX = Mathf.Clamp(P.Pos.x, L.ArenaPx.xMin + 16f + Size.x * 0.5f, L.ArenaPx.xMax - 16f - Size.x * 0.5f);
            if (_shadow != null)
            {
                _shadow.transform.position = Vis.ToWorld(new Vector2(_shadowX, _groundY));
                _warn?.SetRect(SlamRect(_shadowX));
                _shadow.color = _t <= a.telegraphLock ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(1f, 1f, 1f, 0.8f);
            }
            Pos.x = Mathf.MoveTowards(Pos.x, _shadowX, (_s == S.Leap ? Mathf.Abs(_shadowX - Pos.x) / Mathf.Max(0.05f, _t) : 400f) * dt);
            if (_t > 0f) return;
            Pos.x = _shadowX; _lift = 0f;
            var c = new Vector2(_shadowX, _groundY);
            DangerZone.Flash(L, SlamRect(_shadowX));
            if (a.vfxClip != null) Level.FitFx(L.PlayFx(a.vfxClip, c), a.radius * 2f, a.radius * 0.6f);
            else L.Burst(PlaceholderArt.Ring(Mathf.RoundToInt(a.radius)), c, 0.3f, new Color(1f, 0.85f, 0.5f));
            L.Feedback(0f, _d.Tuning.shakeSlamPx, _d.Tuning.shakeSlamDur); // slam landing shake, no hit-stop (design/gdd/dynamic-flow.md §3.4)
            if (SlamRect(_shadowX).Overlaps(P.Box)) P.Hurt(a.damage, a.deathCause, c, new Vector2(220f, -160f), true);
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

        // ---------------- signature attacks (todo-playtest-2026-12-05 6e) ----------------

        float CeilingY => L.ArenaPx.yMax - TileWorld.Tile;

        /// <summary>Top of the first solid surface under the ceiling at <paramref name="x"/> (where a dropped object lands).</summary>
        float LandY(float x) => BossMoves.LandY(L.Map, x, CeilingY, L.ArenaPx.yMin, _groundY);

        void PickRainLanes()
        {
            var a = _rainA; float w = a.radius * 2f;
            _rainX = BossMoves.RainLanes(P.Pos.x, Mathf.Max(1, a.projectileCount), w, L.ArenaPx.xMin + TileWorld.Tile, L.ArenaPx.xMax - TileWorld.Tile, L.Rng);
            _rainLand = new float[_rainX.Length];
            for (int i = 0; i < _rainX.Length; i++)
            {
                _rainLand[i] = LandY(_rainX[i]);
                _rainMarks.Add((new DangerZone(L, BossMoves.RainRect(_rainX[i], w, _rainLand[i], CeilingY), a.telegraph + rainFallTime, i == 0 ? Mouth + new Vector2(0f, 8f) : (Vector2?)null), a.telegraph + rainFallTime));
            }
        }

        /// <summary>Damga/Yastık Yağmuru: after the warning, one object per lane falls from the ceiling and lands in rainFallTime s.</summary>
        void TickRain(float dt)
        {
            Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
            _t -= dt;
            if (_t > 0f) return;
            var a = _rainA; float r = a.radius, g = _d.Tuning.gravity;
            for (int i = 0; i < _rainX.Length; i++)
            {
                var from = new Vector2(_rainX[i], CeilingY - r);
                float h = Mathf.Max(8f, from.y - _rainLand[i]), ft = Mathf.Max(0.05f, rainFallTime);
                float vy = -(h / ft - 0.5f * g * ft);                        // lands after rainFallTime s with gravity
                var pr = new Projectile { Kind = ProjKind.Vinegar, Pos = from, Vel = new Vector2(0f, Mathf.Min(0f, vy)), Damage = a.damage, Cause = a.deathCause, Radius = r, Life = 3f, Gravity = true, Attack = a };
                pr.Sr = Vis.Sprite(L.Root, "Rain", Vis.Pick(a.projectileSprite, PlaceholderArt.Box("rain_" + (int)r, (int)(r * 2f), (int)(r * 2f), new Color(0.75f, 0.2f, 0.2f), new Color(0.3f, 0.08f, 0.08f), new Vector2(0.5f, 0.5f))), Order.Telegraph, pr.Pos);
                if (a.projectileSprite != null) { Vis.FitHeight(pr.Sr, r * 2f); pr.SpriteOffset = Vis.CentreOffset(pr.Sr, r * 2f); }
                pr.HitFx = a.vfxClip;
                L.Projectiles.Add(pr);
            }
            _cd[a] = a.cooldown * CdMult;
            Enter(S.Walk);   // the lane warnings stay up until the objects land (_rainMarks)
        }

        /// <summary>Tongue band at <paramref name="reach"/> (0..1) of full length, from the boss's front edge.</summary>
        Rect TongueRect(float reach) =>
            BossMoves.TongueRect(Pos.x + _moveDir * Size.x * 0.5f, _moveDir, _tongueA.range * reach, _groundY, _tongueA.radius, _tongueA.secondaryHeight);

        /// <summary>Uzun Dil: low band across the room; touching it hurts and yanks Torun towards the frog. Jump or stand on a lily pad.</summary>
        void TickTongue(float dt)
        {
            var a = _tongueA;
            Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
            if (_t > 0f) { _t -= dt; if (_t <= 0f) { _warn?.Destroy(); _warn = null; L.Feedback(0f, 1f, 0.1f); } return; }
            float outTime = a.range / Mathf.Max(1f, a.projectileSpeed);
            _moveT += dt;
            float reach = BossMoves.TongueReach(_moveT, outTime, tongueHold);
            var r = TongueRect(reach);
            DrawTongue(a, r);
            if (!_moveHit && reach > 0f && r.Overlaps(P.Box))
            {
                _moveHit = true;
                P.Hurt(a.damage, a.deathCause, P.Center + new Vector2(_moveDir * 20f, 0f), new Vector2(a.secondarySpeed, -60f), false); // knock from beyond Torun: pulled in
            }
            if (_moveT >= outTime * 2f + tongueHold) { _cd[a] = a.cooldown * CdMult; Enter(S.Walk); }
        }

        /// <summary>
        /// Tongue art over exactly the hurt band <paramref name="r"/>: the body sprite stretched from the mouth, the tip
        /// sprite (as tall as the band) at the far end, both flipped for a left lick. Pink bar when the art is missing.
        /// </summary>
        void DrawTongue(AttackDefinition a, Rect r)
        {
            if (a.bodySprite == null || a.projectileSprite == null)
            {
                if (_moveSr == null) _moveSr = Vis.Sprite(L.Root, "Tongue", PlaceholderArt.Box("tongue", 8, 6, new Color(0.95f, 0.45f, 0.55f), new Color(0.55f, 0.15f, 0.25f), Vector2.zero), Order.Telegraph, r.position);
                _moveSr.transform.position = Vis.ToWorld(r.position);
                _moveSr.transform.localScale = new Vector3(Mathf.Max(0.01f, r.width / 8f), r.height / 6f, 1f);
                return;
            }
            if (_moveSr == null) _moveSr = Vis.Sprite(L.Root, "TongueBody", a.bodySprite, Order.Telegraph, r.center);
            if (_tipSr == null) _tipSr = Vis.Sprite(L.Root, "TongueTip", a.projectileSprite, Order.Telegraph, r.center);
            Vis.FitHeight(_tipSr, r.height);
            float tipW = r.height * a.projectileSprite.rect.width / a.projectileSprite.rect.height;
            tipW = Mathf.Min(tipW, r.width);
            float tipX = _moveDir >= 0f ? r.xMax - tipW * 0.5f : r.xMin + tipW * 0.5f;
            _tipSr.flipX = _moveDir < 0f;
            _tipSr.transform.position = Vis.ToWorld(new Vector2(tipX, r.center.y) + Vis.CentreOffset(_tipSr, r.height));
            float bodyW = Mathf.Max(0f, r.width - tipW);
            float bodyX = _moveDir >= 0f ? r.xMin + bodyW * 0.5f : r.xMax - bodyW * 0.5f;
            var bs = a.bodySprite.bounds.size;   // world units
            _moveSr.enabled = bodyW > 0.5f;
            _moveSr.transform.localScale = new Vector3(Mathf.Max(0.001f, bodyW / TileWorld.Tile / bs.x), r.height / TileWorld.Tile / bs.y, 1f);
            _moveSr.transform.position = Vis.ToWorld(new Vector2(bodyX, r.center.y));
        }

        /// <summary>Çorba Taşması: after the warning the floor becomes the flood hazard for hazardLifetime s; counters stay dry.</summary>
        void TickFlood(float dt)
        {
            Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
            _t -= dt;
            if (_t > 0f) return;
            var a = _floodA;
            var rect = BossMoves.FloodRect(L.ArenaPx, _groundY, a.secondaryHeight);
            if (a.hazardSpawn != null)
            {
                var z = L.SpawnZone(a.hazardSpawn, new Vector2(rect.center.x, rect.yMin), rect.width, a.hazardLifetime > 0f ? a.hazardLifetime : 4f);
                z.Rect = rect;
                if (a.hazardSpawn.sprite == null)   // boiling soup exactly as big as the hurt area
                    z.Sr.sprite = PlaceholderArt.Box("flood" + (int)rect.width + "x" + (int)rect.height, (int)rect.width, (int)rect.height, new Color(0.95f, 0.55f, 0.2f, 0.8f), new Color(0.7f, 0.3f, 0.1f, 0.9f), new Vector2(0.5f, 0f));
            }
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, (i + 0.5f) / 6f), rect.yMin);
                if (a.vfxClip != null) L.PlayFx(a.vfxClip, at); else L.Burst(PlaceholderArt.Ring(5), at, 0.4f, new Color(1f, 0.7f, 0.3f));
            }
            L.Feedback(0f, 1.5f, 0.2f);
            _cd[a] = a.cooldown * CdMult; Enter(S.Walk);
        }

        Rect BoomLane => BossMoves.BoomerangLane(Pos.x, _moveDir, _boomA.range, _groundY, _boomA.radius, _boomA.secondaryHeight);

        /// <summary>Kapak Bumerangı: the lid flies out along its lane and back (through walls); hits once. Duck under it or jump it.</summary>
        void TickBoomerang(float dt)
        {
            var a = _boomA;
            Vel.x = 0f; Fall(dt, _d.Tuning.gravity, 1f, _d.Tuning.maxFall);
            if (_t > 0f) { _t -= dt; if (_t <= 0f) { _warn?.Destroy(); _warn = null; } return; }
            float dur = 2f * a.range / Mathf.Max(1f, a.projectileSpeed);
            _moveT += dt;
            float half = a.secondaryHeight * 0.5f;
            var at = new Vector2(Pos.x + _moveDir * BossMoves.BoomerangOffset(_moveT, a.range, dur), _groundY + a.radius + half);
            if (_moveSr == null)
            {
                _moveSr = Vis.Sprite(L.Root, "Lid", Vis.Pick(a.projectileSprite, PlaceholderArt.Circle("lid", Mathf.RoundToInt(half), new Color(0.6f, 0.62f, 0.68f), false)), Order.Telegraph, at);
                if (a.projectileSprite != null) { Vis.FitHeight(_moveSr, a.secondaryHeight); _moveSr.flipX = _moveDir < 0f; }
            }
            _moveSr.transform.position = Vis.ToWorld(at + (a.projectileSprite != null ? Vis.CentreOffset(_moveSr, a.secondaryHeight) : Vector2.zero));
            if (a.projectileSprite == null) _moveSr.transform.rotation = Quaternion.Euler(0f, 0f, -_moveDir * _moveT * 900f);
            if (!_moveHit && Level.CircleBox(at, half, P.Box)) { _moveHit = true; P.Hurt(a.damage, a.deathCause, at, new Vector2(140f, -100f), false); }
            if (_moveT >= dur) { _cd[a] = a.cooldown * CdMult; Enter(S.Walk); }
        }

        /// <summary>Işınlanma: fades out (telegraph s), jumps to the arena side away from Torun, fades back in.</summary>
        void TickTeleport(float dt)
        {
            var a = _teleA;
            Vel.x = 0f;
            _t -= dt;
            float fade = Mathf.Max(0.05f, a.telegraph);
            if (!_teleported)
            {
                _alpha = Mathf.Clamp01(_t / fade);
                if (_t > 0f) return;
                _teleported = true; _t = fade;
                Pos = new Vector2(BossMoves.TeleportX(P.Pos.x, L.ArenaPx, Margin), _groundY);
                _facing = P.Pos.x >= Pos.x ? 1f : -1f;
                L.Burst(PlaceholderArt.Ring(10), Center, 0.4f, new Color(0.8f, 0.6f, 1f));
                return;
            }
            _alpha = 1f - Mathf.Clamp01(_t / fade);
            if (_t > 0f) return;
            _alpha = 1f; _cd[a] = a.cooldown * CdMult; Enter(S.Walk);
        }

        /// <summary>6d: after death the boss fades out over defeatFadeSeconds, then its visuals go (dust where it stood).</summary>
        void TickFade(float dt)
        {
            if (Go == null) return;
            _fadeT += dt;
            if (BossMoves.FadeAlpha(_fadeT, _def.defeatFadeSeconds) > 0f) return;
            for (int i = 0; i < 4; i++)
            {
                var fx = L.Burst(PlaceholderArt.Dust, Pos + new Vector2((i - 1.5f) * Size.x * 0.25f, 2f), 0.5f, new Color(0.85f, 0.8f, 0.75f, 0.7f));
                fx.Velocity = new Vector2((i - 1.5f) * 16f, 14f);
            }
            Destroy();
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
                L.PlayFx(_vapA.vfxClip, new Vector2(Mathf.Max(ar.xMin + inner, ar.xMin + inner + w - 28f), y));   // puff drawn inside the wall, not over the safe floor (6b)
                L.PlayFx(_vapA.vfxClip, new Vector2(Mathf.Min(ar.xMax - inner, ar.xMax - inner - w + 28f), y), flipX: true);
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
            var a = _s == S.Throw ? _throwA : _s == S.Spray ? _sprayA : Attacking ? _cur : null;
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
                : Attacking && _s != S.Teleport && _def.attackClip != null ? _def.attackClip : Armor > 0f ? _def.armoredClip : _def.brokenClip;
            if (!_clip.Play(clip, L.GameDt) && Sr != null) Sr.sprite = PlaceholderArt.Golem(Armor > 0f, lidOpen);
            SyncAttackOverlay();
            if (Sr == null) return;
            Color c = _def.tint;
            // Every attack wind-up blinks the boss red (same warning language as the red floor patch).
            if (Attacking && _t > 0f && _s != S.Teleport) c = Color.Lerp(_def.tint, new Color(1f, 0.4f, 0.35f), Mathf.PingPong(L.Time * 6f, 1f));
            if (_s == S.Throw) Go.transform.rotation = Quaternion.Euler(0f, 0f, -_facing * 8f); // arm raised telegraph
            else if (_s == S.Spray) Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 60f) * 3f); // lid shakes
            else if (_s == S.Stagger) Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(L.Time * 12f) * 6f);
            else Go.transform.rotation = Quaternion.identity;
            if (_invuln > 0f) c.a = 0.6f;
            if (_s == S.Dying || _s == S.Defeated) c = new Color(0.6f, 0.7f, 0.5f, 0.8f * BossMoves.FadeAlpha(_fadeT, _def.defeatFadeSeconds));
            c.a *= _alpha;
            Sr.color = c;
            Sr.sortingOrder = Attacking ? Order.Telegraph - 1 : Order.Boss;
        }
    }
}

using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Small enemy base (design §7.2). Every number comes from the <see cref="EnemyDefinition"/> and its named
    /// <see cref="StateTiming"/>s; the design value is only a fallback when a state is missing.
    /// </summary>
    public abstract class Enemy : Body
    {
        public EnemyDefinition Def;
        public float Hp, MaxHp;
        protected float Facing = 1f, Stun, PullTime;
        protected Vector2 Home;
        readonly ClipPlayer _clip;
        SpriteRenderer _barBack, _bar;
        protected float Flash;
        /// <summary>True when a data clip drove the sprite this frame (placeholder sprite swaps must then stay off).</summary>
        protected bool ClipActive;
        /// <summary>The red floor patch shown during this enemy's wind-up (see <see cref="DangerZone"/>); null when idle.</summary>
        protected DangerZone Warn;
        protected void ShowWarn(Rect px, float duration) { Warn?.Destroy(); Warn = new DangerZone(L, px, duration, Pos + new Vector2(0f, Size.y + 6f)); }
        protected void ClearWarn() { Warn?.Destroy(); Warn = null; }

        protected Enemy(Level l, EnemyDefinition def, Vector2 pos, Sprite placeholder, int order = Order.Enemy)
        {
            L = l; Def = def; Pos = pos; Home = pos; Size = def.size; Hp = MaxHp = def.hp;
            InitVisual(def.id, placeholder, order);
            _clip = new ClipPlayer(Go);
            if (l.Has(HeirloomBehaviour.WideLight)) // Parlayan Gözler: enemy hp bars visible
            {
                _barBack = Vis.Sprite(l.Root, "HpBack", PlaceholderArt.White, Order.Telegraph, pos); _barBack.color = new Color(0f, 0f, 0f, 0.7f);
                _bar = Vis.Sprite(l.Root, "Hp", PlaceholderArt.White, Order.Telegraph + 1, pos); _bar.color = new Color(0.9f, 0.2f, 0.2f);
            }
        }

        /// <summary>Builds the behaviour matching the definition id; unknown ids follow like a jam blob.</summary>
        public static Enemy Create(Level l, EnemyDefinition def, Vector2 pos)
        {
            switch (def.behaviour)
            {
                case EnemyBehaviour.Bomber: return new PickleBomber(l, def, pos);
                case EnemyBehaviour.Dasher: return new PotionRat(l, def, pos);
                case EnemyBehaviour.Hopper: return new JamSlime(l, def, pos);
                case EnemyBehaviour.Follower: return new JamBlob(l, def, pos);
                case EnemyBehaviour.Flyer: return new Flyer(l, def, pos);
                case EnemyBehaviour.Walker: return new Walker(l, def, pos);
                case EnemyBehaviour.Shooter: return new Shooter(l, def, pos);
            }
            switch (def.id)
            {
                case "pickle_bomber": return new PickleBomber(l, def, pos);
                case "potion_rat": return new PotionRat(l, def, pos);
                case "jam_slime": return new JamSlime(l, def, pos);
                default: return new JamBlob(l, def, pos);
            }
        }

        protected float Gravity => L.Data.Tuning.gravity;
        public virtual bool Hittable => !Dead;

        /// <summary>Sight box (design §7.2), ×enemySightMult with Parlayan Gözler.</summary>
        protected bool SeesPlayer()
        {
            var p = L.Player; if (p == null || p.Dead) return false;
            float m = L.Has(HeirloomBehaviour.EnemiesAlert) ? L.P(HeirloomBehaviour.EnemiesAlert).enemySightMult : 1f;
            var d = p.Center - Center;
            return Mathf.Abs(d.x) <= Def.sightX * m && Mathf.Abs(d.y) <= Def.sightY * m;
        }

        protected float DirToPlayer => L.Player.Pos.x >= Pos.x ? 1f : -1f;

        /// <summary>Touch damage with the definition's knockback. Returns true if it landed.</summary>
        protected bool ContactDamage(float mult = 1f)
        {
            var p = L.Player;
            if (p == null || p.Dead || !Box.Overlaps(p.Box)) return false;
            return p.Hurt(Def.damage * mult, Def.deathCause, Center, Def.knockback, false);
        }

        public virtual void Hurt(Hit h)
        {
            if (!Hittable) return;
            Hp -= h.Damage; Flash = 0.1f;
            if (h.Kind != HitKind.Bolt) L.HitSpark(Center - h.Dir.normalized * Size.x * 0.35f, h.Dir);
            if (h.Knock > 0f) { Vel.x = Mathf.Sign(h.Dir.x == 0f ? DirToPlayer * -1f : h.Dir.x) * h.Knock; Vel.y = h.Knock * 0.4f; Stun = 0.2f; }
            if (Hp <= 0f) { Die(); if (h.FromPlayer) CreditKill(); }
        }

        /// <summary>A4 kill momentum + kill hit-stop/shake for a lethal player hit (design/gdd/dynamic-flow.md §3.4, §3.5).</summary>
        protected void CreditKill()
        {
            var p = L.Player;
            if (p == null || p.Dead) return;
            p.OnKill();
            var t = L.Data.Tuning;
            L.Feedback(t.hitStopKill, t.shakeKillPx, t.shakeKillDur);
        }

        /// <summary>Yapışkan Dil pulls a small enemy towards Torun.</summary>
        public void PullTowards(Vector2 target, float speed) { if (Dead) return; PullTime = 0.25f; Vel = (target - Center).normalized * speed; }

        protected virtual void Die()
        {
            Dead = true;
            var od = Def.onDeath;
            if (od != null)
            {
                if (od.hazard != null) L.SpawnZone(od.hazard, Pos, od.hazardSize > 0f ? od.hazardSize : od.hazard.size.x, od.hazardLifetime > 0f ? od.hazardLifetime : od.hazard.lifetime);
                if (od.spawnEnemy != null)
                    for (int i = 0; i < od.spawnCount; i++)
                    {
                        var e = Create(L, od.spawnEnemy, Pos);
                        e.Vel = new Vector2((i % 2 == 0 ? -1f : 1f) * od.spawnLaunchSpeed, 120f); e.Stun = 0.4f;
                        L.AddEnemy(e);
                    }
                if (od.dropsOrbs) L.DropOrbs(Center);
            }
            L.EnemyDeath(Sr != null ? Sr.sprite : null, Def.deathClip, Pos, Size, Facing, Def.visualScale, Def.tint);
            if (Def.deathFxClip != null) L.PlayFx(Def.deathFxClip, Pos, flipX: Facing < 0f);
        }

        public void Tick(float dt)
        {
            Flash -= dt;
            if (PullTime > 0f) { PullTime -= dt; Move(Vel * dt); if (L.Player != null && Box.Overlaps(L.Player.Box)) PullTime = 0f; }
            else if (Stun > 0f)
            {
                Stun -= dt;
                Vel.x = Mathf.MoveTowards(Vel.x, 0f, 400f * dt);
                Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
                OnStunnedTick(dt);
            }
            else Think(dt);
        }

        protected virtual void OnStunnedTick(float dt) { }
        protected abstract void Think(float dt);
        protected virtual AnimationClip CurrentClip => Mathf.Abs(Vel.x) > 1f ? Def.moveClip : Def.idleClip;

        public override void Sync()
        {
            if (Go == null) return;
            base.Sync();
            Go.transform.localScale = new Vector3(Facing * Def.visualScale, Def.visualScale, 1f);
            if (Sr != null) Sr.color = Flash > 0f ? new Color(1f, 0.6f, 0.6f) : Def.tint;
            ClipActive = _clip.Play(Flash > 0f && Def.hurtClip != null ? Def.hurtClip : CurrentClip, L.GameDt); // frozen during hit-stop (engine notes REQUIRED 3)
            if (_bar != null)
            {
                var top = Pos + new Vector2(0f, Size.y + 3f);
                _barBack.transform.position = Vis.ToWorld(top); _barBack.transform.localScale = new Vector3(12f, 2f, 1f);
                float f = Mathf.Clamp01(Hp / MaxHp);
                _bar.transform.position = Vis.ToWorld(top + new Vector2(-6f + 6f * f, 0f)); _bar.transform.localScale = new Vector3(12f * f, 2f, 1f);
            }
        }

        public override void Destroy()
        {
            base.Destroy();
            ClearWarn();
            if (_bar != null) Object.Destroy(_bar.gameObject);
            if (_barBack != null) Object.Destroy(_barBack.gameObject);
        }

        /// <summary>Walks at <paramref name="speed"/> in Facing, turning at walls and ledges. Returns false if it turned.</summary>
        protected bool Walk(float dt, float speed)
        {
            bool turned = false;
            if (Grounded && (WallAhead(Facing) || LedgeAhead(Facing))) { Facing = -Facing; turned = true; }
            Vel.x = Facing * speed;
            Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            return !turned;
        }
    }

    /// <summary>
    /// Patlayan Turşu (design §7.2). Transitions: Patrol --sees--> Chase --dist ≤ Chase.range--> Fuse --Fuse.duration--> Explode.
    /// Chase --lost sight--> Patrol. Fuse --melee--> Launched --lands--> Explode. Fuse --lethal non-melee--> Explode.
    /// Killed before Fuse: no explosion, onDeath puddle only.
    /// </summary>
    public sealed class PickleBomber : Enemy
    {
        enum S { Patrol, Chase, Fuse, Launched, Exploded }
        S _s = S.Patrol; float _t; float _airTime;

        public PickleBomber(Level l, EnemyDefinition d, Vector2 p) : base(l, d, p, PlaceholderArt.Pickle) { }

        public override bool Hittable => !Dead && _s != S.Exploded;
        protected override AnimationClip CurrentClip => _s == S.Fuse ? Def.windupClip : _s == S.Exploded ? Def.deathClip : base.CurrentClip;

        public override void Hurt(Hit h)
        {
            if (!Hittable) return;
            if (_s == S.Fuse || _s == S.Launched)
            {
                if (h.Kind != HitKind.Bolt) L.HitSpark(Center - h.Dir.normalized * Size.x * 0.35f, h.Dir);
                if (h.Kind == HitKind.Melee) // "Fuse'da Ters C yerse geri savrulur ve indiği yerde patlar"
                {
                    _s = S.Launched; _airTime = 0f; ClearWarn();
                    Vel = new Vector2(Mathf.Sign(h.Dir.x == 0f ? 1f : h.Dir.x) * h.Knock, h.Knock * 0.8f);
                    Move(new Vector2(0f, 2f)); Grounded = false;
                    return;
                }
                Hp -= h.Damage; Flash = 0.1f;
                if (Hp <= 0f) { Explode(); if (h.FromPlayer) CreditKill(); }
                return;
            }
            base.Hurt(h);
        }

        protected override void Think(float dt)
        {
            float patrolR = GameplayData.Rng(Def, "Patrol", 48f);
            switch (_s)
            {
                case S.Patrol:
                    if (Pos.x > Home.x + patrolR) Facing = -1f; else if (Pos.x < Home.x - patrolR) Facing = 1f;
                    Walk(dt, GameplayData.Spd(Def, "Patrol", Def.patrolSpeed));
                    if (SeesPlayer()) _s = S.Chase;
                    break;
                case S.Chase:
                    Facing = DirToPlayer;
                    if (!SeesPlayer()) { _s = S.Patrol; Home = Pos; break; }
                    bool blocked = Grounded && LedgeAhead(Facing);
                    Vel.x = blocked ? 0f : Facing * GameplayData.Spd(Def, "Chase", Def.chaseSpeed);
                    Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
                    if (Vector2.Distance(Center, L.Player.Center) <= GameplayData.Rng(Def, "Chase", 28f)) { _s = S.Fuse; _t = GameplayData.Dur(Def, "Fuse", 0.6f); float r = GameplayData.Rng(Def, "Explode", 40f); ShowWarn(new Rect(Center.x - r, Pos.y, r * 2f, r * 0.7f), _t); }
                    break;
                case S.Fuse:
                    Vel.x = 0f; Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
                    _t -= dt; Warn?.Tick(dt);
                    if (_t <= 0f) Explode();
                    break;
                case S.Launched: TickLaunched(dt); break;
                case S.Exploded:
                    _t -= dt;
                    if (_t <= 0f)
                    {
                        Dead = true; var od = Def.onDeath;
                        if (od != null && od.hazard != null) L.SpawnZone(od.hazard, Pos, od.hazardSize > 0f ? od.hazardSize : 48f, od.hazardLifetime > 0f ? od.hazardLifetime : 6f);
                    }
                    break;
            }
        }

        protected override void OnStunnedTick(float dt) { if (_s == S.Launched) TickLaunched(0f); }

        void TickLaunched(float dt)
        {
            _airTime += dt;
            if (dt > 0f) Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            if (Grounded && _airTime > 0.05f) Explode();
        }

        void Explode()
        {
            if (_s == S.Exploded) return;
            if (Warn != null) { DangerZone.Flash(L, Warn.Rect); ClearWarn(); }
            _s = S.Exploded; _t = GameplayData.Dur(Def, "Explode", 1.0f);
            L.Explosion(Center, GameplayData.Rng(Def, "Explode", 40f), Def.damage, Def.deathCause, Def.knockback, this);
            if (Sr != null) Sr.enabled = Def.deathClip != null; // the explode clip plays in place; placeholder just vanishes
        }

        public override void Sync()
        {
            base.Sync();
            if (Go == null) return;
            if (_s == S.Fuse)
            {
                // Telegraph: swell and blink 3 times over the fuse.
                float fuse = GameplayData.Dur(Def, "Fuse", 0.6f), k = 1f - _t / fuse;
                Go.transform.localScale = new Vector3(Facing * (1f + 0.3f * k), 1f + 0.3f * k, 1f);
                if (Sr != null) Sr.color = Mathf.Repeat(k * 3f, 1f) < 0.5f ? Color.white : new Color(1f, 0.35f, 0.25f);
                Sr.sortingOrder = Order.Telegraph;
            }
            else if (Sr != null && Flash <= 0f) { Sr.color = Def.tint; Sr.sortingOrder = Order.Enemy; }
        }
    }

    /// <summary>
    /// İksirli Fare (design §7.2). Scurry (seeded direction every Scurry.duration..durationMax) --sees--> Windup --> Dash
    /// --touch--> bite + micro effect --> Retreat --> Cooldown --> Windup (or Scurry if lost; never with Parlayan Gözler).
    /// Dash without contact --> Cooldown.
    /// </summary>
    public sealed class PotionRat : Enemy
    {
        enum S { Scurry, Windup, Dash, Retreat, Cooldown }
        S _s = S.Scurry; float _t; bool _aggro;
        SpriteRenderer _bang;

        public PotionRat(Level l, EnemyDefinition d, Vector2 p) : base(l, d, p, PlaceholderArt.Rat) { _t = 0f; }

        protected override AnimationClip CurrentClip => _s == S.Windup ? Def.windupClip : _s == S.Dash ? Def.attackClip : base.CurrentClip;

        void Enter(S s)
        {
            _s = s;
            if (s != S.Windup) ClearWarn();
            switch (s)
            {
                case S.Scurry: _t = L.Rng.Range(GameplayData.Dur(Def, "Scurry", 0.8f), GameplayData.DurMax(Def, "Scurry", 1.6f)); Facing = L.Rng.Chance(0.5) ? 1f : -1f; break;
                case S.Windup:
                    _t = GameplayData.Dur(Def, "Windup", 0.25f); Facing = DirToPlayer;
                    float len = GameplayData.Spd(Def, "Dash", 260f) * GameplayData.Dur(Def, "Dash", 0.35f);
                    ShowWarn(new Rect(Facing > 0f ? Pos.x : Pos.x - len, Pos.y, len, Size.y + 2f), _t);
                    break;
                case S.Dash: _t = GameplayData.Dur(Def, "Dash", 0.35f); break;
                case S.Retreat: _t = GameplayData.Dur(Def, "Retreat", 0.8f); break;
                case S.Cooldown: _t = GameplayData.Dur(Def, "Cooldown", 1.2f); break;
            }
        }

        protected override void Think(float dt)
        {
            _t -= dt;
            float maxFall = L.Data.Tuning.maxFall;
            switch (_s)
            {
                case S.Scurry:
                    Walk(dt, GameplayData.Spd(Def, "Scurry", Def.patrolSpeed));
                    if (SeesPlayer()) { _aggro = true; Enter(S.Windup); }
                    else if (_t <= 0f) Enter(S.Scurry);
                    break;
                case S.Windup:
                    Vel.x = 0f; Fall(dt, Gravity, 1f, maxFall); Warn?.Tick(dt);
                    if (_t <= 0f) { if (Warn != null) DangerZone.Flash(L, Warn.Rect); Enter(S.Dash); L.PlayFx(Def.attackFxClip, Pos, flipX: Facing < 0f); }
                    break;
                case S.Dash:
                    Vel.x = Facing * GameplayData.Spd(Def, "Dash", 260f);
                    Fall(dt, Gravity, 1f, maxFall);
                    if (ContactDamage())
                    {
                        var fx = Def.microEffects;
                        if (fx != null && fx.Length > 0) L.Player.ApplyMicro(fx[L.Rng.Range(0, fx.Length)]); // seeded, equal odds
                        Enter(S.Retreat); Facing = -Facing;
                    }
                    else if (_t <= 0f || WallLeft || WallRight) Enter(S.Cooldown);
                    break;
                case S.Retreat:
                    Vel.x = Facing * GameplayData.Spd(Def, "Retreat", 120f);
                    if (Grounded && LedgeAhead(Facing)) Vel.x = 0f;
                    Fall(dt, Gravity, 1f, maxFall);
                    if (_t <= 0f) Enter(S.Cooldown);
                    break;
                case S.Cooldown:
                    Vel.x = 0f; Fall(dt, Gravity, 1f, maxFall);
                    if (_t <= 0f)
                    {
                        bool alert = L.Has(HeirloomBehaviour.EnemiesAlert) && _aggro; // "fareler hiç boşta kalmaz"
                        if (SeesPlayer() || alert) Enter(S.Windup); else { _aggro = false; Enter(S.Scurry); }
                    }
                    break;
            }
        }

        public override void Sync()
        {
            base.Sync();
            if (Go == null) return;
            bool wind = _s == S.Windup && !Dead;
            if (Sr != null && !ClipActive) Sr.sprite = wind ? PlaceholderArt.RatTail : PlaceholderArt.Rat;
            if (wind && _bang == null) _bang = Vis.Sprite(L.Root, "Bang", Vis.Pick(Def.telegraphSprite, PlaceholderArt.Bang), Order.Telegraph, Pos);
            if (!wind && _bang != null) { Object.Destroy(_bang.gameObject); _bang = null; }
            if (_bang != null) _bang.transform.position = Vis.ToWorld(Pos + new Vector2(0f, Size.y + 4f));
        }

        public override void Destroy() { base.Destroy(); if (_bang != null) Object.Destroy(_bang.gameObject); }
    }

    /// <summary>
    /// Reçel Balçığı (design §7.2). Idle --sees--> Hop every Hop.duration s: Hop.range px towards Torun, Hop.speed px high.
    /// Contact damage always. Death: onDeath spawns blobs + sticky floor.
    /// </summary>
    public sealed class JamSlime : Enemy
    {
        float _hopTimer; bool _active;
        public JamSlime(Level l, EnemyDefinition d, Vector2 p) : base(l, d, p, PlaceholderArt.Slime) { }
        protected override AnimationClip CurrentClip => !Grounded ? Def.attackClip : _active && _hopTimer < 0.25f ? Def.windupClip : Def.idleClip;

        protected override void Think(float dt)
        {
            if (!_active && SeesPlayer()) { _active = true; _hopTimer = GameplayData.Dur(Def, "Hop", 1.6f); }
            if (Grounded) Vel.x = 0f;
            if (_active && Grounded)
            {
                _hopTimer -= dt;
                if (_hopTimer <= 0f)
                {
                    _hopTimer = GameplayData.Dur(Def, "Hop", 1.6f);
                    float h = GameplayData.Spd(Def, "Hop", 30f), dist = GameplayData.Rng(Def, "Hop", 60f);
                    float vy = Mathf.Sqrt(2f * Gravity * h), flight = 2f * vy / Gravity;
                    Facing = DirToPlayer; Vel = new Vector2(Facing * dist / flight, vy);
                }
            }
            Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            ContactDamage();
        }

        public override void Sync()
        {
            base.Sync();
            if (Go == null) return;
            float squash = _active && Grounded && _hopTimer < 0.25f ? 0.8f : 1f; // hop telegraph
            float vs = Def.visualScale;
            Go.transform.localScale = new Vector3(Facing * (2f - squash) * vs, squash * vs, 1f);
            if (Sr != null && Flash <= 0f) Sr.color = Def.tint;
        }
    }

    /// <summary>Reçel Parçası (design §7.2): follows Torun at Follow.speed when seen; touch damage; does not split.</summary>
    public sealed class JamBlob : Enemy
    {
        public JamBlob(Level l, EnemyDefinition d, Vector2 p) : base(l, d, p, PlaceholderArt.Blob) { }
        protected override void Think(float dt)
        {
            if (SeesPlayer())
            {
                Facing = DirToPlayer;
                Vel.x = Grounded && LedgeAhead(Facing) ? 0f : Facing * GameplayData.Spd(Def, "Follow", Def.chaseSpeed);
            }
            else Vel.x = 0f;
            Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            ContactDamage();
        }

        public override void Sync()
        {
            base.Sync();
            if (Go != null) Go.transform.localScale = new Vector3(Facing * Def.visualScale, Def.visualScale, 1f);
            if (Sr != null && Flash <= 0f) Sr.color = Def.tint;
        }
    }

    /// <summary>
    /// Flying enemy (Uçan Dosya, Uçan Oklava, Uçan Yastık, Uykulu Hayalet). No gravity.
    /// Hover (bobs around home: Hover.range px, drifts at Hover.speed) --sees--> Windup (Windup.duration, red patch at the
    /// target) --> Swoop (straight at the locked point, Swoop.speed, at most Swoop.duration) --> Return (to home height,
    /// Return.speed) --> Hover. Touch damage in every state.
    /// </summary>
    public sealed class Flyer : Enemy
    {
        enum S { Hover, Windup, Swoop, Return }
        S _s = S.Hover; float _t, _phase; Vector2 _target;

        public Flyer(Level l, EnemyDefinition d, Vector2 p)
            : base(l, d, p + new Vector2(0f, 4f), PlaceholderArt.Box("fly_" + d.id, Mathf.RoundToInt(d.size.x), Mathf.RoundToInt(d.size.y), new Color(0.95f, 0.95f, 0.95f), new Color(0.35f, 0.35f, 0.4f), new Vector2(0.5f, 0f)))
        { Home = Pos; _phase = (p.x * 0.37f) % 6.28f; }

        protected override void Think(float dt)
        {
            _t -= dt;
            switch (_s)
            {
                case S.Hover:
                    var want = Home + new Vector2(Mathf.Sin(L.Time * 0.9f + _phase) * GameplayData.Rng(Def, "Hover", 24f), Mathf.Sin(L.Time * 2.1f + _phase) * 4f);
                    Vel = Vector2.ClampMagnitude((want - Pos) * 4f, GameplayData.Spd(Def, "Hover", 40f));
                    Facing = Vel.x >= 0f ? 1f : -1f;
                    Move(Vel * dt);
                    if (_t <= 0f && SeesPlayer())
                    {
                        _s = S.Windup; _t = GameplayData.Dur(Def, "Windup", 0.5f); _target = L.Player.Center; Facing = DirToPlayer;
                        ShowWarn(new Rect(_target.x - 10f, _target.y - 8f, 20f, 16f), _t);
                    }
                    break;
                case S.Windup:
                    Vel = Vector2.zero; Warn?.Tick(dt);
                    if (_t <= 0f) { if (Warn != null) DangerZone.Flash(L, Warn.Rect); ClearWarn(); _s = S.Swoop; _t = GameplayData.Dur(Def, "Swoop", 0.8f); }
                    break;
                case S.Swoop:
                    Vel = (_target - Center).normalized * GameplayData.Spd(Def, "Swoop", 150f);
                    Move(Vel * dt);
                    if (_t <= 0f || Vector2.Distance(Center, _target) < 4f || WallLeft || WallRight || ContactDamage()) { _s = S.Return; }
                    break;
                case S.Return:
                    Vel = Vector2.ClampMagnitude(Home - Pos, 1f) * GameplayData.Spd(Def, "Return", 60f);
                    Move(Vel * dt);
                    if (Vector2.Distance(Pos, Home) < 3f || WallLeft || WallRight) { _s = S.Hover; _t = GameplayData.Dur(Def, "Cooldown", 1.2f); }
                    break;
            }
            ContactDamage();
        }

        public override void Sync()
        {
            base.Sync();
            if (Go != null && Def.visualScale != 1f) Go.transform.localScale = new Vector3(Facing * Def.visualScale, Def.visualScale, 1f);
        }
    }

    /// <summary>
    /// Ground walker (Bacaklı Saksı, Tencere Kapağı). Patrol (Patrol.speed, turns at walls and ledges) --sees--> Chase
    /// (Chase.speed if set, still stops at ledges) --lost--> Patrol. Touch damage.
    /// </summary>
    public sealed class Walker : Enemy
    {
        public Walker(Level l, EnemyDefinition d, Vector2 p)
            : base(l, d, p, PlaceholderArt.Box("walk_" + d.id, Mathf.RoundToInt(d.size.x), Mathf.RoundToInt(d.size.y), new Color(0.95f, 0.95f, 0.95f), new Color(0.3f, 0.3f, 0.3f), new Vector2(0.5f, 0f))) { }

        protected override void Think(float dt)
        {
            if (SeesPlayer() && GameplayData.Spd(Def, "Chase", 0f) > 0f)
            {
                Facing = DirToPlayer;
                Vel.x = Grounded && LedgeAhead(Facing) ? 0f : Facing * GameplayData.Spd(Def, "Chase", Def.chaseSpeed);
                Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            }
            else Walk(dt, GameplayData.Spd(Def, "Patrol", Def.patrolSpeed));
            ContactDamage();
        }
    }

    /// <summary>
    /// Stationary shooter (Mürekkep Kalemi). Idle --sees--> Windup (Windup.duration, red lane towards Torun) --> one
    /// straight shot (Shot.speed, Shot.range px lane, Def.damage) --> Cooldown --> Idle.
    /// </summary>
    public sealed class Shooter : Enemy
    {
        enum S { Idle, Windup, Cooldown }
        S _s = S.Idle; float _t;

        public Shooter(Level l, EnemyDefinition d, Vector2 p)
            : base(l, d, p, PlaceholderArt.Box("shoot_" + d.id, Mathf.RoundToInt(d.size.x), Mathf.RoundToInt(d.size.y), new Color(0.95f, 0.95f, 0.95f), new Color(0.2f, 0.2f, 0.3f), new Vector2(0.5f, 0f))) { }

        Vector2 Muzzle => Pos + new Vector2(Facing * Size.x * 0.5f, Size.y * 0.6f);

        protected override void Think(float dt)
        {
            _t -= dt;
            Vel.x = 0f; Fall(dt, Gravity, 1f, L.Data.Tuning.maxFall);
            switch (_s)
            {
                case S.Idle:
                    if (SeesPlayer())
                    {
                        Facing = DirToPlayer; _s = S.Windup; _t = GameplayData.Dur(Def, "Windup", 0.6f);
                        float len = GameplayData.Rng(Def, "Shot", 160f);
                        ShowWarn(new Rect(Facing > 0f ? Muzzle.x : Muzzle.x - len, Muzzle.y - 3f, len, 6f), _t);
                    }
                    break;
                case S.Windup:
                    Warn?.Tick(dt);
                    if (_t > 0f) break;
                    ClearWarn();
                    var pr = new Projectile { Kind = ProjKind.Vinegar, Pos = Muzzle, Vel = new Vector2(Facing * GameplayData.Spd(Def, "Shot", 140f), 0f), Damage = Def.damage, Cause = Def.deathCause, Radius = 3f, Life = GameplayData.Rng(Def, "Shot", 160f) / GameplayData.Spd(Def, "Shot", 140f) };
                    pr.Sr = Vis.Sprite(L.Root, "Shot", Vis.Pick(Def.projectileSprite, PlaceholderArt.VinegarBall), Order.Projectile, pr.Pos);
                    pr.Sr.color = Def.tint; pr.HitFx = Def.attackFxClip;
                    if (Def.projectileSprite != null) Vis.FitHeight(pr.Sr, 6f);
                    L.Projectiles.Add(pr);
                    _s = S.Cooldown; _t = GameplayData.Dur(Def, "Cooldown", 1.8f);
                    break;
                case S.Cooldown:
                    if (_t <= 0f) _s = S.Idle;
                    break;
            }
            ContactDamage(0.5f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Torun (design §3 player kit, §5 heirloom behaviours). Movement numbers come from <see cref="PlayerTuning"/> and
    /// <see cref="GameSession.Stats"/>; temporary effects (rat micro effect, sticky floor, vinegar puddle speed cap) are
    /// passed to Stats() so they go through the same fairness floors.
    /// </summary>
    public sealed class Player : Body
    {
        public float Hp, MaxHp, Mana, ManaMax;
        public float Facing = 1f;
        PlayerStats _stats;
        readonly PlayerTuning _t;
        readonly List<HeirloomModifiers> _temp = new List<HeirloomModifiers>();
        readonly ClipPlayer _clip;
        readonly Transform _marks;

        float _coyote, _buffer, _invuln, _controlLock, _meleeCd, _boltCd, _flameCd;
        bool _jumping;
        // heirloom state
        float _still; bool _charged; SpriteRenderer _seal;
        float _startDelay; bool _wasMoving;
        float _idle;
        float _hiccupClock, _hiccupActive;
        bool _pulling; Vector2 _pullTarget; float _pullTime;
        float _flameTime; Vector2 _flameDir; float _flameRange, _flameHalf, _flameDmg; readonly HashSet<object> _flameHit = new HashSet<object>(); SpriteRenderer _flameSr;
        MicroEffectDefinition _micro; float _microTime;
        float _dyingTimer; bool _reported; DeathCause _lastCause = DeathCause.Crush;
        float _clipT; float _meleeAnim;

        public Player(Level l, Vector2 start)
        {
            L = l; _t = l.Data.Tuning; Pos = start; Size = _t.hitboxSize;
            InitVisual("Torun", PlaceholderArt.Torun, Order.Player);
            _clip = new ClipPlayer(Go);
            _marks = new GameObject("HeirloomMarks").transform; _marks.SetParent(Go.transform, false);
            BuildMarks();
            _stats = l.Session.Stats();
            MaxHp = _stats.MaxHp; ManaMax = _stats.ManaMax; Hp = MaxHp; Mana = ManaMax; // design §4.1 step 7: full on (re)entry
            _hiccupClock = 0f;
        }

        // ---------------- visual marks (design §5 "Görsel iz") ----------------

        void BuildMarks()
        {
            foreach (var h in L.Owned)
            {
                if (h == null) continue;
                if (h.markOverlaySprite != null) { var sr = Vis.Sprite(_marks, "Mark_" + h.id, h.markOverlaySprite, Order.Player + 1, Pos); sr.transform.localPosition = Vector3.zero; continue; }
                var f = h.behaviourFlags;
                if ((f & HeirloomBehaviour.PoisonImmune) != 0) { Px(-2, 17, 0.4f, 0.9f, 0.3f); Px(0, 18, 0.4f, 0.9f, 0.3f); Px(2, 17, 0.4f, 0.9f, 0.3f); }
                if ((f & HeirloomBehaviour.TongueBolt) != 0) { Px(1, 10, 0.95f, 0.5f, 0.7f); Px(1, 9, 0.95f, 0.5f, 0.7f); }
                if ((f & HeirloomBehaviour.StillCharge) != 0) { Px(3, 11, 0.85f, 0.1f, 0.1f); Px(4, 11, 0.85f, 0.1f, 0.1f); }
                if ((f & HeirloomBehaviour.FlameCone) != 0) Px(2, 10, 1f, 0.55f, 0.1f);
                if ((f & HeirloomBehaviour.LowHpRage) != 0) for (int x = -2; x <= 2; x++) Px(x, 16, 0.42f, 0.26f, 0.12f);
                if ((f & HeirloomBehaviour.WideLight) != 0) { Px(1, 12, 1f, 0.95f, 0.3f); Px(3, 12, 1f, 0.95f, 0.3f); }
                if ((f & HeirloomBehaviour.Hunch) != 0) { Px(-4, 9, 0.24f, 0.36f, 0.68f); Px(-5, 8, 0.24f, 0.36f, 0.68f); Px(-4, 8, 0.24f, 0.36f, 0.68f); }
                if ((f & HeirloomBehaviour.OrbMagnet) != 0) { Px(2, 5, 1f, 0.85f, 0.2f); Px(3, 4, 1f, 0.85f, 0.2f); }
                if ((f & HeirloomBehaviour.Tremor) != 0) for (int y = 3; y < 13; y += 3) Px(-6, y, 0.95f, 0.95f, 1f);
            }
        }

        void Px(int x, int y, float r, float g, float b)
        {
            var sr = Vis.Sprite(_marks, "Px", PlaceholderArt.White, Order.Player + 1, Pos);
            sr.color = new Color(r, g, b);
            sr.transform.localPosition = new Vector3((x + 0.5f) / 16f, (y + 0.5f) / 16f, 0f);
            sr.transform.localScale = Vector3.one;
        }

        // ---------------- public API ----------------

        public bool Charged => _charged;

        public void Heal(float amount) { Hp = Mathf.Min(MaxHp, Hp + amount); }
        public void AddMana(float amount) { Mana = Mathf.Min(ManaMax, Mana + amount); }

        /// <summary>İksirli Fare bite effect (design §7.2): a new effect replaces the old one.</summary>
        public void ApplyMicro(MicroEffectDefinition m) { if (m == null) return; _micro = m; _microTime = m.duration; }

        /// <summary>
        /// Takes damage. <paramref name="knock"/> uses the data convention (x away from source, y negative = up).
        /// <paramref name="overhead"/> marks hits from above (Kambur ×0.3). <paramref name="dot"/> ticks ignore and don't set invulnerability.
        /// </summary>
        public bool Hurt(float dmg, DeathCause cause, Vector2 from, Vector2 knock, bool overhead, bool dot = false)
        {
            if (Dead || L.IsHub) return false;
            if (!dot && _invuln > 0f) return false;
            if (cause == DeathCause.Poison && L.Has(HeirloomBehaviour.PoisonImmune)) return false; // Sirkeli Kan: poison damage 0
            if (overhead && L.Has(HeirloomBehaviour.Hunch)) dmg *= L.P(HeirloomBehaviour.Hunch).overheadDamageMult;
            Hp -= dmg; _lastCause = cause;
            L.Burst(PlaceholderArt.Ring(6), Center, 0.15f, new Color(1f, 0.3f, 0.3f));
            if (!dot)
            {
                _invuln = _t.invuln;
                if (knock != Vector2.zero)
                {
                    float dir = Pos.x >= from.x ? 1f : -1f;
                    Vel.x = dir * Mathf.Abs(knock.x); Vel.y = -knock.y; _controlLock = _t.wallJumpLock; _pulling = false;
                }
            }
            if (Hp <= 0f) { Hp = 0f; Dead = true; _dyingTimer = 0.25f; } // design §4.1: hitstop 0.25 s
            return true;
        }

        // ---------------- tick ----------------

        public void Tick(float dt)
        {
            if (Dead)
            {
                _dyingTimer -= dt;
                if (Sr != null) Sr.color = new Color(1f, 0.3f, 0.3f);
                if (_dyingTimer <= 0f && !_reported) { _reported = true; L.Session.ReportPlayerDied(_lastCause, Pos); }
                return;
            }
            var input = L.Input;
            RefreshStats(dt);

            Hp = Mathf.Min(MaxHp, Hp + _stats.HpRegen * dt);
            Mana = Mathf.Min(ManaMax, Mana + _stats.ManaRegen * dt);
            _invuln -= dt; _controlLock -= dt; _meleeCd -= dt; _boltCd -= dt; _flameCd -= dt; _buffer -= dt; _coyote -= dt; _meleeAnim -= dt;
            if (Grounded) _coyote = _t.coyote;

            float h = input.Horizontal;
            if (h != 0f) Facing = h;
            Vector2 aim = input.Aim(L.Cam, Center, Facing);

            // Bürokratik Sabır debuff: delay when starting from standstill.
            if (L.Has(HeirloomBehaviour.StartDelay))
            {
                if (h != 0f && !_wasMoving && Mathf.Abs(Vel.x) < 1f && _startDelay <= 0f) _startDelay = L.P(HeirloomBehaviour.StartDelay).startDelay;
                if (_startDelay > 0f) { _startDelay -= dt; _wasMoving = _startDelay <= 0f; if (!_wasMoving) h = 0f; }
                else _wasMoving = h != 0f;
            }

            // Mide Yanması debuff: involuntary hiccup flame.
            if (L.Has(HeirloomBehaviour.Hiccup) && !L.IsHub)
            {
                var hp = L.P(HeirloomBehaviour.Hiccup);
                _hiccupClock += dt;
                if (_hiccupClock >= hp.hiccupInterval)
                {
                    _hiccupClock = 0f; _hiccupActive = hp.hiccupDuration;
                    Mana = Mathf.Max(0f, Mana - hp.hiccupManaCost);
                    StartFlame(new Vector2(Facing, 0f), hp.hiccupDuration);
                }
            }
            if (_hiccupActive > 0f) { _hiccupActive -= dt; h = 0f; Vel.x = 0f; }
            if (_controlLock > 0f) h = 0f;

            if (input.Jump.WasPressedThisFrame()) _buffer = _t.jumpBuffer;

            if (_pulling) TickPull(dt);
            else TickMove(dt, h, input.Jump.IsPressed());

            TickStill(dt, h);
            TickIdleHop(dt, h);
            TickFlame(dt);
            if (_microTime > 0f) { _microTime -= dt; if (_microTime <= 0f) _micro = null; }

            if (!L.IsHub)
            {
                if (input.Melee.WasPressedThisFrame() && _meleeCd <= 0f) Melee(Jitter(aim));
                bool tongue = L.Has(HeirloomBehaviour.TongueBolt), flame = L.Has(HeirloomBehaviour.FlameCone);
                if (input.Bolt.WasPressedThisFrame())
                {
                    if (tongue) Tongue(Jitter(aim));
                    else if (flame) TryFlame(Jitter(aim), _t.manaCost);
                    else Bolt(Jitter(aim));
                }
                // Q only in the Yapışkan Dil + Alevli Nefes combo (design §5).
                if (tongue && flame && input.Flame.WasPressedThisFrame()) TryFlame(Jitter(aim), L.P(HeirloomBehaviour.FlameCone).comboFlameManaCost);
            }
        }

        void RefreshStats(float dt)
        {
            _temp.Clear();
            var mod = HeirloomModifiers.Identity;
            if (_micro != null) mod.spd *= _micro.speedMult;
            foreach (var z in L.Zones)
            {
                if (z.Kind != ZoneKind.Puddle && z.Kind != ZoneKind.Sticky) continue;
                if (!z.ContainsFeet(this)) continue;
                mod.spd *= z.Def.speedMult * z.Def.speedCapMult;
                mod.jump *= z.Def.jumpMult;
            }
            _temp.Add(mod);
            _stats = L.Session.Stats(_temp);
            MaxHp = _stats.MaxHp; ManaMax = _stats.ManaMax;
            Hp = Mathf.Min(Hp, MaxHp); Mana = Mathf.Min(Mana, ManaMax);

            // Hitbox: micro shrink > Kambur > base. Never grow into a wall/ceiling.
            Vector2 want = _micro != null && _micro.hitboxSize != Vector2.zero ? _micro.hitboxSize
                : L.Has(HeirloomBehaviour.Hunch) ? L.P(HeirloomBehaviour.Hunch).hunchHitbox : _t.hitboxSize;
            if (want != Size)
            {
                var old = Size; Size = want;
                if (L.Map.Overlaps(Box)) Size = old;
            }
        }

        void GroundZoneMults(out float accel, out float decel)
        {
            accel = 1f; decel = 1f;
            foreach (var z in L.Zones)
                if ((z.Kind == ZoneKind.Puddle || z.Kind == ZoneKind.Sticky) && z.ContainsFeet(this)) { accel *= z.Def.accelMult; decel *= z.Def.decelMult; }
        }

        void TickMove(float dt, float h, bool jumpHeld)
        {
            GroundZoneMults(out float am, out float dm);
            float target = h * _stats.Speed;
            float a = Grounded ? _stats.AccelGround : _t.accelAir;
            bool decel = h == 0f || Mathf.Sign(h) != Mathf.Sign(Vel.x);
            if (Grounded) a *= decel ? dm : am;
            if (_controlLock <= 0f || h != 0f) Vel.x = Mathf.MoveTowards(Vel.x, target, a * dt);

            bool touchL = !Grounded && WallAhead(-1f), touchR = !Grounded && WallAhead(1f);
            if (_buffer > 0f)
            {
                if (_coyote > 0f) { Vel.y = _stats.JumpVelocity; _buffer = 0f; _coyote = 0f; _jumping = true; _idle = 0f; }
                else if (touchL || touchR)
                {
                    float away = touchL ? 1f : -1f;
                    Vel.y = _t.wallJumpUp * _stats.JumpVelocity; Vel.x = away * _t.wallJumpPush; Facing = away;
                    _controlLock = _t.wallJumpLock; _buffer = 0f; _jumping = true;
                }
            }
            if (_jumping && !jumpHeld && Vel.y > 0f) { Vel.y *= _t.jumpCut; _jumping = false; }
            if (Vel.y <= 0f) _jumping = false;

            Vel.y -= _stats.Gravity * (Vel.y < 0f ? _t.fallGravMult : 1f) * dt;
            if (Vel.y < -_t.maxFall) Vel.y = -_t.maxFall;
            if (Vel.y < 0f && ((h < 0f && touchL) || (h > 0f && touchR))) Vel.y = Mathf.Max(Vel.y, -_t.wallSlide);
            Move(Vel * dt);
        }

        void TickPull(float dt)
        {
            _pullTime -= dt;
            var to = _pullTarget - Center;
            float speed = L.P(HeirloomBehaviour.TongueBolt).tonguePullSpeed;
            var before = Pos;
            Vel = to.normalized * speed;
            Move(Vel * Mathf.Min(dt, to.magnitude / speed));
            if (to.magnitude < 6f || _pullTime <= 0f || (Pos - before).sqrMagnitude < 0.01f) { _pulling = false; Vel *= 0.3f; _coyote = _t.coyote; }
        }

        void TickStill(float dt, float h)
        {
            if (!L.Has(HeirloomBehaviour.StillCharge) || L.IsHub) return;
            var p = L.P(HeirloomBehaviour.StillCharge);
            if (Grounded && h == 0f && Mathf.Abs(Vel.x) < 1f) { _still += dt; if (_still >= p.stillChargeTime && !_charged) { _charged = true; L.Burst(PlaceholderArt.Ring(8), Center, 0.3f, new Color(1f, 0.2f, 0.2f)); } }
            else _still = 0f;
            if (_charged && _seal == null) { _seal = Vis.Sprite(Go.transform, "Seal", PlaceholderArt.Seal, Order.Telegraph, Pos); _seal.transform.localPosition = new Vector3(0f, 20f / 16f, 0f); }
            if (!_charged && _seal != null) { Object.Destroy(_seal.gameObject); _seal = null; }
        }

        void TickIdleHop(float dt, float h)
        {
            if (!L.Has(HeirloomBehaviour.IdleHop)) return;
            if (Grounded && h == 0f && Mathf.Abs(Vel.x) < 1f && _meleeAnim <= 0f) _idle += dt; else _idle = 0f;
            var p = L.P(HeirloomBehaviour.IdleHop);
            if (_idle >= p.idleHopDelay) { _idle = 0f; Vel.y = Mathf.Sqrt(2f * _stats.Gravity * p.idleHopHeight); }
        }

        Vector2 Jitter(Vector2 aim)
        {
            if (!L.Has(HeirloomBehaviour.AimJitter)) return aim;
            float j = L.P(HeirloomBehaviour.AimJitter).aimJitterDeg;
            return (Vector2)(Quaternion.Euler(0f, 0f, L.Rng.Range(-j, j)) * aim);
        }

        /// <summary>Outgoing damage multiplier: stats dmg × Dedenin İnadı × micro shrink.</summary>
        float OutMult() => _stats.DmgMult * HeirloomRules.OutgoingDamageMultiplier(L.Owned, Hp, MaxHp) * (_micro != null ? _micro.damageMult : 1f);

        bool InPoison()
        {
            foreach (var z in L.Zones) if ((z.Kind == ZoneKind.Cloud || z.Kind == ZoneKind.Vapour) && z.Def.deathCause == DeathCause.Poison && z.Overlaps(Box)) return true;
            return false;
        }

        // ---------------- combat ----------------

        void Melee(Vector2 dir)
        {
            _meleeCd = _stats.MeleeCooldown; _meleeAnim = 0.15f; _idle = 0f;
            if (Mathf.Abs(dir.x) > 0.1f) Facing = Mathf.Sign(dir.x);
            float dmg = _t.meleeDmg * OutMult();
            if (L.Has(HeirloomBehaviour.PoisonImmune) && InPoison()) dmg *= 1f + L.P(HeirloomBehaviour.PoisonImmune).poisonZoneMeleeBonus;
            float armorDmg = dmg;
            if (_charged)
            {
                var sp = L.P(HeirloomBehaviour.StillCharge);
                armorDmg = dmg * sp.stillChargeArmorMult; dmg *= sp.stillChargeDamageMult; _charged = false; _still = 0f;
            }
            var hit = new Hit { Damage = dmg, ArmorDamage = armorDmg, Kind = HitKind.Melee, Dir = dir, Knock = _t.meleeKnock };
            var o = Center;
            foreach (var e in L.Enemies) if (!e.Dead && Level.InCone(o, dir, _t.meleeRange, _t.meleeArc, e.Box)) e.Hurt(hit);
            if (L.Boss != null && L.Boss.Active && !L.Boss.Dead && Level.InCone(o, dir, _t.meleeRange, _t.meleeArc, L.Boss.Box)) L.Boss.Hurt(hit);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var fx = L.Burst(PlaceholderArt.MeleeArc(Mathf.RoundToInt(_t.meleeRange), _t.meleeArc), o, 0.12f, Color.white, ang, Order.Projectile);
            fx.Follow = this;
        }

        void Bolt(Vector2 dir)
        {
            if (_boltCd > 0f || Mana < _t.manaCost) return;
            Mana -= _t.manaCost; _boltCd = _t.boltCooldown;
            var pr = new Projectile { Kind = ProjKind.Bolt, Pos = Center + dir * 6f, Vel = dir * _t.boltSpeed, Damage = _t.boltDmg * OutMult(), Radius = 3f, Life = 3f };
            pr.Sr = Vis.Sprite(L.Root, "Bolt", PlaceholderArt.BoltSprite, Order.Projectile, pr.Pos);
            L.Projectiles.Add(pr);
        }

        /// <summary>Yapışkan Dil (design §5): wall/ceiling → pull Torun; small enemy → pull enemy + damage.</summary>
        void Tongue(Vector2 dir)
        {
            var p = L.P(HeirloomBehaviour.TongueBolt);
            if (_boltCd > 0f || Mana < p.tongueManaCost) return;
            Mana -= p.tongueManaCost; _boltCd = p.tongueCooldown;
            var o = Center; float len = p.tongueRange; Enemy caught = null;
            for (float d = 0f; d <= p.tongueRange; d += 2f)
            {
                var pt = o + dir * d;
                foreach (var e in L.Enemies) if (!e.Dead && e.Box.Contains(pt)) { caught = e; break; }
                if (caught != null) { len = d; break; }
                if (L.Map.IsSolidPoint(pt)) { len = d; _pulling = true; _pullTarget = pt - dir * 6f; _pullTime = p.tongueRange / p.tonguePullSpeed + 0.15f; Vel = Vector2.zero; break; }
            }
            if (caught != null)
            {
                caught.Hurt(new Hit { Damage = p.tongueDamage * OutMult(), ArmorDamage = p.tongueDamage, Kind = HitKind.Tongue, Dir = -dir, Knock = 0f });
                caught.PullTowards(o, p.tonguePullSpeed);
            }
            var line = L.Burst(PlaceholderArt.White, o + dir * len * 0.5f, 0.15f, new Color(0.95f, 0.45f, 0.65f), Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, Order.Projectile);
            line.Sr.transform.localScale = new Vector3(len / 16f, 2f / 16f, 1f);
        }

        void TryFlame(Vector2 dir, float cost)
        {
            if (_flameCd > 0f || _flameTime > 0f || Mana < cost) return;
            Mana -= cost; _flameCd = _t.boltCooldown;
            StartFlame(dir, L.P(HeirloomBehaviour.FlameCone).flameConeDuration);
        }

        void StartFlame(Vector2 dir, float duration)
        {
            var p = L.P(HeirloomBehaviour.FlameCone).flameConeRange > 0f ? L.P(HeirloomBehaviour.FlameCone) : L.P(HeirloomBehaviour.Hiccup);
            _flameTime = duration; _flameDir = dir; _flameRange = p.flameConeRange; _flameHalf = p.flameConeHalfAngle; _flameDmg = p.flameConeDamage;
            _flameHit.Clear();
            if (_flameSr == null) _flameSr = Vis.Sprite(L.Root, "Flame", PlaceholderArt.Cone("flame", Mathf.RoundToInt(_flameRange), _flameHalf, new Color(1f, 0.55f, 0.15f, 0.85f)), Order.Projectile, Center);
        }

        /// <summary>Flame cone: damages each enemy once per cast, burns sticky floor and vinegar puddles (design §5 Mide Yanması).</summary>
        void TickFlame(float dt)
        {
            if (_flameTime <= 0f) { if (_flameSr != null) { Object.Destroy(_flameSr.gameObject); _flameSr = null; } return; }
            _flameTime -= dt;
            var o = Center;
            if (_flameSr != null)
            {
                _flameSr.transform.position = Vis.ToWorld(o);
                _flameSr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_flameDir.y, _flameDir.x) * Mathf.Rad2Deg);
            }
            var hit = new Hit { Damage = _flameDmg * OutMult(), ArmorDamage = _flameDmg * OutMult(), Kind = HitKind.Flame, Dir = _flameDir, Knock = 60f };
            foreach (var e in L.Enemies) if (!e.Dead && !_flameHit.Contains(e) && Level.InCone(o, _flameDir, _flameRange, _flameHalf, e.Box)) { _flameHit.Add(e); e.Hurt(hit); }
            if (L.Boss != null && L.Boss.Active && !L.Boss.Dead && !_flameHit.Contains(L.Boss) && Level.InCone(o, _flameDir, _flameRange, _flameHalf, L.Boss.Box)) { _flameHit.Add(L.Boss); L.Boss.Hurt(hit); }
            foreach (var z in L.Zones)
                if (!z.Dead && (z.Kind == ZoneKind.Puddle || z.Kind == ZoneKind.Sticky) && Level.InCone(o, _flameDir, _flameRange, _flameHalf, z.Rect))
                { L.Burst(PlaceholderArt.Ring(6), z.Rect.center, 0.3f, new Color(1f, 0.5f, 0.1f)); z.Destroy(); }
        }

        // ---------------- visual ----------------

        public override void Sync()
        {
            if (Go == null) return;
            base.Sync();
            float scale = _micro != null ? _micro.scale : 1f;
            float squash = L.Has(HeirloomBehaviour.Hunch) ? 0.85f : 1f;
            Go.transform.localScale = new Vector3(Facing * scale, scale * squash, 1f);
            if (Sr != null)
            {
                var col = _micro != null ? _micro.tintColor : Color.white;
                if (_invuln > 0f && !Dead) col.a = Mathf.Repeat(_invuln * 10f, 1f) > 0.5f ? 0.35f : 1f;
                if (!Dead) Sr.color = col;
            }
            // Optional data clips (design §10); placeholder stays static when null.
            _clipT += UnityEngine.Time.deltaTime;
            AnimationClip clip = Dead ? _t.deathClip : _meleeAnim > 0f ? _t.meleeClip : _flameTime > 0f ? _t.castClip : _invuln > _t.invuln - 0.2f ? _t.hurtClip
                : !Grounded ? (WallLeft || WallRight ? _t.wallSlideClip : Vel.y > 0f ? _t.jumpClip : _t.fallClip) : Mathf.Abs(Vel.x) > 5f ? _t.runClip : _t.idleClip;
            if (!_clip.Play(clip, UnityEngine.Time.deltaTime) && Sr != null && Grounded && Mathf.Abs(Vel.x) > 5f)
                Go.transform.position += new Vector3(0f, (Mathf.Repeat(_clipT * 8f, 1f) > 0.5f ? 1f : 0f) / 16f, 0f);
        }
    }
}

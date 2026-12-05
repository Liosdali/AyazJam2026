using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>
    /// Torun (design §3 player kit, §5 heirloom behaviours). Movement numbers come from <see cref="PlayerTuning"/> and
    /// <see cref="GameSession.Stats"/>; temporary effects (rat micro effect, sticky floor, vinegar puddle speed cap) are
    /// passed to Stats() so they go through the same fairness floors.
    /// Dynamic flow Tier 1 (design/gdd/dynamic-flow.md §3.2-3.5): roll (A1) via <see cref="RollState"/>, single-slot
    /// Melee/Roll buffer (A2), hit-stop/shake requests (A3) and kill momentum (A4). Motion is an explicit state machine
    /// (<see cref="PlayerMotionRules"/>). Input is sampled every frame with real dt (<see cref="SampleInput"/>);
    /// <see cref="Tick"/> runs only on unfrozen frames with gameplay dt.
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
        // dynamic flow (design/gdd/dynamic-flow.md §3.2-3.5)
        readonly RollState _roll;
        readonly ActionBuffer _act = new ActionBuffer();
        PlayerMotion _motion = PlayerMotion.Normal;
        bool _boltLatch, _flameLatch;
        float _meleeAge = float.MaxValue;
        bool _jumping;
        // heirloom state
        float _still; bool _charged; SpriteRenderer _seal;
        float _startDelay; bool _wasMoving;
        float _idle;
        float _hiccupClock, _hiccupActive;
        Vector2 _pullTarget; float _pullTime;
        float _flameTime; Vector2 _flameDir; float _flameRange, _flameHalf, _flameDmg; readonly HashSet<object> _flameHit = new HashSet<object>(); SpriteRenderer _flameSr;
        MicroEffectDefinition _micro; float _microTime;
        float _dyingTimer; bool _reported; DeathCause _lastCause = DeathCause.Crush;
        float _clipT; float _meleeAnim;

        public Player(Level l, Vector2 start)
        {
            L = l; _t = l.Data.Tuning; Pos = start; Size = _t.hitboxSize;
            _roll = new RollState(_t);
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
        /// <summary>Current motion state (Dead once Torun has died).</summary>
        public PlayerMotion Motion => Dead ? PlayerMotion.Dead : _motion;
        /// <summary>True during a roll.</summary>
        public bool IsRolling => _motion == PlayerMotion.Rolling;
        /// <summary>Roll timeline (read-only use: cooldown display, debug).</summary>
        public RollState Roll => _roll;

        /// <summary>A4 kill momentum (design/gdd/dynamic-flow.md §3.5): direct mana + roll cooldown refund.</summary>
        public void OnKill()
        {
            if (Dead) return;
            Mana = KillMomentum.ManaAfterKill(Mana, ManaMax, _t.killManaRefund);
            KillMomentum.ApplyKill(_roll, _t);
        }

        /// <summary>Drops buffered/latched presses (phase left gameplay; engine notes REQUIRED 7).</summary>
        public void ClearInputBuffers() { _act.Clear(); _buffer = 0f; _boltLatch = false; _flameLatch = false; }

        /// <summary>
        /// Reads edge-triggered input every frame with REAL dt, even during hit-stop (design/gdd/dynamic-flow.md §3.3).
        /// Buffers tick first, then presses are stored, so the window is never shortened. Jump keeps its own buffer;
        /// Melee/Roll share one slot (last press wins); Bolt/Flame presses are latched until the next <see cref="Tick"/>.
        /// </summary>
        public void SampleInput(float dtReal)
        {
            if (Dead) return;
            var input = L.Input;
            _act.Tick(dtReal);
            _buffer -= dtReal;
            if (input.Jump.WasPressedThisFrame()) _buffer = _t.jumpBuffer;
            if (input.Melee.WasPressedThisFrame()) _act.Press(BufferedAction.Melee, _t.meleeBuffer);
            if (input.Roll.WasPressedThisFrame()) _act.Press(BufferedAction.Roll, _t.rollBuffer);
            if (input.Bolt.WasPressedThisFrame()) _boltLatch = true;
            if (input.Flame.WasPressedThisFrame()) _flameLatch = true;
        }

        bool SetMotion(PlayerMotion to)
        {
            if (!PlayerMotionRules.Allowed(_motion, to)) return false;
            _motion = to;
            return true;
        }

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
            var res = RollHurtRules.Resolve(_invuln, _roll.IFrameActive, dot);
            if (res == HurtResolution.BlockedByInvuln) return false; // no perfect dodge during post-hit invulnerability (GDD §5)
            if (cause == DeathCause.Poison && L.Has(HeirloomBehaviour.PoisonImmune)) return false; // Sirkeli Kan: poison damage 0
            if (res == HurtResolution.BlockedByRoll)
            {
                // Perfect dodge (design/gdd/dynamic-flow.md §3.2): global ICD, reward mana + cooldown refund + short hit-stop.
                if (_roll.TryConsumePerfectDodge())
                {
                    AddMana(_t.perfectDodgeMana);
                    _roll.Refund(_t.perfectDodgeCdRefund);
                    L.Feedback(_t.hitStopPerfectDodge, 0f, 0f);
                    L.Session.ReportPerfectDodge(Center);
                }
                return false;
            }
            if (overhead && L.Has(HeirloomBehaviour.Hunch)) dmg *= L.P(HeirloomBehaviour.Hunch).overheadDamageMult;
            Hp -= dmg; _lastCause = cause;
            if (!dot) L.HitSpark(Center, Center - from);
            else L.Burst(PlaceholderArt.Ring(6), Center, 0.15f, new Color(1f, 0.3f, 0.3f));
            if (!dot)
            {
                _invuln = _t.invuln;
                _act.Clear(); // A2: damage clears the Melee/Roll buffer (GDD §5)
                if (_motion == PlayerMotion.Rolling) { _roll.End(RollEndReason.Hurt); ExitRoll(RollEndReason.Hurt); }
                if (knock != Vector2.zero)
                {
                    float dir = Pos.x >= from.x ? 1f : -1f;
                    Vel.x = dir * Mathf.Abs(knock.x); Vel.y = -knock.y; _controlLock = _t.wallJumpLock;
                    if (_motion == PlayerMotion.Pulling) SetMotion(PlayerMotion.Normal);
                }
            }
            if (Hp <= 0f)
            {
                Hp = 0f; Dead = true; _dyingTimer = 0.25f; // design §4.1: hitstop 0.25 s
                _roll.End(RollEndReason.Death); SetMotion(PlayerMotion.Dead);
            }
            else if (!dot) L.Feedback(_t.hitStopHurt, _t.shakeHurtPx, _t.shakeHurtDur); // A3 (§3.4); death has no extra shake
            return true;
        }

        // ---------------- tick ----------------

        /// <summary>Simulation step with gameplay dt; not called on hit-stop frames (except the death countdown).</summary>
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
            _invuln -= dt; _controlLock -= dt; _meleeCd -= dt; _boltCd -= dt; _flameCd -= dt; _coyote -= dt; _meleeAnim -= dt;
            if (_meleeAge < float.MaxValue) _meleeAge += dt;
            _roll.Tick(dt);
            if (_motion == PlayerMotion.Rolling && !_roll.IsRolling) ExitRoll(RollEndReason.Timeout);
            if (Grounded) _coyote = _t.coyote;
            if (Grounded || WallLeft || WallRight) _roll.ResetAirRoll(); // one air roll per jump (§3.2)

            float rawH = input.Horizontal, h = rawH;
            if (h != 0f && _motion != PlayerMotion.Rolling) Facing = h;
            Vector2 aim = input.Aim(L.Cam, Center, Facing);

            // Bürokratik Sabır debuff: delay when starting from standstill (rolls are exempt, §3.2 table).
            if (L.Has(HeirloomBehaviour.StartDelay))
            {
                if (h != 0f && !_wasMoving && Mathf.Abs(Vel.x) < 1f && _startDelay <= 0f) _startDelay = L.P(HeirloomBehaviour.StartDelay).startDelay;
                if (_startDelay > 0f) { _startDelay -= dt; _wasMoving = _startDelay <= 0f; if (!_wasMoving) h = 0f; }
                else _wasMoving = h != 0f;
            }

            // Mide Yanması debuff: involuntary hiccup flame. The h = 0 lock does not stop a roll (roll breaks the lock).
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
            if (_hiccupActive > 0f) { _hiccupActive -= dt; h = 0f; if (_motion != PlayerMotion.Rolling) Vel.x = 0f; }
            if (_controlLock > 0f) h = 0f;

            // A1/A2: buffered roll. Allowed from Normal/Pulling, after the melee cancel point, in the hub too.
            if (_act.Pending == BufferedAction.Roll && _motion != PlayerMotion.Rolling && _meleeAge >= _t.meleeCancelFrom
                && _roll.CanStart(Grounded || _coyote > 0f))
            {
                _act.TryConsume(BufferedAction.Roll);
                StartRoll(rawH != 0f ? rawH : Facing, Grounded || _coyote > 0f);
            }

            bool jumpHeld = input.Jump.IsPressed();
            if (_motion == PlayerMotion.Pulling) TickPull(dt);
            else if (_motion == PlayerMotion.Rolling) TickRoll(dt, h, jumpHeld);
            else TickMove(dt, h, jumpHeld);

            TickStill(dt, h);
            TickIdleHop(dt, h);
            TickFlame(dt);
            if (_microTime > 0f) { _microTime -= dt; if (_microTime <= 0f) _micro = null; }

            bool bolt = _boltLatch, flameKey = _flameLatch;
            _boltLatch = false; _flameLatch = false;
            if (!L.IsHub && _motion != PlayerMotion.Rolling) // no melee/bolt/new flame during a roll; the buffer carries over
            {
                if (_meleeCd <= 0f && _act.TryConsume(BufferedAction.Melee)) Melee(Jitter(aim));
                bool tongue = L.Has(HeirloomBehaviour.TongueBolt), flame = L.Has(HeirloomBehaviour.FlameCone);
                if (bolt)
                {
                    if (tongue) Tongue(Jitter(aim));
                    else if (flame) TryFlame(Jitter(aim), _t.manaCost);
                    else Bolt(Jitter(aim));
                }
                // Q only in the Yapışkan Dil + Alevli Nefes combo (design §5).
                if (tongue && flame && flameKey) TryFlame(Jitter(aim), L.P(HeirloomBehaviour.FlameCone).comboFlameManaCost);
            }
        }

        void StartRoll(float dir, bool grounded)
        {
            float spdMult = _stats.Speed / Mathf.Max(RollMath.Epsilon, _t.speedBase);
            if (!_roll.TryStart(dir, grounded, spdMult)) return;
            if (!SetMotion(PlayerMotion.Rolling)) { _roll.Reset(); return; }
            _pullTime = 0f;              // Yapışkan Dil: roll cancels the pull
            Facing = _roll.Direction;
            _still = 0f; _idle = 0f;     // StillCharge keeps _charged; IdleHop restarts
            _jumping = false;
            if (_roll.StartedInAir) Vel.y = 0f;
        }

        /// <summary>Roll movement: fixed horizontal speed, vertical held at 0 for air rolls, wall stops it, late jump cancels it.</summary>
        void TickRoll(float dt, float h, bool jumpHeld)
        {
            bool touchL = !Grounded && WallAhead(-1f), touchR = !Grounded && WallAhead(1f);
            if (_roll.CanJumpCancel && _buffer > 0f && (_coyote > 0f || touchL || touchR))
            {
                _roll.End(RollEndReason.JumpCancel); ExitRoll(RollEndReason.JumpCancel);
                TickMove(dt, h, jumpHeld); // performs the buffered (wall) jump
                return;
            }
            Vel.x = _roll.Direction * _roll.Speed;
            if (_roll.StartedInAir) Vel.y = 0f;
            else
            {
                Vel.y -= _stats.Gravity * (Vel.y < 0f ? _t.fallGravMult : 1f) * dt;
                if (Vel.y < -_t.maxFall) Vel.y = -_t.maxFall;
            }
            Move(Vel * dt);
            if (WallLeft || WallRight)
            {
                _roll.End(RollEndReason.Wall); ExitRoll(RollEndReason.Wall);
                _roll.ResetAirRoll();
            }
        }

        void ExitRoll(RollEndReason reason)
        {
            if (_motion != PlayerMotion.Rolling) return;
            SetMotion(PlayerMotion.Normal);
            if (reason == RollEndReason.Timeout || reason == RollEndReason.JumpCancel)
                Vel.x = _roll.Direction * _roll.Speed * _t.rollExitSpeedMult;
            // Bürokratik Sabır: a roll counts as having started walking (accepted risk, §3.2 table).
            if (L.Has(HeirloomBehaviour.StartDelay) && L.Input.Horizontal != 0f) { _wasMoving = true; _startDelay = 0f; }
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

        /// <summary>Sum of the belt drags under Torun's feet (px/s), todo-playtest-2026-12-05 6c.</summary>
        float BeltPush()
        {
            float push = 0f;
            foreach (var z in L.Zones) if (z.Kind == ZoneKind.Puddle || z.Kind == ZoneKind.Sticky) push += z.PushVelocity(Pos, Grounded);
            return push;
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
            if (touchL || touchR) _roll.ResetAirRoll();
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
            Move((Vel + new Vector2(BeltPush(), 0f)) * dt);
        }

        void TickPull(float dt)
        {
            _pullTime -= dt;
            var to = _pullTarget - Center;
            float speed = L.P(HeirloomBehaviour.TongueBolt).tonguePullSpeed;
            var before = Pos;
            Vel = to.normalized * speed;
            Move(Vel * Mathf.Min(dt, to.magnitude / speed));
            if (to.magnitude < 6f || _pullTime <= 0f || (Pos - before).sqrMagnitude < 0.01f) { SetMotion(PlayerMotion.Normal); Vel *= 0.3f; _coyote = _t.coyote; }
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
            if (_motion == PlayerMotion.Normal && Grounded && h == 0f && Mathf.Abs(Vel.x) < 1f && _meleeAnim <= 0f) _idle += dt; else _idle = 0f;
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
            _meleeCd = _stats.MeleeCooldown; _meleeAnim = 0.15f; _idle = 0f; _meleeAge = 0f;
            if (Mathf.Abs(dir.x) > 0.1f) Facing = Mathf.Sign(dir.x);
            float dmg = _t.meleeDmg * OutMult();
            if (L.Has(HeirloomBehaviour.PoisonImmune) && InPoison()) dmg *= 1f + L.P(HeirloomBehaviour.PoisonImmune).poisonZoneMeleeBonus;
            float armorDmg = dmg;
            bool heavy = _charged;
            if (_charged)
            {
                var sp = L.P(HeirloomBehaviour.StillCharge);
                armorDmg = dmg * sp.stillChargeArmorMult; dmg *= sp.stillChargeDamageMult; _charged = false; _still = 0f;
            }
            var hit = new Hit { Damage = dmg, ArmorDamage = armorDmg, Kind = HitKind.Melee, Dir = dir, Knock = _t.meleeKnock, FromPlayer = true };
            var o = Center;
            bool hitEnemy = false, hitBoss = false;
            foreach (var e in L.Enemies) if (!e.Dead && Level.InCone(o, dir, _t.meleeRange, _t.meleeArc, e.Box)) { hitEnemy |= e.Hittable; e.Hurt(hit); }
            if (L.Boss != null && L.Boss.Active && !L.Boss.Dead && Level.InCone(o, dir, _t.meleeRange, _t.meleeArc, L.Boss.Box)) { hitBoss = L.Boss.Hittable; L.Boss.Hurt(hit); }
            // A3 hit-stop/shake per swing (design/gdd/dynamic-flow.md §3.4); the boss hit-stop comes only from here.
            if (hitEnemy || hitBoss)
            {
                if (heavy) L.Feedback(_t.hitStopHeavy, _t.shakeHeavyPx, _t.shakeHeavyDur);
                else if (hitBoss) L.Feedback(_t.hitStopBoss, _t.shakeBossPx, _t.shakeBossDur);
                else L.Feedback(_t.hitStopMelee, _t.shakeMeleePx, _t.shakeMeleeDur);
            }
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            bool left = dir.x < 0f;
            var fx = _t.meleeFxClip != null
                ? L.PlayFx(_t.meleeFxClip, Center, left ? ang - 180f : ang, left, 1f, Order.Projectile) // arc art opens away from Torun (pivot at its back)
                : L.Burst(PlaceholderArt.MeleeArc(Mathf.RoundToInt(_t.meleeRange), _t.meleeArc), o, 0.12f, Color.white, ang, Order.Projectile);
            fx.Follow = this;
        }

        void Bolt(Vector2 dir)
        {
            if (_boltCd > 0f || Mana < _t.manaCost) return;
            Mana -= _t.manaCost; _boltCd = _t.boltCooldown;
            var pr = new Projectile { Kind = ProjKind.Bolt, Pos = Center + dir * 6f, Vel = dir * _t.boltSpeed, Damage = _t.boltDmg * OutMult(), Radius = 3f, Life = 3f };
            pr.Sr = Vis.Sprite(L.Root, "Bolt", Vis.Pick(_t.boltSprite, PlaceholderArt.BoltSprite), Order.Projectile, pr.Pos);
            if (_t.boltSprite != null) { Vis.FitHeight(pr.Sr, 7f); pr.Sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg); }
            pr.HitFx = _t.boltHitFxClip;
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
                if (L.Map.IsSolidPoint(pt)) { len = d; SetMotion(PlayerMotion.Pulling); _pullTarget = pt - dir * 6f; _pullTime = p.tongueRange / p.tonguePullSpeed + 0.15f; Vel = Vector2.zero; break; }
            }
            if (caught != null)
            {
                caught.Hurt(new Hit { Damage = p.tongueDamage * OutMult(), ArmorDamage = p.tongueDamage, Kind = HitKind.Tongue, Dir = -dir, Knock = 0f, FromPlayer = true });
                caught.PullTowards(o, p.tonguePullSpeed);
            }
            float tAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (_t.tongueFxClip != null && _t.tongueFxLengthPx > 0f)
            {
                bool left = dir.x < 0f;
                var tf = L.PlayFx(_t.tongueFxClip, o, left ? tAng - 180f : tAng, left, 1f, Order.Projectile);
                tf.Sr.transform.localScale = new Vector3((left ? -1f : 1f) * len / _t.tongueFxLengthPx, 1f, 1f); // stretched to the reach
            }
            else
            {
                var line = L.Burst(PlaceholderArt.White, o + dir * len * 0.5f, 0.15f, new Color(0.95f, 0.45f, 0.65f), tAng, Order.Projectile);
                line.Sr.transform.localScale = new Vector3(len / 16f, 2f / 16f, 1f);
            }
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
            var hit = new Hit { Damage = _flameDmg * OutMult(), ArmorDamage = _flameDmg * OutMult(), Kind = HitKind.Flame, Dir = _flameDir, Knock = 60f, FromPlayer = true };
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
            if (IsRolling && _t.rollClip == null) squash *= _t.rollPlaceholderSquash;
            Go.transform.localScale = new Vector3(Facing * scale, scale * squash, 1f);
            if (Sr != null)
            {
                var col = _micro != null ? _micro.tintColor : Color.white;
                if (_invuln > 0f && !Dead) col.a = Mathf.Repeat(_invuln * 10f, 1f) > 0.5f ? 0.35f : 1f;
                if (!Dead) Sr.color = col;
            }
            // Optional data clips (design §10); placeholder stays static when null.
            // Clip time uses gameplay dt so animation freezes during hit-stop (engine notes REQUIRED 3).
            float clipDt = L.GameDt;
            _clipT += clipDt;
            AnimationClip clip = Dead ? _t.deathClip : IsRolling ? _t.rollClip : _meleeAnim > 0f ? _t.meleeClip : _flameTime > 0f ? _t.castClip : _invuln > _t.invuln - 0.2f ? _t.hurtClip
                : !Grounded ? (WallLeft || WallRight ? _t.wallSlideClip : Vel.y > 0f ? _t.jumpClip : _t.fallClip) : Mathf.Abs(Vel.x) > 5f ? _t.runClip : _t.idleClip;
            if (!_clip.Play(clip, clipDt) && Sr != null && Grounded && Mathf.Abs(Vel.x) > 5f)
                Go.transform.position += new Vector3(0f, (Mathf.Repeat(_clipT * 8f, 1f) > 0.5f ? 1f : 0f) / 16f, 0f);
        }
    }
}

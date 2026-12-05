using UnityEngine;

namespace IstenmeyenMiras.Gameplay
{
    /// <summary>What dealt a hit to an enemy; the boss armour and pickle fuse react differently (design §7.2, §7.4).</summary>
    public enum HitKind { Melee, Bolt, Tongue, Flame, Explosion }

    /// <summary>One hit on an enemy or the boss.</summary>
    public struct Hit
    {
        public float Damage;
        /// <summary>Damage dealt to boss armour (melee with still charge: ×2, bolt: ×armorBoltMult applied by the boss).</summary>
        public float ArmorDamage;
        public HitKind Kind;
        public Vector2 Dir;
        public float Knock;
        /// <summary>Dealt by Torun: only these earn kill credit (design/gdd/dynamic-flow.md §3.5; enemy explosions do not).</summary>
        public bool FromPlayer;
    }

    /// <summary>A moving box with tile collision. Position = bottom-centre in world px.</summary>
    public abstract class Body
    {
        public Level L;
        public GameObject Go;
        public SpriteRenderer Sr;
        public Vector2 Pos, Vel, Size;
        public bool Grounded, WallLeft, WallRight, Dead;

        public Rect Box => new Rect(Pos.x - Size.x * 0.5f, Pos.y, Size.x, Size.y);
        public Vector2 Center => Pos + new Vector2(0f, Size.y * 0.5f);

        protected void InitVisual(string name, Sprite sprite, int order)
        {
            Sr = Vis.Sprite(L.Root, name, sprite, order, Pos);
            Go = Sr.gameObject;
        }

        /// <summary>Moves with collision; sets Grounded / wall flags and zeroes blocked velocity.</summary>
        public void Move(Vector2 d)
        {
            float dx = L.Map.MoveX(Box, d.x, out bool hx);
            Pos.x += dx;
            WallLeft = hx && d.x < 0f; WallRight = hx && d.x > 0f;
            if (hx) Vel.x = 0f;
            float dy = L.Map.MoveY(Box, d.y, out bool hy);
            Pos.y += dy;
            Grounded = hy && d.y <= 0f;
            if (hy) Vel.y = 0f;
        }

        /// <summary>Gravity (design §3 numbers) then move.</summary>
        public void Fall(float dt, float gravity, float fallMult, float maxFall)
        {
            Vel.y -= gravity * (Vel.y < 0f ? fallMult : 1f) * dt;
            if (Vel.y < -maxFall) Vel.y = -maxFall;
            Move(Vel * dt);
        }

        /// <summary>True if there is no floor just ahead in direction <paramref name="dir"/>.</summary>
        public bool LedgeAhead(float dir) => !L.Map.IsSolidPoint(new Vector2(Pos.x + dir * (Size.x * 0.5f + 2f), Pos.y - 2f));
        /// <summary>True if a wall is just ahead.</summary>
        public bool WallAhead(float dir) => L.Map.Overlaps(new Rect(Box.x + dir * 2f, Box.y + 1f, Size.x, Size.y - 2f));

        public virtual void Sync() { if (Go != null) Go.transform.position = Vis.ToWorld(new Vector2(Mathf.Round(Pos.x), Mathf.Round(Pos.y))); }
        public virtual void Destroy() { if (Go != null) Object.Destroy(Go); Go = null; }
    }

    /// <summary>Short-lived visual: fades out, optionally follows a body.</summary>
    public sealed class Fx
    {
        public SpriteRenderer Sr; public float Life, MaxLife; public Body Follow; public Vector2 Offset; public bool Fade = true;
        public Vector2 Velocity; public float Spin;
        public AnimationClip Clip; public ClipPlayer Anim; public float Speed = 1f;
        float _startAlpha = -1f;
        public bool Tick(float dt)
        {
            Life -= dt;
            if (Sr == null) return false;
            if (_startAlpha < 0f) _startAlpha = Sr.color.a;
            if (Follow != null) Sr.transform.position = Vis.ToWorld(Follow.Center + Offset);
            Sr.transform.position += Vis.ToWorld(Velocity * dt);
            Sr.transform.Rotate(0f, 0f, Spin * dt);
            if (Clip != null) Anim.Play(Clip, dt * Speed);
            if (Fade) { var c = Sr.color; c.a = Mathf.Clamp01(Life / Mathf.Max(0.01f, MaxLife)) * _startAlpha; Sr.color = c; }
            if (Life <= 0f) { Object.Destroy(Sr.gameObject); return false; }
            return true;
        }
    }

    public enum ZoneKind { Puddle, Sticky, Cloud, Vapour }

    /// <summary>
    /// Area hazard (design §7.3): vinegar puddle and sticky floor modify ground movement; poison cloud and garlic vapour
    /// tick damage. Lifetime 0 = permanent.
    /// </summary>
    public sealed class HazardZone
    {
        public HazardDefinition Def; public ZoneKind Kind; public Rect Rect; public float Radius; public Vector2 CenterPx;
        public float Life; public bool Permanent; public SpriteRenderer Sr; public float TickTimer; public bool Dead;
        public ClipPlayer Anim; // loops Def.activeClip (conveyor, moss, vine, pollen, steam)

        /// <summary>Belt direction (+1 right, -1 left) for <see cref="HazardDefinition.pushSpeed"/>.</summary>
        public float PushDir = 1f;

        public bool ContainsFeet(Body b) => ContainsFeet(b.Pos, b.Grounded);

        /// <summary>True when feet at <paramref name="feet"/> stand on this zone.</summary>
        public bool ContainsFeet(Vector2 feet, bool grounded) =>
            grounded && feet.y <= Rect.yMax + 1f && feet.y >= Rect.yMin - 1f && feet.x >= Rect.xMin && feet.x <= Rect.xMax;

        /// <summary>Horizontal drag (px/s) this zone puts on feet standing on it (conveyor belt, todo-playtest-2026-12-05 6c).</summary>
        public float PushVelocity(Vector2 feet, bool grounded) =>
            Def != null && Def.pushSpeed > 0f && ContainsFeet(feet, grounded) ? Def.pushSpeed * PushDir : 0f;

        public bool Overlaps(Rect box)
        {
            if (Kind == ZoneKind.Cloud)
            {
                var p = new Vector2(Mathf.Clamp(CenterPx.x, box.xMin, box.xMax), Mathf.Clamp(CenterPx.y, box.yMin, box.yMax));
                return (p - CenterPx).sqrMagnitude <= Radius * Radius;
            }
            return Rect.Overlaps(box);
        }

        public void Destroy() { Dead = true; if (Sr != null) Object.Destroy(Sr.gameObject); Sr = null; }
    }

    public enum ProjKind { Bolt, Vinegar, Wave }

    /// <summary>Player bolt, boss vinegar ball, slam ground wave.</summary>
    public sealed class Projectile
    {
        public ProjKind Kind; public Vector2 Pos, Vel; public float Damage, Radius, Life, Height; public DeathCause Cause;
        public bool Gravity; public SpriteRenderer Sr; public bool Dead; public AttackDefinition Attack;
        public AnimationClip HitFx; // played where it lands or hits Torun
        /// <summary>Added to Pos when drawing, so art with a bottom pivot is centred on the hurt circle (6b).</summary>
        public Vector2 SpriteOffset;
        public void Destroy() { Dead = true; if (Sr != null) Object.Destroy(Sr.gameObject); Sr = null; }
    }

    /// <summary>Heal / mana orb (design §3 Küreler, §5 magnet / repel / no heal pickup).</summary>
    public sealed class Orb : Body
    {
        public bool Heal; public float Life;
        public Orb(Level l, bool heal, Vector2 pos, Vector2 vel)
        {
            L = l; Heal = heal; Pos = pos; Vel = vel; Size = new Vector2(6f, 6f); Life = l.Data.Rules.orbLifetime;
            var rules = l.Data.Rules;
            InitVisual(heal ? "HealOrb" : "ManaOrb", heal ? Vis.Pick(rules.healOrbSprite, PlaceholderArt.HealOrb) : Vis.Pick(rules.manaOrbSprite, PlaceholderArt.ManaOrb), Order.Projectile);
            Sr.transform.localPosition = Vis.ToWorld(Center);
        }
        public override void Sync() { if (Go != null) Go.transform.position = Vis.ToWorld(Center + new Vector2(0f, Mathf.Sin(L.Time * 5f + Pos.x) * 1.5f)); }
    }

    /// <summary>
    /// Küflü şişe rafı (design §7.3): while Torun is within triggerRange horizontally (and in the same section band),
    /// drops one bottle every seeded intervalMin..intervalMax s. Telegraph: shelf shakes + ground shadow.
    /// Impact: damage (Crush, overhead) then spawnsOnImpact (poison cloud).
    /// </summary>
    public sealed class BottleShelf
    {
        enum S { Wait, Telegraph, Falling }
        readonly Level _l; readonly HazardDefinition _def; readonly Vector2 _anchor; readonly float _floorY;
        readonly SpriteRenderer _shelf; SpriteRenderer _shadow, _bottle;
        S _s = S.Wait; float _t; Vector2 _bPos; float _bVy;

        public BottleShelf(Level l, HazardDefinition def, Vector2 anchorTop)
        {
            _l = l; _def = def; _anchor = anchorTop;
            float d = l.Map.Raycast(anchorTop + new Vector2(0f, -8f), Vector2.down, 400f, out _);
            _floorY = anchorTop.y - 8f - d;
            _shelf = Vis.Sprite(l.Root, "BottleShelf", Vis.Pick(def.sprite, PlaceholderArt.Shelf), Order.Prop, anchorTop);
            _t = NextInterval();
        }

        float NextInterval() => _l.Rng.Range(_def.intervalMin > 0f ? _def.intervalMin : 4f, _def.intervalMax > 0f ? _def.intervalMax : 7f);
        float TelegraphTime => (_def.telegraph > 0f ? _def.telegraph : 0.7f) + (_l.Has(HeirloomBehaviour.WideLight) ? _l.P(HeirloomBehaviour.WideLight).telegraphEarly : 0f);

        bool PlayerInRange()
        {
            var p = _l.Player; if (p == null) return false;
            return Mathf.Abs(p.Pos.x - _anchor.x) <= _def.triggerRange && p.Pos.y <= _anchor.y && p.Pos.y >= _floorY - 8f;
        }

        public void Tick(float dt)
        {
            switch (_s)
            {
                case S.Wait:
                    _shelf.transform.position = Vis.ToWorld(_anchor);
                    if (!PlayerInRange()) break;
                    _t -= dt;
                    if (_t <= 0f)
                    {
                        _s = S.Telegraph; _t = TelegraphTime;
                        _shadow = Vis.Sprite(_l.Root, "BottleShadow", Vis.Pick(_def.telegraphSprite, PlaceholderArt.Shadow), Order.Telegraph, new Vector2(_anchor.x, _floorY));
                    }
                    break;
                case S.Telegraph:
                    _t -= dt;
                    _shelf.transform.position = Vis.ToWorld(_anchor + new Vector2(Mathf.Sin(_l.Time * 60f) * 1f, 0f));
                    if (_shadow != null) _shadow.transform.localScale = new Vector3(0.6f + 0.4f * (1f - _t / TelegraphTime), 1f, 1f);
                    if (_t <= 0f)
                    {
                        _s = S.Falling; _bPos = _anchor + new Vector2(0f, -8f); _bVy = 0f;
                        _bottle = Vis.Sprite(_l.Root, "Bottle", PlaceholderArt.Bottle, Order.Projectile, _bPos);
                    }
                    break;
                case S.Falling:
                    _bVy -= _l.Data.Tuning.gravity * dt;
                    _bPos.y += _bVy * dt;
                    _bottle.transform.position = Vis.ToWorld(_bPos);
                    var box = new Rect(_bPos.x - 2f, _bPos.y - 4f, 4f, 8f);
                    var p = _l.Player;
                    bool hitPlayer = p != null && !p.Dead && box.Overlaps(p.Box);
                    if (hitPlayer || _bPos.y - 4f <= _floorY)
                    {
                        if (hitPlayer) p.Hurt(_def.damage, _def.deathCause, _bPos, new Vector2(60f, -60f), true);
                        if (_def.spawnsOnImpact != null) _l.SpawnCloud(_def.spawnsOnImpact, new Vector2(_bPos.x, Mathf.Max(_floorY, _bPos.y - 4f)));
                        if (_def.activeClip != null) _l.PlayFx(_def.activeClip, new Vector2(_bPos.x, Mathf.Max(_floorY, _bPos.y - 4f)));
                        else _l.Burst(PlaceholderArt.Ring(10), new Vector2(_bPos.x, _bPos.y), 0.25f, new Color(0.5f, 0.9f, 0.3f));
                        Object.Destroy(_bottle.gameObject); _bottle = null;
                        if (_shadow != null) Object.Destroy(_shadow.gameObject); _shadow = null;
                        _s = S.Wait; _t = NextInterval();
                    }
                    break;
            }
        }
    }
}

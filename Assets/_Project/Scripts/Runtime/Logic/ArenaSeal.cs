using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>States of the boss-room doorway.</summary>
    public enum SealState { Open = 0, Closing = 1, Sealed = 2, Opening = 3 }

    /// <summary>Per-frame facts the seal needs; the level fills it after all bodies moved.</summary>
    public struct SealInput
    {
        /// <summary>Torun's whole box is past the doorway, inside the arena.</summary>
        public bool PlayerFullyInside;
        /// <summary>Any body (Torun, enemy, boss) overlaps the doorway tiles: closing is deferred so nothing gets trapped.</summary>
        public bool DoorBlocked;
        /// <summary>The floor's boss exists and is not defeated.</summary>
        public bool BossAlive;
    }

    /// <summary>
    /// Boss-room seal state machine (user decision B, camera + seal task). Transition table:
    /// <code>
    /// Open    --(enabled, boss alive, not released, player fully inside, doorway clear)--> Closing
    /// Closing --(progress reaches 1)--> Sealed
    /// Closing/Sealed --(boss no longer alive)--> Opening (latches Released: never closes again)
    /// Opening --(progress reaches 0)--> Open
    /// Open    --(boss no longer alive)--> Open (latches Released)
    /// </code>
    /// The doorway is solid while Closing or Sealed (Opening is already passable). Pure C#, no engine objects.
    /// </summary>
    public sealed class ArenaSeal
    {
        readonly bool _enabled;
        readonly float _tween;

        /// <summary>Current state.</summary>
        public SealState State { get; private set; } = SealState.Open;
        /// <summary>Visual closed amount, 0 = open, 1 = fully closed.</summary>
        public float Progress { get; private set; }
        /// <summary>True once the boss was seen dead; the seal never closes again.</summary>
        public bool Released { get; private set; }
        /// <summary>The doorway blocks movement.</summary>
        public bool IsSolid => State == SealState.Closing || State == SealState.Sealed;

        /// <param name="enabled">False when the floor has no doorway (bossDoor empty).</param>
        /// <param name="tweenSeconds">Closing / opening time (0 = instant).</param>
        public ArenaSeal(bool enabled, float tweenSeconds)
        {
            _enabled = enabled; _tween = Mathf.Max(0f, tweenSeconds);
        }

        /// <summary>Advances by gameplay dt (0 on frozen frames: only the decision runs, the tween holds).</summary>
        public void Tick(float dt, SealInput input)
        {
            if (!_enabled) return;
            if (!input.BossAlive)
            {
                Released = true;
                if (State == SealState.Closing || State == SealState.Sealed) State = SealState.Opening;
            }
            switch (State)
            {
                case SealState.Open:
                    if (!Released && input.PlayerFullyInside && !input.DoorBlocked) { State = SealState.Closing; Progress = 0f; }
                    break;
                case SealState.Opening:
                    Progress = _tween <= 0f ? 0f : Mathf.Max(0f, Progress - dt / _tween);
                    if (Progress <= 0f) State = SealState.Open;
                    return;
            }
            if (State == SealState.Closing)
            {
                Progress = _tween <= 0f ? 1f : Mathf.Min(1f, Progress + dt / _tween);
                if (Progress >= 1f) State = SealState.Sealed;
            }
        }

        /// <summary>
        /// True when the whole <paramref name="box"/> lies inside <paramref name="arena"/> and entirely on the arena side of
        /// <paramref name="door"/> (never while it still touches the doorway).
        /// </summary>
        public static bool IsFullyInside(Rect box, Rect door, Rect arena)
        {
            bool arenaRight = arena.center.x > door.center.x;
            bool pastDoor = arenaRight ? box.xMin >= door.xMax - 0.001f : box.xMax <= door.xMin + 0.001f;
            return pastDoor && box.xMin >= arena.xMin && box.xMax <= arena.xMax && box.yMin >= arena.yMin && box.yMax <= arena.yMax;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Screens the game moves through. Owned by <see cref="GameSession"/>.</summary>
    public enum GamePhase { Title, Opening, Hub, Playing, Wheel, GameOver, SliceEnd }

    /// <summary>
    /// The contract between gameplay (Scripts/Runtime/Gameplay) and UI (Scripts/Runtime/UI).
    /// Gameplay reports facts (damage, death, floor entered, boss defeated); UI shows screens and
    /// calls the Request* methods when the player confirms. Neither side references the other.
    /// </summary>
    public sealed class GameSession
    {
        /// <summary>All data assets.</summary>
        public GameDatabase Db { get; }
        /// <summary>Current run; replaced on restart.</summary>
        public RunState Run { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Title;
        /// <summary>The outcome of the last death, for the wheel, hub and game-over screens.</summary>
        public DeathOutcome LastDeath { get; private set; }
        /// <summary>Floor the player is on (0 = hub).</summary>
        public int CurrentFloor { get; private set; }

        // Live player values, written by gameplay every frame, read by the HUD.
        public float Hp, MaxHp, Mana, ManaMax;
        /// <summary>Boss bar: null when no boss fight is active.</summary>
        public string BossName; public float BossHp, BossMaxHp, BossArmor, BossMaxArmor;

        public event Action<GamePhase> PhaseChanged;
        /// <summary>Gameplay listens: rebuild the floor for this index (0 = hub) and place the player.</summary>
        public event Action<int> FloorRequested;
        /// <summary>A floor banner / short toast for the HUD.</summary>
        public event Action<string> Toast;

        public GameSession(GameDatabase db)
        {
            Db = db ?? throw new ArgumentNullException(nameof(db));
            NewRun(0);
        }

        public RunConfig BuildConfig() => new RunConfig
        {
            Rules = Db.runRules, Wheel = Db.wheelTuning, WitchNotes = Db.witchNotes,
            Dialogue = Db.dialogue, Floors = Db.floors
        };

        void NewRun(int runIndex) { Run = new RunState(BuildConfig(), runIndex); LastDeath = null; }

        void SetPhase(GamePhase p) { Phase = p; PhaseChanged?.Invoke(p); }

        /// <summary>Current derived stats (heirlooms, floors applied).</summary>
        public PlayerStats Stats(IReadOnlyList<HeirloomModifiers> temporary = null) => Run.ComputeStats(Db.playerTuning, temporary);

        // ---- UI calls these ----
        public void RequestStart() => SetPhase(GamePhase.Opening);
        public void RequestOpeningDone() => GoToHub();
        /// <summary>Hub door: enter the highest floor reached (at least 1).</summary>
        public void RequestEnterTower() { EnterFloor(Mathf.Max(1, Run.HighestFloor)); }
        public void RequestWheelDone() => GoToHub();
        public void RequestRestart() { NewRun(Run.RunIndex + 1); SetPhase(GamePhase.Title); }
        public void RequestTitle() { NewRun(Run.RunIndex + 1); SetPhase(GamePhase.Title); }

        // ---- Gameplay calls these ----
        public void ReportFloorEntered(int floorIndex, string displayName)
        {
            CurrentFloor = floorIndex; Run.EnterFloor(floorIndex);
            if (!string.IsNullOrEmpty(displayName)) Toast?.Invoke(displayName);
        }
        public void ReportToast(string text) => Toast?.Invoke(text);
        /// <summary>The player died. Resolves the death and moves to the wheel (or game over).</summary>
        public void ReportPlayerDied(DeathCause cause, Vector2 position)
        {
            if (Phase != GamePhase.Playing) return;
            LastDeath = Run.ResolveDeath(cause, CurrentFloor, position);
            SetPhase(LastDeath.IsGameOver ? GamePhase.GameOver : GamePhase.Wheel);
        }
        /// <summary>The floor's boss died and its exit was reached on a slice-end floor.</summary>
        public void ReportSliceEnd() => SetPhase(GamePhase.SliceEnd);

        void GoToHub() { CurrentFloor = 0; FloorRequested?.Invoke(0); SetPhase(GamePhase.Hub); }
        void EnterFloor(int floor) { FloorRequested?.Invoke(floor); SetPhase(GamePhase.Playing); }
    }
}

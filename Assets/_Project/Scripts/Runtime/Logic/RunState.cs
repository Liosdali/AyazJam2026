using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>Everything a run needs, injected (no singletons, no scene lookups).</summary>
    public sealed class RunConfig
    {
        public RunRules Rules;
        public WheelTuning Wheel;
        public WitchNotes WitchNotes;
        public DialogueLibrary Dialogue;
        /// <summary>Floors by <see cref="FloorDefinition.floorIndex"/>; may be empty.</summary>
        public IReadOnlyList<FloorDefinition> Floors = Array.Empty<FloorDefinition>();

        /// <summary>Returns the floor with the given index, or null.</summary>
        public FloorDefinition GetFloor(int floorIndex)
        {
            if (Floors == null) return null;
            for (int i = 0; i < Floors.Count; i++)
                if (Floors[i] != null && Floors[i].floorIndex == floorIndex) return Floors[i];
            return null;
        }
    }

    /// <summary>A permanent "N. denemede burada düştün" marker. Survives floor resets.</summary>
    public readonly struct DeathMarker
    {
        public readonly int FloorIndex;
        public readonly Vector2 Position;
        /// <summary>The attempt Torun died in (1-based).</summary>
        public readonly int Attempt;
        public readonly DeathCause Cause;

        /// <summary>Creates a marker.</summary>
        public DeathMarker(int floorIndex, Vector2 position, int attempt, DeathCause cause)
        {
            FloorIndex = floorIndex; Position = position; Attempt = attempt; Cause = cause;
        }
    }

    /// <summary>The result of resolving one death (design §4.1). Presentation plays it step by step.</summary>
    public sealed class DeathOutcome
    {
        public DeathCause Cause;
        public int FloorIndex;
        public Vector2 Position;
        public DeathMarker Marker;
        public int DeathCount;
        public int StonesLeft;
        /// <summary>True on the last stone: show the skeleton screen, no wheel.</summary>
        public bool IsGameOver;
        public WitchNoteChoice WitchNote;
        /// <summary>Null on game over or when the pool was empty.</summary>
        public WheelResult Wheel;
        public HeirloomDefinition ChosenHeirloom;
        /// <summary>"Yeni miras eklendiğinde" note, always on the wheel card.</summary>
        public DialogueLine NewHeirloomNote;
        /// <summary>Dede's hub dialogue; null on game over.</summary>
        public DedeSequence Dede;
        /// <summary>Floor the tower door leads to after resurrection.</summary>
        public int RespawnFloor;
    }

    /// <summary>
    /// The state of one run: stones, owned heirlooms, markers, and death resolution in the exact order of design §4.1.
    /// Plain C#; owns the run's single <see cref="SeededRandom"/>.
    /// </summary>
    public sealed class RunState
    {
        private readonly RunConfig _config;
        private readonly SeededRandom _rng;
        private readonly List<HeirloomDefinition> _owned = new List<HeirloomDefinition>();
        private readonly List<DeathMarker> _markers = new List<DeathMarker>();
        private readonly Dictionary<int, int> _deathsPerFloor = new Dictionary<int, int>();

        /// <summary>Starts run <paramref name="runIndex"/> (0 = first). Seed = RunRules.seed + runIndex.</summary>
        public RunState(RunConfig config, int runIndex = 0)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            if (config.Rules == null) throw new ArgumentException("RunConfig.Rules is required", nameof(config));
            if (config.Wheel == null) throw new ArgumentException("RunConfig.Wheel is required", nameof(config));
            RunIndex = runIndex;
            Seed = SeedForRun(config.Rules.seed, runIndex);
            _rng = new SeededRandom(Seed);
            HighestFloor = 1;
            if (config.Rules.startingHeirlooms != null)
                foreach (var h in config.Rules.startingHeirlooms)
                    if (h != null && !_owned.Contains(h)) _owned.Add(h);
        }

        /// <summary>Seed for a restart: seed + run (design §4.1 step 3).</summary>
        public static int SeedForRun(int baseSeed, int runIndex) => unchecked(baseSeed + runIndex);

        public int RunIndex { get; }
        public int Seed { get; }
        /// <summary>The run's RNG; gameplay systems share it so the whole run is reproducible.</summary>
        public SeededRandom Random => _rng;
        public int DeathCount { get; private set; }
        public int StonesLeft => Mathf.Max(0, _config.Rules.maxStones - DeathCount);
        /// <summary>Current attempt number, 1-based.</summary>
        public int Attempt => DeathCount + 1;
        public bool IsGameOver { get; private set; }
        public int HighestFloor { get; private set; }
        /// <summary>Heirlooms granted by the wheel (not starting ones).</summary>
        public int WheelGrantedCount { get; private set; }
        public bool StackLinePlayed { get; private set; }
        public IReadOnlyList<HeirloomDefinition> OwnedHeirlooms => _owned;
        public IReadOnlyList<DeathMarker> DeathMarkers => _markers;

        /// <summary>Records reaching a floor; the tower door leads to the highest one.</summary>
        public void EnterFloor(int floorIndex)
        {
            if (floorIndex > HighestFloor) HighestFloor = floorIndex;
        }

        /// <summary>Markers on one floor.</summary>
        public List<DeathMarker> GetMarkersForFloor(int floorIndex)
        {
            var list = new List<DeathMarker>();
            foreach (var m in _markers)
                if (m.FloorIndex == floorIndex) list.Add(m);
            return list;
        }

        /// <summary>Current stats with owned heirlooms and the death count.</summary>
        public PlayerStats ComputeStats(PlayerTuning tuning, IReadOnlyList<HeirloomModifiers> temporary = null) =>
            StatCalculator.Compute(tuning, _config.Rules, _owned, DeathCount, temporary);

        /// <summary>Resolves a death in design §4.1 order. The wheel never causes game over; only the stone count does.</summary>
        public DeathOutcome ResolveDeath(DeathCause cause, int floorIndex, Vector2 position)
        {
            if (IsGameOver) throw new InvalidOperationException("Run is over; start a new RunState.");
            var rules = _config.Rules;

            // 1. record
            var outcome = new DeathOutcome { Cause = cause, FloorIndex = floorIndex, Position = position };

            // 2. stone cracks, permanent marker
            DeathCount++;
            _deathsPerFloor.TryGetValue(floorIndex, out int floorDeaths);
            _deathsPerFloor[floorIndex] = ++floorDeaths;
            var marker = new DeathMarker(floorIndex, position, DeathCount, cause);
            _markers.Add(marker);
            outcome.Marker = marker;
            outcome.DeathCount = DeathCount;
            outcome.StonesLeft = StonesLeft;

            // 3. game over
            if (StonesLeft == 0)
            {
                IsGameOver = true;
                outcome.IsGameOver = true;
                outcome.WitchNote = NoteSelector.Select(0, DeathCount, floorIndex, _config.WitchNotes, rules.dedeRefNoteChance, _rng);
                outcome.RespawnFloor = HighestFloor;
                return outcome;
            }

            // 4. witch note
            var floor = _config.GetFloor(floorIndex);
            outcome.WitchNote = NoteSelector.Select(StonesLeft, DeathCount, floorIndex, _config.WitchNotes, rules.dedeRefNoteChance, _rng,
                floor != null ? floor.witchNote : null);

            // 5. wheel (result decided here, before any animation)
            var wheel = WheelSpinner.Spin(rules.heirloomPool, _owned, cause, _config.Wheel, _rng);
            outcome.NewHeirloomNote = _config.WitchNotes != null ? _config.WitchNotes.newHeirloom : null;

            // 6. heirloom sticks
            if (!wheel.IsSkipped)
            {
                outcome.Wheel = wheel;
                outcome.ChosenHeirloom = wheel.Chosen;
                _owned.Add(wheel.Chosen);
                WheelGrantedCount++;
            }

            // 7. hearth: Dede
            var dialogue = _config.Dialogue;
            var dede = DedeLineSelector.Select(StonesLeft, floorDeaths == 1, outcome.ChosenHeirloom, WheelGrantedCount, StackLinePlayed,
                rules.stackLineThreshold, dialogue != null ? dialogue.lastStone : null, floor != null ? floor.dedeDialogue : null,
                dialogue != null ? dialogue.stackLine : null);
            if (dede.PlayedStackLine) StackLinePlayed = true;
            outcome.Dede = dede;

            // 8. tower door
            outcome.RespawnFloor = HighestFloor;
            return outcome;
        }
    }
}

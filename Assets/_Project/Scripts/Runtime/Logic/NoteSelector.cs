namespace IstenmeyenMiras
{
    /// <summary>Which witch note was chosen.</summary>
    public enum WitchNoteKind { GameOver = 0, LastStone = 1, FirstDeath = 2, DedeRef = 3, Floor = 4 }

    /// <summary>A chosen witch note.</summary>
    public readonly struct WitchNoteChoice
    {
        public readonly WitchNoteKind Kind;
        public readonly DialogueLine Line;

        /// <summary>Creates a choice.</summary>
        public WitchNoteChoice(WitchNoteKind kind, DialogueLine line) { Kind = kind; Line = line; }
    }

    /// <summary>
    /// Witch note selection, first match wins (design §4.3): stones==0 → Son ölüm · stones==1 → Son hakka kalınca ·
    /// deathCount==1 → İlk ölüm · seeded chance → Dede göndermesi · otherwise the floor note.
    /// The RNG is rolled only when the first three rules do not match.
    /// </summary>
    public static class NoteSelector
    {
        /// <summary>Selects the death-screen note.</summary>
        /// <param name="floorNoteOverride">FloorDefinition.witchNote; used instead of WitchNotes.floorNotes when not empty.</param>
        public static WitchNoteChoice Select(int stones, int deathCount, int floorIndex, WitchNotes notes, float dedeRefChance,
            SeededRandom rng, DialogueLine floorNoteOverride = null)
        {
            if (stones <= 0) return new WitchNoteChoice(WitchNoteKind.GameOver, notes != null ? notes.gameOver : null);
            if (stones == 1) return new WitchNoteChoice(WitchNoteKind.LastStone, notes != null ? notes.lastStone : null);
            if (deathCount == 1) return new WitchNoteChoice(WitchNoteKind.FirstDeath, notes != null ? notes.firstDeath : null);
            if (rng != null && rng.Chance(dedeRefChance)) return new WitchNoteChoice(WitchNoteKind.DedeRef, notes != null ? notes.dedeRef : null);

            DialogueLine floor = floorNoteOverride != null && !floorNoteOverride.IsEmpty
                ? floorNoteOverride
                : notes != null ? notes.GetFloorNote(floorIndex) : null;
            return new WitchNoteChoice(WitchNoteKind.Floor, floor);
        }
    }
}

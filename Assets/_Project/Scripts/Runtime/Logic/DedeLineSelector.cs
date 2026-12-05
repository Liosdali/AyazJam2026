using System.Collections.Generic;

namespace IstenmeyenMiras
{
    /// <summary>A block of Dede's hub dialogue.</summary>
    public enum DedeBlockKind { LastStone = 0, FloorDialogue = 1, HeirloomBark = 2, StackLine = 3 }

    /// <summary>The ordered dialogue Dede plays at the hearth after a death.</summary>
    public sealed class DedeSequence
    {
        /// <summary>Blocks in play order.</summary>
        public readonly List<DedeBlockKind> Blocks = new List<DedeBlockKind>();
        /// <summary>All lines in play order (each line may still be split into bubbles by <see cref="BubbleSplitter"/>).</summary>
        public readonly List<DialogueLine> Lines = new List<DialogueLine>();
        /// <summary>True when the stack line was included; the caller marks it as played for the run.</summary>
        public bool PlayedStackLine;
    }

    /// <summary>
    /// Dede line order (design §4.3): 1) last stone dialogue if stones==1, else the floor dialogue if this is the first
    /// death on that floor; 2) the new heirloom's bark; 3) the stack line once per run when wheel-granted heirlooms ≥ threshold.
    /// </summary>
    public static class DedeLineSelector
    {
        /// <summary>Builds the sequence.</summary>
        public static DedeSequence Select(int stones, bool firstDeathOnFloor, HeirloomDefinition newHeirloom, int wheelGrantedCount,
            bool stackLineAlreadyPlayed, int stackLineThreshold, DialogueSet lastStoneSet, DialogueSet floorSet, DialogueSet stackSet)
        {
            var seq = new DedeSequence();
            if (stones == 1)
                AddSet(seq, DedeBlockKind.LastStone, lastStoneSet);
            else if (firstDeathOnFloor)
                AddSet(seq, DedeBlockKind.FloorDialogue, floorSet);

            if (newHeirloom != null && newHeirloom.dedeBark != null && !newHeirloom.dedeBark.IsEmpty)
            {
                seq.Blocks.Add(DedeBlockKind.HeirloomBark);
                seq.Lines.Add(newHeirloom.dedeBark);
            }

            if (wheelGrantedCount >= stackLineThreshold && !stackLineAlreadyPlayed)
            {
                AddSet(seq, DedeBlockKind.StackLine, stackSet);
                seq.PlayedStackLine = true;
            }
            return seq;
        }

        private static void AddSet(DedeSequence seq, DedeBlockKind kind, DialogueSet set)
        {
            seq.Blocks.Add(kind);
            if (set == null || set.lines == null) return;
            foreach (var line in set.lines)
                if (line != null) seq.Lines.Add(line);
        }
    }
}

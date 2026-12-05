using System.Collections.Generic;
using System.Text;

namespace IstenmeyenMiras
{
    /// <summary>
    /// Lines and wheels the player has already seen this app session (design/gdd/dynamic-flow.md §3.11).
    /// Survives NewRun; not saved to disk. Lines are keyed by reference.
    /// </summary>
    public sealed class SeenLog
    {
        readonly HashSet<DialogueLine> _seen = new HashSet<DialogueLine>();

        /// <summary>True when this exact line was already shown.</summary>
        public bool IsSeen(DialogueLine line) => line != null && _seen.Contains(line);
        /// <summary>Call when a line starts showing.</summary>
        public void MarkSeen(DialogueLine line) { if (line != null) _seen.Add(line); }
        /// <summary>How many wheel spins were shown so far.</summary>
        public int WheelSpinsShown { get; private set; }
        /// <summary>Call when a wheel spin starts showing.</summary>
        public void MarkWheelShown() => WheelSpinsShown++;
    }

    /// <summary>
    /// Which lines may be skipped (design/gdd/dynamic-flow.md §3.11): first-time story lines can only be sped up,
    /// seen lines and lines flagged <see cref="DialogueLine.skippableUnseen"/> can be skipped.
    /// </summary>
    public static class LineGate
    {
        /// <summary>True when the line may be skipped: already seen, or not a story line.</summary>
        public static bool Skippable(bool seen, bool story) => seen || !story;

        /// <summary>A story line is any real line not flagged <see cref="DialogueLine.skippableUnseen"/>.</summary>
        public static bool IsStory(DialogueLine line) => line != null && !line.skippableUnseen;
    }

    /// <summary>Typewriter counter: how many visible (non-tag) characters are shown (design/gdd/dynamic-flow.md §3.11).</summary>
    public sealed class TextReveal
    {
        float _shown, _cps;

        /// <summary>Total visible characters of the current text.</summary>
        public int Length { get; private set; }
        /// <summary>Visible characters shown so far, 0..Length.</summary>
        public int Visible => _shown >= Length ? Length : (int)_shown;
        /// <summary>True when all characters are shown.</summary>
        public bool Complete => _shown >= Length;

        /// <summary>Starts a new text. <paramref name="charsPerSecond"/> &lt;= 0 shows it all at once.</summary>
        public void Start(int length, float charsPerSecond)
        {
            Length = length < 0 ? 0 : length;
            _cps = charsPerSecond;
            _shown = charsPerSecond > 0f ? 0f : Length;
        }

        /// <summary>Advances by real (unscaled) time; <paramref name="speedMult"/> speeds it up (e.g. while held).</summary>
        public void Tick(float dtUnscaled, float speedMult = 1f)
        {
            if (Complete || dtUnscaled <= 0f) return;
            _shown += dtUnscaled * _cps * (speedMult > 1f ? speedMult : 1f);
            if (_shown > Length) _shown = Length;
        }

        /// <summary>Shows everything now.</summary>
        public void CompleteNow() => _shown = Length;
    }

    /// <summary>
    /// Hold-to-skip (design/gdd/dynamic-flow.md §3.11, engine notes REQUIRED 4). Only a press that STARTS after
    /// <see cref="Reset"/> counts: a key still held from the previous bubble must be released first.
    /// </summary>
    public sealed class HoldGate
    {
        const float MinHold = 0.01f;
        readonly float _holdSeconds;
        float _held;
        bool _armed, _pressing, _fired;

        /// <summary>Creates a gate that fires after <paramref name="holdSeconds"/> of holding. Starts unarmed.</summary>
        public HoldGate(float holdSeconds) { _holdSeconds = holdSeconds > MinHold ? holdSeconds : MinHold; }

        /// <summary>True on the tick an armed press was released before it fired (a short tap).</summary>
        public bool Tapped { get; private set; }

        /// <summary>Seconds the current armed press has been held.</summary>
        public float HeldSeconds => _held;

        /// <summary>Call when a new bubble appears: a press already down is ignored until released.</summary>
        public void Reset() { _armed = false; _pressing = false; _fired = false; _held = 0f; Tapped = false; }

        /// <summary>Returns true exactly once, on the tick the armed hold reaches the hold time. Releasing resets it.</summary>
        public bool Tick(bool held, float dtUnscaled)
        {
            Tapped = false;
            if (!held)
            {
                if (_pressing && !_fired) Tapped = true;
                _armed = true; _pressing = false; _fired = false; _held = 0f;
                return false;
            }
            if (!_armed) return false;
            _pressing = true;
            if (dtUnscaled > 0f) _held += dtUnscaled;
            if (_fired || _held < _holdSeconds) return false;
            _fired = true;
            return true;
        }
    }

    /// <summary>What a bubble should do this frame.</summary>
    public enum BubbleCommand { None, RevealAll, Advance, SkipSeen }

    /// <summary>Input → bubble command (design/gdd/dynamic-flow.md §3.11).</summary>
    public static class BubbleAdvance
    {
        /// <summary>
        /// Skippable bubbles: skip or hold → <see cref="BubbleCommand.SkipSeen"/> at once (one key, even mid-reveal).
        /// Otherwise an unfinished reveal turns any input into <see cref="BubbleCommand.RevealAll"/>; a finished one
        /// advances on confirm. A first-time story line is never skipped: skip/hold only reveal it.
        /// </summary>
        public static BubbleCommand Decide(bool revealComplete, bool skippable, bool confirm, bool skip, bool holdFired)
        {
            if (skippable && (skip || holdFired)) return BubbleCommand.SkipSeen;
            if (!revealComplete) return confirm || skip || holdFired ? BubbleCommand.RevealAll : BubbleCommand.None;
            return confirm ? BubbleCommand.Advance : BubbleCommand.None;
        }
    }

    /// <summary>Death-flow pacing (design/gdd/dynamic-flow.md §3.11). The wheel result never changes, only its animation.</summary>
    public static class WheelPacing
    {
        /// <summary>First wheel spins for the full time, later wheels for base × <paramref name="laterMult"/>.</summary>
        public static float SpinDuration(float baseDuration, int wheelsShown, float laterMult) =>
            wheelsShown <= 0 ? baseDuration : baseDuration * laterMult;

        /// <summary>Typewriter speed: seen text types <paramref name="seenMult"/> times faster.</summary>
        public static float RevealCps(float baseCps, bool seen, float seenMult) => seen ? baseCps * seenMult : baseCps;

        /// <summary>Clamps a UI frame delta to [0, max] so a focus-loss spike never skips a whole reveal (engine notes 10).</summary>
        public static float ClampUiDelta(float dtUnscaled, float maxDelta) =>
            dtUnscaled < 0f ? 0f : (dtUnscaled > maxDelta ? maxDelta : dtUnscaled);
    }

    /// <summary>
    /// Partial reveal for legacy rich text without moving words (engine notes REQUIRED 5): the full text is laid out
    /// and the unrevealed tail is made transparent. Tags are kept and properly nested; only visible characters count.
    /// </summary>
    public static class RichReveal
    {
        /// <summary>Transparent colour tag used for hidden characters.</summary>
        public const string HideOpen = "<color=#00000000>";
        /// <summary>Closes <see cref="HideOpen"/>.</summary>
        public const string HideClose = "</color>";

        static readonly string[] TagNames = { "b", "i", "size", "color", "material", "quad" };

        /// <summary>Length of the rich-text tag starting at <paramref name="i"/>, or 0 when it is not a tag.</summary>
        public static int TagLength(string s, int i)
        {
            if (s[i] != '<') return 0;
            int close = s.IndexOf('>', i + 1);
            if (close < 0) return 0;
            int start = i + 1;
            if (start < close && s[start] == '/') start++;
            foreach (var name in TagNames)
            {
                if (close - start < name.Length || string.CompareOrdinal(s, start, name, 0, name.Length) != 0) continue;
                int after = start + name.Length;
                if (after == close || s[after] == '=') return close - i + 1;
            }
            return 0;
        }

        /// <summary>Visible (non-tag) characters in <paramref name="rich"/>.</summary>
        public static int VisibleLength(string rich)
        {
            if (string.IsNullOrEmpty(rich)) return 0;
            int n = 0;
            for (int i = 0; i < rich.Length;)
            {
                int t = TagLength(rich, i);
                if (t > 0) { i += t; continue; }
                n++; i++;
            }
            return n;
        }

        /// <summary>
        /// Returns <paramref name="rich"/> with every visible character after the first <paramref name="visible"/>
        /// wrapped in a transparent colour. Each hidden run is closed before a tag and reopened after it.
        /// </summary>
        public static string Apply(string rich, int visible)
        {
            if (string.IsNullOrEmpty(rich)) return rich ?? "";
            if (visible >= VisibleLength(rich)) return rich;
            var sb = new StringBuilder(rich.Length + 64);
            int shown = 0;
            bool open = false;
            for (int i = 0; i < rich.Length;)
            {
                int t = TagLength(rich, i);
                if (t > 0)
                {
                    if (open) { sb.Append(HideClose); open = false; }
                    sb.Append(rich, i, t);
                    i += t;
                    continue;
                }
                if (shown >= visible && !open) { sb.Append(HideOpen); open = true; }
                sb.Append(rich[i]);
                shown++; i++;
            }
            if (open) sb.Append(HideClose);
            return sb.ToString();
        }
    }
}

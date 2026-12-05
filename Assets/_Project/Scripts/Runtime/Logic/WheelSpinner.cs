using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstenmeyenMiras
{
    /// <summary>One slice of the wheel.</summary>
    public readonly struct WheelSlice
    {
        public readonly HeirloomDefinition Heirloom;
        public readonly float Weight;
        public readonly bool Linked;

        /// <summary>Creates a slice.</summary>
        public WheelSlice(HeirloomDefinition heirloom, float weight, bool linked)
        {
            Heirloom = heirloom; Weight = weight; Linked = linked;
        }
    }

    /// <summary>
    /// The decided outcome of one wheel spin. Everything is fixed when this is created; the animation only reads it.
    /// Angles are in wheel space: slice i covers [i·SliceAngle, (i+1)·SliceAngle) degrees.
    /// </summary>
    public sealed class WheelResult
    {
        /// <summary>A result meaning the pool was empty and the wheel is skipped.</summary>
        public static readonly WheelResult Skipped = new WheelResult(Array.Empty<WheelSlice>(), -1, 0f, 0f);

        public readonly IReadOnlyList<WheelSlice> Slices;
        public readonly int ResultIndex;
        /// <summary>Wheel-space angle under the pointer when the wheel stops, [0, 360).</summary>
        public readonly float PointerAngle;
        /// <summary>Total degrees to rotate: full turns plus <see cref="PointerAngle"/>.</summary>
        public readonly float TotalRotation;

        /// <summary>Creates a result.</summary>
        public WheelResult(IReadOnlyList<WheelSlice> slices, int resultIndex, float pointerAngle, float totalRotation)
        {
            Slices = slices; ResultIndex = resultIndex; PointerAngle = pointerAngle; TotalRotation = totalRotation;
        }

        /// <summary>True when there was nothing to spin.</summary>
        public bool IsSkipped => ResultIndex < 0;
        /// <summary>The chosen heirloom, or null when skipped.</summary>
        public HeirloomDefinition Chosen => IsSkipped ? null : Slices[ResultIndex].Heirloom;
        /// <summary>Degrees per slice.</summary>
        public float SliceAngle => Slices.Count > 0 ? 360f / Slices.Count : 0f;

        /// <summary>
        /// Rotation (degrees) at <paramref name="elapsed"/> seconds of an ease-out spin lasting <paramref name="duration"/>.
        /// Pure: fast-forwarding only shortens the duration, the end value is always <see cref="TotalRotation"/>.
        /// </summary>
        public float RotationAt(float elapsed, float duration)
        {
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            return TotalRotation * eased;
        }

        /// <summary>Index of the slice under a wheel-space angle for a wheel with <paramref name="sliceCount"/> slices.</summary>
        public static int SliceIndexAt(float angle, int sliceCount)
        {
            if (sliceCount <= 0) return -1;
            float a = angle % 360f;
            if (a < 0f) a += 360f;
            int i = Mathf.FloorToInt(a / (360f / sliceCount));
            return Mathf.Clamp(i, 0, sliceCount - 1);
        }
    }

    /// <summary>Vasiyet Ruleti logic (design §4.2). Picks slices and the result with the seeded RNG before any animation.</summary>
    public static class WheelSpinner
    {
        /// <summary>Weight of an heirloom for a death cause.</summary>
        public static float WeightFor(HeirloomDefinition h, DeathCause cause, WheelTuning tuning) =>
            h.IsLinkedTo(cause) ? tuning.linkedWeight : tuning.unlinkedWeight;

        /// <summary>
        /// Builds min(sliceCount, unowned) slices by weighted draw without replacement, picks the result among
        /// them with the same weights, then the stop angle inside the chosen slice (± jitter).
        /// </summary>
        /// <param name="pool">All heirlooms the wheel may offer.</param>
        /// <param name="owned">Heirlooms already owned; never put on the wheel.</param>
        public static WheelResult Spin(IReadOnlyList<HeirloomDefinition> pool, IReadOnlyList<HeirloomDefinition> owned,
            DeathCause cause, WheelTuning tuning, SeededRandom rng)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var candidates = new List<HeirloomDefinition>();
            var weights = new List<float>();
            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    var h = pool[i];
                    if (h == null || Contains(owned, h) || candidates.Contains(h)) continue;
                    candidates.Add(h);
                    weights.Add(WeightFor(h, cause, tuning));
                }
            }

            int count = Mathf.Min(tuning.sliceCount, candidates.Count);
            if (count <= 0) return WheelResult.Skipped;

            var slices = new List<WheelSlice>(count);
            var sliceWeights = new List<float>(count);
            for (int s = 0; s < count; s++)
            {
                int idx = rng.WeightedIndex(weights);
                if (idx < 0) idx = 0; // all weights zero: fall back to order
                var h = candidates[idx];
                slices.Add(new WheelSlice(h, weights[idx], h.IsLinkedTo(cause)));
                sliceWeights.Add(weights[idx]);
                candidates.RemoveAt(idx);
                weights.RemoveAt(idx);
            }

            int result = rng.WeightedIndex(sliceWeights);
            if (result < 0) result = rng.Range(0, count);

            float jitter = Mathf.Clamp(tuning.jitter, 0f, 0.49f);
            float offset = rng.Range(-jitter, jitter);
            float sliceAngle = 360f / count;
            float pointer = (result + 0.5f + offset) * sliceAngle;
            float total = Mathf.Max(0, tuning.turns) * 360f + pointer;
            return new WheelResult(slices, result, pointer, total);
        }

        private static bool Contains(IReadOnlyList<HeirloomDefinition> list, HeirloomDefinition h)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == h) return true;
            return false;
        }
    }
}

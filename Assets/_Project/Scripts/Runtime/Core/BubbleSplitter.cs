using System.Collections.Generic;

namespace IstenmeyenMiras
{
    /// <summary>Splits a dialogue line into speech bubbles of at most N characters at word boundaries (design §4.3). Words are never changed.</summary>
    public static class BubbleSplitter
    {
        /// <summary>Default bubble length from design §4.3.</summary>
        public const int DefaultMaxChars = 120;

        /// <summary>Returns the bubbles for <paramref name="text"/>; a single word longer than the limit stays whole.</summary>
        public static List<string> Split(string text, int maxChars = DefaultMaxChars)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            string rest = text.Trim();
            while (rest.Length > maxChars)
            {
                int cut = rest.LastIndexOf(' ', maxChars);
                if (cut <= 0) cut = rest.IndexOf(' ');
                if (cut <= 0) break;
                result.Add(rest.Substring(0, cut).TrimEnd());
                rest = rest.Substring(cut + 1).TrimStart();
            }
            if (rest.Length > 0) result.Add(rest);
            return result;
        }
    }
}

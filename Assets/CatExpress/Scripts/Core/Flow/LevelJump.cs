using System;
using System.Collections.Generic;

namespace CatExpress.Core.Flow
{
    /// <summary>Turns what a developer types into a playlist index (used by the debug cheat panel).</summary>
    public static class LevelJump
    {
        /// <summary>A playlist number (1-based), an exact id, or part of one id.</summary>
        public static bool TryResolve(string input, IReadOnlyList<string> ids, out int index, out string error)
        {
            index = -1;
            error = null;
            input = input == null ? null : input.Trim();
            if (string.IsNullOrEmpty(input)) { error = "Type a level number or part of a level id."; return false; }
            if (ids == null || ids.Count == 0) { error = "The playlist is empty."; return false; }

            var isNumber = IsNumber(input, out var number);
            if (isNumber && number >= 1 && number <= ids.Count)
            {
                index = number - 1;
                return true;
            }

            for (var i = 0; i < ids.Count; i++)
            {
                if (!string.Equals(ids[i], input, StringComparison.OrdinalIgnoreCase)) continue;
                index = i;
                return true;
            }

            // A number outside the playlist may still be part of one id (for example 0128).
            var matches = Filter(ids, input);
            if (matches.Count == 1) { index = matches[0]; return true; }
            if (isNumber) { error = "Level numbers run from 1 to " + ids.Count + "."; return false; }
            error = matches.Count == 0 ? "No level matches '" + input + "'." : matches.Count + " levels match '" + input + "'; pick one from the list.";
            return false;
        }

        /// <summary>True for plain digits without a leading zero; "0019" is part of an id, not a number.</summary>
        public static bool IsNumber(string text, out int number)
        {
            number = 0;
            text = text == null ? null : text.Trim();
            return !string.IsNullOrEmpty(text) && text[0] != '0' && int.TryParse(text, out number);
        }

        /// <summary>Indexes of the ids that contain every space-separated word of the filter (case-insensitive).</summary>
        public static List<int> Filter(IReadOnlyList<string> ids, string filter)
        {
            var result = new List<int>();
            if (ids == null) return result;
            var words = (filter ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < ids.Count; i++)
            {
                var all = true;
                foreach (var word in words)
                {
                    if (ids[i].IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    all = false;
                    break;
                }

                if (all) result.Add(i);
            }

            return result;
        }

        /// <summary>The index a step lands on, held inside the playlist.</summary>
        public static int Step(int current, int delta, int count)
        {
            if (count <= 0) return 0;
            var target = current + delta;
            return target < 0 ? 0 : target >= count ? count - 1 : target;
        }
    }
}

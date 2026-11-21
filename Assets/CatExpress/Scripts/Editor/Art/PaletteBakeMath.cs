using UnityEngine;

namespace CatExpress.EditorTools.Art
{
    /// <summary>Interprets encoded RGB mask weights and composites the selected colors in linear light.</summary>
    internal static class PaletteBakeMath
    {
        public static Color32 Apply(Color32 mask, Color red, Color green, Color blue, Color neutral, Color linework,
            int neutralTolerance, int lineworkCutoff, float valuePower)
        {
            var minimum = Mathf.Min(mask.r, Mathf.Min(mask.g, mask.b));
            var maximum = Mathf.Max(mask.r, Mathf.Max(mask.g, mask.b));
            if (maximum <= lineworkCutoff)
                return Encode(linework, mask.a);

            var surface = neutral;
            var value = (float)maximum;
            if (maximum - minimum > neutralTolerance)
            {
                var redWeight = mask.r - minimum;
                var greenWeight = mask.g - minimum;
                var blueWeight = mask.b - minimum;
                value = redWeight + greenWeight + blueWeight + minimum;
                surface = (red * redWeight + green * greenWeight + blue * blueWeight + neutral * minimum) / value;
            }

            // Summed coverage preserves the brightness of anti-aliased boundaries between two painted regions.
            var encodedValue = Mathf.InverseLerp(lineworkCutoff, byte.MaxValue, value);
            var linearValue = Mathf.Pow(Mathf.GammaToLinearSpace(encodedValue), valuePower);
            return Encode(Color.Lerp(linework, surface, linearValue), mask.a);
        }

        private static Color32 Encode(Color linear, byte alpha)
        {
            Color32 encoded = linear.gamma;
            encoded.a = alpha;
            return encoded;
        }
    }
}

using System;

namespace CatExpress.Game
{
    /// <summary>Colour arithmetic for the train readability checks. sRGB channels in 0 to 1; no engine types.</summary>
    public static class ColorMetrics
    {
        // CIE D65 white point.
        private const double Xn = 0.95047;
        private const double Yn = 1.0;
        private const double Zn = 1.08883;

        public static double SrgbToLinear(double c) =>
            c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        /// <summary>CIE L*a*b* of an sRGB colour.</summary>
        public static (double L, double A, double B) Lab(double r, double g, double b) =>
            LabFromLinear(SrgbToLinear(r), SrgbToLinear(g), SrgbToLinear(b));

        public static double Lightness(double r, double g, double b) => Lab(r, g, b).L;

        /// <summary>CIE76 distance between two sRGB colours.</summary>
        public static double DeltaE76((double R, double G, double B) first, (double R, double G, double B) second)
        {
            var a = Lab(first.R, first.G, first.B);
            var b = Lab(second.R, second.G, second.B);
            return Math.Sqrt((a.L - b.L) * (a.L - b.L) + (a.A - b.A) * (a.A - b.A) + (a.B - b.B) * (a.B - b.B));
        }

        /// <summary>
        /// The paint colour a grey texel gives under the baked ladder: the sRGB texture is sampled to linear and multiplied
        /// by the tint in linear space, as the toon shader does before lighting. Returns the sRGB-encoded result.
        /// </summary>
        public static (double R, double G, double B) Shade((double R, double G, double B) tint, double greySrgb)
        {
            var grey = SrgbToLinear(greySrgb);
            return (LinearToSrgb(SrgbToLinear(tint.R) * grey), LinearToSrgb(SrgbToLinear(tint.G) * grey),
                LinearToSrgb(SrgbToLinear(tint.B) * grey));
        }

        /// <summary>A tint over a baked texel: both sRGB, multiplied per channel in linear space, returned as sRGB.</summary>
        public static (double R, double G, double B) Multiply((double R, double G, double B) tint, (double R, double G, double B) texel) =>
            (LinearToSrgb(SrgbToLinear(tint.R) * SrgbToLinear(texel.R)), LinearToSrgb(SrgbToLinear(tint.G) * SrgbToLinear(texel.G)),
                LinearToSrgb(SrgbToLinear(tint.B) * SrgbToLinear(texel.B)));

        public static double LinearToSrgb(double c) =>
            c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;

        private static (double L, double A, double B) LabFromLinear(double r, double g, double b)
        {
            var x = (0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / Xn;
            var y = (0.2126729 * r + 0.7151522 * g + 0.0721750 * b) / Yn;
            var z = (0.0193339 * r + 0.1191920 * g + 0.9503041 * b) / Zn;
            var fx = F(x);
            var fy = F(y);
            var fz = F(z);
            return (116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
        }

        private static double F(double t) => t > 216.0 / 24389.0 ? Math.Cbrt(t) : (24389.0 / 27.0 * t + 16) / 116;
    }
}

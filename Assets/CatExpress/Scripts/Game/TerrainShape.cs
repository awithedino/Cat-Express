using System;
using CatExpress.Core.Layout;

namespace CatExpress.Game
{
    /// <summary>Terrain height over the stage: the plateau, its cliff, the back hill and the banks beside the yard arches.</summary>
    public sealed class TerrainShape
    {
        public ReferenceLayout Layout { get; }
        public PlateauLayout Plateau { get; }
        public PlateauSettings Settings { get; }
        public double ArchHalfWidth { get; }
        /// <summary>Depth of the output arches' stone shells behind their mouths, in stage pixels.</summary>
        public double OutputShellRear { get; }

        public TerrainShape(ReferenceLayout layout, PlateauLayout plateau, PlateauSettings settings,
            double archHalfWidth, double outputShellRear)
        {
            Layout = layout;
            Plateau = plateau;
            Settings = settings;
            ArchHalfWidth = archHalfWidth;
            OutputShellRear = outputShellRear;
        }

        /// <summary>Where the hill face starts: behind the shell in front of an output arch, at the mouth line beside it.</summary>
        public double HillFront(double x)
        {
            var nearest = Math.Min(Math.Abs(x - Layout.LoopPortalX(0)), Math.Abs(x - Layout.LoopPortalX(1)));
            var notch = 1 - Smooth((nearest - ArchHalfWidth - Settings.ShoulderMargin) / Settings.ShoulderBlend);
            return Layout.OutMouth - notch * OutputShellRear;
        }

        /// <summary>True on the back wall of an output arch's notch, where the tunnel shows dark.</summary>
        public bool InTunnelWall(double x, double y)
        {
            var nearest = Math.Min(Math.Abs(x - Layout.LoopPortalX(0)), Math.Abs(x - Layout.LoopPortalX(1)));
            var wall = Layout.OutMouth - OutputShellRear;
            return nearest < ArchHalfWidth && y <= wall + Settings.GridStep && y >= wall - Settings.FaceDepth - Settings.GridStep;
        }

        /// <summary>The far end of the yard-facing slope: behind the arches, and out to the mouth line beside them.</summary>
        public double SlopeStart(double x)
        {
            var nearest = Math.Min(Math.Abs(x - Layout.YardPortalX(0)), Math.Abs(x - Layout.YardPortalX(1)));
            var bank = Smooth((nearest - ArchHalfWidth - Settings.ShoulderMargin) / Settings.ShoulderBlend);
            return Plateau.Ramp.MaxY + bank * (Layout.InMouth - Plateau.Ramp.MaxY);
        }

        /// <summary>True on the back wall of a yard arch's niche, where the tunnel shows dark.</summary>
        public bool InYardTunnelWall(double x, double y) =>
            YardOffset(x) < ArchHalfWidth && y <= Plateau.Ramp.MaxY + Settings.GridStep && y >= Plateau.Ramp.MinY - Settings.GridStep;

        /// <summary>True where the hill around a yard arch rises above the plain slope.</summary>
        public bool InYardHill(double x, double y) => YardHill(x, y) > 0.001;

        /// <summary>Hill that holds a yard arch: higher than its stone roof beside and behind it, open in front of the shell.</summary>
        private double YardHill(double x, double y)
        {
            var mouth = Layout.InMouth;
            var foot = Plateau.Ramp.MaxY;
            if (y >= mouth)
                return 0;

            var offset = YardOffset(x) - ArchHalfWidth;
            var hill = Plateau.Height + Settings.YardHillHeight;
            var flank = 1 - Smooth(offset / Settings.YardHillFlank);
            if (y >= foot)
            {
                // Beside the shell: a hill as tall as the roof, rising right behind the mouth line; the opening stays a floor.
                var side = Smooth((offset + Settings.YardHillRise * 0.5) / Settings.YardHillRise);
                return hill * side * flank * Smooth((mouth - y) / Settings.YardHillRise);
            }

            if (y <= Plateau.Ramp.MinY)
                return 0;

            // Behind the shell the hill closes over the opening, then settles onto the plateau top.
            var closing = Smooth((foot - y) / Settings.YardHillRise);
            var settle = Smooth((foot - y) / Math.Max(foot - Plateau.Ramp.MinY, 1));
            return (closing * hill + (Plateau.Height - hill) * settle) * flank;
        }

        private double YardOffset(double x) => Math.Min(Math.Abs(x - Layout.YardPortalX(0)), Math.Abs(x - Layout.YardPortalX(1)));

        /// <summary>Terrain height above the field at a stage point, in world units.</summary>
        public double Height(double x, double y)
        {
            // The wobble only pushes edges outward, so the flat top under the rails never changes.
            var leftOut = Plateau.FlatTop.MinX - x - Wobble(y, Settings.EdgeWavelength) * Settings.EdgeWobble;
            var rightOut = x - Plateau.FlatTop.MaxX - Wobble(y + 531, Settings.EdgeWavelength) * Settings.EdgeWobble;
            var outside = Math.Max(Math.Max(leftOut, rightOut), 0);
            var side = 1 - Smooth(outside / Settings.SideSlope);
            var ridgeRear = Plateau.BackHillside.MinY + Settings.BackDepth
                - Wobble(x + 277, Settings.EdgeWavelength) * Settings.EdgeWobble;
            var top = Plateau.Height;
            double profile;
            if (y >= SlopeStart(x))
                profile = 0;
            else if (y > Plateau.Ramp.MinY)
                profile = top * Facet(x, (SlopeStart(x) - y) / (SlopeStart(x) - Plateau.Ramp.MinY));
            else if (y > HillFront(x))
                profile = top;
            else if (y > ridgeRear)
                profile = top + Settings.RidgeHeight * Smooth((HillFront(x) - y) / Settings.FaceDepth);
            else
                profile = (top + Settings.RidgeHeight) * (1 - Smooth((ridgeRear - y) / Settings.BackDepth));
            return Math.Max(profile, YardHill(x, y)) * side;
        }

        // Breaks the slope into facets; zero at both ends, so the foot and the top edge keep their place.
        private double Facet(double x, double t)
        {
            t = Math.Min(Math.Max(t, 0), 1);
            var jitter = (Wobble(x, Settings.CliffFacet) * 2 - 1) * Settings.CliffJitter;
            return Math.Min(Math.Max(t + jitter * 4 * t * (1 - t), 0), 1);
        }

        /// <summary>Smooth deterministic noise in 0..1 along one axis, in stage pixels.</summary>
        private static double Wobble(double t, double wavelength)
        {
            var scaled = t / wavelength;
            var cell = Math.Floor(scaled);
            return Lerp(Hash((int)cell), Hash((int)cell + 1), Smooth(scaled - cell));
        }

        private static double Hash(int i)
        {
            unchecked
            {
                var n = i * 374761393 + 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0;
            }
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private static double Smooth(double t)
        {
            t = Math.Min(Math.Max(t, 0), 1);
            return t * t * (3 - 2 * t);
        }
    }
}

namespace CatExpress.Core.Layout
{
    /// <summary>Terrain dimensions in stage pixels, except height in world units.</summary>
    public readonly struct PlateauSpec
    {
        public double Height { get; }
        public double RampDepth { get; }
        public double MinRampDepth { get; }
        public double FrontMargin { get; }
        public double SideMargin { get; }
        public double BackDepth { get; }
        public double YardArchRearOffset { get; }
        public double ArchHalfWidth { get; }
        public double OutputArchRearOffset { get; }
        public double DepotWidth { get; }
        public double DepotDepth { get; }

        public PlateauSpec(double height, double rampDepth, double minRampDepth, double frontMargin,
            double sideMargin, double backDepth, double yardArchRearOffset, double archHalfWidth,
            double outputArchRearOffset, double depotWidth, double depotDepth)
        {
            Height = height;
            RampDepth = rampDepth;
            MinRampDepth = minRampDepth;
            FrontMargin = frontMargin;
            SideMargin = sideMargin;
            BackDepth = backDepth;
            YardArchRearOffset = yardArchRearOffset;
            ArchHalfWidth = archHalfWidth;
            OutputArchRearOffset = outputArchRearOffset;
            DepotWidth = depotWidth;
            DepotDepth = depotDepth;
        }
    }
}

using CatExpress.Core;

namespace CatExpress.Game
{
    /// <summary>
    /// Marker for the presentation assembly (docs/IMPLEMENTATION_PLAN.md section 4.1).
    /// It proves that Game can see Core. Remove this class once the first real view or controller exists.
    /// </summary>
    public static class GameInfo
    {
        public const string AssemblyName = "CatExpress.Game";

        public static string CoreName => CoreInfo.AssemblyName;
    }
}

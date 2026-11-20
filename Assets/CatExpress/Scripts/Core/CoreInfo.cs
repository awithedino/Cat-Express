namespace CatExpress.Core
{
    /// <summary>
    /// Marker for the pure-C# rules assembly (docs/IMPLEMENTATION_PLAN.md section 4.1).
    /// This assembly sets noEngineReferences, so nothing in it may use UnityEngine or UnityEditor.
    /// Remove this class once the first real rule class exists.
    /// </summary>
    public static class CoreInfo
    {
        public const string AssemblyName = "CatExpress.Core";
    }
}

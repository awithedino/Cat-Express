using System.Linq;
using CatExpress.Core;
using CatExpress.Game;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// Smoke tests (milestone M0): the test pipeline runs, Game can see Core, and the assemblies that must stay
    /// free of Unity really are.
    /// </summary>
    public class SmokeTests
    {
        [Test]
        public void GameAssemblyCanSeeCore()
        {
            Assert.AreEqual(CoreInfo.AssemblyName, GameInfo.CoreName);
        }

        [Test]
        public void CoreAssemblyHasNoUnityReferences()
        {
            // GDD section 19.1 and PROJECT.md section 6: the rules run headless, so Core must not touch Unity.
            AssertNoUnityReferences(typeof(CoreInfo).Assembly);
        }

        [Test]
        public void LevelsAssemblyHasNoUnityReferences()
        {
            // The level reader and formatter also run headless (a generator, CI), so they must not touch Unity either.
            AssertNoUnityReferences(typeof(LevelReader).Assembly);
        }

        private static void AssertNoUnityReferences(System.Reflection.Assembly assembly)
        {
            var referenced = assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
            var unity = referenced.Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor")).ToList();
            Assert.IsEmpty(unity, assembly.GetName().Name + " references: " + string.Join(", ", unity));
        }
    }
}

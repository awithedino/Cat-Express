using System.IO;
using System.Linq;
using CatExpress.Core;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// Milestone M0 smoke tests (docs/IMPLEMENTATION_PLAN.md section 5). They prove that the test pipeline runs,
    /// that Game can see Core, that Core really has no engine references, and that the extracted level data is intact.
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
            var referenced = typeof(CoreInfo).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
            var unity = referenced.Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor")).ToList();
            Assert.IsEmpty(unity, "Core references: " + string.Join(", ", unity));
        }

        [Test]
        public void LevelDataFileExistsAndHasEightLevels()
        {
            // The file is a plain JSON asset, so a text check is enough here. The real loader comes in M1.
            var path = Path.Combine(UnityEngine.Application.dataPath, "CatExpress", "Data", "Levels", "levels.json");
            Assert.IsTrue(File.Exists(path), "Missing " + path);
            var text = File.ReadAllText(path);
            Assert.AreEqual(8, CountOccurrences(text, "\"solution\""), "Expected one stored solution per level (8 levels).");
        }

        private static int CountOccurrences(string text, string token)
        {
            var count = 0;
            var index = 0;
            while ((index = text.IndexOf(token, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += token.Length;
            }

            return count;
        }
    }
}

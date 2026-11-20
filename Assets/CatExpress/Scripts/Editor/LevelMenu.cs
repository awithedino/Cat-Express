using System.Collections.Generic;
using System.IO;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools
{
    /// <summary>
    /// Menu commands for the level files in Assets/CatExpress/Data/Levels. They call the same code as the tests, so what
    /// the menu accepts is what CI accepts.
    /// </summary>
    public static class LevelMenu
    {
        private static string LevelDir => Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels");

        [MenuItem("CatExpress/Levels/Format all level files")]
        public static void FormatAll()
        {
            var issues = new List<ValidationIssue>();
            var changed = LevelFolder.FormatAll(LevelDir, issues, true);
            Report(issues);
            Debug.Log("CatExpress levels: formatted " + changed + " file(s).");
            AssetDatabase.Refresh();
        }

        [MenuItem("CatExpress/Levels/Validate all level files")]
        public static void ValidateAll()
        {
            var issues = new List<ValidationIssue>();
            var docs = LevelFolder.CheckAll(LevelDir, issues, out _);
            Report(issues);
            Debug.Log("CatExpress levels: checked " + docs.Count + " level(s), " + issues.Count + " issue(s).");
        }

        private static void Report(List<ValidationIssue> issues)
        {
            foreach (var i in issues)
            {
                if (i.IsWarning)
                {
                    Debug.LogWarning(i.ToString());
                }
                else
                {
                    Debug.LogError(i.ToString());
                }
            }
        }
    }
}

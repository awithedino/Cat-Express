using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using UnityEngine;

namespace CatExpress.Game
{
    [CreateAssetMenu(menuName = "CatExpress/Levels/Level Database")]
    public sealed class LevelDatabase : ScriptableObject
    {
        [SerializeField, Tooltip("Ready level JSON assets in the order defined by Playlist.json.")]
        private TextAsset[] levels = Array.Empty<TextAsset>();

        public int Count => levels.Length;

        public LevelDocument Load(int index)
        {
            var file = levels[index];
            if (file == null)
                throw new InvalidOperationException($"Missing level asset at playlist index {index}.");

            var issues = new List<ValidationIssue>();
            var document = LevelReader.Read(file.text, issues);
            if (document != null)
                issues.AddRange(LevelFileChecks.Check(document, file.name + ".json"));

            if (document == null || document.Stage != LevelStage.Ready || issues.Exists(issue => !issue.IsWarning))
                throw new InvalidOperationException($"Cannot load ready level {file.name}. {string.Join(" | ", issues)}");

            return document;
        }
    }
}

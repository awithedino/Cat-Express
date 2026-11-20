using System;
using System.Collections.Generic;
using System.IO;
using CatExpress.Core.LevelData;
using CatExpress.Game;
using CatExpress.Levels;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools
{
    public static class LevelDatabaseMenu
    {
        private const string LevelAssetFolder = "Assets/CatExpress/Data/Levels";
        public const string DatabasePath = "Assets/CatExpress/Data/LevelDatabase.asset";

        [MenuItem("CatExpress/Levels/Rebuild level database")]
        public static void Rebuild()
        {
            var issues = new List<ValidationIssue>();
            var documents = LevelFolder.CheckAll(Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels"),
                issues, out var playlist);
            if (playlist == null || playlist.Levels.Count == 0 || issues.Exists(issue => !issue.IsWarning))
                throw new InvalidOperationException($"Cannot rebuild level database. {string.Join(" | ", issues)}");

            var assets = new TextAsset[playlist.Levels.Count];
            for (var i = 0; i < assets.Length; i++)
            {
                var id = playlist.Levels[i].Id;
                if (documents[id].Stage != LevelStage.Ready)
                    throw new InvalidOperationException($"Playlist level {id} has not reached the ready stage.");

                var file = AssetDatabase.LoadAssetAtPath<TextAsset>($"{LevelAssetFolder}/{id}.json");
                if (file == null)
                    throw new InvalidOperationException($"Playlist level {id} is missing its imported JSON asset.");

                assets[i] = file;
            }

            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            var created = database == null;
            if (created)
            {
                database = ScriptableObject.CreateInstance<LevelDatabase>();
                AssetDatabase.CreateAsset(database, DatabasePath);
                Undo.RegisterCreatedObjectUndo(database, "Create Cat Express Level Database");
            }
            else
            {
                Undo.RecordObject(database, "Rebuild Cat Express Level Database");
            }

            var serialized = new SerializedObject(database);
            var levels = serialized.FindProperty("levels");
            levels.arraySize = assets.Length;
            for (var i = 0; i < assets.Length; i++)
                levels.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];

            if (serialized.ApplyModifiedProperties() || created)
                AssetDatabase.SaveAssetIfDirty(database);
        }
    }
}

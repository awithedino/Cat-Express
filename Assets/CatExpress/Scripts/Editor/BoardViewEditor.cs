using CatExpress.Game;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools
{
    /// <summary>Adds the Edit-mode level preview controls to the BoardView inspector.</summary>
    [CustomEditor(typeof(BoardView))]
    public sealed class BoardViewEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Edit-mode preview", EditorStyles.boldLabel);
            using (var change = new EditorGUI.ChangeCheckScope())
            {
                var shown = EditorGUILayout.Toggle("Show preview", BoardPreview.Enabled);
                var level = EditorGUILayout.IntField("Level (1 based)", BoardPreview.Level + 1) - 1;
                if (change.changed)
                {
                    BoardPreview.Level = level;
                    BoardPreview.Enabled = shown;
                    if (shown)
                        BoardPreview.Rebuild();
                    else
                        BoardPreview.ClearAll();
                }
            }

            if (GUILayout.Button("Rebuild preview"))
                BoardPreview.Rebuild();
        }
    }
}

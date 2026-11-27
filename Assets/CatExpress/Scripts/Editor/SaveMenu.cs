using CatExpress.Game;
using UnityEditor;

namespace CatExpress.EditorTools
{
    /// <summary>Clears the Editor's progress save between play sessions.</summary>
    internal static class SaveMenu
    {
        [MenuItem("CatExpress/Debug/Reset progress")]
        private static void ResetProgress()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Stop Play Mode", "Stop Play Mode before resetting progress. The current session can save its in-memory progress again.", "OK");
                return;
            }

            if (EditorUtility.DisplayDialog("Reset progress?", "Clear Cat Express progress and saved settings in this Editor?", "Reset", "Cancel"))
                PlayerPrefsSave.Clear();
        }
    }
}

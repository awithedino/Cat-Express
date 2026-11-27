using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CatExpress.EditorTools
{
    /// <summary>Makes Play mode start from the Boot scene, except for Test Runner runs.</summary>
    [InitializeOnLoad]
    internal static class PlayFromBoot
    {
        private const string BootScenePath = "Assets/CatExpress/Scenes/Boot.unity";
        private const string EnabledKey = "CatExpress.PlayFromBoot.Enabled";
        private const string MenuPath = "CatExpress/Debug/Always play from Boot";
        // The Test Framework hosts its runner in a scene with this name prefix, and a start scene would replace it.
        private const string TestHostScenePrefix = "InitTestScene";

        static PlayFromBoot()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Apply(true);
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set => EditorPrefs.SetBool(EnabledKey, value);
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply(true);
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                Apply(!SceneManager.GetActiveScene().name.StartsWith(TestHostScenePrefix));
            else if (change == PlayModeStateChange.EnteredEditMode)
                Apply(true);
        }

        private static void Apply(bool useBoot)
        {
            var scene = Enabled && useBoot ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath) : null;
            if (EditorSceneManager.playModeStartScene != scene)
                EditorSceneManager.playModeStartScene = scene;
        }
    }
}

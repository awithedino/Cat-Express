using System.IO;
using CatExpress.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.EditorTools
{
    /// <summary>Builds the developer cheat window prefab from code, so it can be rebuilt the same way each time.</summary>
    public static class CheatPanelBuilder
    {
        public const string PrefabPath = "Assets/CatExpress/Prefabs/UI/Debug/CheatPanel.prefab";
        private const string LockedTrialPath = "Assets/CatExpress/Data/Levels/Drafts/lvl-0037.json";

        private static readonly Color Dark = new Color(0.09f, 0.10f, 0.14f, 0.94f);
        private static readonly Color Bar = new Color(0.17f, 0.19f, 0.27f, 1f);
        private static readonly Color Blue = new Color(0.22f, 0.42f, 0.78f, 1f);
        private static readonly Color Green = new Color(0.20f, 0.60f, 0.32f, 1f);
        private static readonly Color Red = new Color(0.78f, 0.25f, 0.25f, 1f);
        private static readonly Color Grey = new Color(0.40f, 0.43f, 0.52f, 1f);
        private static readonly Color Field = new Color(0.20f, 0.22f, 0.30f, 1f);

        [MenuItem("CatExpress/Debug/Build cheat panel prefab")]
        public static void BuildAndSave()
        {
            var root = Build();
            EnsureFolder("Assets/CatExpress/Prefabs/UI/Debug");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Cheat panel prefab saved to " + PrefabPath);
        }

        public static GameObject Build()
        {
            var res = Resources();
            var root = new GameObject("Canvas_Debug", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();
            var panel = root.AddComponent<CheatPanel>();

            var window = new GameObject("Window", typeof(RectTransform), typeof(Image));
            window.transform.SetParent(root.transform, false);
            window.GetComponent<Image>().color = Dark;
            var windowRt = (RectTransform)window.transform;
            windowRt.anchorMin = windowRt.anchorMax = new Vector2(0.5f, 1f);
            windowRt.pivot = new Vector2(0.5f, 1f);
            windowRt.sizeDelta = new Vector2(1020f, 0f);
            windowRt.anchoredPosition = new Vector2(0f, -70f);
            Stack(window, 10, 16, vertical: true);
            window.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var header = Row(window.transform, "Header", 8, 90f);
            header.AddComponent<Image>().color = Bar;
            var drag = header.AddComponent<CheatWindowDrag>();
            Set(drag, "target", windowRt);
            Set(drag, "canvas", canvas);
            var title = Text(header.transform, "Title", "Cheats  (drag the title bar)", 34, TextAlignmentOptions.MidlineLeft);
            Layout(title.gameObject, flexW: 1f);
            var collapse = Button(res, header.transform, "CollapseButton", "-", 44, Grey);
            Layout(collapse.gameObject, prefW: 130f, prefH: 70f);
            var close = Button(res, header.transform, "CloseButton", "X", 40, Red);
            Layout(close.gameObject, prefW: 130f, prefH: 70f);

            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(window.transform, false);
            Stack(body, 10, 0, vertical: true);

            var state = Text(body.transform, "StateText", "state", 28, TextAlignmentOptions.TopLeft);
            Layout(state.gameObject, minH: 50f);

            var steps = Row(body.transform, "StepRow", 10, 80f);
            var back10 = Button(res, steps.transform, "StepBack10", "<< 10", 34, Grey); Layout(back10.gameObject, flexW: 1f);
            var back1 = Button(res, steps.transform, "StepBack1", "<", 40, Grey); Layout(back1.gameObject, flexW: 1f);
            var fwd1 = Button(res, steps.transform, "StepForward1", ">", 40, Grey); Layout(fwd1.gameObject, flexW: 1f);
            var fwd10 = Button(res, steps.transform, "StepForward10", "10 >>", 34, Grey); Layout(fwd10.gameObject, flexW: 1f);

            var quick = Row(body.transform, "QuickRow", 10, 80f);
            var restart = Button(res, quick.transform, "RestartButton", "Restart", 34, Blue); Layout(restart.gameObject, flexW: 1f);
            var autoplay = Button(res, quick.transform, "AutoplayButton", "Autoplay", 34, Green); Layout(autoplay.gameObject, flexW: 1f);
            var mine = Button(res, quick.transform, "MyLevelButton", "My level", 34, Grey); Layout(mine.gameObject, flexW: 1f);
            var lockTrial = Button(res, quick.transform, "LockTrialButton", "Lock trial", 32, Blue); Layout(lockTrial.gameObject, flexW: 1f);

            var outcomes = Row(body.transform, "OutcomeRow", 10, 80f);
            var win = Button(res, outcomes.transform, "PreviewWin", "Win screen", 34, Green); Layout(win.gameObject, flexW: 1f);
            var revive = Button(res, outcomes.transform, "PreviewRevive", "Revive screen", 34, Blue); Layout(revive.gameObject, flexW: 1f);
            var lose = Button(res, outcomes.transform, "PreviewLose", "Lose screen", 34, Red); Layout(lose.gameObject, flexW: 1f);

            var form = Row(body.transform, "FormRow", 10, 80f);
            var input = Input(res, form.transform, "Input");
            Layout(input.gameObject, flexW: 1f);
            var go = Button(res, form.transform, "GoButton", "Go", 38, Green);
            Layout(go.gameObject, prefW: 170f);

            var scrollGo = new GameObject("Levels", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(body.transform, false);
            scrollGo.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.22f, 1f);
            Layout(scrollGo, prefH: 460f, flexW: 1f);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)viewport.transform);
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRt = (RectTransform)content.transform;
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = Vector2.zero;
            Stack(content, 4, 6, vertical: true);
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = (RectTransform)viewport.transform;
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var template = Button(res, content.transform, "LevelTemplate", "level", 28, Field);
            Layout(template.gameObject, prefH: 64f);
            template.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
            template.gameObject.SetActive(false);

            var result = Text(body.transform, "ResultText", string.Empty, 28, TextAlignmentOptions.TopLeft);
            result.color = new Color(1f, 0.9f, 0.5f, 1f);
            Layout(result.gameObject, minH: 70f);
            result.gameObject.SetActive(false);

            var so = new SerializedObject(panel);
            so.FindProperty("window").objectReferenceValue = window;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("collapseButton").objectReferenceValue = collapse;
            so.FindProperty("collapseLabel").objectReferenceValue = collapse.GetComponentInChildren<TMP_Text>();
            so.FindProperty("stateText").objectReferenceValue = state;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.FindProperty("stepBack10").objectReferenceValue = back10;
            so.FindProperty("stepBack1").objectReferenceValue = back1;
            so.FindProperty("stepForward1").objectReferenceValue = fwd1;
            so.FindProperty("stepForward10").objectReferenceValue = fwd10;
            so.FindProperty("restartButton").objectReferenceValue = restart;
            so.FindProperty("autoplayButton").objectReferenceValue = autoplay;
            so.FindProperty("myLevelButton").objectReferenceValue = mine;
            so.FindProperty("lockedTrialButton").objectReferenceValue = lockTrial;
            so.FindProperty("lockedTrialLevel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(LockedTrialPath);
            so.FindProperty("previewWin").objectReferenceValue = win;
            so.FindProperty("previewRevive").objectReferenceValue = revive;
            so.FindProperty("previewLose").objectReferenceValue = lose;
            so.FindProperty("input").objectReferenceValue = input;
            so.FindProperty("goButton").objectReferenceValue = go;
            so.FindProperty("listContent").objectReferenceValue = contentRt;
            so.FindProperty("listTemplate").objectReferenceValue = template;
            so.ApplyModifiedPropertiesWithoutUndo();
            // Saved inactive so the layout groups do not write computed sizes into scene instances as overrides.
            window.SetActive(false);
            return root;
        }

        private static TMP_DefaultControls.Resources Resources() => new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        private static GameObject Row(Transform parent, string name, int spacing, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stack(go, spacing, 0, vertical: false);
            Layout(go, minH: height);
            return go;
        }

        // A developer tool, so the layout groups size their children (the player UI rule is for animated screens).
        private static void Stack(GameObject go, int spacing, int padding, bool vertical)
        {
            HorizontalOrVerticalLayoutGroup group = vertical
                ? go.AddComponent<VerticalLayoutGroup>()
                : (HorizontalOrVerticalLayoutGroup)go.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = vertical ? TextAnchor.UpperCenter : TextAnchor.MiddleCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = !vertical;
        }

        private static void Layout(GameObject go, float minW = -1f, float minH = -1f, float prefW = -1f, float prefH = -1f, float flexW = -1f, float flexH = -1f)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null)
                element = go.AddComponent<LayoutElement>();
            element.minWidth = minW; element.minHeight = minH; element.preferredWidth = prefW;
            element.preferredHeight = prefH; element.flexibleWidth = flexW; element.flexibleHeight = flexH;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, float size, TextAlignmentOptions align)
        {
            var go = TMP_DefaultControls.CreateText(new TMP_DefaultControls.Resources());
            go.name = name;
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.alignment = align;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button Button(TMP_DefaultControls.Resources res, Transform parent, string name, string label, float size, Color color)
        {
            var go = TMP_DefaultControls.CreateButton(res);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            var tmp = go.GetComponentInChildren<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.enableAutoSizing = false;
            return go.GetComponent<Button>();
        }

        private static TMP_InputField Input(TMP_DefaultControls.Resources res, Transform parent, string name)
        {
            var go = TMP_DefaultControls.CreateInputField(res);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Field;
            var field = go.GetComponent<TMP_InputField>();
            field.textComponent.fontSize = 34;
            field.textComponent.color = Color.white;
            var placeholder = field.placeholder as TMP_Text;
            if (placeholder != null)
            {
                placeholder.fontSize = 30;
                placeholder.text = "level number or id";
                placeholder.color = new Color(1f, 1f, 1f, 0.4f);
            }

            return field;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}

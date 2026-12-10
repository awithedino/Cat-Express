using System;
using System.Collections.Generic;
using CatExpress.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Developer window: jump to any level, step, restart, autoplay. Its behaviour is compiled out of release builds.</summary>
    [DisallowMultipleComponent]
    public sealed class CheatPanel : MonoBehaviour
    {
#pragma warning disable 0414, 0649
        [Header("Game")]
        [SerializeField, Tooltip("The controller whose level the panel swaps.")]
        private GameController game;

        [Header("Window")]
        [SerializeField, Tooltip("The whole window; hidden while the panel is closed.")]
        private GameObject window;
        [SerializeField, Tooltip("Everything under the title bar; hidden while the window is collapsed.")]
        private GameObject body;
        [SerializeField, Tooltip("Closes the window.")]
        private Button closeButton;
        [SerializeField, Tooltip("Collapses or expands the body.")]
        private Button collapseButton;
        [SerializeField, Tooltip("Label of the collapse button.")]
        private TMP_Text collapseLabel;

        [Header("Texts")]
        [SerializeField, Tooltip("Frame rate and the current level.")]
        private TMP_Text stateText;
        [SerializeField, Tooltip("Result of the last action.")]
        private TMP_Text resultText;

        [Header("Level buttons")]
        [SerializeField, Tooltip("Ten levels back.")]
        private Button stepBack10;
        [SerializeField, Tooltip("One level back.")]
        private Button stepBack1;
        [SerializeField, Tooltip("One level forward.")]
        private Button stepForward1;
        [SerializeField, Tooltip("Ten levels forward.")]
        private Button stepForward10;
        [SerializeField, Tooltip("Loads the current level again.")]
        private Button restartButton;
        [SerializeField, Tooltip("Plays the stored solution of the current level.")]
        private Button autoplayButton;
        [SerializeField, Tooltip("Leaves a debug level and loads the level the save is on.")]
        private Button myLevelButton;

        [Header("Trial levels")]
        [SerializeField, Tooltip("Loads the standalone locked-train trial level without changing progress.")]
        private Button lockedTrialButton;
        [SerializeField, Tooltip("Standalone serialized level JSON asset for the locked-train trial.")]
        private TextAsset lockedTrialLevel;

        [Header("Outcome previews")]
        [SerializeField, Tooltip("Preview the win screen.")]
        private Button previewWin;
        [SerializeField, Tooltip("Preview the revive screen.")]
        private Button previewRevive;
        [SerializeField, Tooltip("Preview the lose screen.")]
        private Button previewLose;

        [Header("Go to level")]
        [SerializeField, Tooltip("A playlist number or part of a level id; it also filters the list.")]
        private TMP_InputField input;
        [SerializeField, Tooltip("Jumps to what the input says.")]
        private Button goButton;
        [SerializeField, Tooltip("Parent of the level buttons.")]
        private RectTransform listContent;
        [SerializeField, Tooltip("Inactive template for one level button.")]
        private Button listTemplate;

        [SerializeField, Min(0.05f), Tooltip("Seconds between refreshes of the state line.")]
        private float refreshSeconds = 0.25f;
#pragma warning restore 0414, 0649

        public void Open()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SetOpen(true);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private readonly List<string> ids = new List<string>();
        private readonly List<Button> listButtons = new List<Button>();
        private float nextRefresh;
        private float fps;

        public bool IsOpen => window.activeSelf;

        private void Awake()
        {
            Require(game, nameof(game)); Require(window, nameof(window)); Require(body, nameof(body));
            Require(closeButton, nameof(closeButton));
            Require(collapseButton, nameof(collapseButton)); Require(collapseLabel, nameof(collapseLabel));
            Require(stateText, nameof(stateText)); Require(resultText, nameof(resultText));
            Require(stepBack10, nameof(stepBack10)); Require(stepBack1, nameof(stepBack1));
            Require(stepForward1, nameof(stepForward1)); Require(stepForward10, nameof(stepForward10));
            Require(restartButton, nameof(restartButton)); Require(autoplayButton, nameof(autoplayButton));
            Require(myLevelButton, nameof(myLevelButton)); Require(input, nameof(input));
            Require(lockedTrialButton, nameof(lockedTrialButton)); Require(lockedTrialLevel, nameof(lockedTrialLevel));
            Require(previewWin, nameof(previewWin)); Require(previewRevive, nameof(previewRevive));
            Require(previewLose, nameof(previewLose));
            Require(goButton, nameof(goButton)); Require(listContent, nameof(listContent));
            Require(listTemplate, nameof(listTemplate));

            closeButton.onClick.AddListener(() => SetOpen(false));
            collapseButton.onClick.AddListener(ToggleCollapse);
            stepBack10.onClick.AddListener(() => Step(-10));
            stepBack1.onClick.AddListener(() => Step(-1));
            stepForward1.onClick.AddListener(() => Step(1));
            stepForward10.onClick.AddListener(() => Step(10));
            restartButton.onClick.AddListener(Restart);
            autoplayButton.onClick.AddListener(Autoplay);
            myLevelButton.onClick.AddListener(() => Say(game.DebugLoadProgress() ?? "Back on your progress level."));
            lockedTrialButton.onClick.AddListener(LoadLockedTrial);
            previewWin.onClick.AddListener(() => Preview(MochiAction.WinPaperPopper));
            previewRevive.onClick.AddListener(() => Preview(MochiAction.ReviveCoverMouth));
            previewLose.onClick.AddListener(() => Preview(MochiAction.LoseSitAndCry));
            goButton.onClick.AddListener(Go);
            input.onValueChanged.AddListener(RefreshList);
            listTemplate.gameObject.SetActive(false);
            SetOpen(false);
        }

        private void Start()
        {
            for (var i = 0; i < game.LevelCount; i++)
            {
                ids.Add(game.LevelIdAt(i));
                var button = Instantiate(listTemplate, listContent);
                var index = i;
                button.GetComponentInChildren<TMP_Text>(true).text = (i + 1) + "   " + ids[i];
                button.onClick.AddListener(() => Jump(index));
                button.gameObject.SetActive(true);
                listButtons.Add(button);
            }
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            if (dt > 0f)
                fps = Mathf.Lerp(fps, 1f / dt, 0.1f);

            if (Input.GetKeyDown(KeyCode.F1))
                SetOpen(!IsOpen);

            if (IsOpen && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + refreshSeconds;
                var index = game.LevelIndex;
                var id = game.CurrentLevelId ?? (index >= 0 && index < ids.Count ? ids[index] : "-");
                stateText.text = $"{fps:0} fps   level {index + 1}/{game.LevelCount}   {id}{(game.IsAutoplaying ? "   autoplay" : string.Empty)}";
            }
        }

        private void SetOpen(bool open)
        {
            window.SetActive(open);
            nextRefresh = 0f;
        }

        private void ToggleCollapse()
        {
            body.SetActive(!body.activeSelf);
            collapseLabel.text = body.activeSelf ? "-" : "+";
        }

        private void Step(int delta) => Jump(LevelJump.Step(game.LevelIndex, delta, game.LevelCount));

        private void Jump(int index)
        {
            var refusal = game.DebugLoad(index);
            Say(refusal ?? $"Loaded {index + 1}/{game.LevelCount} {ids[index]} (your progress is unchanged).");
        }

        private void Restart()
        {
            var refusal = game.DebugRestart();
            Say(refusal ?? "Restarted.");
        }

        private void LoadLockedTrial()
        {
            var refusal = game.DebugLoadAsset(lockedTrialLevel);
            Say(refusal ?? $"Loaded trial {lockedTrialLevel.name} (your progress is unchanged).");
        }

        private void Autoplay()
        {
            game.StartAutoplay();
            Say(game.IsAutoplaying ? "Playing the stored solution." : "Autoplay did not start.");
        }

        private void Preview(MochiAction pose)
        {
            var refusal = game.DebugPreviewOutcome(pose);
            if (refusal == null)
                SetOpen(false);
            else
                Say(refusal);
        }

        private void Go()
        {
            if (LevelJump.TryResolve(input.text, ids, out var index, out var error))
                Jump(index);
            else
                Say(error);
        }

        private void RefreshList(string filter)
        {
            var shown = LevelJump.Filter(ids, LevelJump.IsNumber(filter, out _) ? null : filter);
            for (var i = 0; i < listButtons.Count; i++)
                listButtons[i].gameObject.SetActive(shown.Contains(i));
        }

        private void Say(string text)
        {
            resultText.text = text;
            resultText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void Require(UnityEngine.Object part, string field)
        {
            if (part == null)
                throw new InvalidOperationException($"CheatPanel on '{name}' is missing '{field}'.");
        }
#else
        private void Awake() => Destroy(gameObject);
#endif
    }
}

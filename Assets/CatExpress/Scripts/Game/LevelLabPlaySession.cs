#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Transfers a Level Lab draft and its recording across Play mode domain reloads.</summary>
    [InitializeOnLoad]
    public sealed class LevelLabPlaySession
    {
        public const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const string Prefix = "CatExpress.LevelLab.";
        private const string DraftKey = Prefix + "Draft";
        private const string HashKey = Prefix + "Hash";
        private const string IdKey = Prefix + "Id";
        private const string TapsKey = Prefix + "Taps";
        private const string FailureKey = Prefix + "Failure";
        private const string ResultReadyKey = Prefix + "ResultReady";
        private const string ArmedKey = Prefix + "Armed";
        private const string LiveKey = Prefix + "Live";
        private const double ArmSeconds = 60;

        private readonly int trainCount;
        private readonly List<int> taps = new List<int>();
        private bool usedBooster;

        static LevelLabPlaySession()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        internal LevelLabPlaySession(int trainCount)
        {
            this.trainCount = trainCount;
        }

        /// <summary>A draft is honoured only while a Play session the Lab started is running, never when a key was left behind.</summary>
        public static bool IsActive => SessionState.GetString(DraftKey, "") != "" && SessionState.GetBool(LiveKey, false);
        public static bool CanRecord => IsActive && SessionState.GetIntArray(TapsKey, Array.Empty<int>()).Length > 0;

        public static void Begin(string json, string levelId, string hash)
        {
            ClearResult();
            SessionState.SetString(HashKey, hash);
            SessionState.SetString(IdKey, levelId);
            SessionState.SetString(DraftKey, json);
            SessionState.SetString(ArmedKey, DateTime.UtcNow.Ticks.ToString());
            SessionState.EraseBool(LiveKey);
        }

        public static bool TakeResult(out string levelId, out string hash, out int[] recording, out string failure)
        {
            levelId = hash = failure = null;
            recording = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !SessionState.GetBool(ResultReadyKey, false))
                return false;

            levelId = SessionState.GetString(IdKey, "");
            hash = SessionState.GetString(HashKey, "");
            recording = SessionState.GetIntArray(TapsKey, Array.Empty<int>());
            failure = SessionState.GetString(FailureKey, "");
            ClearResult();
            return true;
        }

        public static void Cancel()
        {
            SessionState.EraseString(DraftKey);
            SessionState.EraseString(ArmedKey);
            SessionState.EraseBool(LiveKey);
            ClearResult();
        }

        internal static LevelDocument LoadOverride(string scenePath)
        {
            if (!Application.isPlaying || scenePath != ScenePath || !IsActive)
                return null;

            var issues = LabLevel.Open(SessionState.GetString(DraftKey, ""), out var lab);
            if (lab != null)
            {
                var capacityIssue = lab.CheckCapacity();
                issues = capacityIssue == null ? lab.CheckPlayable() : new[] { capacityIssue };
            }

            if (lab == null || issues.Count > 0)
            {
                var message = "Level Lab could not load the draft. " + string.Join(" | ", issues);
                SessionState.SetString(FailureKey, message);
                throw new InvalidOperationException(message);
            }

            return lab.Document;
        }

        internal void YardTap(int trainId, TapResult result)
        {
            if (result == TapResult.Departed)
                taps.Add(trainId);
        }

        internal void Observe(SimEvent cue)
        {
            switch (cue.Kind)
            {
                case SimEventKind.CraneLifted:
                case SimEventKind.LoopExtended:
                    usedBooster = true;
                    if (!CanRecord)
                        SessionState.SetString(FailureKey, "Recording rejected because Crane or +2 Loop was used.");
                    break;
                case SimEventKind.Won:
                    if (!usedBooster && taps.Count == trainCount)
                    {
                        SessionState.SetIntArray(TapsKey, taps.ToArray());
                        SessionState.EraseString(FailureKey);
                    }
                    else if (!usedBooster && !CanRecord)
                        SessionState.SetString(FailureKey, "Recording requires every train to depart from a live yard tap.");
                    break;
                case SimEventKind.OutOfMoves:
                    if (!usedBooster && !CanRecord)
                        SessionState.SetString(FailureKey, "Recording rejected because the playtest ran out of moves.");
                    break;
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                EnterPlay();
                return;
            }

            if ((state != PlayModeStateChange.ExitingPlayMode && state != PlayModeStateChange.EnteredEditMode) || !IsActive)
                return;

            SessionState.EraseString(DraftKey);
            SessionState.EraseBool(LiveKey);
            if (SessionState.GetIntArray(TapsKey, Array.Empty<int>()).Length == 0 && SessionState.GetString(FailureKey, "") == "")
                SessionState.SetString(FailureKey, "Recording rejected because the playtest ended before a win.");
            SessionState.SetBool(ResultReadyKey, true);
        }

        // A Play session the Lab just armed takes the draft; any other Play (tests, Ari) drops a stale one.
        private static void EnterPlay()
        {
            var armed = long.TryParse(SessionState.GetString(ArmedKey, ""), out var ticks)
                && (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds <= ArmSeconds;
            SessionState.EraseString(ArmedKey);
            if (armed && SessionState.GetString(DraftKey, "") != "")
            {
                SessionState.SetBool(LiveKey, true);
                return;
            }

            SessionState.EraseString(DraftKey);
            SessionState.EraseBool(LiveKey);
        }

        private static void ClearResult()
        {
            SessionState.EraseString(HashKey);
            SessionState.EraseString(IdKey);
            SessionState.EraseIntArray(TapsKey);
            SessionState.EraseString(FailureKey);
            SessionState.EraseBool(ResultReadyKey);
        }
    }
}
#endif

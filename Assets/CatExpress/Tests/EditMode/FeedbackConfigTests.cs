using System.Collections.Generic;
using System.Reflection;
using CatExpress.Game.Feedback;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>Config validity (CF-6, CF-7, CF-12) and the defaults of the M4 plan.</summary>
    public class FeedbackConfigTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        AudioCueTable table;
        FeedbackConfig config;

        [SetUp]
        public void SetUp()
        {
            table = ScriptableObject.CreateInstance<AudioCueTable>();
            config = ScriptableObject.CreateInstance<FeedbackConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(table);
            Object.DestroyImmediate(config);
        }

        // Reflection on the private serialized fields keeps OnValidate (which logs errors) out of these tests.
        static FieldInfo FieldOf(System.Type type, string name)
        {
            var field = type.GetField(name, Fields);
            Assert.IsNotNull(field, type.Name + "." + name + " should exist");
            return field;
        }

        static void SetField(Object asset, string name, object value) => FieldOf(asset.GetType(), name).SetValue(asset, value);

        static List<AudioCueEntry> Rows(AudioCueTable t) => (List<AudioCueEntry>)FieldOf(typeof(AudioCueTable), "entries").GetValue(t);

        static void SetRow(AudioCueTable t, int row, string field, object value)
        {
            var rows = Rows(t);
            object boxed = rows[row];
            FieldOf(typeof(AudioCueEntry), field).SetValue(boxed, value);
            rows[row] = (AudioCueEntry)boxed;
        }

        static void SetPulse(FeedbackConfig c, int index, float time)
        {
            var list = (List<HapticPulse>)FieldOf(typeof(FeedbackConfig), "clicketyClack").GetValue(c);
            list[index] = new HapticPulse(time, list[index].Amplitude);
        }

        [Test]
        public void AudioCueTable_Default_IsValidAndHasEveryCue()
        {
            var errors = new List<string>();
            Assert.IsTrue(AudioCueTable.Validate(table.VoicePoolSize, table.Entries, errors), string.Join(" ", errors));
            Assert.IsTrue(table.IsValid);
            Assert.AreEqual(13, table.Entries.Count, "ten GDD cues and three for locked trains");
            Assert.IsEmpty(table.MissingKeys());
        }

        [Test]
        public void AudioCueTable_Default_MewsVaryPitchBetween095And110()
        {
            foreach (var key in new[] { CueKeys.Mew, CueKeys.Mew2 })
            {
                Assert.IsTrue(table.TryGet(key, out var entry));
                Assert.AreEqual(0.95f, entry.PitchMin, 1e-6f);
                Assert.AreEqual(1.10f, entry.PitchMax, 1e-6f);
            }

            Assert.IsTrue(table.TryGet(CueKeys.Whistle, out var whistle));
            Assert.AreEqual(whistle.PitchMin, whistle.PitchMax, "other cues keep a fixed pitch");
        }

        [Test]
        public void AudioCueTable_TryGet_UnknownKeyIsFalse()
        {
            Assert.IsFalse(table.TryGet("nope", out _));
        }

        [Test]
        public void AudioCueTable_DuplicateKey_IsInvalid()
        {
            SetRow(table, 1, "key", CueKeys.Whistle);
            var errors = new List<string>();
            Assert.IsFalse(AudioCueTable.Validate(table.VoicePoolSize, table.Entries, errors));
            StringAssert.Contains("repeats a key", string.Join(" ", errors));
        }

        [Test]
        public void AudioCueTable_EmptyKey_IsInvalid()
        {
            SetRow(table, 0, "key", " ");
            Assert.IsFalse(table.IsValid);
        }

        [Test]
        public void AudioCueTable_FamilyWithDifferentLimits_IsInvalid()
        {
            SetRow(table, 0, "familyVoiceLimit", 3);
            var errors = new List<string>();
            Assert.IsFalse(AudioCueTable.Validate(table.VoicePoolSize, table.Entries, errors));
            StringAssert.Contains("differs", string.Join(" ", errors));
        }

        [TestCase("pitchMin", 1.2f, 5, TestName = "AudioCueTable_PitchMinAboveMax_IsInvalid")]
        [TestCase("pitchMin", 0f, 0, TestName = "AudioCueTable_ZeroPitch_IsInvalid")]
        [TestCase("pitchMax", float.NaN, 5, TestName = "AudioCueTable_NaNPitch_IsInvalid")]
        [TestCase("volume", float.NaN, 0, TestName = "AudioCueTable_NaNVolume_IsInvalid")]
        [TestCase("volume", 1.5f, 0, TestName = "AudioCueTable_VolumeAboveOne_IsInvalid")]
        [TestCase("cooldownSeconds", -1f, 0, TestName = "AudioCueTable_NegativeCooldown_IsInvalid")]
        public void AudioCueTable_BadFloatField_IsInvalid(string field, float value, int row)
        {
            SetRow(table, row, field, value);
            Assert.IsFalse(table.IsValid);
        }

        [Test]
        public void AudioCueTable_EmptyFamilyOrZeroLimitOrEmptyPool_AreInvalid()
        {
            SetRow(table, 0, "family", "");
            Assert.IsFalse(table.IsValid, "empty family");
            TearDown();
            SetUp();

            SetRow(table, 0, "familyVoiceLimit", 0);
            Assert.IsFalse(table.IsValid, "limit 0");
            TearDown();
            SetUp();

            SetField(table, "voicePoolSize", 0);
            Assert.IsFalse(table.IsValid, "empty pool");
        }

        [Test]
        public void AudioCueTable_MissingKeys_ListsCuesWithoutARow()
        {
            Rows(table).RemoveAt(0);
            CollectionAssert.AreEqual(new[] { CueKeys.Whistle }, table.MissingKeys());
        }

        [Test]
        public void FeedbackConfig_Default_IsValidAndMatchesThePlan()
        {
            var errors = new List<string>();
            Assert.IsTrue(config.Validate(errors), string.Join(" ", errors));
            Assert.IsTrue(config.IsValid);
            Assert.IsTrue(config.SoundEnabled);
            Assert.IsTrue(config.HapticsEnabled);
            Assert.AreEqual(0.26f, config.SteamIntervalMin, 1e-6f);
            Assert.AreEqual(0.34f, config.SteamIntervalMax, 1e-6f);
            Assert.AreEqual(0.85f, config.PuffLifetime, 1e-6f);
            Assert.AreEqual(3, config.BurstPuffs);
            Assert.AreEqual(2, config.LandingSparkles);
            Assert.AreEqual(8, config.StationSparkles);
            Assert.AreEqual(0.9f, config.TootBubbleSeconds, 1e-6f);
            Assert.AreEqual(0.6f, config.BlockerBubbleSeconds, 1e-6f);
            Assert.AreEqual(1.0f, config.NoRoomBubbleSeconds, 1e-6f);
            Assert.AreEqual(0.6f, config.BubbleStartScale, 1e-6f);
            Assert.AreEqual(0.4f, config.WiggleSeconds, 1e-6f);
            Assert.AreEqual(0.7f, config.BlockerWiggleStrength, 1e-6f);
            Assert.AreEqual("Toot!", config.TootText);
            Assert.AreEqual("!", config.BlockerText);
            Assert.AreEqual("No room!", config.NoRoomText);
            Assert.AreEqual("thanks!", config.ThanksText);
            Assert.Greater(config.ClicketyClack.Count, 1);
        }

        [Test]
        public void FeedbackConfig_SteamIntervalMinAboveMax_IsInvalid()
        {
            SetField(config, "steamIntervalMin", 0.5f);
            Assert.IsFalse(config.IsValid);
        }

        [TestCase("puffLifetime", 0f)]
        [TestCase("puffLifetime", float.NaN)]
        [TestCase("tootBubbleSeconds", 0f)]
        [TestCase("blockerBubbleSeconds", float.NaN)]
        [TestCase("noRoomBubbleSeconds", -1f)]
        [TestCase("meterPulsePeriod", 0f)]
        [TestCase("noRoomFlashStrength", 1.5f)]
        [TestCase("outOfMovesFlashStrength", float.NaN)]
        [TestCase("flashDecayPerSecond", 0f)]
        [TestCase("thanksSignSeconds", 0f)]
        [TestCase("burstSpacing", -0.1f)]
        [TestCase("puffSizeScale", 0f)]
        [TestCase("puffRiseScale", -1f)]
        [TestCase("puffBackScale", float.NaN)]
        [TestCase("puffHeightScale", -1f)]
        [TestCase("bubbleStartScale", 0f)]
        [TestCase("bubbleStartScale", 1.5f)]
        [TestCase("bubbleStartScale", float.NaN)]
        [TestCase("bubblePopSeconds", 0f)]
        [TestCase("bubbleFadeSeconds", float.NaN)]
        [TestCase("meterOutlineBaseAlpha", 2f)]
        [TestCase("meterOutlinePulseAlpha", -1f)]
        [TestCase("meterFlashGain", -1f)]
        [TestCase("wiggleSeconds", 0f)]
        [TestCase("wiggleFrequency", 0f)]
        [TestCase("wiggleAmplitude", -0.01f)]
        [TestCase("blockerWiggleStrength", 1.1f)]
        [TestCase("glowPulseAlpha", 1.5f)]
        [TestCase("flashAlpha", -0.1f)]
        [TestCase("amberFill", 2f)]
        public void FeedbackConfig_BadFloatField_IsInvalid(string field, float value)
        {
            SetField(config, field, value);
            Assert.IsFalse(config.IsValid);
        }

        [TestCase("burstPuffs", 0)]
        [TestCase("landingSparkles", -1)]
        [TestCase("stationSparkles", -1)]
        public void FeedbackConfig_BadCount_IsInvalid(string field, int value)
        {
            SetField(config, field, value);
            Assert.IsFalse(config.IsValid);
        }

        [TestCase("tootText")]
        [TestCase("blockerText")]
        [TestCase("noRoomText")]
        [TestCase("thanksText")]
        public void FeedbackConfig_EmptyText_IsInvalid(string field)
        {
            SetField(config, field, " ");
            Assert.IsFalse(config.IsValid);
        }

        [Test]
        public void FeedbackConfig_ClicketyClackTimesMustNotGoBack()
        {
            SetPulse(config, 1, 0.5f);
            SetPulse(config, 2, 0.2f);
            var errors = new List<string>();
            Assert.IsFalse(config.Validate(errors));
            StringAssert.Contains("does not go back", string.Join(" ", errors));
        }

        [Test]
        public void FeedbackConfig_EmptyClicketyClack_IsInvalid()
        {
            SetField(config, "clicketyClack", new List<HapticPulse>());
            Assert.IsFalse(config.IsValid);
        }

        [Test]
        public void FeedbackConfig_DefaultHaptics_MatchGentleTuning()
        {
            Assert.AreEqual(1f, config.HapticIntensityScale, 1e-6f);
            Assert.AreEqual(0.065f, config.HapticMinIntervalSeconds, 1e-6f);
            AssertGentlePattern(config.ClicketyClack, "ClicketyClack");
            AssertGentlePattern(config.WarningPattern, "WarningPattern");
            AssertGentlePattern(config.SuccessPattern, "SuccessPattern");
            AssertGentlePattern(config.FailurePattern, "FailurePattern");
        }

        [TestCase("hapticIntensityScale", -0.1f)]
        [TestCase("hapticIntensityScale", 1.2f)]
        [TestCase("hapticIntensityScale", float.NaN)]
        [TestCase("hapticMinIntervalSeconds", -0.01f)]
        [TestCase("hapticMinIntervalSeconds", float.NaN)]
        public void FeedbackConfig_BadHapticScalar_IsInvalid(string field, float value)
        {
            SetField(config, field, value);
            Assert.IsFalse(config.IsValid);
        }

        [TestCase("warningPattern")]
        [TestCase("successPattern")]
        [TestCase("failurePattern")]
        public void FeedbackConfig_EmptyOrReversedHapticPattern_IsInvalid(string field)
        {
            SetField(config, field, new List<HapticPulse>());
            Assert.IsFalse(config.IsValid, field + " empty");

            TearDown();
            SetUp();
            SetField(config, field, new List<HapticPulse>
            {
                new HapticPulse(0.2f, 0.3f),
                new HapticPulse(0.1f, 0.2f),
            });
            Assert.IsFalse(config.IsValid, field + " reversed time");
        }

        [Test]
        public void FeedbackAssets_UseGentleEmphasisAndHaveNoPresets()
        {
            var asset = AssetDatabase.LoadAssetAtPath<FeedbackConfig>("Assets/CatExpress/Data/Config/FeedbackConfig.asset");
            Assert.IsNotNull(asset);
            var errors = new List<string>();
            Assert.IsTrue(asset.Validate(errors), string.Join(" ", errors));
            AssertGentlePattern(asset.ClicketyClack, "FeedbackConfig.ClicketyClack");
            AssertGentlePattern(asset.WarningPattern, "FeedbackConfig.WarningPattern");
            AssertGentlePattern(asset.SuccessPattern, "FeedbackConfig.SuccessPattern");
            AssertGentlePattern(asset.FailurePattern, "FeedbackConfig.FailurePattern");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatExpress/Prefabs/Game/Feedback.prefab");
            Assert.IsNotNull(prefab);
            var hp = prefab.GetComponentInChildren<HapticPlayer>(true);
            Assert.IsNotNull(hp);

            var hpSo = new SerializedObject(hp);
            foreach (var name in new[] { "clicketyClack", "warning", "lightClick", "soft", "medium", "success", "failure" })
            {
                var player = hpSo.FindProperty(name).objectReferenceValue;
                Assert.IsNotNull(player, name);
                var playerSo = new SerializedObject(player);
                var list = playerSo.FindProperty("FeedbacksList");
                Assert.IsNotNull(list, name + ".FeedbacksList");
                Assert.AreEqual(1, list.arraySize, name + " feedback count");
                var entry = list.GetArrayElementAtIndex(0);
                StringAssert.Contains("MMF_NVEmphasis", entry.managedReferenceFullTypename, name + " must use emphasis");
                Assert.IsTrue(entry.FindPropertyRelative("Active").boolValue, name + " Active");
                Assert.Greater(entry.FindPropertyRelative("MinAmplitude").floatValue, 0f, name + " MinAmplitude");
                Assert.LessOrEqual(entry.FindPropertyRelative("MaxAmplitude").floatValue, 0.5f, name + " MaxAmplitude");
            }
        }

        static void AssertGentlePattern(IReadOnlyList<HapticPulse> pulses, string label)
        {
            Assert.IsNotNull(pulses, label);
            Assert.GreaterOrEqual(pulses.Count, 2, label + " count");
            var prev = -1f;
            for (var i = 0; i < pulses.Count; i++)
            {
                Assert.GreaterOrEqual(pulses[i].Time, prev, label + "[" + i + "].Time");
                prev = pulses[i].Time;
                Assert.Greater(pulses[i].Amplitude, 0f, label + "[" + i + "].Amplitude");
                Assert.LessOrEqual(pulses[i].Amplitude, 0.5f, label + "[" + i + "].Amplitude");
            }
        }
    }
}

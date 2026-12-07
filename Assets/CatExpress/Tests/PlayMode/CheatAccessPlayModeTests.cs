#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using SandDrop;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class CheatAccessPlayModeTests
    {
        private GameHud hud;
        private CheatPanel panel;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AppFlowPlayModeTests.UseSave(new MemorySave());
            yield return AppFlowPlayModeTests.OpenScene("Game");
            yield return null;

            hud = Object.FindObjectOfType<GameHud>();
            panel = Object.FindObjectOfType<CheatPanel>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            Assert.That(Window().activeInHierarchy, Is.False);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => AppFlowPlayModeTests.CleanUpFlow();

        [UnityTest]
        public IEnumerator FifthQuickTapOnSettingsTitleOpensThePanelAndClosesSettings()
        {
            var title = OpenSettingsTitle();
            var window = Window();

            for (var i = 0; i < 4; i++)
            {
                Click(title);
                Assert.That(window.activeInHierarchy, Is.False);
            }
            Assert.That(hud.SettingsOpen, Is.True);

            Click(title);

            Assert.That(window.activeInHierarchy, Is.True);
            yield return HudPausePlayModeTests.WaitForSettingsToClose(hud);
            Assert.That(window.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator GapBetweenTapsRestartsTheCount()
        {
            var title = OpenSettingsTitle();
            var trigger = title.GetComponent<CheatTapTrigger>();
            var maxGap = new SerializedObject(trigger).FindProperty("maxGapSeconds").floatValue;
            Click(title);
            Click(title);

            var deadline = Time.unscaledTime + maxGap;
            while (Time.unscaledTime <= deadline)
                yield return null;

            Click(title);
            Click(title);
            Click(title);

            Assert.That(Window().activeInHierarchy, Is.False);
            Assert.That(hud.SettingsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator PanelHasNoOpenButtonAndCanBeOpenedThroughItsApi()
        {
            Assert.That(panel.GetComponentsInChildren<Transform>(true).Any(part => part.name == "OpenButton"), Is.False);

            panel.Open();

            Assert.That(Window().activeInHierarchy, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OutcomePreviewButtonsLeaveTheAttemptIntact()
        {
            var game = Object.FindObjectOfType<GameController>();
            var attempt = game.CurrentSimulation;
            var capacity = attempt.Cap;

            Preview("PreviewWin", MochiAction.WinPaperPopper);
            PressOutcome("Action");
            Assert.That(hud.ResultVisible, Is.False);

            Preview("PreviewRevive", MochiAction.ReviveCoverMouth);
            PressOutcome("GiveUp");
            AppFlowPlayModeTests.AssertMochiPose(Object.FindObjectOfType<MochiOutcomePanel>(), MochiAction.LoseSitAndCry);
            PressOutcome("Action");

            Preview("PreviewLose", MochiAction.LoseSitAndCry);
            PressOutcome("Action");
            Assert.That(game.CurrentSimulation, Is.SameAs(attempt));
            Assert.That(attempt.Cap, Is.EqualTo(capacity));
            Assert.That(attempt.Ended, Is.False);
            Assert.That(hud.ResultVisible, Is.False);
            yield return null;
        }

        private void Preview(string name, MochiAction pose)
        {
            panel.Open();
            Window().GetComponentsInChildren<Button>().Single(button => button.name == name).onClick.Invoke();
            Assert.That(Window().activeSelf, Is.False);
            Assert.That(hud.ResultVisible, Is.True);
            AppFlowPlayModeTests.AssertMochiPose(Object.FindObjectOfType<MochiOutcomePanel>(), pose);
        }

        private static void PressOutcome(string name) => Object.FindObjectOfType<MochiOutcomePanel>()
            .GetComponentsInChildren<Button>().Single(button => button.name == name).onClick.Invoke();

        private GameObject OpenSettingsTitle()
        {
            var gear = hud.GetComponentsInChildren<Button>().Single(button => button.name == "Gear");
            Assert.That(gear.IsInteractable(), Is.True);
            gear.onClick.Invoke();
            var popup = hud.GetComponentInChildren<SettingsPopup>();
            Assert.That(popup, Is.Not.Null);
            var trigger = popup.GetComponentInChildren<CheatTapTrigger>();
            Assert.That(trigger, Is.Not.Null);
            Assert.That(trigger.gameObject.name, Is.EqualTo("Title"));
            Assert.That(trigger.GetComponents<Graphic>().Any(graphic => graphic.raycastTarget), Is.True);
            return trigger.gameObject;
        }

        private GameObject Window()
        {
            var window = (GameObject)new SerializedObject(panel).FindProperty("window").objectReferenceValue;
            Assert.That(window, Is.Not.Null);
            return window;
        }

        private static void Click(GameObject title)
        {
            Assert.That(EventSystem.current, Is.Not.Null);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(title, pointer, ExecuteEvents.pointerClickHandler);
        }
    }
}
#endif

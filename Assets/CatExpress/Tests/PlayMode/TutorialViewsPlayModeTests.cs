#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatExpress.Tests
{
    public sealed class TutorialViewsPlayModeTests
    {
        private const string OverlayPath = "Assets/CatExpress/Prefabs/UI/Tutorial/TutorialOverlay.prefab";
        private const string StagePath = "Assets/CatExpress/Prefabs/UI/MochiStage.prefab";
        private const string TransitionPath = "Assets/CatExpress/Prefabs/UI/Flow/TransitionScreen.prefab";
        private const float ViewTimeout = 3f;

        private GameObject overlay;
        private GameObject ownedEventSystem;
        private EventSystem events;
        private GraphicRaycaster raycaster;
        private TutorialDimView dim;
        private PointerHandView hand;
        private MochiBubbleView bubble;
        private MochiStage stage;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AppFlowPlayModeTests.UseSave(new MemorySave());
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OverlayPath);
            Assert.That(prefab, Is.Not.Null, OverlayPath);
            overlay = Object.Instantiate(prefab);
            overlay.SetActive(true);
            raycaster = Find<GraphicRaycaster>();
            dim = Find<TutorialDimView>();
            hand = Find<PointerHandView>();
            bubble = Find<MochiBubbleView>();

            events = EventSystem.current;
            if (events == null)
            {
                ownedEventSystem = new GameObject("Tutorial Test EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events = ownedEventSystem.GetComponent<EventSystem>();
            }

            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (overlay != null) Object.Destroy(overlay);
            if (stage != null) Object.Destroy(stage.gameObject);
            if (ownedEventSystem != null) Object.Destroy(ownedEventSystem);
            yield return AppFlowPlayModeTests.CleanUpFlow();
        }

        [UnityTest]
        public IEnumerator BubbleScreenFractionUsesTheSafeAreaAndClamps()
        {
            yield return null;
            var safe = Screen.safeArea;

            Assert.That(bubble.ScreenYForFraction(0f), Is.EqualTo(safe.yMin));
            Assert.That(bubble.ScreenYForFraction(0.5f), Is.EqualTo(safe.center.y));
            Assert.That(bubble.ScreenYForFraction(1f), Is.EqualTo(safe.yMax));
            Assert.That(bubble.ScreenYForFraction(2f), Is.EqualTo(safe.yMax));
        }

        [UnityTest]
        public IEnumerator DimBlocksOutsideItsHoleAndReleasesInputAfterHiding()
        {
            var backdrop = Part<Image>(dim, "backdrop");
            var screen = Screen.safeArea;
            var first = new Vector2(screen.width * 0.25f, screen.height * 0.25f) + screen.min;
            var second = new Vector2(screen.width * 0.75f, screen.height * 0.75f) + screen.min;
            var size = screen.size * 0.1f;
            dim.Show(new[] { new Rect(first - size * 0.5f, size) });
            yield return null;

            Assert.That(dim.IsShowing, Is.True);
            Assert.That(Hits(backdrop, first), Is.False);
            Assert.That(Hits(backdrop, second), Is.True);

            dim.SetHoles(new[] { new Rect(second - size * 0.5f, size) });
            Assert.That(Hits(backdrop, first), Is.True);
            Assert.That(Hits(backdrop, second), Is.False);

            dim.Hide();
            yield return WaitFor(() => !dim.IsShowing, "The dim did not finish fading out.");
            Assert.That(Hits(backdrop, first), Is.False);
            Assert.That(Hits(backdrop, second), Is.False);
        }

        [UnityTest]
        public IEnumerator HandKeepsItsBobWhenMovedAndStopsOnHideOrReducedMotion()
        {
            var transition = AssetDatabase.LoadAssetAtPath<TransitionScreen>(TransitionPath);
            Assert.That(transition, Is.Not.Null, TransitionPath);
            var beginSession = typeof(AppFlow).GetMethod("BeginSession", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(beginSession, Is.Not.Null);
            beginSession.Invoke(null, new object[] { transition });
            Assert.That(AppFlow.ReducedMotion, Is.False);

            var visual = Part<RectTransform>(hand, "visual");
            var root = (RectTransform)hand.transform;
            var rest = visual.anchoredPosition;
            var target = Screen.safeArea.center;

            hand.Show(target);
            Assert.That(IsTweening(visual), Is.True);
            yield return WaitFor(() => visual.anchoredPosition.y < rest.y, "The hand did not bob down.");
            var beforeMove = visual.anchoredPosition;
            hand.Move(target + Vector2.right);
            Assert.That(RectTransformUtility.WorldToScreenPoint(null, root.position).x, Is.EqualTo(target.x + 1f).Within(1f));
            Assert.That(visual.anchoredPosition, Is.EqualTo(beforeMove));
            Assert.That(IsTweening(visual), Is.True);

            hand.Hide();
            Assert.That(visual.gameObject.activeSelf, Is.False);
            Assert.That(IsTweening(visual), Is.False);

            hand.Show(target);
            Assert.That(IsTweening(visual), Is.True);
            AppFlow.SetSettings(true, true, true, true);
            Assert.That(AppFlow.ReducedMotion, Is.True);
            yield return WaitFor(() => !IsTweening(visual), "Reduced Motion did not stop the hand tween.");
            Assert.That(visual.anchoredPosition, Is.EqualTo(rest));

            hand.Hide();
            hand.Show(target);
            Assert.That(visual.gameObject.activeSelf, Is.True);
            Assert.That(IsTweening(visual), Is.False);
        }

        [UnityTest]
        public IEnumerator BubbleReceivesClicksShowsItsHintAndReleasesInputOnHide()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StagePath);
            Assert.That(prefab, Is.Not.Null, StagePath);
            var prefabStage = prefab.GetComponent<MochiStage>();
            Assert.That(prefabStage, Is.Not.Null);
            stage = Object.Instantiate(prefabStage);
            Find<MochiAvatarView>().Bind(stage);
            var group = Part<CanvasGroup>(bubble, "group");
            var hint = Part<TMP_Text>(bubble, "hint");
            var placement = Part<RectTransform>(bubble, "placement");
            var taps = 0;
            bubble.Tapped += () => taps++;

            bubble.PlaceAtScreenFraction(0.5f);
            bubble.Show("Test dialogue", pointUp: true);
            yield return WaitFor(() => group.alpha == 1f, "The bubble did not finish fading in.");
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);
            Assert.That(stage.Current, Is.EqualTo(MochiAction.TalkPointUpRight));

            var center = RectTransformUtility.WorldToScreenPoint(null, placement.TransformPoint(placement.rect.center));
            var pointer = PointerAt(center);
            var hit = Raycast(pointer).FirstOrDefault(result => result.gameObject.transform.IsChildOf(bubble.transform));
            Assert.That(hit.gameObject, Is.Not.Null, "The bubble's panel should receive the raycast.");
            ExecuteEvents.ExecuteHierarchy(hit.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(taps, Is.EqualTo(1));

            bubble.SetHint(true);
            Assert.That(hint.gameObject.activeSelf, Is.True);
            yield return WaitFor(() => hint.alpha == 1f, "The continue hint did not finish fading in.");

            bubble.PlaceAtScreenFraction(0f);
            AssertInsideSafeArea(placement);
            AssertInsideSafeArea(hint.rectTransform);
            bubble.PlaceAtScreenFraction(1f);
            AssertInsideSafeArea(placement);
            AssertInsideSafeArea(hint.rectTransform);

            bubble.HideText();
            yield return WaitFor(() => group.alpha == 0f, "The dialogue did not finish fading out.");
            Assert.That(stage.IsShowing, Is.True);
            bubble.ShowProud("Good Job!");
            Assert.That(stage.Current, Is.EqualTo(MochiAction.ToastProudHands));
            yield return WaitFor(() => group.alpha == 1f, "The proud bubble did not finish fading in.");
            bubble.Hide();
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.interactable, Is.False);
            yield return WaitFor(() => !stage.IsShowing, "Hiding the bubble did not release the Mochi stage.");
            Assert.That(bubble.IsVisible, Is.False);
        }

        private T Find<T>() where T : Component
        {
            var component = overlay.GetComponentInChildren<T>(true);
            Assert.That(component, Is.Not.Null, typeof(T).Name);
            return component;
        }

        private static T Part<T>(Component owner, string field) where T : Object
        {
            var property = new SerializedObject(owner).FindProperty(field);
            Assert.That(property, Is.Not.Null, field);
            var value = (T)property.objectReferenceValue;
            Assert.That(value, Is.Not.Null, field);
            return value;
        }

        private PointerEventData PointerAt(Vector2 point) => new PointerEventData(events)
        {
            position = point,
            button = PointerEventData.InputButton.Left
        };

        private bool Hits(Graphic graphic, Vector2 point) =>
            Raycast(PointerAt(point)).Any(hit => hit.gameObject == graphic.gameObject);

        private List<RaycastResult> Raycast(PointerEventData pointer)
        {
            Canvas.ForceUpdateCanvases();
            var hits = new List<RaycastResult>();
            raycaster.Raycast(pointer, hits);
            return hits;
        }

        private static IEnumerator WaitFor(Func<bool> condition, string message)
        {
            var deadline = Time.realtimeSinceStartup + ViewTimeout;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, message);
        }

        private static bool IsTweening(RectTransform visual)
        {
            var dotween = Type.GetType("DG.Tweening.DOTween, DOTween", throwOnError: true);
            var method = dotween.GetMethod("IsTweening", new[] { typeof(object), typeof(bool) });
            return (bool)method.Invoke(null, new object[] { visual, false });
        }

        private static void AssertInsideSafeArea(RectTransform rect)
        {
            var safe = Screen.safeArea;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                Assert.That(point.x, Is.InRange(safe.xMin - 1f, safe.xMax + 1f), rect.name);
                Assert.That(point.y, Is.InRange(safe.yMin - 1f, safe.yMax + 1f), rect.name);
            }
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using System.Reflection;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class MochiPoseSetTests
    {
        private const BindingFlags PrivateFields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string AssetPath = "Assets/CatExpress/Data/Config/MochiPoseSet.asset";
        private const string BubblePrefabPath = "Assets/CatExpress/Prefabs/UI/MochiBubble.prefab";
        private const string OutcomePrefabPath = "Assets/CatExpress/Prefabs/UI/MochiOutcomePanel.prefab";

        private static readonly string[] TextureFieldNames =
        {
            "talkPointUpRight",
            "talkPointDownRight",
            "winPaperPopper",
            "loseSitAndCry",
            "reviveCoverMouth",
            "toastProudHands",
        };

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }

            createdObjects.Clear();
        }

        [Test]
        public void EmptyPoseSet_IsInvalid_AndListsAllMissingActions()
        {
            MochiPoseSet poseSet = Track(ScriptableObject.CreateInstance<MochiPoseSet>());
            var errors = new List<string>();

            bool valid = poseSet.IsValid(errors);

            Assert.That(valid, Is.False);
            Assert.That(errors.Count, Is.EqualTo(Enum.GetValues(typeof(MochiAction)).Length));
        }

        [Test]
        public void CompletePoseSet_IsValid_AndMapsAllSixActions()
        {
            MochiPoseSet poseSet = BuildValidPoseSet();
            var errors = new List<string>();

            bool valid = poseSet.IsValid(errors);

            Assert.That(valid, Is.True);
            Assert.That(errors, Is.Empty);

            var seen = new HashSet<Texture2D>();
            var actions = (MochiAction[])Enum.GetValues(typeof(MochiAction));
            for (int i = 0; i < actions.Length; i++)
            {
                Texture2D tex = poseSet.GetTexture(actions[i]);
                Assert.That(tex, Is.Not.Null, actions[i].ToString());
                Assert.That(seen.Add(tex), Is.True, $"Expected distinct texture for {actions[i]}");
            }
        }

        [Test]
        public void InvalidPortraitUvRect_IsRejected()
        {
            MochiPoseSet poseSet = BuildValidPoseSet();
            SetPrivateField(poseSet, "portraitUvRect", new Rect(0.5f, 0.5f, 0.8f, 0.8f));
            var errors = new List<string>();

            Assert.That(poseSet.IsValid(errors), Is.False);
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void CommittedPoseSetAsset_AndPrefabs_AreValidAndWired()
        {
            var asset = AssetDatabase.LoadAssetAtPath<MochiPoseSet>(AssetPath);
            Assert.That(asset, Is.Not.Null, AssetPath);

            var errors = new List<string>();
            Assert.That(asset.IsValid(errors), Is.True, string.Join("\n", errors));

            var actions = (MochiAction[])Enum.GetValues(typeof(MochiAction));
            for (int i = 0; i < actions.Length; i++)
            {
                Texture2D tex = asset.GetTexture(actions[i]);
                Assert.That(tex, Is.Not.Null, actions[i].ToString());
                Assert.That(tex.width, Is.GreaterThanOrEqualTo(512), tex.name);
                Assert.That(tex.height, Is.GreaterThanOrEqualTo(512), tex.name);
            }

            AssertPrefabWired(BubblePrefabPath, asset, expectedFullBody: false);
            AssertPrefabWired(OutcomePrefabPath, asset, expectedFullBody: true);
        }

        [Test]
        public void AvatarView_WithPoseSet_ShowsTextureWithoutStage_AndRespectsFullBodyFraming()
        {
            MochiPoseSet poseSet = BuildValidPoseSet();
            var customUv = new Rect(0.15f, 0.25f, 0.7f, 0.7f);
            SetPrivateField(poseSet, "portraitUvRect", customUv);

            var root = Track(new GameObject("AvatarViewRoot", typeof(RectTransform), typeof(MochiAvatarView)));
            var rawGo = Track(new GameObject("Image", typeof(RectTransform), typeof(RawImage)));
            rawGo.transform.SetParent(root.transform, false);

            var rawImage = rawGo.GetComponent<RawImage>();
            var view = root.GetComponent<MochiAvatarView>();
            SetPrivateField(view, "image", rawImage);
            SetPrivateField(view, "poseSet", poseSet);
            SetPrivateField(view, "fullBody", false);

            view.Show(MochiAction.TalkPointUpRight);

            Assert.That(rawImage.enabled, Is.True);
            Assert.That(rawImage.texture, Is.SameAs(poseSet.GetTexture(MochiAction.TalkPointUpRight)));
            Assert.That(rawImage.uvRect, Is.EqualTo(customUv));

            SetPrivateField(view, "fullBody", true);
            view.Show(MochiAction.WinPaperPopper);

            Assert.That(rawImage.texture, Is.SameAs(poseSet.GetTexture(MochiAction.WinPaperPopper)));
            Assert.That(rawImage.uvRect, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));

            view.Hide();
            Assert.That(rawImage.enabled, Is.False);
            Assert.That(rawImage.texture, Is.Null);
        }

        [Test]
        public void AvatarView_WithoutPoseSetOrStage_ThrowsInvalidOperationException()
        {
            var root = Track(new GameObject("MissingRefsRoot", typeof(RectTransform), typeof(MochiAvatarView)));
            var rawGo = Track(new GameObject("Image", typeof(RectTransform), typeof(RawImage)));
            rawGo.transform.SetParent(root.transform, false);

            var view = root.GetComponent<MochiAvatarView>();
            SetPrivateField(view, "image", rawGo.GetComponent<RawImage>());

            Assert.Throws<InvalidOperationException>(() => view.Show(MochiAction.TalkPointUpRight));
        }

        private static void AssertPrefabWired(string prefabPath, MochiPoseSet expectedAsset, bool expectedFullBody)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath);

            var view = prefab.GetComponentInChildren<MochiAvatarView>(true);
            Assert.That(view, Is.Not.Null, prefabPath);

            var wiredPoseSet = (MochiPoseSet)GetPrivateField(view, "poseSet");
            var wiredFullBody = (bool)GetPrivateField(view, "fullBody");
            Assert.That(wiredPoseSet, Is.SameAs(expectedAsset), prefabPath);
            Assert.That(wiredFullBody, Is.EqualTo(expectedFullBody), prefabPath);
        }

        private MochiPoseSet BuildValidPoseSet()
        {
            MochiPoseSet poseSet = Track(ScriptableObject.CreateInstance<MochiPoseSet>());
            for (int i = 0; i < TextureFieldNames.Length; i++)
            {
                var tex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
                tex.name = "MockPose_" + i;
                SetPrivateField(poseSet, TextureFieldNames[i], tex);
            }

            return poseSet;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, PrivateFields);
            Assert.That(field, Is.Not.Null, $"{target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static object GetPrivateField(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, PrivateFields);
            Assert.That(field, Is.Not.Null, $"{target.GetType().Name}.{fieldName}");
            return field.GetValue(target);
        }
    }
}

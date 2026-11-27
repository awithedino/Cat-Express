using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class MochiClipTests
    {
        private const string MochiModelPath = "Assets/CatExpress/Art/Models/Mochi/Mochi.fbx";
        private const string TalkClipName = "Guide - Talk and point up-right";

        [Test]
        public void ImportedTalkClipHoldsEachExpressionUntilTheNextKey()
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(MochiModelPath).OfType<AnimationClip>()
                .SingleOrDefault(asset => asset.name == TalkClipName);
            Assert.That(clip, Is.Not.Null, $"Missing imported clip '{TalkClipName}'.");

            var bindings = AnimationUtility.GetCurveBindings(clip)
                .Where(binding => binding.propertyName == "m_LocalPosition.y" &&
                    binding.path.EndsWith("Params", StringComparison.Ordinal))
                .ToArray();
            Assert.That(bindings, Has.Length.EqualTo(1), "Expected one Params expression curve.");

            var curve = AnimationUtility.GetEditorCurve(clip, bindings[0]);
            Assert.That(curve, Is.Not.Null);
            var keys = curve.keys;
            var sawStep = false;
            for (var i = 0; i < keys.Length; i++)
            {
                Assert.That(AnimationUtility.GetKeyLeftTangentMode(curve, i), Is.EqualTo(AnimationUtility.TangentMode.Constant), $"Left tangent at key {i}.");
                Assert.That(AnimationUtility.GetKeyRightTangentMode(curve, i), Is.EqualTo(AnimationUtility.TangentMode.Constant), $"Right tangent at key {i}.");

                if (i == 0 || keys[i - 1].value == keys[i].value)
                    continue;

                var midpoint = Mathf.Lerp(keys[i - 1].time, keys[i].time, 0.5f);
                Assert.That(curve.Evaluate(midpoint), Is.EqualTo(keys[i - 1].value), $"Expression between keys {i - 1} and {i}.");
                sawStep = true;
            }

            Assert.That(sawStep, Is.True, "Expected at least one expression change in the imported clip.");
        }
    }
}

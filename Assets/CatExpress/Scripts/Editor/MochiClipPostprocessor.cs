using System;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools
{
    /// <summary>Steps Mochi's expression curve so the Animator holds each atlas cell until the next key.</summary>
    public sealed class MochiClipPostprocessor : AssetPostprocessor
    {
        private const string MochiModelPath = "Assets/CatExpress/Art/Models/Mochi/Mochi.fbx";

        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (assetPath != MochiModelPath)
                return;

            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName != "m_LocalPosition.y" || !binding.path.EndsWith("Params", StringComparison.Ordinal))
                    continue;

                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                for (var i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }
    }
}

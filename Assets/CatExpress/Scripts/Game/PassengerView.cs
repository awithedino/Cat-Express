using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>One cat in either pose: curled and asleep on a platform, or mid-jump. The coat tints the body, light and dark slots.</summary>
    [DisallowMultipleComponent]
    public sealed class PassengerView : MonoBehaviour
    {
        [Serializable]
        private sealed class PoseModel
        {
            [Tooltip("Root of this pose; switched on while the pose is shown.")]
            public GameObject root;
            [Tooltip("Renderer of the cat mesh.")]
            public Renderer body;
            [Tooltip("Material slot of CoatBody on the mesh.")]
            public int bodySlot;
            [Tooltip("Material slot of CoatLight on the mesh.")]
            public int lightSlot = 1;
            [Tooltip("Material slot of CoatDark on the mesh.")]
            public int darkSlot = 2;
        }

        [SerializeField, Tooltip("Curled sleeping pose, shown on platforms.")]
        private PoseModel curled;
        [SerializeField, Tooltip("Jumping pose, shown while a cat flies to its platform.")]
        private PoseModel jump;
        [SerializeField, Tooltip("Cushion the cat sleeps on; shown on platforms only.")]
        private GameObject cushion;
        [SerializeField, Tooltip("Cushion bolster renderer.")]
        private Renderer cushionBody;
        [SerializeField, Tooltip("Recessed inner mattress renderer inside the bolster rim.")]
        private Renderer cushionInnerBed;
        [SerializeField, Tooltip("Paw print on the cushion, shown while no cat sits there.")]
        private Renderer[] pawPrint;
        [SerializeField, Range(0f, 1f), Tooltip("How far the light patches are mixed towards white.")]
        private float lightShare = 0.35f;
        [SerializeField, Range(0f, 1f), Tooltip("How much the dark patches are darkened.")]
        private float darkShare = 0.25f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private Color shown;
        private bool tinted;
        private bool restPoseCached;
        private Vector3 curledBasePos;
        private Vector3 curledBaseScale;
        private Vector3 cushionBaseScale;

        /// <summary>Shows the cat in flight: the jumping pose, without its cushion.</summary>
        public void SetPose(bool jumping)
        {
            EnsureRestPoseCached();
            ResetRestPose();
            curled.root.SetActive(!jumping);
            jump.root.SetActive(jumping);
            cushion.SetActive(!jumping);
        }

        /// <summary>Shows the platform seat: the cushion, with the cat curled on it or with a paw print while it is empty.</summary>
        public void ShowResting(bool occupied)
        {
            EnsureRestPoseCached();
            ResetRestPose();
            jump.root.SetActive(false);
            cushion.SetActive(true);
            curled.root.SetActive(occupied);
            SetPawPrintVisible(!occupied);
        }

        internal void SetRestPose(bool showCat, Vector3 catScaleMul, float catLiftY, Vector3 cushionScaleMul)
        {
            EnsureRestPoseCached();
            jump.root.SetActive(false);

            var catVisible = showCat && catScaleMul.x > 0.001f && catScaleMul.y > 0.001f && catScaleMul.z > 0.001f;
            curled.root.SetActive(catVisible);
            if (catVisible)
            {
                curled.root.transform.localPosition = curledBasePos + new Vector3(0f, catLiftY, 0f);
                curled.root.transform.localScale = Vector3.Scale(curledBaseScale, catScaleMul);
            }

            var cushionVisible = cushionScaleMul.x > 0.001f && cushionScaleMul.y > 0.001f && cushionScaleMul.z > 0.001f;
            cushion.SetActive(cushionVisible);
            if (cushionVisible)
                cushion.transform.localScale = Vector3.Scale(cushionBaseScale, cushionScaleMul);

            SetPawPrintVisible(!showCat && cushionVisible);
        }

        internal void TintCushion(Color color, Color mark) => TintCushion(color, color, mark, false);

        internal void TintCushion(Color bolsterColor, Color innerBedColor, Color markColor, bool transient = false)
        {
            if (!transient)
            {
                SharedColorMaterials.Apply(cushionBody, bolsterColor);
                if (cushionInnerBed != null)
                    SharedColorMaterials.Apply(cushionInnerBed, innerBedColor);
                foreach (var part in pawPrint)
                    SharedColorMaterials.Apply(part, markColor);
                return;
            }

            if (block == null)
                block = new MaterialPropertyBlock();

            block.Clear();
            block.SetColor(BaseColor, bolsterColor);
            cushionBody.SetPropertyBlock(block);

            if (cushionInnerBed != null)
            {
                block.Clear();
                block.SetColor(BaseColor, innerBedColor);
                cushionInnerBed.SetPropertyBlock(block);
            }

            block.Clear();
            block.SetColor(BaseColor, markColor);
            foreach (var part in pawPrint)
                part.SetPropertyBlock(block);
        }

        private void EnsureRestPoseCached()
        {
            if (restPoseCached)
                return;

            restPoseCached = true;
            curledBasePos = curled.root != null ? curled.root.transform.localPosition : Vector3.zero;
            curledBaseScale = curled.root != null ? curled.root.transform.localScale : Vector3.one;
            cushionBaseScale = cushion != null ? cushion.transform.localScale : Vector3.one;
        }

        private void ResetRestPose()
        {
            if (curled.root != null)
            {
                curled.root.transform.localPosition = curledBasePos;
                curled.root.transform.localScale = curledBaseScale;
            }

            if (cushion != null)
                cushion.transform.localScale = cushionBaseScale;
        }

        private void SetPawPrintVisible(bool visible)
        {
            if (pawPrint == null)
                return;

            foreach (var mark in pawPrint)
            {
                if (mark == null)
                    continue;

                mark.enabled = visible;
                mark.gameObject.SetActive(visible);
            }
        }

        internal void Tint(Color color)
        {
            if (tinted && color == shown)
                return;

            shown = color;
            tinted = true;

            Apply(curled, color);
            Apply(jump, color);
        }

        private void Apply(PoseModel pose, Color color)
        {
            Paint(pose.body, pose.bodySlot, color);
            Paint(pose.body, pose.lightSlot, Color.Lerp(color, Color.white, lightShare));
            var dark = color * (1f - darkShare);
            dark.a = color.a;
            Paint(pose.body, pose.darkSlot, dark);
        }

        private void Paint(Renderer target, int slot, Color color)
        {
            SharedColorMaterials.Apply(target, slot, color);
        }
    }
}

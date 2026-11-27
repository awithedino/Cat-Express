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
        [SerializeField, Tooltip("Cushion renderer.")]
        private Renderer cushionBody;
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

        /// <summary>Shows the cat in flight: the jumping pose, without its cushion.</summary>
        public void SetPose(bool jumping)
        {
            curled.root.SetActive(!jumping);
            jump.root.SetActive(jumping);
            cushion.SetActive(!jumping);
        }

        /// <summary>Shows the platform seat: the cushion, with the cat curled on it or with a paw print while it is empty.</summary>
        public void ShowResting(bool occupied)
        {
            jump.root.SetActive(false);
            cushion.SetActive(true);
            curled.root.SetActive(occupied);
            foreach (var mark in pawPrint)
            {
                mark.enabled = !occupied;
                mark.gameObject.SetActive(!occupied);
            }
        }

        internal void TintCushion(Color color, Color mark)
        {
            if (block == null)
                block = new MaterialPropertyBlock();

            block.Clear();
            block.SetColor(BaseColor, color);
            cushionBody.SetPropertyBlock(block);
            block.Clear();
            block.SetColor(BaseColor, mark);
            foreach (var part in pawPrint)
                part.SetPropertyBlock(block);
        }

        internal void Tint(Color color)
        {
            if (tinted && color == shown)
                return;

            shown = color;
            tinted = true;
            if (block == null)
                block = new MaterialPropertyBlock();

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
            block.Clear();
            block.SetColor(BaseColor, color);
            target.SetPropertyBlock(block, slot);
        }
    }
}

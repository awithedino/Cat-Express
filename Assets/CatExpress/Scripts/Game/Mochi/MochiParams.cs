using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Decodes the three animation channels carried by Mochi's Params bone.</summary>
    public static class MochiParams
    {
        public static int ExpressionIndex(float raw, int cells)
        {
            var lastCell = Mathf.Max(1, cells) - 1;
            return Mathf.FloorToInt(Mathf.Clamp(raw + 0.5f, 0f, lastCell));
        }

        public static float PopperScale(float raw) => Mathf.Clamp01(raw);

        public static bool BurstStarted(float previous, float current) => previous < 0f && current >= 0f;

        public static float Component(Vector3 delta, int axis, bool flip) => flip ? -delta[axis] : delta[axis];
    }
}

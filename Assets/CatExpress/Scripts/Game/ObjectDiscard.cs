using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Disposes an owned Unity object in either Play mode or Edit mode.</summary>
    public static class ObjectDiscard
    {
        public static void Of(Object target)
        {
            if (target == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}

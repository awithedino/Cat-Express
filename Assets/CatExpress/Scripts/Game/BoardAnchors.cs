using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Scene markers for where the loop, the yard and the loop sign sit. BoardView reads them in place of the stage numbers.</summary>
    [DisallowMultipleComponent]
    public sealed class BoardAnchors : MonoBehaviour
    {
        [SerializeField, Tooltip("Centre of the loop on the board plane.")]
        private Transform loopCentre;
        [SerializeField, Tooltip("Right edge of the loop, level with its centre. The loop's outer width is twice the distance from the centre.")]
        private Transform loopEdge;
        [SerializeField, Tooltip("Where the top lane of the yard lands. Only its depth on the board counts.")]
        private Transform yardTop;
        [SerializeField, Tooltip("Where the loop sign stands.")]
        private Transform loopSignSpot;

        public bool IsComplete => loopCentre != null && loopEdge != null && yardTop != null && loopSignSpot != null;

        /// <summary>Loop centre, loop outer width and yard top, in stage pixels, read from the markers relative to the board.</summary>
        public (double centreX, double centreY, double width, double yardTop) ReadStage(Transform board)
        {
            var (cx, cy) = BoardProjection.StageFromWorld(board.InverseTransformPoint(loopCentre.position));
            var (ex, _) = BoardProjection.StageFromWorld(board.InverseTransformPoint(loopEdge.position));
            var (_, top) = BoardProjection.StageFromWorld(board.InverseTransformPoint(yardTop.position));
            return (cx, cy, System.Math.Abs(ex - cx) * 2, top);
        }

        /// <summary>The sign's place in board space.</summary>
        public Vector3 ReadSignSpot(Transform board) => board.InverseTransformPoint(loopSignSpot.position);

        /// <summary>A value that changes whenever a marker moves; the Editor preview rebuilds on it.</summary>
        public int Signature()
        {
            unchecked
            {
                var hash = 17;
                foreach (var marker in new[] { loopCentre, loopEdge, yardTop, loopSignSpot })
                    hash = hash * 31 + (marker != null ? marker.position.GetHashCode() : 0);

                return hash;
            }
        }

        private void OnDrawGizmos()
        {
            if (!IsComplete)
                return;

            Gizmos.color = new Color(0.2f, 0.6f, 1f, 1f);
            Gizmos.DrawWireSphere(loopCentre.position, 0.12f);
            Gizmos.DrawLine(loopCentre.position, loopEdge.position);
            Gizmos.DrawWireSphere(loopEdge.position, 0.08f);
            var mirror = loopCentre.position - (loopEdge.position - loopCentre.position);
            Gizmos.DrawLine(loopCentre.position, mirror);
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 1f);
            Gizmos.DrawWireSphere(yardTop.position, 0.12f);
            Gizmos.DrawLine(yardTop.position + Vector3.left * 1.6f, yardTop.position + Vector3.right * 1.6f);
            Gizmos.color = new Color(0.3f, 0.9f, 0.3f, 1f);
            Gizmos.DrawWireCube(loopSignSpot.position, new Vector3(0.6f, 0.05f, 0.35f));
        }
    }
}

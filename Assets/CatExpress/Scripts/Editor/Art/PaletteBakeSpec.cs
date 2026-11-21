using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CatExpress.EditorTools.Art
{
    [CreateAssetMenu(menuName = "CatExpress/Art/Palette Bake Spec")]
    public sealed class PaletteBakeSpec : ScriptableObject
    {
        private const string OutputRoot = "Assets/CatExpress/Art/Textures/Baked/";

        [SerializeField, Tooltip("Source PNG mask. All encoded RGB values are read directly from the file.")]
        private Texture2D sourceMask;
        [SerializeField, Tooltip("Paint for the red mask region, in sRGB.")]
        private Color32 red = new Color32(180, 180, 180, 255);
        [SerializeField, Tooltip("Paint for the green mask region, in sRGB.")]
        private Color32 green = new Color32(143, 152, 156, 255);
        [SerializeField, Tooltip("Paint for the blue mask region, in sRGB.")]
        private Color32 blue = new Color32(93, 105, 114, 255);
        [SerializeField, Tooltip("Paint for neutral gray and the common gray component of colored pixels, in sRGB.")]
        private Color32 neutral = new Color32(153, 157, 150, 255);
        [SerializeField, Tooltip("Paint for dark linework, in sRGB. The original mask alpha is preserved.")]
        private Color32 linework = new Color32(31, 27, 31, 255);
        [SerializeField, Range(0, 24), Tooltip("Maximum difference between RGB bytes to treat a pixel as neutral gray.")]
        private int neutralTolerance = 3;
        [SerializeField, Range(0, 64), Tooltip("Pixels with all channels at or below this byte value use the linework color.")]
        private int lineworkCutoff = 9;
        [SerializeField, Range(0.1f, 3f), Tooltip("Exponent applied to linear mask intensity. Values below one lift midtones while preserving linework.")]
        private float valuePower = 1f;
        [SerializeField, Tooltip("Project-relative output PNG path under Assets/CatExpress/Art/Textures/Baked/.")]
        private string outputPath;
        [SerializeField, Tooltip("Optional train paint meshes. The first material slot is sampled for the directional gray bake.")]
        private MeshFilter[] paintedParts = Array.Empty<MeshFilter>();
        [SerializeField, Range(0.65f, 1f), Tooltip("Encoded gray for a vertical train side. Roof-facing normals reach white.")]
        private float sideGray = 0.7f;
        [SerializeField, Range(0.45f, 0.65f), Tooltip("Encoded gray for the train's downward-facing surfaces.")]
        private float undersideGray = 0.45f;

        public Texture2D SourceMask => sourceMask;
        public Color Red => ((Color)red).linear;
        public Color Green => ((Color)green).linear;
        public Color Blue => ((Color)blue).linear;
        public Color Neutral => ((Color)neutral).linear;
        public Color Linework => ((Color)linework).linear;
        public int NeutralTolerance => neutralTolerance;
        public int LineworkCutoff => lineworkCutoff;
        public float ValuePower => valuePower;
        public string OutputPath => outputPath?.Trim().Replace('\\', '/');
        internal MeshFilter[] PaintedParts => paintedParts;
        internal float SideGray => sideGray;
        internal float UndersideGray => undersideGray;

        internal string ValidationError()
        {
            if (sourceMask == null)
                return "Assign a source PNG mask.";

            var path = OutputPath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(OutputRoot, StringComparison.Ordinal) ||
                !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                path.Split('/').Any(segment => segment.Length == 0 || segment.EndsWith(".", StringComparison.Ordinal) ||
                    segment.EndsWith(" ", StringComparison.Ordinal) || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
                return $"Set an output PNG path under {OutputRoot}";

            if (neutralTolerance < 0 || neutralTolerance > 24 || lineworkCutoff < 0 || lineworkCutoff > 64 ||
                !(valuePower >= 0.1f && valuePower <= 3f))
                return "Palette controls are outside their Inspector ranges.";
            if (paintedParts.Length > 0 && (paintedParts.Any(part => part == null || part.sharedMesh == null) ||
                !(sideGray >= 0.65f && sideGray <= 1f && undersideGray >= 0.45f && undersideGray <= 0.65f)))
                return "Assign valid painted train meshes and keep the gray values inside their Inspector ranges.";

            return null;
        }

        private void OnValidate()
        {
            if (sourceMask == null && string.IsNullOrWhiteSpace(outputPath))
                return;

            var error = ValidationError();
            if (error != null)
                Debug.LogError(error, this);
        }
    }
}

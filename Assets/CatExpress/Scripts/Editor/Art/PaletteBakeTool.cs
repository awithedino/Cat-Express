using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools.Art
{
    /// <summary>Bakes an sRGB albedo PNG from a source mask and a palette spec.</summary>
    public static class PaletteBakeTool
    {
        private const string Menu = "CatExpress/Art/Bake Selected Palettes";

        [MenuItem(Menu, true)]
        private static bool CanBakeSelection() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            Selection.objects.Any(asset => asset is PaletteBakeSpec);

        [MenuItem(Menu)]
        public static void BakeSelection()
        {
            foreach (var spec in Selection.objects.OfType<PaletteBakeSpec>())
            {
                try
                {
                    Bake(spec);
                    Debug.Log($"Baked palette to {spec.OutputPath}", spec);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"{spec.name}: {exception.Message}", spec);
                }
            }
        }

        public static Texture2D Bake(PaletteBakeSpec spec)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Bake palettes in Edit Mode.");
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            var error = spec.ValidationError();
            if (error != null)
                throw new InvalidOperationException(error);

            var sourcePath = AssetDatabase.GetAssetPath(spec.SourceMask);
            var outputPath = spec.OutputPath;
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Assign a source PNG mask.");
            if (string.Equals(sourcePath, outputPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose an output path distinct from the mask.");

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(sourcePath)))
                    throw new InvalidOperationException($"Could not decode {sourcePath}");

                var pixels = texture.GetPixels32();
                var originalMask = spec.PaintedParts.Length == 0 ? null : (Color32[])pixels.Clone();
                var red = spec.Red;
                var green = spec.Green;
                var blue = spec.Blue;
                var neutral = spec.Neutral;
                var linework = spec.Linework;
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = PaletteBakeMath.Apply(pixels[i], red, green, blue, neutral, linework,
                        spec.NeutralTolerance, spec.LineworkCutoff, spec.ValuePower);
                }

                if (originalMask != null)
                    TrainNormalPaletteBake.Apply(spec, originalMask, pixels, texture.width, texture.height);

                texture.SetPixels32(pixels);
                texture.Apply(false);
                WriteIfChanged(outputPath, ImageConversion.EncodeToPNG(texture));
                AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(outputPath);
                if (importer == null)
                    throw new InvalidOperationException($"Could not import {outputPath}");
                if (!importer.sRGBTexture || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.sRGBTexture = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }

                return AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void WriteIfChanged(string path, byte[] png)
        {
            var exists = File.Exists(path);
            if (exists && File.ReadAllBytes(path).SequenceEqual(png))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporaryPath, png);
                if (exists)
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
    }
}

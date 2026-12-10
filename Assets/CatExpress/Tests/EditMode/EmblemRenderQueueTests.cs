using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>The coat emblems must draw before the booster and tutorial dim, or they stay bright on dimmed trains.</summary>
    public sealed class EmblemRenderQueueTests
    {
        private const string DimMaterialPath = "Assets/CatExpress/Art/Materials/BoosterHighlightDim.mat";
        private const string EmblemPathFormat = "Assets/CatExpress/Art/Materials/Toon/M_Emblem{0}.mat";

        [Test]
        public void Emblems_DrawBeforeTheHighlightDim([Values(0, 1, 2, 3, 4)] int coat)
        {
            var dim = AssetDatabase.LoadAssetAtPath<Material>(DimMaterialPath);
            var emblem = AssetDatabase.LoadAssetAtPath<Material>(string.Format(EmblemPathFormat, coat));
            Assert.That(dim, Is.Not.Null, DimMaterialPath);
            Assert.That(emblem, Is.Not.Null, string.Format(EmblemPathFormat, coat));

            Assert.That(emblem.renderQueue, Is.LessThan(dim.renderQueue));
        }
    }
}

using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    public class StationTransitionTests
    {
        private const string PassengerPrefabPath = "Assets/CatExpress/Prefabs/Game/PassengerMarker.prefab";
        private const string StationPrefabPath = "Assets/CatExpress/Prefabs/Game/Station.prefab";

        [Test]
        public void CatLandBounce_SquashesEarlyAndSettlesToIdentityAtDuration()
        {
            var start = StationTransitionMath.EvaluateCatLandBounce(0f, 0.28f, false);
            Assert.Greater(start.CatScale.x, 1.15f);
            Assert.Less(start.CatScale.y, 0.80f);
            Assert.Greater(start.CatLiftY, 0.03f);
            Assert.Less(start.CushionScale.y, 0.85f);

            var end = StationTransitionMath.EvaluateCatLandBounce(0.28f, 0.28f, false);
            Assert.AreEqual(1f, end.CatScale.x, 1e-4f);
            Assert.AreEqual(1f, end.CatScale.y, 1e-4f);
            Assert.AreEqual(1f, end.CatScale.z, 1e-4f);
            Assert.AreEqual(0f, end.CatLiftY, 1e-5f);
            Assert.AreEqual(Vector3.one, end.CushionScale);
        }

        [TestCase(3)]
        [TestCase(6)]
        public void DoneSeat_StaggersSeatsAndReachesZeroScaleBeforeCompletion(int seatCount)
        {
            var first = StationTransitionMath.EvaluateDoneSeat(0.42f, 0, seatCount, false);
            var last = StationTransitionMath.EvaluateDoneSeat(0.42f, seatCount - 1, seatCount, false);
            Assert.Greater(first.CatHopY, last.CatHopY, "first seat should start hopping before last seat");

            for (var i = 0; i < seatCount; i++)
            {
                var finished = StationTransitionMath.EvaluateDoneSeat(0.98f, i, seatCount, false);
                Assert.AreEqual(0f, finished.CatScale, 1e-4f, $"seat {i} cat should shrink out cleanly before reopen");
                Assert.AreEqual(0f, finished.CushionScale, 1e-4f, $"seat {i} cushion should tuck away cleanly before reopen");
            }
        }

        [Test]
        public void DonePlatform_PulsesEarlyAndDipsBeforeTransition()
        {
            var pulse = StationTransitionMath.EvaluateDonePlatform(0.18f, false);
            Assert.Greater(pulse.ScaleMul.y, 1.04f);
            Assert.Greater(pulse.GlowBoost, 0.15f);

            var dip = StationTransitionMath.EvaluateDonePlatform(1.0f, false);
            Assert.Less(dip.ScaleMul.y, 0.92f);
            Assert.Less(dip.OffsetY, 0f);
        }

        [Test]
        public void OpenPopIn_StartsAtZeroAndSettlesToOne()
        {
            var firstStart = StationTransitionMath.EvaluateOpenPopIn(0f, 0.30f, 0, 3, false);
            Assert.AreEqual(0f, firstStart.CushionScale, 1e-4f);
            Assert.AreEqual(0f, firstStart.ColorBlend, 1e-4f);

            var settled = StationTransitionMath.EvaluateOpenPopIn(0.30f, 0.30f, 2, 3, false);
            Assert.AreEqual(1f, settled.CushionScale, 1e-4f);
            Assert.AreEqual(1f, settled.ColorBlend, 1e-4f);
            Assert.AreEqual(1f, settled.PlatformScaleMul.x, 1e-4f);
            Assert.AreEqual(1f, settled.PlatformScaleMul.y, 1e-4f);
            Assert.AreEqual(0f, settled.PlatformOffsetY, 1e-4f);
        }

        [Test]
        public void ClosedSettle_BlendsColorSmoothlyFromZeroToOne()
        {
            var start = StationTransitionMath.EvaluateClosedSettle(0f, 0.34f);
            var mid = StationTransitionMath.EvaluateClosedSettle(0.17f, 0.34f);
            var end = StationTransitionMath.EvaluateClosedSettle(0.34f, 0.34f);

            Assert.AreEqual(0f, start.ColorBlend, 1e-4f);
            Assert.AreEqual(0.5f, mid.ColorBlend, 1e-3f);
            Assert.AreEqual(1f, end.ColorBlend, 1e-4f);
            Assert.AreEqual(0f, end.PlatformOffsetY, 1e-4f);
        }

        [Test]
        public void ReducedMotion_RemovesOvershootAndBreathing()
        {
            Assert.AreEqual(Vector3.one, StationTransitionMath.EvaluateSleepBreath(1.25f, 1f, true));
            var land = StationTransitionMath.EvaluateCatLandBounce(0.05f, 0.28f, true);
            Assert.AreEqual(Vector3.one, land.CatScale);

            var popMid = StationTransitionMath.EvaluateOpenPopIn(0.24f, 0.30f, 0, 3, true);
            Assert.LessOrEqual(popMid.CushionScale, 1.0001f);
            Assert.LessOrEqual(popMid.PlatformScaleMul.y, 1.0001f);
        }

        [Test]
        public void PassengerMarkerPrefab_HasBolsterInnerBedAndOutlineAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PassengerPrefabPath);
            Assert.That(prefab, Is.Not.Null, PassengerPrefabPath);

            var pv = prefab.GetComponent<PassengerView>();
            Assert.That(pv, Is.Not.Null);

            var so = new SerializedObject(pv);
            var body = so.FindProperty("cushionBody").objectReferenceValue as MeshRenderer;
            var innerBed = so.FindProperty("cushionInnerBed").objectReferenceValue as MeshRenderer;
            Assert.That(body, Is.Not.Null, "cushionBody should be assigned");
            Assert.That(innerBed, Is.Not.Null, "cushionInnerBed should be assigned");

            var bodyFilter = body.GetComponent<MeshFilter>();
            var innerFilter = innerBed.GetComponent<MeshFilter>();
            Assert.That(bodyFilter.sharedMesh, Is.Not.Null);
            Assert.That(innerFilter.sharedMesh, Is.Not.Null);
            Assert.AreEqual("CatCushionBolster", bodyFilter.sharedMesh.name);
            Assert.AreEqual("CatCushionWell", innerFilter.sharedMesh.name);

            var silhouette = body.transform.Find("Silhouette");
            Assert.That(silhouette, Is.Not.Null, "Cushion/Body/Silhouette outline should exist");
            Assert.That(silhouette.GetComponent<MeshRenderer>().sharedMaterial, Is.Not.Null);

            var stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            Assert.That(stationPrefab, Is.Not.Null, StationPrefabPath);
        }
    }
}

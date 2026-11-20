using System;
using System.Collections.Generic;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game
{
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField, Tooltip("Cube mesh prefab used for boards, grid lines and portal shells.")]
        private Renderer blockPrefab;
        [SerializeField, Tooltip("Track line prefab used for the ring, stadium and branches.")]
        private LineRenderer trackPrefab;
        [SerializeField, Tooltip("Reusable engine and carriage prefab.")]
        private TrainCarView trainCarPrefab;
        [SerializeField, Tooltip("Reusable station platform prefab.")]
        private StationView stationPrefab;
        [SerializeField, Tooltip("Mesh marker used for an airborne passenger.")]
        private Renderer passengerPrefab;
        [SerializeField, Tooltip("Train and station colors in the level data palette order.")]
        private Color[] palette;
        [SerializeField, Tooltip("Board surface colors, ordered loop, yard, grid, tunnel and home.")]
        private Color[] surfaceColors;

        private readonly Dictionary<int, (Train Train, TrainCarView[] Cars, Renderer[] Links)> rollingStock =
            new Dictionary<int, (Train, TrainCarView[], Renderer[])>();
        private readonly Dictionary<Flyer, Vector3> hopOrigins = new Dictionary<Flyer, Vector3>();
        private readonly List<Renderer> hopping = new List<Renderer>();
        private readonly List<Flyer> expiredHops = new List<Flyer>();
        private MaterialPropertyBlock paint;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private StationView[] stations;
        private Transform attempt;
        private ReferenceLayout layout;

        private void Awake() => paint = new MaterialPropertyBlock();

        public void Build(Simulation simulation)
        {
            if (attempt != null)
            {
                attempt.gameObject.SetActive(false);
                Destroy(attempt.gameObject);
            }

            rollingStock.Clear();
            hopping.Clear();
            hopOrigins.Clear();
            attempt = new GameObject("Attempt").transform;
            attempt.SetParent(transform, false);
            layout = simulation.Layout;
            BuildYard(simulation.Level);
            BuildTracks();

            Portal("YardTunnel", layout.InX, layout.InMouth, layout.InWidth);
            Portal("LoopTunnel", layout.OutX, layout.OutMouth, layout.Car * 1.65);
            Block("Home", layout.HouseIn + layout.Car * 0.65, layout.Yc,
                layout.Car * 1.3, layout.Car * 1.8, 0.25f, surfaceColors[4]);

            stations = new StationView[simulation.Stations.Count];
            var stationSize = layout.Car * 2.1;
            for (var i = 1; i < stations.Length; i++)
                stationSize = Math.Min(stationSize, (layout.StationTop[i] - layout.StationTop[i - 1]) * 0.90);

            for (var i = 0; i < stations.Length; i++)
            {
                var view = Instantiate(stationPrefab, attempt);
                view.name = $"Station{i + 1}";
                view.transform.localPosition = BoardProjection.World(layout.X0 + layout.StationTop[i], layout.Yc);
                view.transform.localScale = Vector3.one * (float)(stationSize * BoardProjection.WorldUnitsPerPixel);
                stations[i] = view;
            }

            foreach (var train in simulation.Trains)
            {
                var root = new GameObject($"Train{train.Id}").transform;
                root.SetParent(attempt, false);
                var views = new TrainCarView[train.Length];
                var links = new Renderer[train.Length - 1];
                for (var i = 0; i < views.Length; i++)
                {
                    views[i] = Instantiate(trainCarPrefab, root);
                    views[i].name = i == 0 ? "Engine" : $"Carriage{i}";
                    views[i].SetColor(palette[train.Color]);
                }

                for (var i = 0; i < links.Length; i++)
                {
                    links[i] = Instantiate(blockPrefab, root);
                    links[i].name = $"Coupler{i + 1}";
                    Tint(links[i], Color.Lerp(palette[train.Color], surfaceColors[3], 0.65f));
                }

                rollingStock.Add(train.Id, (train, views, links));
            }

            Draw(simulation);
        }

        public void Draw(Simulation simulation)
        {
            foreach (var train in simulation.Trains)
                DrawTrain(train, simulation.HintTrainId == train.Id);

            foreach (var station in simulation.Stations)
            {
                var closed = station.State == StationState.Closed;
                var color = closed ? surfaceColors[2] : palette[station.Color];
                stations[station.Index].Draw(color, closed ? 0 : station.Required, station.Have);
            }

            DrawPassengers(simulation);
        }

        private void DrawTrain(Train train, bool hinted)
        {
            var hidden = train.State == TrainState.Tunnel || train.State == TrainState.Gone;
            var parked = train.State == TrainState.Idle || (train.State == TrainState.Exit && train.Lifted);
            var spacing = parked || train.State == TrainState.Exit ? layout.Cs : layout.Car;
            var (_, views, links) = rollingStock[train.Id];
            for (var i = 0; i < views.Length; i++)
            {
                var view = views[i];
                var offset = i * spacing;
                var point = default(Point2);
                var visible = !hidden;
                if (visible)
                {
                    point = SampleCar(train, parked, offset);
                    if (train.State == TrainState.Exit && !parked)
                        visible = point.Y >= layout.InMouth;
                    else if (train.State == TrainState.Emerge ||
                        (train.State == TrainState.Loop && offset > train.LoopDistance))
                        visible = point.Y >= layout.OutMouth;
                    else if (train.State == TrainState.Depot)
                        visible = point.X <= layout.HouseIn;
                }

                view.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                var front = SampleCar(train, parked, Math.Max(0, offset - spacing * 0.22));
                var back = SampleCar(train, parked, offset + spacing * 0.22);
                var direction = BoardProjection.World(front.X, front.Y) - BoardProjection.World(back.X, back.Y);
                var height = parked && train.Lifted ? (float)train.Lift * 0.70f : 0.06f;
                view.Draw(BoardProjection.World(point.X, point.Y, height), direction,
                    (float)spacing * BoardProjection.WorldUnitsPerPixel, i == 0, train.HasCat(i), hinted && i == 0);
            }

            var linkSize = (float)spacing * BoardProjection.WorldUnitsPerPixel;
            for (var i = 0; i < links.Length; i++)
            {
                var link = links[i].transform;
                var ahead = views[i].transform;
                var behind = views[i + 1].transform;
                var direction = ahead.localPosition - behind.localPosition;
                var length = direction.magnitude;
                var visible = ahead.gameObject.activeSelf && behind.gameObject.activeSelf && length > 0.001f;
                link.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                link.localPosition = (ahead.localPosition + behind.localPosition) * 0.5f + Vector3.up * (linkSize * 0.16f);
                link.localRotation = Quaternion.LookRotation(direction);
                link.localScale = new Vector3(linkSize * 0.25f, linkSize * 0.10f, length);
            }
        }

        private Point2 SampleCar(Train train, bool parked, double offset) =>
            parked ? TrainPath.Parked(train, layout, offset) : TrainPath.Car(train, layout, offset);

        public void CaptureHops(Simulation simulation)
        {
            foreach (var flyer in simulation.Flyers)
            {
                if (hopOrigins.ContainsKey(flyer))
                    continue;

                var train = rollingStock[flyer.FromTrain].Train;
                var point = TrainPath.Loop(layout, train.HeadS - flyer.FromCar * layout.Car);
                hopOrigins.Add(flyer, BoardProjection.World(point.X, point.Y, 0.20f));
            }
        }

        private void DrawPassengers(Simulation simulation)
        {
            var count = simulation.Flyers.Count;
            while (hopping.Count < count)
            {
                var marker = Instantiate(passengerPrefab, attempt);
                marker.transform.localScale = Vector3.one * 0.095f;
                hopping.Add(marker);
            }

            expiredHops.Clear();
            foreach (var flyer in hopOrigins.Keys)
            {
                if (simulation.Ticks >= flyer.LandTick)
                    expiredHops.Add(flyer);
            }

            foreach (var flyer in expiredHops)
                hopOrigins.Remove(flyer);

            for (var i = 0; i < hopping.Count; i++)
            {
                var marker = hopping[i];
                marker.gameObject.SetActive(i < count);
                if (i >= count)
                    continue;

                var flyer = simulation.Flyers[i];
                var u = 1f - (flyer.LandTick - simulation.Ticks) / (float)simulation.Tuning.HopTicks;
                var target = stations[flyer.Station.Index].Spot(flyer.Slot, flyer.Station.Required);
                var localTarget = attempt.InverseTransformPoint(target);
                marker.transform.localPosition = Vector3.Lerp(hopOrigins[flyer], localTarget, u)
                    + Vector3.up * (0.32f * 4 * u * (1 - u));
                Tint(marker, palette[flyer.Station.Color]);
            }
        }

        private void BuildYard(LevelDef level)
        {
            var width = layout.Cs * level.W;
            var depth = layout.Cs * level.H;
            Block("LoopMat", ReferenceLayout.StageWidth / 2, layout.TopHeight / 2,
                ReferenceLayout.StageWidth, layout.TopHeight, -0.04f, surfaceColors[0]);
            Block("YardMat", layout.OriginX + width / 2, layout.OriginY + depth / 2,
                width, depth, -0.045f, surfaceColors[1]);

            for (var x = 0; x <= level.W; x++)
                Block("GridColumn", layout.OriginX + x * layout.Cs, layout.OriginY + depth / 2,
                    1.3, depth, -0.036f, surfaceColors[2]);
            for (var y = 0; y <= level.H; y++)
                Block("GridRow", layout.OriginX + width / 2, layout.OriginY + y * layout.Cs,
                    width, 1.3, -0.035f, surfaceColors[2]);
        }

        private void BuildTracks()
        {
            const int segments = 96;
            var oval = new Point2[segments];
            for (var i = 0; i < segments; i++)
                oval[i] = TrainPath.Loop(layout, i * layout.P / segments);

            Track("Loop", oval, layout.TrackWidth, true);
            var ring = Route.Make(new[]
            {
                new Point2(layout.InX, layout.LaneTop),
                new Point2(layout.LaneRight, layout.LaneTop),
                new Point2(layout.LaneRight, layout.LaneBottom),
                new Point2(layout.LaneLeft, layout.LaneBottom),
                new Point2(layout.LaneLeft, layout.LaneTop),
                new Point2(layout.InX, layout.LaneTop)
            }, layout.Cs * 0.75);
            Track("YardRing", ring.Points, layout.Cs * 0.38, false);
            Track("TunnelApproach", new[] { new Point2(layout.InX, layout.LaneTop),
                new Point2(layout.InX, layout.InMouth) }, layout.Cs * 0.38, false);

            var emerge = layout.EmergeRoute(2);
            var approach = new List<Point2> { new Point2(layout.OutX, layout.OutMouth) };
            for (var i = 1; i < emerge.Points.Count; i++)
            {
                if (emerge.Points[i].Y >= layout.OutMouth)
                    approach.Add(emerge.Points[i]);
            }

            Track("LoopApproach", approach, layout.TrackWidth, false);
            Track("HomeBranch", new[] { new Point2(layout.X1 + layout.R, layout.Yc),
                new Point2(layout.HouseIn, layout.Yc) }, layout.TrackWidth, false);
        }

        private void Track(string label, IReadOnlyList<Point2> points, double width, bool closed)
        {
            var line = Instantiate(trackPrefab, attempt);
            line.name = label;
            line.loop = closed;
            line.widthMultiplier = (float)width * BoardProjection.WorldUnitsPerPixel;
            var positions = new Vector3[points.Count];
            for (var i = 0; i < positions.Length; i++)
                positions[i] = BoardProjection.World(points[i].X, points[i].Y, 0.015f);

            line.positionCount = positions.Length;
            line.SetPositions(positions);
        }

        private void Portal(string label, double x, double y, double width) =>
            Block(label, x, y - width * 0.24, width, width * 0.48, 0.17f, surfaceColors[3]);

        private void Block(string label, double x, double y, double width, double depth, float height, Color color)
        {
            var block = Instantiate(blockPrefab, attempt);
            block.name = label;
            block.transform.localPosition = BoardProjection.World(x, y, height);
            block.transform.localScale = new Vector3((float)width * BoardProjection.WorldUnitsPerPixel,
                height > 0 ? height * 2 : 0.04f, (float)depth * BoardProjection.WorldUnitsPerPixel);
            Tint(block, color);
        }

        private void Tint(Renderer target, Color color)
        {
            paint.SetColor(BaseColor, color);
            target.SetPropertyBlock(paint);
        }
    }
}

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
        [SerializeField, Tooltip("Mesh prefab used for boards and grid lines.")]
        private Renderer blockPrefab;
        [SerializeField, Tooltip("Curved flexible coupler prefab placed between consecutive cars.")]
        private TrainCouplerView couplerPrefab;
        [SerializeField, Tooltip("Rail and sleeper meshes used for the stadium and branches.")]
        private TrackView trackPrefab;
        [SerializeField, Tooltip("One straight perimeter tile. The ends face local positive and negative Z.")]
        private Transform yardStraightPrefab;
        [SerializeField, Tooltip("One curved perimeter tile. The ends face local positive X and negative Z.")]
        private Transform yardCornerPrefab;
        [SerializeField, Tooltip("Three-way rail whose branch curves toward local negative X and opens toward negative Z.")]
        private Transform leftJunctionPrefab;
        [SerializeField, Tooltip("Three-way rail whose branch curves toward local positive X and opens toward negative Z.")]
        private Transform rightJunctionPrefab;
        [SerializeField, Tooltip("Tunnel with its mouth centered on the origin and facing local positive Z.")]
        private Transform tunnelPrefab;
        [SerializeField, Tooltip("Transparent floor gradient inside each tunnel.")]
        private Shader tunnelInteriorShader;
        [SerializeField, Min(1f), Tooltip("Extra room across a tunnel mouth, relative to its base width.")]
        private float tunnelWidthScale = 1.30f;
        [SerializeField, Min(1f), Tooltip("Extra headroom relative to the original tunnel model.")]
        private float tunnelHeightScale = 1.65f;
        [SerializeField, Range(0.01f, 0.45f), Tooltip("How far behind the arch front the dark opening panel stands, in the stone model's own units. Too deep and the cliff rock covers it.")]
        private float tunnelPlugInset = 0.05f;
        [SerializeField, Min(0.1f), Tooltip("Depth of the visible inner rail and fade, measured in cars.")]
        private float tunnelInteriorCars = 0.84f;
        [SerializeField, Tooltip("Depot with its door centered on the origin and facing local positive Z.")]
        private Transform depotPrefab;
        [SerializeField, Tooltip("Reusable engine and carriage prefab.")]
        private TrainCarView trainCarPrefab;
        [SerializeField, Tooltip("One rigid engine model that spans both slots of a two-cell engine. Used only by levels with engineCells 2.")]
        private TrainCarView longEnginePrefab;
        [SerializeField, Tooltip("Key and padlock pair shown on a locked train and its key train.")]
        private LockKeyView lockKeyPrefab;
        [SerializeField, Tooltip("Reusable station platform prefab.")]
        private StationView stationPrefab;
        [SerializeField, Tooltip("Mesh marker used for an airborne passenger.")]
        private PassengerView passengerPrefab;
        [SerializeField, Range(0.02f, 0.6f), Tooltip("Share of a hop spent growing out of the carriage roof.")]
        private float hopPopShare = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("Size of a passenger as it leaves the roof, relative to its size in the air.")]
        private float hopPopStartScale = 0.15f;
        [SerializeField, Tooltip("World-space south (-Z) offset applied to parked trains so their 3D height fits inside yard cells under the tilted camera; blends to 0 as a train departs.")]
        private float parkedTrainSouthOffset = 0.2f;
        [SerializeField, ColorUsage(false, true), Tooltip("Train and station colors in the level data palette order.")]
        private Color[] palette;
        [SerializeField, Tooltip("Board surface colors, ordered loop, yard, grid and coupler trim.")]
        private Color[] surfaceColors;
        [SerializeField, Tooltip("Ribbon prefab for the glow strip under the loop rails.")]
        private RibbonView glowPrefab;
        [SerializeField, Min(1f), Tooltip("Glow strip width as a multiple of the loop track width.")]
        private float glowWidthScale = 1.6f;
        [SerializeField, Tooltip("Height of the glow strip, between the floor mats and the rails.")]
        private float glowHeight = -0.02f;
        [SerializeField, Tooltip("Concrete bed under the rails, with an uneven grass line along its edge.")]
        private BallastSettings ballast = new BallastSettings();
        [SerializeField, Tooltip("Drawbar between an engine and its carriages.")]
        private Color couplerColor = new Color(0.95f, 0.80f, 0.38f, 1f);
        [SerializeField, Range(0.02f, 0.3f), Tooltip("Curved coupler tube diameter as a share of the car spacing.")]
        private float couplerWidthShare = 0.17f;
        [SerializeField, Range(0f, 0.5f), Tooltip("Vertical lift of the coupler above the hitch midline, as a share of car spacing.")]
        private float couplerLiftShare = 0.22f;
        [SerializeField, Range(-0.15f, 0.35f), Tooltip("Extra gap between the engine and the first carriage once a train has escaped the yard, as a share of car spacing.")]
        private float escapedEngineGapShare = 0.045f;
        [SerializeField, Range(-0.15f, 0.25f), Tooltip("Extra gap between adjacent carriage hitches once a train has escaped the yard, as a share of car spacing.")]
        private float escapedCarGapShare = 0f;
        [SerializeField, Range(0.25f, 3f), Tooltip("Travel distance (in car spacings) over which carriages smoothly pack closer and couplers fade out on escape.")]
        private float escapedPackDistanceInCars = 1.25f;
        [Header("Booster Highlighting")]
        [SerializeField, Tooltip("Primary outline colour for Crane-qualified trains.")]
        private Color boosterHighlightColor = Color.white;
        [SerializeField, Tooltip("Peak pulse outline colour for Crane-qualified trains.")]
        private Color boosterHighlightPulseColor = new Color(0.95f, 0.98f, 1f, 1f);
        [SerializeField, Tooltip("Outline colour for Treat-qualified stations. Only the width pulses.")]
        private Color stationHighlightColor = new Color(1f, 0.824f, 0.247f, 1f);
        [SerializeField, Range(0.005f, 0.08f), Tooltip("Outline extrusion width on qualified trains while Crane is armed.")]
        private float trainOutlineHighlightWidth = 0.028f;
        [SerializeField, Range(0.005f, 0.08f), Tooltip("Outline extrusion width on qualified stations while Treat is armed.")]
        private float stationOutlineHighlightWidth = 0.030f;
        [SerializeField, Min(0f), Tooltip("Pulse speed in radians per second for booster target outlines.")]
        private float boosterHighlightPulseSpeed = 4.5f;
        [SerializeField, Tooltip("Screen-space dim tint applied behind qualified booster targets.")]
        private Color boosterDimColor = new Color(0.003f, 0.004f, 0.014f, 0.91f);
        [SerializeField, Tooltip("Stencil write material (CatExpress/UI/BoosterHighlightMask) for qualified bodies.")]
        private Material highlightBodyMaskMaterial;
        [SerializeField, Tooltip("Stencil write material (CatExpress/UI/BoosterOutlineMask) for qualified outlines.")]
        private Material highlightOutlineMaskMaterial;
        [SerializeField, Tooltip("Stencil-tested dim scrim material (CatExpress/UI/BoosterHighlightDim).")]
        private Material highlightDimMaterial;
        [Header("Crane Visual")]
        [SerializeField, Tooltip("Animated Spine hand prefab that grabs and lifts a train when Crane is used.")]
        private CraneHandVisual craneHandPrefab;
        [SerializeField, Min(0.2f), Tooltip("Seconds for the Crane hand to carry the grabbed train from the yard to above its upper loop spot.")]
        private float craneCarryDuration = 0.55f;
        [SerializeField, Min(0.05f), Tooltip("Seconds to drop the lifted train onto the upper loop rail once the Out release clip begins.")]
        private float craneDropDuration = 0.22f;
        [SerializeField, Min(0.1f), Tooltip("Height above the upper loop rail while the Crane hand carries and hovers a lifted train before setting it down.")]
        private float craneHoverHeight = 0.85f;
        [Header("Treat Visual")]
        [SerializeField, Tooltip("Fish that drops onto the station a Treat serves.")]
        private TreatDropView treatDropPrefab;
        [SerializeField, Tooltip("Size of the raised grass plateau under the station loop.")]
        private PlateauSettings plateauSettings = new PlateauSettings();
        [SerializeField, Tooltip("Trees, bushes, rocks, grass and flowers around the board.")]
        private DressingSettings dressing = new DressingSettings();
        [SerializeField, Tooltip("Where the loop and the yard sit on screen, the same for every level.")]
        private StageMapSettings stageMap = new StageMapSettings();
        [SerializeField, Tooltip("Hand-modelled terrain pieces; when complete they replace the generated plateau, hills and dressing.")]
        private TerrainKitSettings terrainKit = new TerrainKitSettings();
        [SerializeField, Tooltip("The sign under the loop that shows the carriage count.")]
        private LoopSignSettings loopSign = new LoopSignSettings();
        [SerializeField, Tooltip("Scene markers for the loop, the yard and the sign. When complete they replace the stage numbers and the sign gap.")]
        private BoardAnchors anchors;

        private readonly Dictionary<int, (Train Train, TrainCarView[] Cars, TrainCouplerView[] Links, Transform Root, float[] Opacities)> rollingStock =
            new Dictionary<int, (Train, TrainCarView[], TrainCouplerView[], Transform, float[])>();
        private static readonly string[] SideNames = { "Top", "Right", "Bottom", "Left" };
        private readonly Dictionary<Flyer, Vector3> hopOrigins = new Dictionary<Flyer, Vector3>();
        // The tick each carriage lost its cat, which times its lid; keyed by train id and car slot.
        private readonly Dictionary<(int Train, int Car), int> carHopTicks = new Dictionary<(int Train, int Car), int>();
        private readonly HashSet<(int Train, int Car)> poppedLids = new HashSet<(int Train, int Car)>();
        private readonly List<PassengerView> hopping = new List<PassengerView>();
        private readonly List<LockKeyView> lockPairs = new List<LockKeyView>();
        private readonly List<Flyer> expiredHops = new List<Flyer>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ShadowColor = Shader.PropertyToID("_SColor");
        private static readonly int UseRim = Shader.PropertyToID("_UseRim");
        private static readonly int RimColor = Shader.PropertyToID("_RimColor");
        private static readonly int RimMin = Shader.PropertyToID("_RimMin");
        private static readonly int RimMax = Shader.PropertyToID("_RimMax");
        private static readonly int UseRimLightMask = Shader.PropertyToID("_UseRimLightMask");
        // The fitted rail mesh is normalized to the full width of the curated tile's sleepers.
        private const double SleeperWidthShare = 0.649;
        private const string AttemptName = "Attempt";
        private const float PairedTunnelDepthShare = 0.65f;
        private const float PairedLoopTunnelWidthScale = 0.95f;
        private const float PairedYardTunnelLengthShare = 0.8f;
        private const float LongEngineOverhang = 0.7f;
        private const float HopMarkerSize = 0.15f;
        private const float CouplerOverlapShare = 0.05f;
        private const int BallastCornerSegments = 24;
        private const float InteriorRailShellShare = 0.97f;
        // The dark panel in a tunnel mouth, in the stone model's own units: inside the walls and under the roof.
        private const float TunnelPlugHalfWidth = 0.40f;
        private const float TunnelPlugHeight = 0.44f;
        private const float TunnelPlugFade = 0.7f;
        private const double LoopTunnelWidthInCars = 1.65;
        private const double DepotWidthInCars = 1.8;
        private RibbonView glow;
        private StationView[] stations;
        private Transform attempt;
        private Vector3 loopSignSpot;
        private Transform yardGroup;
        private Transform stationsGroup;
        private Transform depotGroup;
        private Transform portalsGroup;
        private Transform trainsGroup;
        private Transform passengersGroup;
        private Transform tracksGroup;
        private ReferenceLayout layout;
        private PlateauLayout plateau;
        private StageMap map;
        private ZoneWorld loopZone = ZoneWorld.Identity;
        private ZoneWorld yardZone = ZoneWorld.Identity;
        // The zone the code being built or drawn belongs to: Project and Px place and size things in it.
        private ZoneWorld drawZone = ZoneWorld.Identity;
        private LevelDef level;
        private TerrainShape shape;
        private TerrainHeightMap kitHeights;
        private Mesh kitHeightsMesh;
        private RollingStockOpacity trainOpacity;
        private readonly List<UnityEngine.Object> terrainAssets = new List<UnityEngine.Object>();
        private struct TrainSnapshot
        {
            public TrainState State;
            public bool Lifted;
            public bool PlacingOnRail;
            public double RouteDistance;
            public double HeadS;
            public double LoopDistance;
            public double DepotDistance;
            public double Lift;
        }

        private sealed class CraneCarryState
        {
            public CraneHandVisual Hand;
            public float Elapsed;
            public float GrabDuration;
            public float CarryDuration;
            public float DropElapsed;
            public bool Releasing;
        }

        private readonly Dictionary<int, TrainSnapshot> prevTrains = new Dictionary<int, TrainSnapshot>();
        private readonly Dictionary<int, CraneCarryState> craneCarries = new Dictionary<int, CraneCarryState>();
        private readonly List<int> craneCarryKeys = new List<int>();
        private Mesh tunnelInteriorMesh;
        private Mesh tunnelPlugMesh;
        private Material tunnelInteriorMaterial;
        private Simulation lastSimulation;
        private TreatDropView treatDrop;
        private int treatReleaseTick;
        private Mesh dimQuadMesh;
        private MaterialPropertyBlock dimBlock;
        private int tutorialHighlightTrainId = -1;
        private int tutorialHighlightStationIndex = -1;
        private bool tutorialDimBackground;
        private float InteriorDepthInCars => layout.PairedTunnels
            ? tunnelInteriorCars * PairedTunnelDepthShare : tunnelInteriorCars;
        private float YardTunnelLengthShare => layout.PairedTunnels ? PairedYardTunnelLengthShare : 1f;

        /// <summary>The loop count sign of the current attempt; null before the first Build or without a sign prefab.</summary>
        public LoopSignView LoopSign { get; private set; }

        /// <summary>The glow strip under the loop rails of the current attempt; null before the first Build.</summary>
        public Renderer GlowRenderer => glow != null ? glow.Renderer : null;

        /// <summary>World-space south (-Z) offset applied to parked trains.</summary>
        public float ParkedTrainSouthOffset => parkedTrainSouthOffset;

        /// <summary>Train highlighted by an active tutorial step, or -1 when none is highlighted.</summary>
        public int TutorialHighlightTrainId => tutorialHighlightTrainId;

        /// <summary>Station highlighted by an active tutorial step, or -1 when none is highlighted.</summary>
        public int TutorialHighlightStationIndex => tutorialHighlightStationIndex;

        public void SetTutorialHighlight(int trainId, bool dimBackground)
        {
            tutorialHighlightTrainId = trainId;
            tutorialHighlightStationIndex = -1;
            tutorialDimBackground = dimBackground;
        }

        public void SetTutorialStationHighlight(int stationIndex, bool dimBackground)
        {
            tutorialHighlightTrainId = -1;
            tutorialHighlightStationIndex = stationIndex;
            tutorialDimBackground = dimBackground;
        }

        public void ClearTutorialHighlight()
        {
            tutorialHighlightTrainId = -1;
            tutorialHighlightStationIndex = -1;
            tutorialDimBackground = false;
        }

        private void OnDestroy()
        {
            trainOpacity?.Dispose();
            ClearTerrain();
            if (tunnelInteriorMesh != null)
                ObjectDiscard.Of(tunnelInteriorMesh);
            if (tunnelPlugMesh != null)
                ObjectDiscard.Of(tunnelPlugMesh);
            if (tunnelInteriorMaterial != null)
                ObjectDiscard.Of(tunnelInteriorMaterial);
            if (dimQuadMesh != null)
                ObjectDiscard.Of(dimQuadMesh);
        }

        private void LateUpdate()
        {
            if (lastSimulation != null && !lastSimulation.Ended &&
                (lastSimulation.CraneArmed || lastSimulation.TreatArmed ||
                 ((tutorialHighlightTrainId >= 0 || tutorialHighlightStationIndex >= 0) && tutorialDimBackground)))
                SubmitBoosterHighlightOverlay(null);
        }

        /// <summary>Builds the board for a level outside Play mode. Every object of the tree is flagged so it is never saved.</summary>
        public void BuildPreview(Simulation simulation)
        {
            Build(simulation);
            foreach (var part in attempt.GetComponentsInChildren<Transform>(true))
                part.gameObject.hideFlags |= HideFlags.DontSave;
        }

        /// <summary>Changes whenever a scene marker moves; 0 without markers.</summary>
        public int AnchorSignature() => anchors != null ? anchors.Signature() : 0;

        /// <summary>Removes every built tree, including one left over from before a recompile.</summary>
        public void ClearBuilt()
        {
            lastSimulation = null;
            trainOpacity?.Dispose();
            trainOpacity = null;
            ClearTerrain();
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name != AttemptName)
                    continue;

                child.gameObject.SetActive(false);
                ObjectDiscard.Of(child.gameObject);
            }

            attempt = null;
            tutorialHighlightTrainId = -1;
            tutorialHighlightStationIndex = -1;
            tutorialDimBackground = false;
            rollingStock.Clear();
            prevTrains.Clear();
            craneCarries.Clear();
            craneCarryKeys.Clear();
            treatDrop = null;
            glow = null;
            LoopSign = null;
            lockPairs.Clear();
            hopping.Clear();
            hopOrigins.Clear();
            carHopTicks.Clear();
            poppedLids.Clear();
        }

        /// <summary>Raised once per newly emptied carriage when its cap begins popping off (world position, car scale).</summary>
        public event Action<Vector3, float> LidPopped;

        /// <summary>Raised when a flying key reaches its padlock.</summary>
        public event Action LockOpened;

        /// <summary>Shakes the padlock of a locked train.</summary>
        public void JiggleLock(int trainId)
        {
            foreach (var pair in lockPairs)
            {
                if (pair.LockedTrainId == trainId)
                    pair.Jiggle();
            }
        }

        /// <summary>The engine of a train while it is drawn; false while it is hidden or unknown.</summary>
        public bool TryGetEngine(int trainId, out Transform engine)
        {
            if (TryGetEngineView(trainId, out var view))
            {
                engine = view.transform;
                return true;
            }

            engine = null;
            return false;
        }

        /// <summary>The engine view of a train while it is drawn; false while it is hidden or unknown.</summary>
        public bool TryGetEngineView(int trainId, out TrainCarView view)
        {
            if (rollingStock.TryGetValue(trainId, out var stock) && stock.Cars[0].gameObject.activeSelf)
            {
                view = stock.Cars[0];
                return true;
            }

            view = null;
            return false;
        }

        /// <summary>The parent of a train's cars. Its transform is not written by the board.</summary>
        public bool TryGetTrainRoot(int trainId, out Transform root)
        {
            if (rollingStock.TryGetValue(trainId, out var stock))
            {
                root = stock.Root;
                return true;
            }

            root = null;
            return false;
        }

        public bool TryStation(Vector2 screenPoint, BoardCamera boardCamera, out int stationIndex)
        {
            stationIndex = -1;
            if (stations == null || stations.Length == 0 || boardCamera == null || boardCamera.Camera == null)
                return false;

            var ray = boardCamera.Camera.ScreenPointToRay(screenPoint);
            var plane = new Plane(Vector3.up, stations[0].transform.position);
            if (!plane.Raycast(ray, out var distance))
                return false;

            var hit = ray.GetPoint(distance);
            for (var i = 0; i < stations.Length; i++)
            {
                if (stations[i].ContainsWorldPoint(hit))
                {
                    stationIndex = i;
                    return true;
                }
            }

            return false;
        }

        public int StationCount => stations != null ? stations.Length : 0;

        public bool TryGetStation(int index, out StationView station)
        {
            if (stations != null && index >= 0 && index < stations.Length)
            {
                station = stations[index];
                return true;
            }

            station = null;
            return false;
        }

        public void Build(Simulation simulation)
        {
            ClearBuilt();
            trainOpacity = new RollingStockOpacity();
            attempt = new GameObject(AttemptName).transform;
            attempt.SetParent(transform, false);
            layout = simulation.Layout;
            level = simulation.Level;
            plateau = layout.PairedTunnels ? new PlateauLayout(layout, PlateauSpecFor(layout)) : null;
            shape = plateau != null ? new TerrainShape(layout, plateau, plateauSettings, ArchHalfWidth(layout),
                ShellRear(layout.Car, 1f)) : null;
            CreateStageMap();
            loopSignSpot = LoopSignSpot();
            BuildTerrain();
            yardGroup = Group("Yard", attempt);
            stationsGroup = Group("Stations", attempt);
            depotGroup = Group("Depot", attempt);
            portalsGroup = Group("Portals", attempt);
            trainsGroup = Group("Trains", attempt);
            passengersGroup = Group("Passengers", attempt);
            tracksGroup = layout.PairedTunnels ? null : Group("Tracks", attempt);
            drawZone = yardZone;
            BuildYard(simulation.Level);
            BuildYardRing(simulation.Level);
            drawZone = loopZone;
            BuildTracks();

            var loopRailTile = layout.PairedTunnels ? layout.StationTileSize : layout.Car;
            var loopWidthScale = layout.PairedTunnels ? PairedLoopTunnelWidthScale : tunnelWidthScale;
            for (var i = 0; i < (layout.PairedTunnels ? 2 : 1); i++)
            {
                PlaceTunnel($"YardTunnel{i}", layout.YardPortalX(i), layout.InMouth, layout.InWidth,
                    layout.Cs, layout.Cs, tunnelWidthScale, YardTunnelLengthShare, yardZone);
                PlaceTunnel($"LoopTunnel{i}", layout.LoopPortalX(i), layout.OutMouth, layout.Car * LoopTunnelWidthInCars,
                    layout.Car, loopRailTile, loopWidthScale, 1f, loopZone);
            }
            PlaceLoopSign();
            drawZone = loopZone;
            PlaceBuilding(depotPrefab, depotGroup, "Home", layout.HouseIn, layout.Yc, layout.Car * DepotWidthInCars, -90f)
                .SetAsFirstSibling();

            stations = new StationView[simulation.Stations.Count];
            var platforms = Group("Platforms", stationsGroup);
            var stationSize = layout.Car * 2.1;
            for (var i = 1; i < stations.Length; i++)
                stationSize = Math.Min(stationSize, (layout.StationX[i] - layout.StationX[i - 1]) * 0.90);
            if (layout.PairedTunnels)
                stationSize = 2 * layout.StationTileSize;

            for (var i = 0; i < stations.Length; i++)
            {
                var view = Instantiate(stationPrefab, platforms);
                view.name = $"Station{i}";
                view.transform.localPosition = Project(layout.StationX[i], layout.Yc);
                view.transform.localScale = Vector3.one * Px(stationSize);
                if (layout.PairedTunnels)
                    view.SetDepth(2f);
                stations[i] = view;
            }

            foreach (var train in simulation.Trains)
            {
                var root = Group($"Train{train.Id}", trainsGroup);
                var cars = Group("Cars", root);
                var couplers = Group("Couplers", root);
                // A two-cell engine is one view: view 0 covers slots 0 and 1, then one view per carriage slot.
                var views = new TrainCarView[train.Length - (train.EngineCells - 1)];
                var links = new TrainCouplerView[views.Length - 1];
                var coatColor = palette[train.Color];

                for (var i = 0; i < views.Length; i++)
                {
                    var longEngine = i == 0 && train.EngineCells > 1;
                    if (longEngine && longEnginePrefab == null)
                        throw new InvalidOperationException("BoardView.longEnginePrefab is not set.");

                    views[i] = Instantiate(longEngine ? longEnginePrefab : trainCarPrefab, cars);
                    views[i].name = i == 0 ? "Engine" : $"Carriage{SlotOf(train, i)}";
                    views[i].SetCoat(train.Color, coatColor);
                }

                if (links.Length > 0 && couplerPrefab == null)
                    throw new InvalidOperationException("BoardView.couplerPrefab is not set.");

                var couplerBold = TrainCarView.BoldTone(coatColor);
                for (var i = 0; i < links.Length; i++)
                {
                    links[i] = Instantiate(couplerPrefab, couplers);
                    links[i].name = $"Coupler{i}";
                    links[i].SetColor(couplerBold);
                }

                rollingStock.Add(train.Id, (train, views, links, root, new float[views.Length]));
            }

            BuildLockPairs(simulation);
            CaptureTick(simulation);
            Draw(simulation);
        }

        private void BuildLockPairs(Simulation simulation)
        {
            Transform group = null;
            foreach (var train in simulation.Trains)
            {
                if (train.Def.LockedBy == TrainDef.NoKey)
                    continue;

                if (lockKeyPrefab == null)
                    throw new InvalidOperationException("BoardView.lockKeyPrefab is not set.");

                if (group == null)
                    group = Group("Locks", attempt);

                var pair = Instantiate(lockKeyPrefab, group);
                pair.name = $"Lock{train.Id}";
                var zone = drawZone;
                drawZone = yardZone;
                pair.Bind(train.Id, train.Def.LockedBy, Px(layout.Car));
                drawZone = zone;
                lockPairs.Add(pair);
            }
        }

        // Driven by the simulation's state, so every way a key train can leave opens the padlock.
        private void DrawLockPairs(Simulation simulation)
        {
            foreach (var pair in lockPairs)
            {
                if (!rollingStock.TryGetValue(pair.LockedTrainId, out var locked) ||
                    !rollingStock.TryGetValue(pair.KeyTrainId, out var keyStock))
                    continue;

                if (locked.Train.State != TrainState.Idle)
                {
                    pair.SnapOpen();
                }
                else if (simulation.IsLocked(locked.Train))
                {
                    pair.Follow(locked.Cars[0].transform.position, keyStock.Cars[0].transform.position);
                }
                else if (!pair.Opened)
                {
                    var animate = Application.isPlaying && !(AppFlow.IsSessionActive && AppFlow.ReducedMotion);
                    pair.Open(animate, () => LockOpened?.Invoke());
                }
            }
        }

        public void CaptureTick(Simulation simulation)
        {
            if (simulation == null)
                return;

            foreach (var train in simulation.Trains)
            {
                prevTrains[train.Id] = new TrainSnapshot
                {
                    State = train.State,
                    Lifted = train.Lifted,
                    PlacingOnRail = train.PlacingOnRail,
                    RouteDistance = train.RouteDistance,
                    HeadS = train.HeadS,
                    LoopDistance = train.LoopDistance,
                    DepotDistance = train.DepotDistance,
                    Lift = train.Lift
                };
            }
        }

        public void Draw(Simulation simulation) => Draw(simulation, 1f);

        public void Draw(Simulation simulation, float alpha)
        {
            lastSimulation = simulation;
            alpha = Mathf.Clamp01(alpha);
            var pulse = ComputeHighlightPulse();
            var outlineColor = Color.Lerp(boosterHighlightColor, boosterHighlightPulseColor, pulse);
            var pulseScale = Mathf.Lerp(0.92f, 1.12f, pulse);
            var trainWidth = trainOutlineHighlightWidth * pulseScale;
            var stationWidth = stationOutlineHighlightWidth * pulseScale;

            RecordHopTicks(simulation);
            foreach (var train in simulation.Trains)
                DrawTrain(train, simulation, outlineColor, trainWidth, alpha);

            DrawLockPairs(simulation);

            foreach (var station in simulation.Stations)
            {
                var closed = station.State == StationState.Closed;
                var done = station.State == StationState.Done;
                var doneProgress = done
                    ? Mathf.Clamp01((simulation.Ticks - station.DoneAtTick) / (float)Mathf.Max(1, simulation.Tuning.DonePauseTicks))
                    : 0f;
                var color = closed ? surfaceColors[2] : palette[station.Color];
                var qualified = tutorialHighlightStationIndex >= 0
                    ? station.Index == tutorialHighlightStationIndex && station.State == StationState.Open
                    : simulation.TreatArmed && IsTreatTarget(simulation, station.Index);
                if (!closed)
                    stations[station.Index].SetEmblem(station.Color);
                stations[station.Index].Draw(color, closed ? 0 : station.Required, station.Have,
                    qualified, stationHighlightColor, stationWidth, false, done, doneProgress);
            }

            CaptureHops(simulation);
            DrawPassengers(simulation);
        }

        /// <summary>Submits stencil masks for qualified targets and the screen-space dim scrim into targetCamera.</summary>
        public void SubmitBoosterHighlightOverlay(Camera targetCamera)
        {
            if (lastSimulation == null || lastSimulation.Ended)
                return;

            var hasTutorialDim = (tutorialHighlightTrainId >= 0 || tutorialHighlightStationIndex >= 0) && tutorialDimBackground;
            var hasBooster = lastSimulation.CraneArmed || lastSimulation.TreatArmed;
            if (!hasTutorialDim && !hasBooster)
                return;
            if (highlightBodyMaskMaterial == null || highlightOutlineMaskMaterial == null || highlightDimMaterial == null)
                return;

            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
                return;

            var pulseScale = Mathf.Lerp(0.92f, 1.12f, ComputeHighlightPulse());
            var trainWidth = trainOutlineHighlightWidth * pulseScale;
            var stationWidth = stationOutlineHighlightWidth * pulseScale;

            if (hasTutorialDim)
            {
                if (tutorialHighlightTrainId >= 0)
                {
                    foreach (var train in lastSimulation.Trains)
                    {
                        if (train.Id == tutorialHighlightTrainId && train.State == TrainState.Idle)
                            DrawTrainStencilMask(train, trainWidth, cam);
                    }
                }
                else if (tutorialHighlightStationIndex >= 0 && stations != null && tutorialHighlightStationIndex < stations.Length)
                {
                    var view = stations[tutorialHighlightStationIndex];
                    if (view != null && view.gameObject.activeInHierarchy)
                        view.DrawStencilMask(highlightBodyMaskMaterial, highlightOutlineMaskMaterial, stationWidth, cam);
                }
            }
            else if (lastSimulation.CraneArmed)
            {
                foreach (var train in lastSimulation.Trains)
                {
                    if (lastSimulation.CanCraneLift(train))
                        DrawTrainStencilMask(train, trainWidth, cam);
                }
            }

            if (!hasTutorialDim && lastSimulation.TreatArmed && stations != null)
            {
                foreach (var station in lastSimulation.Stations)
                {
                    if (!IsTreatTarget(lastSimulation, station.Index) || station.Index >= stations.Length)
                        continue;

                    var view = stations[station.Index];
                    if (view != null && view.gameObject.activeInHierarchy)
                        view.DrawStencilMask(highlightBodyMaskMaterial, highlightOutlineMaskMaterial, stationWidth, cam);
                }
            }

            if (dimBlock == null)
                dimBlock = new MaterialPropertyBlock();
            dimBlock.Clear();
            dimBlock.SetColor(BaseColor, boosterDimColor);
            var quad = GetDimQuadMesh();
            var matrix = Matrix4x4.TRS(cam.transform.position + cam.transform.forward * 5f, cam.transform.rotation, Vector3.one * 20f);
            Graphics.DrawMesh(quad, matrix, highlightDimMaterial, 0, cam, 0, dimBlock, false, false, false);
        }

        private void DrawTrainStencilMask(Train train, float trainWidth, Camera cam)
        {
            if (!rollingStock.TryGetValue(train.Id, out var stock))
                return;

            for (var i = 0; i < stock.Cars.Length; i++)
            {
                var car = stock.Cars[i];
                if (car != null && car.gameObject.activeInHierarchy)
                    car.DrawStencilMask(highlightBodyMaskMaterial, highlightOutlineMaskMaterial, trainWidth, cam);
            }

            for (var i = 0; i < stock.Links.Length; i++)
            {
                var link = stock.Links[i];
                if (link != null && link.gameObject.activeInHierarchy)
                    link.DrawStencilMask(highlightBodyMaskMaterial, highlightOutlineMaskMaterial, trainWidth, cam);
            }
        }

        private float ComputeHighlightPulse() => AppFlow.ReducedMotion
            ? 0.5f
            : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * boosterHighlightPulseSpeed);

        private Mesh GetDimQuadMesh()
        {
            if (dimQuadMesh == null)
            {
                dimQuadMesh = new Mesh { name = "BoosterHighlightDimQuad", hideFlags = HideFlags.DontSave };
                dimQuadMesh.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f)
                };
                dimQuadMesh.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                dimQuadMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            }
            return dimQuadMesh;
        }

        private void DrawTrain(Train train, Simulation simulation, Color outlineColor, float outlineWidth, float alpha)
        {
            var isQualified = tutorialHighlightTrainId >= 0
                ? train.Id == tutorialHighlightTrainId && train.State == TrainState.Idle
                : simulation.CraneArmed && simulation.CanCraneLift(train);
            var highlightMode = isQualified
                ? TrainCarView.HighlightMode.Qualified
                : TrainCarView.HighlightMode.Normal;
            var craneCarried = craneCarries.TryGetValue(train.Id, out var craneCarry);
            var hidden = train.State == TrainState.Tunnel || train.State == TrainState.Gone;
            var parked = train.State == TrainState.Idle || (train.State == TrainState.Exit && train.Lifted);
            var spacing = parked || train.State == TrainState.Exit ? layout.Cs : layout.Car;
            var interiorCars = InteriorDepthInCars * (train.State == TrainState.Exit ? YardTunnelLengthShare : 1f);
            // Move the fade toward the mouth so the shorter roof conceals the far end of the engine.
            var fadeOffset = spacing * (tunnelInteriorCars - interiorCars) * 0.5;
            var (_, views, links, _, opacities) = rollingStock[train.Id];
            drawZone = train.State == TrainState.Idle || train.State == TrainState.Exit ? yardZone : loopZone;

            var routeDist = train.RouteDistance;
            var headS = train.HeadS;
            var loopDist = train.LoopDistance;
            var depotDist = train.DepotDistance;
            var lift = train.Lift;
            if (alpha < 1f && prevTrains.TryGetValue(train.Id, out var prev) &&
                prev.State == train.State && prev.Lifted == train.Lifted && prev.PlacingOnRail == train.PlacingOnRail)
            {
                double t = alpha;
                routeDist = prev.RouteDistance + (train.RouteDistance - prev.RouteDistance) * t;
                headS = prev.HeadS + (train.HeadS - prev.HeadS) * t;
                loopDist = prev.LoopDistance + (train.LoopDistance - prev.LoopDistance) * t;
                depotDist = prev.DepotDistance + (train.DepotDistance - prev.DepotDistance) * t;
                lift = prev.Lift + (train.Lift - prev.Lift) * t;
            }

            var placingOnRail = train.State == TrainState.Exit && train.Lifted && train.PlacingOnRail;
            var placeProgress = Mathf.Clamp01((float)lift);
            var placeEase = Mathf.SmoothStep(0f, 1f, placeProgress);
            var placeArcHeight = 0.06f + Mathf.Sin(placeProgress * Mathf.PI) * 0.85f;
            var craneMoveT = 0f;
            var craneExtraLiftY = 0f;
            if (craneCarried)
            {
                if (craneCarry.Releasing)
                {
                    craneMoveT = 1f;
                    var dropT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(craneCarry.DropElapsed / Mathf.Max(0.05f, craneDropDuration)));
                    craneExtraLiftY = craneHoverHeight * (1f - dropT);
                }
                else if (craneCarry.Elapsed < craneCarry.GrabDuration)
                {
                    craneMoveT = 0f;
                    craneExtraLiftY = 0f;
                }
                else
                {
                    var travelT = Mathf.Clamp01((craneCarry.Elapsed - craneCarry.GrabDuration) / Mathf.Max(0.05f, craneCarry.CarryDuration));
                    craneMoveT = Mathf.SmoothStep(0f, 1f, travelT);
                    var liftUpT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(travelT / 0.30f));
                    craneExtraLiftY = craneHoverHeight * liftUpT + Mathf.Sin(craneMoveT * Mathf.PI) * 0.30f;
                }
            }

            var exitingYard = train.State == TrainState.Idle || (train.State == TrainState.Exit && !train.Lifted);
            var packBlend = 0f;
            if (craneCarried)
                packBlend = craneMoveT;
            else if (placingOnRail)
                packBlend = placeEase;
            else if (!parked && train.State == TrainState.Exit)
                packBlend = train.TreatEscaping && !train.DroveOutAfterTreat ? 1f :Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(routeDist / (spacing * escapedPackDistanceInCars))));
            else if (train.State == TrainState.Emerge || train.State == TrainState.Loop || train.State == TrainState.Depot)
                packBlend = 1f;

            var tunnelFadeSpan = Math.Max(interiorCars * 1.45f, 0.85f) * (float)spacing;
            var prevPackedOffset = 0.0;
            var prevPackedLoopOffset = 0.0;
            var trainCenter = Vector3.zero;
            var visibleCars = 0;
            var linkSize = 0f;
            for (var i = 0; i < views.Length; i++)
            {
                var view = views[i];
                var slot = SlotOf(train, i);
                // A long engine stands at the midpoint of its slots and points from its last slot to its first.
                var centreSlots = i == 0 ? (train.EngineCells - 1) * 0.5 : 0.0;
                var unpackedOffset = (slot + centreSlots) * spacing;
                double packedOffset;
                if (i == 0)
                {
                    packedOffset = unpackedOffset;
                }
                else
                {
                    var gapShare = i == 1 ? escapedEngineGapShare : escapedCarGapShare;
                    var packedStep = (views[i - 1].HitchHalfLength(i - 1 == 0) + view.HitchHalfLength(false) + gapShare) * spacing;
                    packedOffset = Math.Min(unpackedOffset, prevPackedOffset + packedStep);
                }
                prevPackedOffset = packedOffset;
                var offset = unpackedOffset + (packedOffset - unpackedOffset) * packBlend;

                var unpackedLoopOffset = (slot + centreSlots) * layout.Car;
                double packedLoopOffset;
                if (i == 0)
                {
                    packedLoopOffset = unpackedLoopOffset;
                }
                else
                {
                    var gapShare = i == 1 ? escapedEngineGapShare : escapedCarGapShare;
                    var packedLoopStep = (views[i - 1].HitchHalfLength(i - 1 == 0) + view.HitchHalfLength(false) + gapShare) * layout.Car;
                    packedLoopOffset = Math.Min(unpackedLoopOffset, prevPackedLoopOffset + packedLoopStep);
                }
                prevPackedLoopOffset = packedLoopOffset;

                var point = default(Point2);
                var opacity = hidden ? 0f : 1f;
                if (craneCarried)
                {
                    opacity = 1f;
                }
                else if (!hidden)
                {
                    point = SampleCar(train, parked, offset, routeDist, headS, loopDist, depotDist);
                    if (train.State == TrainState.Exit && !parked)
                        opacity = TunnelOpacity(point.Y, layout.InMouth + fadeOffset + spacing * 0.10, tunnelFadeSpan);
                    else if (train.State == TrainState.Emerge ||
                        (train.State == TrainState.Loop && offset > loopDist))
                        opacity = TunnelOpacity(point.Y, layout.OutMouth + fadeOffset + spacing * 0.10, tunnelFadeSpan);
                    else if (train.State == TrainState.Depot)
                    {
                        if (train.SkippedLoopToDepot && offset > depotDist)
                            opacity = 0f;
                        else
                            opacity = DepotOpacity(point.X, layout.HouseIn, spacing);
                    }
                }

                opacities[i] = opacity;
                var visible = opacity > 0f;
                view.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                var reach = centreSlots > 0 ? centreSlots * spacing : spacing * 0.34;
                var frontOffset = Math.Max(0, offset - reach);
                var backOffset = offset + reach;
                Vector3 position;
                Vector3 direction;
                float carSize;
                if (craneCarried)
                {
                    var yardOffset = (slot + centreSlots) * layout.Cs;
                    var yardReach = centreSlots > 0 ? centreSlots * layout.Cs : layout.Cs * 0.34;
                    var yardPt = TrainPath.Parked(train, layout, yardOffset);
                    var yardFrontPt = TrainPath.Parked(train, layout, Math.Max(0, yardOffset - yardReach));
                    var yardBackPt = TrainPath.Parked(train, layout, yardOffset + yardReach);
                    drawZone = yardZone;
                    var yardPos = Project(yardPt.X, yardPt.Y, 0.06f);
                    yardPos.z -= parkedTrainSouthOffset;
                    var yardDir = Project(yardFrontPt.X, yardFrontPt.Y) - Project(yardBackPt.X, yardBackPt.Y);
                    var yardSize = Px(layout.Cs);

                    var loopReach = centreSlots > 0 ? centreSlots * layout.Car : layout.Car * 0.34;
                    var endPt = layout.LoopPointAt(headS - packedLoopOffset);
                    var endFrontPt = layout.LoopPointAt(headS - Math.Max(0, packedLoopOffset - loopReach));
                    var endBackPt = layout.LoopPointAt(headS - (packedLoopOffset + loopReach));
                    drawZone = loopZone;
                    var loopPos = Project(endPt.X, endPt.Y, 0.06f);
                    var loopDir = Project(endFrontPt.X, endFrontPt.Y) - Project(endBackPt.X, endBackPt.Y);
                    var loopSize = Px(layout.Car);

                    position = Vector3.Lerp(yardPos, loopPos, craneMoveT) + Vector3.up * craneExtraLiftY;
                    direction = Vector3.Lerp(yardDir, loopDir, craneMoveT);
                    if (direction.sqrMagnitude < 0.0001f)
                        direction = loopDir;
                    carSize = Mathf.Lerp(yardSize, loopSize, craneMoveT);
                    linkSize = carSize;
                }
                else if (placingOnRail)
                {
                    // The train arcs from its parked cells onto the rail, turning from the yard heading to the rail heading.
                    var startPoint = TrainPath.Parked(train, layout, unpackedOffset);
                    var endPoint = TrainPath.RailPlacedCar(train, layout, offset, routeDist);
                    position = Project(startPoint.X + (endPoint.X - startPoint.X) * placeEase,
                        startPoint.Y + (endPoint.Y - startPoint.Y) * placeEase, placeArcHeight);

                    var startFront = TrainPath.Parked(train, layout, Math.Max(0, unpackedOffset - reach));
                    var startBack = TrainPath.Parked(train, layout, unpackedOffset + reach);
                    var endFront = TrainPath.RailPlacedCar(train, layout, frontOffset, routeDist);
                    var endBack = TrainPath.RailPlacedCar(train, layout, backOffset, routeDist);
                    var startDirection = (Project(startFront.X, startFront.Y) - Project(startBack.X, startBack.Y)).normalized;
                    var endDirection = (Project(endFront.X, endFront.Y) - Project(endBack.X, endBack.Y)).normalized;
                    direction = Vector3.Lerp(startDirection, endDirection, placeEase);
                    if (direction.sqrMagnitude < 0.0001f)
                        direction = endDirection;
                    position.z -= parkedTrainSouthOffset * (1f - placeEase);
                    carSize = Px(spacing);
                    linkSize = carSize;
                }
                else
                {
                    var front = SampleCar(train, parked, frontOffset, routeDist, headS, loopDist, depotDist);
                    var back = SampleCar(train, parked, backOffset, routeDist, headS, loopDist, depotDist);
                    var frontPos = Project(front.X, front.Y);
                    var backPos = Project(back.X, back.Y);
                    var height = parked && train.Lifted ? (float)lift * 0.70f : 0.06f;
                    position = Project(point.X, point.Y, height);
                    if (exitingYard)
                    {
                        frontPos.z -= parkedTrainSouthOffset * YardSouthWeight(front);
                        backPos.z -= parkedTrainSouthOffset * YardSouthWeight(back);
                        position.z -= parkedTrainSouthOffset * YardSouthWeight(point);
                    }
                    else if (train.State == TrainState.Exit && train.Lifted)
                    {
                        position.z -= parkedTrainSouthOffset * (1f - Mathf.Clamp01((float)lift));
                    }

                    direction = frontPos - backPos;
                    carSize = Px(spacing);
                    linkSize = carSize;
                }

                view.Draw(position, direction,
                    carSize, i == 0, train.HasCat(slot));
                trainCenter += position;
                visibleCars++;
                if (i > 0)
                {
                    var ticksSinceHop = TicksSinceHop(simulation, train.Id, slot, alpha);
                    view.PoseLid(train.HasCat(slot), ticksSinceHop);
                    if (!train.HasCat(slot) && !float.IsPositiveInfinity(ticksSinceHop) && poppedLids.Add((train.Id, slot)))
                        LidPopped?.Invoke(view.LidWorldPosition, carSize);
                }
                view.SetHighlight(highlightMode, outlineColor, outlineWidth);
                view.ApplyOpacity(trainOpacity, opacity);
            }

            var couplerVisibility = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(packBlend / 0.6f));
            if (linkSize <= 0f)
                linkSize = Px(spacing);
            var liftVec = Vector3.up * (linkSize * couplerLiftShare);
            var tubeRadius = linkSize * couplerWidthShare * 0.45f;
            var overlap = linkSize * CouplerOverlapShare;
            for (var i = 0; i < links.Length; i++)
            {
                var link = links[i];
                if (couplerVisibility <= 0.01f || !views[i].gameObject.activeSelf || !views[i + 1].gameObject.activeSelf)
                {
                    link.gameObject.SetActive(false);
                    continue;
                }

                // The flexible hose curves from the front hitch of the car behind into the rear hitch of the car ahead.
                var from = views[i + 1].FrontHitch + liftVec;
                var fromDir = views[i + 1].transform.localRotation * Vector3.forward;
                var to = views[i].RearHitch + liftVec;
                var toDir = -(views[i].transform.localRotation * Vector3.forward);
                link.UpdateCurve(from, fromDir, to, toDir, tubeRadius, overlap);
                if (!link.gameObject.activeSelf)
                    continue;

                link.SetHighlight(highlightMode, outlineColor, outlineWidth);
                link.ApplyOpacity(trainOpacity, Mathf.Min(opacities[i], opacities[i + 1]) * couplerVisibility);
            }

            if (craneCarried && visibleCars > 0 && !craneCarry.Releasing && craneCarry.Hand != null)
                craneCarry.Hand.Follow(trainCenter / visibleCars, Camera.main);
        }

        /// <summary>True while any Crane carry/release animation is still active.</summary>
        public bool IsCraneAnimating => craneCarries.Count > 0;

        /// <summary>Starts a Crane hand carry animation from the train's parked yard cells onto its placed upper-loop spot.</summary>
        public void StartCraneCarry(int trainId, Simulation simulation)
        {
            if (attempt == null || simulation == null || (AppFlow.IsSessionActive && AppFlow.ReducedMotion))
                return;
            if (!rollingStock.TryGetValue(trainId, out var stock))
                return;

            RemoveCraneCarry(trainId);

            var train = stock.Train;
            var views = stock.Cars;
            var yardCenter = Vector3.zero;
            drawZone = yardZone;
            for (var i = 0; i < views.Length; i++)
            {
                var slot = SlotOf(train, i);
                var centreSlots = i == 0 ? (train.EngineCells - 1) * 0.5 : 0.0;
                var pt = TrainPath.Parked(train, layout, (slot + centreSlots) * layout.Cs);
                var pos = Project(pt.X, pt.Y, 0.06f);
                pos.z -= parkedTrainSouthOffset;
                yardCenter += pos;
            }
            if (views.Length > 0)
                yardCenter /= views.Length;

            CraneHandVisual hand = null;
            var grabDuration = 0f;
            if (craneHandPrefab != null)
            {
                hand = Instantiate(craneHandPrefab, attempt);
                hand.name = $"CraneHand{trainId}";
                if ((attempt.gameObject.hideFlags & HideFlags.DontSave) != 0)
                {
                    foreach (var t in hand.GetComponentsInChildren<Transform>(true))
                        t.gameObject.hideFlags |= HideFlags.DontSave;
                }
                grabDuration = hand.BeginGrab(yardCenter, Camera.main);
            }

            craneCarries[trainId] = new CraneCarryState
            {
                Hand = hand,
                Elapsed = 0f,
                GrabDuration = grabDuration,
                CarryDuration = craneCarryDuration,
                DropElapsed = 0f,
                Releasing = false
            };
        }

        /// <summary>Advances active Crane carry animations and triggers the Spine release clip once set down on the loop.</summary>
        public void TickCraneCarry(double seconds, Simulation simulation)
        {
            if (craneCarries.Count == 0)
                return;

            craneCarryKeys.Clear();
            foreach (var key in craneCarries.Keys)
                craneCarryKeys.Add(key);

            var dt = (float)Math.Max(0.0, seconds);
            for (var i = 0; i < craneCarryKeys.Count; i++)
            {
                var id = craneCarryKeys[i];
                if (!craneCarries.TryGetValue(id, out var state))
                    continue;

                if (state.Releasing)
                {
                    state.DropElapsed += dt;
                    if (state.Hand == null)
                    {
                        if (state.DropElapsed >= craneDropDuration)
                            craneCarries.Remove(id);
                    }
                    else
                    {
                        state.Hand.TickRelease(dt);
                    }
                    continue;
                }

                state.Elapsed += dt;
                if (state.Elapsed >= state.GrabDuration + state.CarryDuration)
                {
                    state.Releasing = true;
                    state.DropElapsed = 0f;
                    if (state.Hand != null)
                    {
                        var capturedId = id;
                        state.Hand.Release(_ => RemoveCraneCarry(capturedId));
                    }
                }
            }

            craneCarryKeys.Clear();
        }

        private void RemoveCraneCarry(int trainId)
        {
            if (!craneCarries.TryGetValue(trainId, out var state))
                return;

            craneCarries.Remove(trainId);
            if (state.Hand != null)
                ObjectDiscard.Of(state.Hand.gameObject);
        }

        /// <summary>True while the Treat fish is still on its way and the Treat has not been applied.</summary>
        public bool IsTreatDropping => treatDrop != null && !treatDrop.Released;

        /// <summary>Station the falling fish is heading for, or -1 when none is falling.</summary>
        public int TreatDropStation => IsTreatDropping ? treatDrop.StationIndex : -1;

        /// <summary>Starts the fish over a station, replacing one that is still fading.</summary>
        public void StartTreatDrop(int stationIndex)
        {
            if (treatDropPrefab == null)
                throw new InvalidOperationException("BoardView.treatDropPrefab is not set.");
            if (attempt == null || !TryGetStation(stationIndex, out var station))
                return;

            CancelTreatDrop();
            treatDrop = Instantiate(treatDropPrefab, attempt);
            treatDrop.name = "TreatDrop";
            if ((attempt.gameObject.hideFlags & HideFlags.DontSave) != 0)
                treatDrop.gameObject.hideFlags |= HideFlags.DontSave;
            treatDrop.Begin(stationIndex, station.DeckCentre, station.DeckWidth, Camera.main,
                AppFlow.IsSessionActive && AppFlow.ReducedMotion);
        }

        /// <summary>Advances the fish. Returns true only on the call where it releases the Treat.</summary>
        public bool TickTreatDrop(double seconds, Simulation simulation)
        {
            if (treatDrop == null || simulation == null)
                return false;

            var catsLanded = treatDrop.Released && simulation.Ticks >= treatReleaseTick + simulation.Tuning.HopTicks;
            var released = treatDrop.Advance((float)Math.Max(0.0, seconds), catsLanded);
            if (released)
                treatReleaseTick = simulation.Ticks;
            else if (treatDrop.Done)
                CancelTreatDrop();
            return released;
        }

        public void CancelTreatDrop()
        {
            if (treatDrop == null)
                return;

            treatDrop.gameObject.SetActive(false);
            ObjectDiscard.Of(treatDrop.gameObject);
            treatDrop = null;
        }

        // While the fish falls, only its station stays highlighted.
        private bool IsTreatTarget(Simulation simulation, int stationIndex) => IsTreatDropping
            ? stationIndex == treatDrop.StationIndex
            : simulation.CanTreatStation(stationIndex);

        private float YardSouthWeight(Point2 point) => ComputeYardSouthWeight(point, layout, level);

        /// <summary>
        /// Weight in [0, 1] for <see cref="ParkedTrainSouthOffset"/> in stage space: 1 inside the yard grid
        /// and fading smoothly to 0 across the half-cell gap onto the surrounding perimeter rail.
        /// </summary>
        public static float ComputeYardSouthWeight(Point2 point, ReferenceLayout layout, LevelDef level)
        {
            if (layout == null || level == null || layout.Cs <= 0)
                return 0f;

            var minX = layout.OriginX;
            var maxX = layout.OriginX + level.W * layout.Cs;
            var minY = layout.OriginY;
            var maxY = layout.OriginY + level.H * layout.Cs;
            var dx = Math.Max(0.0, Math.Max(minX - point.X, point.X - maxX));
            var dy = Math.Max(0.0, Math.Max(minY - point.Y, point.Y - maxY));
            var outside = Math.Max(dx, dy);
            var fadeDist = layout.OriginY - layout.LaneTop;
            if (fadeDist <= 0)
                fadeDist = layout.Cs * 0.48;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(outside / fadeDist)));
        }

        private static float TunnelOpacity(double y, double fadeEnd, float fadeSpan) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-fadeSpan, 0f, (float)(y - fadeEnd)));

        private static float DepotOpacity(double x, double houseIn, double spacing) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp((float)(houseIn + spacing * 0.65),
                (float)(houseIn - spacing * 0.25), (float)x));

        /// <summary>The first slot a view covers: view 0 is the engine, later views are one carriage slot each.</summary>
        private static int SlotOf(Train train, int view) => view == 0 ? 0 : view + train.EngineCells - 1;

        private Point2 SampleCar(Train train, bool parked, double offset,
            double routeDistance, double headS, double loopDistance, double depotDistance) =>
            parked
                ? TrainPath.Parked(train, layout, offset)
                : TrainPath.Car(train, layout, offset, routeDistance, headS, loopDistance, depotDistance);

        public void CaptureHops(Simulation simulation)
        {
            RecordHopTicks(simulation);
            foreach (var flyer in simulation.Flyers)
            {
                if (hopOrigins.ContainsKey(flyer))
                    continue;

                var train = rollingStock[flyer.FromTrain].Train;
                Point2 point;
                switch (train.State)
                {
                    case TrainState.Idle:
                    case TrainState.Gone:
                        drawZone = yardZone;
                        point = TrainPath.Parked(train, layout, flyer.FromCar * layout.Cs);
                        break;
                    case TrainState.Exit:
                        drawZone = yardZone;
                        // A train being set onto the rail is still parked in the yard cells.
                        point = train.PlacingOnRail
                            ? TrainPath.Parked(train, layout, flyer.FromCar * layout.Cs)
                            : TrainPath.Car(train, layout, flyer.FromCar * layout.Cs);
                        break;
                    case TrainState.Tunnel:
                        drawZone = loopZone;
                        point = new Point2(layout.LoopPortalX(train.Portal), layout.OutMouth);
                        break;
                    case TrainState.Emerge:
                        drawZone = loopZone;
                        point = TrainPath.Car(train, layout, flyer.FromCar * layout.Car);
                        break;
                    default:
                        drawZone = loopZone;
                        point = layout.LoopPointAt(train.HeadS - flyer.FromCar * layout.Car);
                        break;
                }

                var origin = Project(point.X, point.Y, 0.20f);
                if (train.State == TrainState.Idle || train.State == TrainState.Gone ||
                    (train.State == TrainState.Exit && train.PlacingOnRail))
                    origin.z -= parkedTrainSouthOffset;
                else if (train.State == TrainState.Exit && !train.Lifted)
                    origin.z -= parkedTrainSouthOffset * YardSouthWeight(point);
                hopOrigins.Add(flyer, origin);
            }
        }

        private void RecordHopTicks(Simulation simulation)
        {
            foreach (var flyer in simulation.Flyers)
                carHopTicks[(flyer.FromTrain, flyer.FromCar)] = flyer.LandTick - simulation.Tuning.HopTicks;
        }

        // A carriage with no recorded hop was already empty, so it counts as long open; so does Reduced Motion.
        private float TicksSinceHop(Simulation simulation, int train, int car, float alpha)
        {
            if (AppFlow.ReducedMotion || !carHopTicks.TryGetValue((train, car), out var hopTick))
                return float.PositiveInfinity;

            return Mathf.Max(0f, simulation.Ticks - hopTick - (1f - alpha));
        }

        private void DrawPassengers(Simulation simulation)
        {
            var count = simulation.Flyers.Count;
            while (hopping.Count < count)
            {
                var marker = Instantiate(passengerPrefab, passengersGroup);
                marker.SetPose(true);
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
                var origin = hopOrigins[flyer];
                marker.transform.localPosition = Vector3.Lerp(origin, localTarget, u)
                    + Vector3.up * (0.32f * loopZone.Scale * 4 * u * (1 - u));
                var heading = localTarget - origin;
                heading.y = 0f;
                if (heading.sqrMagnitude > 0.0001f)
                    marker.transform.localRotation = Quaternion.LookRotation(heading);

                var pop = Mathf.SmoothStep(hopPopStartScale, 1f, Mathf.Clamp01(u / hopPopShare));
                marker.transform.localScale = Vector3.one * (HopMarkerSize * loopZone.Scale * pop);
                marker.Tint(palette[flyer.Station.Color]);
            }
        }

        private void BuildYard(LevelDef level)
        {
            var width = layout.Cs * level.W;
            var depth = layout.Cs * level.H;
            var stationBackdrop = Group("Backdrop", stationsGroup);
            // The station mat belongs to the loop zone; the yard mats below it to the yard zone.
            var yardZoneNow = drawZone;
            drawZone = loopZone;
            if (layout.PairedTunnels)
                BuildStationGrid(stationBackdrop);
            else
                Block(stationBackdrop, "Mat", ReferenceLayout.StageWidth / 2, layout.TopHeight / 2,
                    ReferenceLayout.StageWidth, layout.TopHeight, -0.04f, surfaceColors[0]);
            drawZone = yardZoneNow;

            var backdrop = Group("Backdrop", yardGroup);
            Block(backdrop, "Mat", layout.OriginX + width / 2, layout.OriginY + depth / 2,
                width, depth, -0.045f, surfaceColors[1]);
            var grid = Group("Grid", backdrop);
            var columns = Group("Columns", grid);
            var rows = Group("Rows", grid);
            for (var x = 0; x <= level.W; x++)
                Block(columns, $"Column{x}", layout.OriginX + x * layout.Cs, layout.OriginY + depth / 2,
                    1.3, depth, -0.036f, surfaceColors[2]);
            for (var y = 0; y <= level.H; y++)
                Block(rows, $"Row{y}", layout.OriginX + width / 2, layout.OriginY + y * layout.Cs,
                    width, 1.3, -0.035f, surfaceColors[2]);
        }

        private void BuildStationGrid(Transform backdrop)
        {
            var tile = layout.StationTileSize;
            var columnCount = ReferenceLayout.StationGridColumns;
            var rowCount = ReferenceLayout.StationGridRows;
            var centerX = (layout.X0 + layout.X1) * 0.5;
            var gridColor = Color.Lerp(surfaceColors[0], surfaceColors[2], 0.18f);
            Block(backdrop, "Mat", centerX, layout.Yc, columnCount * tile, rowCount * tile, -0.04f, surfaceColors[0]);
            var grid = Group("Grid", backdrop);
            var columns = Group("Columns", grid);
            var rows = Group("Rows", grid);
            for (var x = 1; x < columnCount; x++)
                Block(columns, $"Column{x}", layout.X0 + x * tile, layout.Yc, 1, rowCount * tile, -0.032f, gridColor);
            for (var y = 1; y < rowCount; y++)
                Block(rows, $"Row{y}", centerX, layout.Y0 + layout.R + y * tile, columnCount * tile, 1, -0.031f, gridColor);
        }

        private void BuildYardRing(LevelDef level)
        {
            var root = Group("Ring", yardGroup);
            var cornerGroup = Group("Corners", root);
            var sides = new Transform[SideNames.Length];
            for (var side = 0; side < sides.Length; side++)
                sides[side] = Group(SideNames[side], root);

            var cellSize = Px(layout.Cs);
            var corners = new[]
            {
                Project(layout.LaneLeft, layout.LaneTop),
                Project(layout.LaneRight, layout.LaneTop),
                Project(layout.LaneRight, layout.LaneBottom),
                Project(layout.LaneLeft, layout.LaneBottom)
            };

            for (var side = 0; side < corners.Length; side++)
            {
                var corner = Instantiate(yardCornerPrefab, cornerGroup);
                corner.name = $"Corner{side}";
                corner.SetLocalPositionAndRotation(corners[side], Quaternion.Euler(0f, 90f * side, 0f));
                corner.localScale = Vector3.one * cellSize;

                var next = corners[(side + 1) % corners.Length];
                var delta = next - corners[side];
                var direction = delta.normalized;
                var tiles = side % 2 == 0 ? level.W : level.H;
                var length = (delta.magnitude - cellSize) / tiles;
                var rotation = Quaternion.LookRotation(direction);
                for (var i = 0; i < tiles; i++)
                {
                    var opening = layout.PairedTunnels && side == 0 && (i == 0 || i == tiles - 1);
                    var prefab = opening ? (i == 0 ? rightJunctionPrefab : leftJunctionPrefab) : yardStraightPrefab;
                    var tile = Instantiate(prefab, sides[side]);
                    tile.name = opening ? $"Junction{i}" : $"Tile{i}";
                    var center = corners[side] + direction * (cellSize * 0.5f + (i + 0.5f) * length);
                    tile.SetLocalPositionAndRotation(center, opening ? Quaternion.Euler(0f, 180f, 0f) : rotation);
                    tile.localScale = opening ? new Vector3(length, cellSize, cellSize) : new Vector3(cellSize, cellSize, length);
                }
            }
        }

        private void BuildTracks()
        {
            BuildGlow(layout.PairedTunnels ? stationsGroup : tracksGroup);
            if (layout.PairedTunnels)
            {
                BuildStationLoop();
                return;
            }

            const int segments = 96;
            var oval = new Point2[segments];
            for (var i = 0; i < segments; i++)
                oval[i] = layout.LoopPointAt(i * layout.P / segments);

            Track(tracksGroup, "Loop", oval, layout.TrackWidth, true);
            Track(tracksGroup, "TunnelApproach", new[] { new Point2(layout.InX, layout.LaneTop),
                new Point2(layout.InX, layout.InMouth) }, layout.Cs * 0.38, false);

            var emerge = layout.EmergeRoute(2);
            var approach = new List<Point2> { new Point2(layout.OutX, layout.OutMouth) };
            for (var i = 1; i < emerge.Points.Count; i++)
            {
                if (emerge.Points[i].Y >= layout.OutMouth)
                    approach.Add(emerge.Points[i]);
            }

            Track(tracksGroup, "LoopApproach", approach, layout.TrackWidth, false);
            Track(depotGroup, "Branch", new[] { new Point2(layout.X1 + layout.R, layout.Yc),
                new Point2(layout.HouseIn, layout.Yc) }, layout.TrackWidth, false);
        }

        private void BuildGlow(Transform parent)
        {
            if (glowPrefab == null)
                throw new InvalidOperationException("BoardView.glowPrefab is not set.");

            const int samples = 192;
            var points = new Vector3[samples];
            for (var i = 0; i < samples; i++)
            {
                var point = layout.LoopPointAt(i * layout.P / samples);
                points[i] = Project(point.X, point.Y, glowHeight);
            }

            glow = Instantiate(glowPrefab, parent);
            glow.name = "Glow";
            glow.Build(points, Px(layout.TrackWidth) * glowWidthScale, true);
        }

        private void BuildStationLoop()
        {
            var root = Group("Ring", stationsGroup);
            var cornerGroup = Group("Corners", root);
            var top = Group("Top", root);
            var rightSide = Group("Right", root);
            var bottom = Group("Bottom", root);
            var leftSide = Group("Left", root);
            var tile = layout.StationTileSize;
            var left = layout.X0 - layout.R;
            var right = layout.X1 + layout.R;
            var columns = ReferenceLayout.StationGridColumns;
            var rows = ReferenceLayout.StationGridRows;
            PlaceStationTile(cornerGroup, yardCornerPrefab, "TopLeft", left, layout.Y0, 0f, tile);
            PlaceStationTile(cornerGroup, yardCornerPrefab, "TopRight", right, layout.Y0, 90f, tile);
            PlaceStationTile(cornerGroup, yardCornerPrefab, "BottomRight", right, layout.Y1, 180f, tile);
            PlaceStationTile(cornerGroup, yardCornerPrefab, "BottomLeft", left, layout.Y1, 270f, tile);

            for (var i = 0; i < columns; i++)
            {
                var x = layout.X0 + (i + 0.5) * tile;
                var opening = i == 0 || i == columns - 1;
                var name = opening ? (i == 0 ? "JunctionLeft" : "JunctionRight") : $"Tile{i}";
                PlaceStationTile(top, opening ? leftJunctionPrefab : yardStraightPrefab, name,
                    x, layout.Y0, opening ? 180f : 90f, tile);
                PlaceStationTile(bottom, yardStraightPrefab, $"Tile{i}", x, layout.Y1, 90f, tile);
            }

            for (var i = 0; i < rows; i++)
            {
                var y = layout.Y0 + (i + 1) * tile;
                PlaceStationTile(leftSide, yardStraightPrefab, $"Tile{i}", left, y, 0f, tile);
                var besideDepot = i == rows / 2 - 1 || i == rows / 2;
                var offset = i < rows / 2 ? -tile * 0.25 : tile * 0.25;
                PlaceStationTile(rightSide, yardStraightPrefab, $"Tile{i}",
                    right, besideDepot ? y + offset : y, 0f, tile, besideDepot ? 0.5f : 1f);
            }

            PlaceStationTile(rightSide, rightJunctionPrefab, "DepotJunction", right, layout.Yc, -90f, tile)
                .SetSiblingIndex(rows / 2);
            Track(depotGroup, "Branch", new[] { new Point2(right + layout.R, layout.Yc),
                new Point2(layout.HouseIn, layout.Yc) }, tile * SleeperWidthShare, false);
        }

        private Transform PlaceStationTile(Transform parent, Transform prefab, string name, double x, double y,
            float yaw, double tile, float lengthScale = 1f)
        {
            var instance = Instantiate(prefab, parent);
            instance.name = name;
            instance.SetLocalPositionAndRotation(Project(x, y), Quaternion.Euler(0f, yaw, 0f));
            var scale = Px(tile);
            instance.localScale = new Vector3(scale, scale, scale * lengthScale);
            return instance;
        }

        /// <summary>The raised loop zone of the current attempt; null for legacy layouts and before the first Build.</summary>
        public PlateauLayout Plateau => plateau;

        /// <summary>World point at the bottom middle of the stage, the same for every level, so the loop never moves on screen.</summary>
        public Vector3 FrameAnchor => BoardProjection.World(ReferenceLayout.StageWidth * 0.5, ReferenceLayout.StageHeight);

        private void BuildTerrain()
        {
            if (plateau == null)
                return;

            var terrain = Group("Terrain", attempt);
            Surface(terrain, "Field", PlateauTerrain.BuildField(plateauSettings.FieldHalfExtent), plateauSettings.FieldColor);
            if (terrainKit.IsComplete)
            {
                BuildKitTerrain(terrain);
                return;
            }

            Surface(terrain, "Plateau", PlateauTerrain.BuildPlateau(shape, map), plateauSettings.GrassColor,
                plateauSettings.RockColor, plateauSettings.LipColor, plateauSettings.FootColor, plateauSettings.TunnelDarkColor);
            BuildBallast(Group("Ballast", terrain));
            BuildDressing(Group("Dressing", terrain));
        }

        // The mountain is only the base: the loop, the arches, the yard and the dressing are placed on it as before.
        private void BuildKitTerrain(Transform terrain)
        {
            var mountain = PlaceKit(terrain, "Mountain", terrainKit.Mountain, Vector3.zero, 1f);
            var mesh = mountain.GetComponentInChildren<MeshFilter>().sharedMesh;
            if (kitHeights == null || kitHeightsMesh != mesh)
            {
                kitHeights = TerrainHeightMap.Build(mesh, terrainKit.HeightCell);
                kitHeightsMesh = mesh;
            }

            CarveMountainTunnels(mountain);
            BuildBallast(Group("Ballast", terrain));
            BuildDressing(Group("Dressing", terrain));
        }

        private readonly struct TunnelCorridor
        {
            public readonly Vector3 Portal;
            public readonly float HalfWidth;
            public readonly float CarveDepth;
            public readonly float RoofY;
            public readonly float FloorY;

            public TunnelCorridor(Vector3 portal, float halfWidth, float carveDepth, float roofY, float floorY)
            {
                Portal = portal;
                HalfWidth = halfWidth;
                CarveDepth = carveDepth;
                RoofY = roofY;
                FloorY = floorY;
            }
        }

        // Depress mountain floor vertices inside each stone tunnel arch so interior and extended rails remain visible.
        private void CarveMountainTunnels(Transform mountain)
        {
            var filter = mountain.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return;

            var source = filter.sharedMesh;
            var carved = Instantiate(source);
            carved.name = source.name + " (Carved)";
            terrainAssets.Add(carved);

            var corridors = new List<TunnelCorridor>(4);
            var loopWidthScale = layout.PairedTunnels ? PairedLoopTunnelWidthScale : tunnelWidthScale;
            var count = layout.PairedTunnels ? 2 : 1;
            for (var i = 0; i < count; i++)
            {
                corridors.Add(MakeTunnelCorridor(layout.YardPortalX(i), layout.InMouth, layout.InWidth,
                    layout.Cs, tunnelWidthScale, YardTunnelLengthShare, yardZone));
                corridors.Add(MakeTunnelCorridor(layout.LoopPortalX(i), layout.OutMouth, layout.Car * LoopTunnelWidthInCars,
                    layout.Car, loopWidthScale, 1f, loopZone));
            }

            var meshTransform = filter.transform;
            var verts = carved.vertices;
            var moved = new bool[verts.Length];
            var modified = false;
            for (var v = 0; v < verts.Length; v++)
            {
                var p = attempt.InverseTransformPoint(meshTransform.TransformPoint(verts[v]));
                for (var c = 0; c < corridors.Count; c++)
                {
                    var corridor = corridors[c];
                    if (Mathf.Abs(p.x - corridor.Portal.x) <= corridor.HalfWidth &&
                        p.z >= corridor.Portal.z - 0.04f &&
                        p.z <= corridor.Portal.z + corridor.CarveDepth &&
                        p.y <= corridor.RoofY)
                    {
                        if (p.y > corridor.FloorY)
                        {
                            p.y = corridor.FloorY;
                            verts[v] = meshTransform.InverseTransformPoint(attempt.TransformPoint(p));
                            moved[v] = true;
                            modified = true;
                        }
                        break;
                    }
                }
            }

            if (modified)
            {
                carved.vertices = verts;
                RecalculateMovedNormals(carved, source.normals, moved);
                carved.RecalculateBounds();
            }

            filter.sharedMesh = carved;
        }

        // Only the carved vertices get new normals; the rest of the mountain keeps its authored shading.
        private static void RecalculateMovedNormals(Mesh mesh, Vector3[] authored, bool[] moved)
        {
            mesh.RecalculateNormals();
            if (authored.Length != moved.Length)
                return;

            var normals = mesh.normals;
            for (var v = 0; v < moved.Length; v++)
            {
                if (!moved[v])
                    normals[v] = authored[v];
            }
            mesh.normals = normals;
        }

        private TunnelCorridor MakeTunnelCorridor(double x, double mouth, double width, double car,
            float widthScale, float lengthShare, ZoneWorld zone)
        {
            var portal = zone.Apply(Stage(x, mouth));
            var unit = BoardProjection.WorldUnitsPerPixel * zone.Scale;
            var portalWidth = (float)width * unit * widthScale;
            var innerHalfWidth = portalWidth * 0.43f;
            var carScale = (float)(car / width);
            var shellDepth = (carScale * (InteriorDepthInCars + LongEngineOverhang) * lengthShare) * (float)width * unit;
            var carveDepth = shellDepth * 0.78f;
            var roofY = portal.y + (float)width * unit * tunnelHeightScale * 0.62f;
            var floorY = portal.y - 0.025f;
            return new TunnelCorridor(portal, innerHalfWidth, carveDepth, roofY, floorY);
        }

        // Open field off the mountain, the mesh surface on it, and nothing on rock or steep ground.
        private bool KitGround(float x, float z, out float ground)
        {
            ground = PlateauTerrain.FieldHeight;
            if (!kitHeights.TryHeight(x, z, out var height))
                return true;
            if (kitHeights.SlopeDegrees(x, z) > terrainKit.MaxDressingSlope)
                return false;

            ground = Mathf.Max(height, PlateauTerrain.FieldHeight);
            return true;
        }

        private Transform PlaceKit(Transform parent, string label, GameObject prefab, Vector3 position, float scale)
        {
            var piece = Instantiate(prefab, parent).transform;
            piece.name = label;
            piece.localPosition = position;
            piece.localScale = Vector3.one * scale;
            foreach (var renderer in piece.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                var materials = new Material[slots.Length];
                var baseMaterial = TerrainBaseMaterial;
                for (var i = 0; i < materials.Length; i++)
                {
                    var slotName = slots[i].name;
                    var slotBase = slotName == "Rock" && terrainKit.RockMaterial != null
                        ? terrainKit.RockMaterial
                        : baseMaterial;
                    var mat = new Material(slotBase) { name = slotName };
                    mat.SetColor(BaseColor, KitColor(slotName));
                    ConfigureTerrainSlotMaterial(mat, slotName);
                    materials[i] = mat;
                    terrainAssets.Add(mat);
                }

                renderer.sharedMaterials = materials;
            }

            return piece;
        }

        private void ConfigureTerrainSlotMaterial(Material mat, string slot)
        {
            if ((slot == "Rock" || slot == "Scree") && mat.HasProperty(ShadowColor))
            {
                mat.SetColor(ShadowColor, plateauSettings.RockShadowColor);
            }
            else if (slot == "Lip" && mat.HasProperty(UseRim))
            {
                mat.EnableKeyword("TCP2_RIM_LIGHTING");
                mat.EnableKeyword("TCP2_RIM_LIGHTING_LIGHTMASK");
                mat.SetFloat(UseRim, 1f);
                if (mat.HasProperty(UseRimLightMask))
                    mat.SetFloat(UseRimLightMask, 1f);
                if (mat.HasProperty(RimMin))
                    mat.SetFloat(RimMin, 0.65f);
                if (mat.HasProperty(RimMax))
                    mat.SetFloat(RimMax, 0.82f);
                if (mat.HasProperty(RimColor))
                    mat.SetColor(RimColor, plateauSettings.LipRimColor);
            }
        }

        private Color KitColor(string slot)
        {
            switch (slot)
            {
                case "Grass": return plateauSettings.GrassColor;
                case "Rock": return plateauSettings.RockColor;
                case "Lip": return plateauSettings.LipColor;
                case "Foot": return plateauSettings.FootColor;
                case "Verge": return plateauSettings.VergeColor;
                case "Scree": return plateauSettings.ScreeColor;
                case "TunnelDark": return plateauSettings.TunnelDarkColor;
                default: throw new InvalidOperationException($"Terrain kit slot '{slot}' has no colour.");
            }
        }

        // A concrete bed under the rails, so the rails do not melt into the grass.
        private void BuildBallast(Transform parent)
        {
            var loop = new List<Vector3>();
            const int loopSamples = 192;
            for (var i = 0; i < loopSamples; i++)
            {
                var point = layout.LoopPointAt(i * layout.P / loopSamples);
                loop.Add(loopZone.Apply(Stage(point.X, point.Y, ballast.Height)));
            }

            var unit = BoardProjection.WorldUnitsPerPixel * ballast.WidthShare;
            Ballast(parent, "Loop", loop, (float)layout.StationTileSize * unit * loopZone.Scale, true);

            var yard = new List<Vector3>();
            var radius = layout.Cs * 0.5;
            var corners = new[]
            {
                (X: layout.LaneLeft + radius, Y: layout.LaneTop + radius, Start: 180.0),
                (X: layout.LaneRight - radius, Y: layout.LaneTop + radius, Start: 270.0),
                (X: layout.LaneRight - radius, Y: layout.LaneBottom - radius, Start: 0.0),
                (X: layout.LaneLeft + radius, Y: layout.LaneBottom - radius, Start: 90.0)
            };
            foreach (var corner in corners)
            {
                for (var step = 0; step <= BallastCornerSegments; step++)
                {
                    var angle = (corner.Start + 90.0 * step / BallastCornerSegments) * Math.PI / 180.0;
                    yard.Add(yardZone.Apply(Stage(corner.X + radius * Math.Cos(angle),
                        corner.Y + radius * Math.Sin(angle), ballast.Height)));
                }
            }

            Ballast(parent, "Yard", yard, (float)layout.Cs * unit * yardZone.Scale, true);
            Ballast(parent, "Depot", new List<Vector3>
            {
                loopZone.Apply(Stage(layout.X1 + 2 * layout.R, layout.Yc, ballast.Height)),
                loopZone.Apply(Stage(layout.HouseIn, layout.Yc, ballast.Height))
            }, (float)layout.StationTileSize * unit * loopZone.Scale, false);
        }

        // The grass fringe is a slightly wider, slightly lower bed under the concrete, so it shows as an uneven line.
        private void Ballast(Transform parent, string label, IReadOnlyList<Vector3> points, float width, bool closed)
        {
            var half = width * 0.5f;
            var seed = ballast.Seed + label.Length * 31;
            var lowered = new List<Vector3>(points.Count);
            foreach (var point in points)
                lowered.Add(point + Vector3.down * 0.004f);

            var fringe = BallastMesh.Build(lowered, closed, half + ballast.FringeWidth, ballast.EdgeJitter * 1.6f,
                ballast.EdgeWavelength * 0.7f, ballast.SampleSpacing, seed + 5, $"Ballast {label} fringe");
            Surface(parent, label + "Fringe", fringe, ballast.FringeColor);

            var bed = BallastMesh.Build(points, closed, half, ballast.EdgeJitter, ballast.EdgeWavelength,
                ballast.SampleSpacing, seed, $"Ballast {label}");
            Surface(parent, label, bed, ballast.ConcreteColor);
        }

        private void BuildDressing(Transform parent)
        {
            var spec = dressing.ToSpec(plateauSettings.SideSlope,
                (float)shape.OutputShellRear + plateauSettings.FaceDepth);
            var items = TerrainDressing.Place(layout, plateau, spec);
            var placed = terrainKit.IsComplete ? new List<Vector3>(items.Count + 48) : null;
            foreach (var item in items)
            {
                var prefab = dressing.For(item.Kind).Pick(item.Variant);
                if (prefab == null)
                    continue;

                map.Map(item.X, item.Y, out var mappedX, out var mappedY);
                if (loopSign.Prefab != null && InLoopSignClearing(BoardProjection.World(mappedX, mappedY)))
                    continue;

                var ground = PlateauTerrain.FieldHeight;
                if (terrainKit.IsComplete)
                {
                    var spot = BoardProjection.World(mappedX, mappedY);
                    if (!KitGround(spot.x, spot.z, out ground))
                        continue;
                }
                else
                {
                    ground += (float)map.HeightAt(shape.Height(item.X, item.Y), plateau.Height, item.Y);
                }

                var piece = Instantiate(prefab, parent).transform;
                var pos = BoardProjection.World(mappedX, mappedY, ground);
                piece.localPosition = pos;
                piece.localRotation = Quaternion.Euler(0f, (float)item.YawDegrees, 0f);
                piece.localScale = Vector3.one * (float)(item.Scale * map.ScaleAt(item.Y));
                if (placed != null)
                {
                    var worldRadius = (float)(item.Radius * map.ScaleAt(item.Y)) * BoardProjection.WorldUnitsPerPixel;
                    placed.Add(new Vector3(pos.x, pos.z, Mathf.Max(0.12f, worldRadius)));
                }
            }

            if (terrainKit.IsComplete && kitHeights != null)
                BuildMountainBackDressing(parent, spec.Seed, placed);
        }

        private void BuildMountainBackDressing(Transform parent, uint seed, List<Vector3> placed)
        {
            var hash = 2166136261u;
            var id = layout.LevelId ?? string.Empty;
            for (var i = 0; i < id.Length; i++)
                hash = (hash ^ id[i]) * 16777619u;

            var rng = hash ^ seed ^ 0x51A7C3u;
            if (rng == 0u)
                rng = 0x6D2B79F5u;

            float NextUnit()
            {
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                return rng / 4294967296f;
            }

            var portalCount = layout.PairedTunnels ? 2 : 1;
            for (var p = 0; p < portalCount; p++)
            {
                var px = layout.PairedTunnels ? layout.LoopPortalX(p) : layout.OutX;
                var portalPos = loopZone.Apply(Stage(px, layout.OutMouth));
                placed.Add(new Vector3(portalPos.x, portalPos.z + 0.15f, 0.52f));
            }

            var baseScale = (float)map.ScaleAt(plateau.BackHillside.MinY);
            var minZ = terrainKit.MountainDecorMinZ;
            var maxZ = Mathf.Max(minZ, terrainKit.MountainDecorMaxZ);
            var halfWidth = terrainKit.MountainDecorHalfWidth;
            var minHeight = PlateauTerrain.FieldHeight + 0.2f;
            var flankSlope = Mathf.Max(terrainKit.MaxDressingSlope, 45f);
            var rules = new (DressKind Kind, int Count, float Radius, float MaxSlope)[]
            {
                (DressKind.Tree, terrainKit.MountainTreeCount, 0.28f, flankSlope),
                (DressKind.Bush, terrainKit.MountainBushCount, 0.18f, terrainKit.MountainMaxSlopeDecor),
                (DressKind.Rock, terrainKit.MountainRockCount, 0.14f, terrainKit.MountainMaxSlopeDecor),
                (DressKind.Grass, terrainKit.MountainGrassCount, 0.10f, terrainKit.MountainMaxSlopeDecor),
                (DressKind.Flower, terrainKit.MountainFlowerCount, 0.10f, flankSlope),
            };

            foreach (var rule in rules)
            {
                var kindSettings = dressing.For(rule.Kind);
                var variantCount = kindSettings.Prefabs != null ? kindSettings.Prefabs.Length : 0;
                if (rule.Count <= 0 || variantCount == 0)
                    continue;

                for (var i = 0; i < rule.Count; i++)
                {
                    var scale = 0.85f + 0.35f * NextUnit();
                    var radius = rule.Radius * scale * baseScale;
                    var yaw = NextUnit() * 360f;
                    var variant = (int)(NextUnit() * variantCount);

                    for (var attempt = 0; attempt < 64; attempt++)
                    {
                        var x = (NextUnit() * 2f - 1f) * halfWidth;
                        var z = minZ + (maxZ - minZ) * NextUnit();
                        if (!kitHeights.TryHeight(x, z, out var height) || height <= minHeight)
                            continue;

                        var slope = kitHeights.SlopeDegrees(x, z);
                        if (slope > rule.MaxSlope)
                            continue;

                        if (!IsMountainSpotClear(x, z, radius, placed))
                            continue;

                        var prefab = kindSettings.Pick(variant);
                        if (prefab == null)
                            break;

                        var sink = Mathf.InverseLerp(20f, 60f, slope) * terrainKit.MountainSlopeSink * scale;
                        var piece = Instantiate(prefab, parent).transform;
                        piece.localPosition = new Vector3(x, height - sink, z);
                        piece.localRotation = Quaternion.Euler(0f, yaw, 0f);
                        piece.localScale = Vector3.one * (scale * baseScale);
                        placed.Add(new Vector3(x, z, radius));
                        break;
                    }
                }
            }
        }

        private static bool IsMountainSpotClear(float x, float z, float radius, List<Vector3> placed)
        {
            for (var i = 0; i < placed.Count; i++)
            {
                var other = placed[i];
                var dx = x - other.x;
                var dz = z - other.y;
                var gap = radius + other.z;
                if (dx * dx + dz * dz < gap * gap)
                    return false;
            }

            return true;
        }

        private Material TerrainBaseMaterial =>
            terrainKit.TerrainMaterial != null ? terrainKit.TerrainMaterial : blockPrefab.sharedMaterial;

        private Renderer Surface(Transform parent, string label, Mesh mesh, params Color[] colors)
        {
            var surface = Group(label, parent);
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var baseMaterial = TerrainBaseMaterial;
            var materials = new Material[colors.Length];
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = new Material(baseMaterial) { name = $"{label} {i}" };
                materials[i].SetColor(BaseColor, colors[i]);
                terrainAssets.Add(materials[i]);
            }

            var renderer = surface.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            terrainAssets.Add(mesh);
            return renderer;
        }

        private void ClearTerrain()
        {
            foreach (var asset in terrainAssets)
            {
                if (asset != null)
                    ObjectDiscard.Of(asset);
            }

            terrainAssets.Clear();
        }

        private Vector3 Stage(double x, double y, float height = 0f) =>
            BoardProjection.World(x, y, height + (plateau != null ? (float)plateau.HeightAt(y) : 0f));

        private Vector3 Project(double x, double y, float height = 0f) => drawZone.Apply(Stage(x, y, height));

        private float Px(double pixels) => (float)pixels * BoardProjection.WorldUnitsPerPixel * drawZone.Scale;

        /// <summary>True when the hand-modelled mountain is the ground under the loop.</summary>
        public bool UsesMountain => terrainKit.IsComplete;

        /// <summary>Surface height of the mountain under a board point, or null off the mountain or without one.</summary>
        public float? MountainHeightAt(float x, float z) =>
            terrainKit.IsComplete && kitHeights != null && kitHeights.TryHeight(x, z, out var height) ? height : (float?)null;

        /// <summary>The size factor the loop zone is drawn at, relative to the stage.</summary>
        public float LoopScale => loopZone.Scale;

        /// <summary>A stage point of the yard as a world point, after the yard has moved to its fixed place.</summary>
        public Vector3 YardPoint(double x, double y, float height = 0f) =>
            transform.TransformPoint(yardZone.Apply(BoardProjection.World(x, y, height)));

        /// <summary>The yard cell under a world point, if any.</summary>
        public bool TryCell(Vector3 world, out Cell cell)
        {
            cell = default;
            if (layout == null || level == null)
                return false;

            var local = transform.InverseTransformPoint(world);
            return BoardProjection.TryCell((local - yardZone.Offset) / yardZone.Scale, layout, level, out cell);
        }

        // Where the sign stands, centred under the loop's lower rail edge, before the ground height is known.
        private Vector3 LoopSignSpot()
        {
            if (anchors != null && anchors.IsComplete)
                return anchors.ReadSignSpot(transform);

            var x = (layout.X0 + layout.X1) * 0.5;
            var y = layout.Y1 + layout.StationTileSize * 0.5 + loopSign.Gap;
            return loopZone.Apply(Stage(x, y));
        }

        private bool InLoopSignClearing(Vector3 point) =>
            Mathf.Abs(point.x - loopSignSpot.x) < loopSign.ClearHalfSize.x &&
            Mathf.Abs(point.z - loopSignSpot.z) < loopSign.ClearHalfSize.y;

        private void PlaceLoopSign()
        {
            if (loopSign.Prefab == null)
                return;

            var spot = loopSignSpot;
            var ground = MountainHeightAt(spot.x, spot.z);
            if (ground.HasValue)
                spot.y = ground.Value;

            spot.y -= loopSign.Sink;
            LoopSign = Instantiate(loopSign.Prefab, attempt);
            LoopSign.name = "LoopSign";
            LoopSign.transform.SetLocalPositionAndRotation(spot, Quaternion.Euler(-loopSign.TiltDegrees, 180f, 0f));
        }

        private void CreateStageMap()
        {
            map = null;
            loopZone = ZoneWorld.Identity;
            yardZone = ZoneWorld.Identity;
            if (plateau == null)
                return;

            // Only the ramp stretches; the yard hill and the stone shells below its foot stay rigid.
            var (centreX, centreY, width, yardTop) = (stageMap.LoopCentreX, stageMap.LoopCentreY, stageMap.LoopWidth, stageMap.YardTop);
            if (anchors != null && anchors.IsComplete)
            {
                var read = anchors.ReadStage(transform);
                (centreX, centreY, width, yardTop) = ((float)read.centreX, (float)read.centreY, (float)read.width, (float)read.yardTop);
            }

            map = new StageMap(layout, plateau.Ramp.MinY, plateau.Ramp.MaxY, centreX, centreY, width, yardTop,
                stageMap.MinRampOnScreen);
            if (map.BlendDepth <= 0)
                throw new InvalidOperationException(
                    $"Level {layout.LevelId}: the ramp between the loop and the yard has no room on screen ({map.BlendDepth:F1} px).");

            loopZone = MakeZone(map.Loop, (float)plateau.Height);
            yardZone = MakeZone(map.Yard, 0f);
        }

        private static ZoneWorld MakeZone(ZoneTransform zone, float baseHeight)
        {
            var pivot = BoardProjection.World(zone.PivotX, zone.PivotY);
            var target = BoardProjection.World(zone.TargetX, zone.TargetY);
            var scale = (float)zone.Scale;
            return new ZoneWorld(scale, new Vector3(target.x - scale * pivot.x, baseHeight * (1f - scale),
                target.z - scale * pivot.z));
        }

        /// <summary>A scale and a move on the board plane: what a zone of the stage does to the points built in it.</summary>
        private readonly struct ZoneWorld
        {
            public static readonly ZoneWorld Identity = new ZoneWorld(1f, Vector3.zero);

            public ZoneWorld(float scale, Vector3 offset)
            {
                Scale = scale;
                Offset = offset;
            }

            public float Scale { get; }
            public Vector3 Offset { get; }

            public Vector3 Apply(Vector3 point) => Offset + point * Scale;
        }

        // Stone shell behind a mouth, in stage pixels: the same depth PlaceTunnel gives the arch.
        private double ShellRear(double car, float lengthShare) =>
            car * lengthShare * (InteriorDepthInCars + LongEngineOverhang);

        private double ArchHalfWidth(ReferenceLayout l) =>
            Math.Max(l.InWidth * tunnelWidthScale, l.Car * LoopTunnelWidthInCars * PairedLoopTunnelWidthScale) * 0.5;

        private PlateauSpec PlateauSpecFor(ReferenceLayout l)
        {
            var depot = l.Car * DepotWidthInCars;
            return plateauSettings.ToSpec(ShellRear(l.Cs, YardTunnelLengthShare), ArchHalfWidth(l),
                ShellRear(l.Car, 1f), depot, depot, terrainKit.IsComplete ? terrainKit.TerraceHeight : (float?)null);
        }

        private static Transform Group(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private TrackView Track(Transform parent, string label, IReadOnlyList<Point2> points, double width, bool closed)
        {
            var track = Instantiate(trackPrefab, parent);
            track.name = label;
            var positions = new Vector3[points.Count];
            for (var i = 0; i < positions.Length; i++)
                positions[i] = Project(points[i].X, points[i].Y);

            track.Build(positions, Px(width), closed);
            return track;
        }

        private Transform PlaceBuilding(Transform prefab, Transform parent, string label, double x, double y, double width, float yaw)
        {
            var building = Instantiate(prefab, parent);
            building.name = label;
            building.localPosition = Project(x, y);
            building.localRotation = Quaternion.Euler(0f, yaw, 0f);
            building.localScale = Vector3.one * Px(width);
            return building;
        }

        private void PlaceTunnel(string label, double x, double mouth, double width, double car, double railTile,
            float widthScale, float lengthShare, ZoneWorld zone)
        {
            drawZone = zone;
            var portal = PlaceBuilding(tunnelPrefab, portalsGroup, label, x, mouth, width, 180f);
            var scale = portal.localScale;
            var carScale = (float)(car / width);
            var depth = carScale * InteriorDepthInCars * lengthShare;
            // The stone prefab runs half a local unit behind its mouth. Extend it past the fade
            // so the roof can conceal the front of a long engine as its centre disappears.
            const float prefabDepth = 0.5f;
            var shellDepthScale = (depth + carScale * LongEngineOverhang * lengthShare) / prefabDepth;
            portal.localScale = new Vector3(scale.x * widthScale, scale.y * tunnelHeightScale,
                scale.z * shellDepthScale);
            // The rail and its shadow run to the back wall of the shell, not just to where the engine fades.
            var localInteriorDepth = prefabDepth * InteriorRailShellShare;

            var rail = Instantiate(yardStraightPrefab, portal);
            rail.name = "Interior Rail";
            rail.SetLocalPositionAndRotation(new Vector3(0f, 0f, -localInteriorDepth * 0.5f), Quaternion.identity);
            var railScale = (float)(railTile / width);
            rail.localScale = new Vector3(railScale / widthScale, railScale / tunnelHeightScale, localInteriorDepth);

            // Extend the physical track further back so it continues cleanly into the tunnel and clips into the mountain.
            var extensionRail = Instantiate(yardStraightPrefab, portal);
            extensionRail.name = "Tunnel Extension Rail";
            extensionRail.SetLocalPositionAndRotation(new Vector3(0f, 0f, -localInteriorDepth * 1.45f), Quaternion.identity);
            extensionRail.localScale = new Vector3(railScale / widthScale, railScale / tunnelHeightScale, localInteriorDepth * 1.1f);

            if (tunnelInteriorMesh == null)
            {
                if (tunnelInteriorShader == null)
                    throw new InvalidOperationException("BoardView.tunnelInteriorShader is not set.");

                tunnelInteriorMaterial = new Material(tunnelInteriorShader);
                tunnelInteriorMesh = new Mesh { name = "Tunnel floor gradient" };
                tunnelInteriorMesh.vertices = new[] { new Vector3(-0.42f, 0.085f, 0f), new Vector3(0.42f, 0.085f, 0f),
                    new Vector3(-0.42f, 0.085f, -1f), new Vector3(0.42f, 0.085f, -1f) };
                tunnelInteriorMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                tunnelInteriorMesh.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                tunnelInteriorMesh.RecalculateBounds();
            }

            if (terrainKit.IsComplete)
                AddTunnelPlug(portal);

            var shadow = Group("Interior Shadow", portal);
            shadow.localScale = new Vector3(1f, 1f / tunnelHeightScale, localInteriorDepth);
            shadow.gameObject.AddComponent<MeshFilter>().sharedMesh = tunnelInteriorMesh;
            var renderer = shadow.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = tunnelInteriorMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // The mountain mesh fills the inside of every shell, so the arch would show rock. A near-black panel just
        // inside the mouth, with a soft foot, stands in front of it; the shadow shader gives the fade.
        private void AddTunnelPlug(Transform portal)
        {
            if (tunnelPlugMesh == null)
            {
                var z = -tunnelPlugInset;
                tunnelPlugMesh = new Mesh { name = "Tunnel plug" };
                tunnelPlugMesh.vertices = new[] { new Vector3(-TunnelPlugHalfWidth, 0f, z), new Vector3(TunnelPlugHalfWidth, 0f, z),
                    new Vector3(-TunnelPlugHalfWidth, TunnelPlugHeight, z), new Vector3(TunnelPlugHalfWidth, TunnelPlugHeight, z) };
                tunnelPlugMesh.uv = new[] { new Vector2(0.5f, TunnelPlugFade), new Vector2(0.5f, TunnelPlugFade),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f) };
                tunnelPlugMesh.triangles = new[] { 0, 1, 2, 1, 3, 2 };
                tunnelPlugMesh.RecalculateBounds();
            }

            var plug = Group("Interior Plug", portal);
            plug.gameObject.AddComponent<MeshFilter>().sharedMesh = tunnelPlugMesh;
            var renderer = plug.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = tunnelInteriorMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Block(Transform parent, string label, double x, double y, double width, double depth, float height, Color color)
        {
            var block = Instantiate(blockPrefab, parent);
            block.name = label;
            block.transform.localPosition = Project(x, y, height);
            block.transform.localScale = new Vector3(Px(width),
                height > 0 ? height * 2 : 0.04f, Px(depth));
            Tint(block, color);
        }

        private void Tint(Renderer target, Color color)
        {
            SharedColorMaterials.Apply(target, color);
        }
    }
}

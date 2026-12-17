using System;
using System.Collections.Generic;

namespace Maps
{
    public enum MapShape { Circle, Square }

    public enum MapOrientation
    {
        /// <summary>North is always up. Best for 2D, and for the full map.</summary>
        NorthUp,
        /// <summary>The map turns so the way the viewer faces is always up. The usual 3D minimap.</summary>
        ViewerUp
    }

    /// <summary>How one map view behaves. A minimap and a full map are the same class with different settings.</summary>
    public sealed class MapViewSettings
    {
        /// <summary>How many world units from the centre to the edge of the view, one per zoom step (small = zoomed in).</summary>
        public float[] ZoomRadii = { 25f, 40f, 70f };
        public int StartZoom = 1;
        public MapShape Shape = MapShape.Circle;
        public MapOrientation Orientation = MapOrientation.ViewerUp;
        /// <summary>True: centred on the viewer. False: a free camera you pan around (the full map).</summary>
        public bool FollowViewer = true;
        /// <summary>True picks markers that ShowOnMinimap, false picks those that ShowOnFullMap.</summary>
        public bool IsMinimap = true;
        /// <summary>Where a pinned marker sits, as a fraction of the way to the rim (1 = on the rim).</summary>
        public float PinInset = 0.9f;
    }

    /// <summary>One marker, placed for drawing. Position is in view units: -1..1 across, x to the right, y UP.</summary>
    public struct MapPip
    {
        public IMapMarker Marker;
        public MarkerType Type;
        public MapVec Position;
        /// <summary>Degrees clockwise from the top of the view.</summary>
        public float Heading;
        /// <summary>It was off the map and has been stuck to the rim.</summary>
        public bool IsPinned;
    }

    /// <summary>
    /// Everything a renderer needs to draw one view, in view units (the view is the square -1..1, y up).
    /// The same instance is refilled every Build, so a renderer must not keep it across frames.
    /// Draw order: the art (ArtRect), turned by RotationClockwise about the view centre; then the fog over the art; then Pips.
    /// </summary>
    public sealed class MapFrame
    {
        public bool HasArea;
        public MapAreaDef Area;
        public float ViewRadius;
        /// <summary>Where the area's picture sits, BEFORE rotation. X, Y is its bottom-left corner.</summary>
        public MapRect ArtRect;
        /// <summary>Turn the art and fog this many degrees clockwise (on screen) about the view centre. Pips are already turned.</summary>
        public float RotationClockwise;
        /// <summary>A unit vector pointing to north in the view (for an "N" on the rim).</summary>
        public MapVec North;
        /// <summary>The fog of this area, or null when it has none.</summary>
        public ExploredGrid Fog;
        public readonly List<MapPip> Pips = new List<MapPip>();

        internal void Clear()
        {
            HasArea = false; Area = null; Fog = null; ViewRadius = 0f; RotationClockwise = 0f;
            ArtRect = new MapRect(); North = new MapVec(0f, 1f);
            Pips.Clear();
        }
    }

    /// <summary>Turns the registry, the fog and the viewer into a MapFrame. No drawing and no engine in here.</summary>
    public sealed class MapView
    {
        static readonly Comparison<MapPip> ByOrder = (a, b) => a.Type.Order.CompareTo(b.Type.Order);

        readonly MapRegistry registry;
        readonly Exploration exploration;
        readonly List<IMapMarker> scratch = new List<IMapMarker>();
        readonly MapFrame frame = new MapFrame();
        int zoom;
        MapVec camera;
        bool cameraSet;

        public readonly MapViewSettings Settings;

        /// <summary>Show this area instead of the viewer's (browsing another area on the full map). None = the viewer's.</summary>
        public MapAreaId AreaOverride { get; set; }

        public event Action ZoomChanged;

        public MapView(MapRegistry registry, Exploration exploration, MapViewSettings settings)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            if (exploration == null) throw new ArgumentNullException("exploration");
            if (settings == null) throw new ArgumentNullException("settings");
            if (settings.ZoomRadii == null || settings.ZoomRadii.Length == 0) throw new ArgumentException("Settings need at least one zoom radius.", "settings");
            this.registry = registry;
            this.exploration = exploration;
            Settings = settings;
            zoom = Math.Max(0, Math.Min(settings.ZoomRadii.Length - 1, settings.StartZoom));
        }

        public int ZoomIndex { get { return zoom; } }
        public int ZoomSteps { get { return Settings.ZoomRadii.Length; } }
        public float ViewRadius { get { return Settings.ZoomRadii[zoom]; } }

        public void ZoomIn() { SetZoom(zoom - 1); }
        public void ZoomOut() { SetZoom(zoom + 1); }

        public void SetZoom(int index)
        {
            index = Math.Max(0, Math.Min(Settings.ZoomRadii.Length - 1, index));
            if (index == zoom) return;
            zoom = index;
            if (ZoomChanged != null) ZoomChanged();
        }

        /// <summary>Free camera only: moves the camera by this many WORLD units (clamped to the area).</summary>
        public void Pan(MapVec worldDelta)
        {
            camera = camera + worldDelta;
            cameraSet = true;
        }

        public void CenterOn(MapVec world) { camera = world; cameraSet = true; }

        /// <summary>Free camera only: next Build puts the camera back on the viewer.</summary>
        public void Recenter() { cameraSet = false; }

        public MapFrame Build(IMapViewer viewer)
        {
            frame.Clear();

            MapAreaId areaId = AreaOverride.IsValid ? AreaOverride : (viewer != null ? viewer.Area : MapAreaId.None);
            var def = areaId.IsValid ? registry.GetArea(areaId) : null;
            if (def == null) return frame;

            bool follow = Settings.FollowViewer && viewer != null;
            if (!follow && !cameraSet)
            {
                camera = viewer != null && viewer.Area == areaId ? viewer.Position : def.Bounds.Center;
                cameraSet = true;
            }
            MapVec center = follow ? viewer.Position : def.Bounds.Clamp(camera);
            if (!follow) camera = center;

            float radius = ViewRadius;
            if (def.ViewRadius > 0f)   // the area picks the distance; the zoom keys still scale it
                radius = def.ViewRadius * radius / Settings.ZoomRadii[Math.Max(0, Math.Min(Settings.ZoomRadii.Length - 1, Settings.StartZoom))];
            float turn = follow && Settings.Orientation == MapOrientation.ViewerUp ? viewer.Heading : 0f;

            frame.HasArea = true;
            frame.Area = def;
            frame.ViewRadius = radius;
            frame.RotationClockwise = -turn;
            frame.North = new MapVec(0f, 1f).RotatedCcw(turn);
            frame.ArtRect = new MapRect((def.Bounds.X - center.X) / radius, (def.Bounds.Y - center.Y) / radius, def.Bounds.Width / radius, def.Bounds.Height / radius);
            frame.Fog = exploration.GridFor(areaId);

            scratch.Clear();
            registry.MarkersIn(areaId, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                var m = scratch[i];
                var type = m.Type;
                if (type == null || !m.IsVisible) continue;
                if (Settings.IsMinimap ? !type.ShowOnMinimap : !type.ShowOnFullMap) continue;
                if (type.HiddenInFog && frame.Fog != null && !frame.Fog.IsExplored(m.Position)) continue;

                MapVec p = ((m.Position - center) / radius).RotatedCcw(turn);
                float reach = Settings.Shape == MapShape.Circle ? p.Length : Math.Max(Math.Abs(p.X), Math.Abs(p.Y));
                bool pinned = false;
                if (reach > 1f)
                {
                    if (!type.PinToEdge) continue;
                    p = p * (Settings.PinInset / reach);
                    pinned = true;
                }
                frame.Pips.Add(new MapPip { Marker = m, Type = type, Position = p, Heading = m.Heading - turn, IsPinned = pinned });
            }
            frame.Pips.Sort(ByOrder);
            return frame;
        }
    }
}

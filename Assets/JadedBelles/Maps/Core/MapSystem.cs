using System;

namespace Maps
{
    /// <summary>
    /// The whole map system, as plain C#. Make one, give it a viewer, register areas and markers, call Update every frame,
    /// and ask for a frame to draw. A backend (UI Toolkit, uGUI, a console test) draws the frames.
    ///   var map = new MapSystem();
    ///   map.Registry.AddArea(new MapAreaDef(area, "Meadow", MapRect.FromCenter(MapVec.Zero, 200, 200), art, fogCellSize: 4));
    ///   map.Registry.Add(someMarker);
    ///   map.Viewer = player;                     // an IMapViewer
    ///   map.Update();                            // each frame: tracks the area, uncovers fog
    ///   MapFrame frame = map.BuildMinimap();     // each frame the HUD draws
    /// </summary>
    public sealed class MapSystem
    {
        public readonly MapRegistry Registry;
        public readonly Exploration Exploration;
        public readonly MapView Minimap;
        public readonly MapView FullMap;

        /// <summary>How far around the viewer the fog clears, in world units.</summary>
        public float RevealRadius = 15f;

        public IMapViewer Viewer { get; set; }

        /// <summary>The area the viewer is in, as of the last Update.</summary>
        public MapAreaId CurrentArea { get; private set; }

        /// <summary>(old area, new area). Fires from Update when the viewer changes area.</summary>
        public event Action<MapAreaId, MapAreaId> AreaChanged;

        public MapSystem() : this(null, null) { }

        public MapSystem(MapViewSettings minimap, MapViewSettings fullMap)
        {
            Registry = new MapRegistry();
            Exploration = new Exploration(Registry);
            Minimap = new MapView(Registry, Exploration, minimap ?? new MapViewSettings());
            FullMap = new MapView(Registry, Exploration, fullMap ?? new MapViewSettings
            {
                ZoomRadii = new[] { 40f, 80f, 160f, 320f },
                StartZoom = 1,
                Shape = MapShape.Square,
                Orientation = MapOrientation.NorthUp,
                FollowViewer = false,
                IsMinimap = false
            });
        }

        /// <summary>Call once per frame.</summary>
        public void Update()
        {
            var viewer = Viewer;
            if (viewer == null) return;

            MapAreaId area = viewer.Area;
            if (area != CurrentArea)
            {
                MapAreaId old = CurrentArea;
                CurrentArea = area;
                FullMap.Recenter();
                if (AreaChanged != null) AreaChanged(old, area);
            }
            if (area.IsValid) Exploration.Reveal(area, viewer.Position, RevealRadius);
        }

        public MapFrame BuildMinimap() { return Minimap.Build(Viewer); }

        public MapFrame BuildFullMap() { return FullMap.Build(Viewer); }
    }
}

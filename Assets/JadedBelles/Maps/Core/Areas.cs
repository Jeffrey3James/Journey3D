using System;
using System.Collections.Generic;

namespace Maps
{
    /// <summary>
    /// The picture behind an area. The core never looks inside it; the Unity layer supplies one that wraps a texture.
    /// An area with no art still works (markers over a plain background).
    /// </summary>
    public interface IMapArt { }

    /// <summary>One mappable area. The picture covers Bounds exactly (its bottom-left is Bounds' south-west corner).</summary>
    public sealed class MapAreaDef
    {
        public readonly MapAreaId Id;
        public string Title;
        public MapRect Bounds;
        public IMapArt Art;
        /// <summary>World size of one fog cell. 0 = no fog of war in this area: everything is always shown.</summary>
        public float FogCellSize;
        /// <summary>How far a view reaches at its starting zoom in this area. 0 = the view's own zoom steps. Used for small interiors.</summary>
        public float ViewRadius;

        public MapAreaDef(MapAreaId id, string title, MapRect bounds, IMapArt art = null, float fogCellSize = 0f)
        {
            if (!id.IsValid) throw new ArgumentException("An area needs a real id (not None).", "id");
            if (bounds.Width <= 0f || bounds.Height <= 0f) throw new ArgumentException("An area needs a size.", "bounds");
            Id = id; Title = title; Bounds = bounds; Art = art; FogCellSize = fogCellSize;
        }
    }

    /// <summary>Every area and every marker the map knows about.</summary>
    public sealed class MapRegistry
    {
        readonly Dictionary<MapAreaId, MapAreaDef> areas = new Dictionary<MapAreaId, MapAreaDef>();
        readonly List<IMapMarker> markers = new List<IMapMarker>();

        public event Action<MapAreaDef> AreaRegistered;

        /// <summary>Adds an area, or replaces the one with the same id (a scene that is loaded again brings fresh art).</summary>
        public void AddArea(MapAreaDef area)
        {
            if (area == null) throw new ArgumentNullException("area");
            areas[area.Id] = area;
            if (AreaRegistered != null) AreaRegistered(area);
        }

        public bool TryGetArea(MapAreaId id, out MapAreaDef area) { return areas.TryGetValue(id, out area); }

        public MapAreaDef GetArea(MapAreaId id)
        {
            MapAreaDef a;
            return areas.TryGetValue(id, out a) ? a : null;
        }

        public IEnumerable<MapAreaDef> Areas { get { return areas.Values; } }

        public void Add(IMapMarker marker)
        {
            if (marker == null) throw new ArgumentNullException("marker");
            if (!markers.Contains(marker)) markers.Add(marker);
        }

        public bool Remove(IMapMarker marker) { return markers.Remove(marker); }

        public int MarkerCount { get { return markers.Count; } }

        /// <summary>Every marker that belongs to this area (or to all areas), into a list you own. Allocation free if you reuse it.</summary>
        public void MarkersIn(MapAreaId area, List<IMapMarker> into)
        {
            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                if (m.Area == area || !m.Area.IsValid) into.Add(m);
            }
        }
    }
}

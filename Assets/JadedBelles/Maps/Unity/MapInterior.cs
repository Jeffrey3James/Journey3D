using System.Collections.Generic;
using Maps;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>
    /// The inside of a building, or one floor of it. While the player is within the box, the map shows this picture, zoomed to fit.
    /// The box is world-aligned and centred on this object. Its TOP is where the picture is cut, so keep it below the ceiling.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapInterior : MonoBehaviour
    {
        const float ExitMargin = 0.4f;   // stops the map flickering in a doorway

        [Tooltip("Must differ between interiors. Filled in when the component is added.")]
        [SerializeField] int areaId;
        [Tooltip("Shown above the map. Empty = this object's name.")]
        [SerializeField] string title = "";
        [SerializeField] Vector3 size = new Vector3(8f, 3f, 8f);
        [Tooltip("Made by Tools > Journey To The End > Minimap > Map This Scene.")]
        [SerializeField] Texture2D art;

        static readonly List<MapInterior> all = new List<MapInterior>();
        MapSystem registeredWith;

        public MapAreaId Area { get { return new MapAreaId(areaId); } }
        public Bounds Box { get { return new Bounds(transform.position, size); } }

        /// <summary>The smallest interior containing the point. If none does, "current" is kept until the point is clearly outside it.</summary>
        public static MapInterior At(Vector3 point, MapInterior current = null)
        {
            MapInterior best = null;
            float bestVolume = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var room = all[i];
                float volume = room.size.x * room.size.y * room.size.z;
                if (volume < bestVolume && room.Box.Contains(point)) { best = room; bestVolume = volume; }
            }
            if (best != null || current == null || !current.isActiveAndEnabled) return best;

            Bounds wider = current.Box;
            wider.Expand(ExitMargin * 2f);
            return wider.Contains(point) ? current : null;
        }

        void Reset() { areaId = Random.Range(1000, int.MaxValue); }

        void OnEnable()
        {
            if (areaId == 0) { Debug.LogError("[Map] " + name + ": Area Id is 0. Give it any number above 1000.", this); return; }
            all.Add(this);
        }

        void OnDisable() { all.Remove(this); registeredWith = null; }

        void Update()
        {
            var map = MapHost.Map;
            if (map == null || map == registeredWith || areaId == 0) return;

            var bounds = MapRect.FromCenter(transform.position.ToMap(MapPlane.XZ_3D), size.x, size.z);
            var area = new MapAreaDef(Area, string.IsNullOrEmpty(title) ? name : title, bounds, art != null ? new TextureMapArt(art) : null);
            area.ViewRadius = Mathf.Max(5f, Mathf.Max(size.x, size.z) * 0.5f);
            map.Registry.AddArea(area);
            registeredWith = map;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}

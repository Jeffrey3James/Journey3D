using Maps;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>
    /// Put this on anything that should show on the map: an NPC, a shop, an enemy, a gate, a pickup.
    /// It shows while the object is active and disappears when it is disabled or destroyed (a dead enemy leaves the map by itself).
    /// It belongs to the area of the Unity scene it lives in (the scene's MapAreaAuthoring). Set Area Override only to put it somewhere else.
    /// </summary>
    public sealed class MapTracker : MonoBehaviour, IMapMarker
    {
        [SerializeField] BuiltInMarker kind = BuiltInMarker.Npc;
        [SerializeField] MapPlane plane = MapPlane.XZ_3D;
        [Tooltip("Turn the icon to match which way this object faces (enemies). Off for things that don't turn.")]
        [SerializeField] bool useHeading = false;
        [Tooltip("Leave None to use the scene this object is in.")]
        [SerializeField] SceneSystem.SceneId areaOverride = SceneSystem.SceneId.None;

        MarkerType type;
        MapAreaId area;
        bool resolved;
        bool attached;

        // Resolved on first use that succeeds, because this can switch on before its scene's MapAreaAuthoring does.
        // Until then it counts as being in the area the player is in.
        public MapAreaId Area
        {
            get
            {
                if (areaOverride == SceneSystem.SceneId.None)
                {
                    var room = MapInterior.At(transform.position);   // asked every time: NPCs walk in and out
                    if (room != null) return room.Area;
                }
                if (resolved) return area;
                var scene = areaOverride != SceneSystem.SceneId.None ? areaOverride : MapAreaAuthoring.AreaOf(gameObject.scene);
                if (scene != SceneSystem.SceneId.None) { area = scene.ToArea(); resolved = true; return area; }
                return MapHost.Instance != null ? MapHost.Instance.PlayerArea : MapAreaId.None;
            }
        }
        public MapVec Position { get { return transform.position.ToMap(plane); } }
        public float Heading { get { return useHeading ? transform.MapHeading(plane) : 0f; } }
        public MarkerType Type { get { return type; } }
        public bool IsVisible { get { return isActiveAndEnabled; } }

        /// <summary>Use one of your own MarkerTypes instead of the dropdown's.</summary>
        public void SetType(MarkerType custom) { type = custom; }

        void Awake() { type = kind.ToType(); }

        void OnEnable() { TryAttach(); }

        void Update() { if (!attached) TryAttach(); }

        void OnDisable()
        {
            var map = MapHost.Map;
            if (map != null) map.Registry.Remove(this);
            attached = false;
        }

        void TryAttach()
        {
            var map = MapHost.Map;
            if (map == null) return;
            map.Registry.Add(this);
            attached = true;
        }
    }
}

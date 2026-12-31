using Maps;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>
    /// Put this on the player. The map centres on it, clears the fog around it, and draws it as the player arrow.
    /// For a minimap that turns with the CAMERA (usual in 3D third person), drag the camera into Heading Source.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapViewerTarget : MonoBehaviour, IMapViewer, IMapMarker
    {
        [SerializeField] MapPlane plane = MapPlane.XZ_3D;
        [Tooltip("What decides which way is up on a turning minimap. Empty = this object. Drag the camera here for a camera-relative map.")]
        [SerializeField] Transform headingSource;
        [Tooltip("Off for 2D games whose player never rotates: the arrow stays pointing up and the map stays north-up.")]
        [SerializeField] bool useHeading = true;

        bool attached;
        bool yields;   // a child has its own: that one draws the arrow, so there is only one

        public MapAreaId Area { get { return MapHost.Instance != null ? MapHost.Instance.PlayerArea : MapAreaId.None; } }
        public MapVec Position { get { return transform.position.ToMap(plane); } }
        public float Heading { get { return useHeading ? (headingSource != null ? headingSource : transform).MapHeading(plane) : 0f; } }

        // as a marker: the player arrow turns with the PLAYER, not the camera
        float IMapMarker.Heading { get { return useHeading ? transform.MapHeading(plane) : 0f; } }
        public MarkerType Type { get { return MarkerType.Player; } }
        public bool IsVisible { get { return true; } }

        void OnEnable()
        {
            // The player root never turns but its model does, so when both carry this the model's wins.
            yields = false;
            foreach (var other in GetComponentsInChildren<MapViewerTarget>())
                if (other != this && other.enabled) yields = true;
            TryAttach();
        }

        void Update() { if (!attached && !yields) TryAttach(); }

        void OnDisable() { Detach(); }

        void TryAttach()
        {
            var map = MapHost.Map;
            if (map == null || yields) return;
            map.Viewer = this;
            map.Registry.Add(this);
            attached = true;
        }

        void Detach()
        {
            var map = MapHost.Map;
            if (map != null)
            {
                map.Registry.Remove(this);
                if (map.Viewer == (IMapViewer)this) map.Viewer = null;
            }
            attached = false;
        }
    }
}

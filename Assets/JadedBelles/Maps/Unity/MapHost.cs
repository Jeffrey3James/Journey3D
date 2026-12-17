using System;
using Maps;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>Inspector version of MapViewSettings.</summary>
    [Serializable]
    public sealed class MapViewConfig
    {
        [Tooltip("World units from the centre to the edge of the map, one per zoom step. Small = zoomed in.")]
        public float[] zoomRadii = { 25f, 40f, 70f };
        public int startZoom = 1;
        public MapShape shape = MapShape.Circle;
        [Tooltip("ViewerUp turns the map so the way you face is up (3D). NorthUp never turns (2D).")]
        public MapOrientation orientation = MapOrientation.ViewerUp;

        public MapViewSettings ToSettings(bool minimap)
        {
            return new MapViewSettings
            {
                ZoomRadii = zoomRadii != null && zoomRadii.Length > 0 ? (float[])zoomRadii.Clone() : new[] { 40f },
                StartZoom = startZoom,
                Shape = shape,
                Orientation = orientation,
                FollowViewer = minimap,
                IsMinimap = minimap
            };
        }
    }

    /// <summary>
    /// Owns the MapSystem and ticks it. One per game, in the persistent Bootstrap scene next to SceneFlowHost.
    /// It learns which area the player is in from SceneFlow (SceneId and MapAreaId are the same number).
    /// Everything else (areas, trackers, the player, the HUD) finds it through MapHost.Map.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class MapHost : MonoBehaviour
    {
        public static MapHost Instance { get; private set; }

        /// <summary>The pure C# map system, or null if there is no MapHost yet.</summary>
        public static MapSystem Map { get { return Instance != null ? Instance.map : null; } }

        [Tooltip("Keeps this object alive across scene loads. Leave on in the Bootstrap scene.")]
        [SerializeField] bool persistAcrossScenes = true;
        [Tooltip("The area to use until SceneFlow reports one. Only for trying a single scene without the Bootstrap scene.")]
        [SerializeField] SceneId startArea = SceneId.None;
        [Tooltip("How far around the player the fog clears, in world units.")]
        [SerializeField] float revealRadius = 15f;
        [SerializeField] MapViewConfig minimap = new MapViewConfig();
        [SerializeField] MapViewConfig fullMap = new MapViewConfig
        {
            zoomRadii = new[] { 40f, 80f, 160f, 320f }, startZoom = 1, shape = MapShape.Square, orientation = MapOrientation.NorthUp
        };

        MapSystem map;
        SceneFlow flow;
        MapAreaId zoneArea;        // the scene's area
        MapInterior interior;      // the building the player is in, or null

        /// <summary>The area the player is in right now (what trackers and the viewer report).</summary>
        public MapAreaId PlayerArea { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);

            // BuiltInMarker mirrors MarkerType's ids. If someone edits one and not the other, say so now, not as a wrong icon later.
            foreach (BuiltInMarker m in Enum.GetValues(typeof(BuiltInMarker)))
                if (m.ToType() == null) Debug.LogError("[Map] BuiltInMarker." + m + " has no MarkerType with id " + (int)m + ".");

            map = new MapSystem(minimap.ToSettings(true), fullMap.ToSettings(false));
            map.RevealRadius = revealRadius;
            zoneArea = PlayerArea = startArea.ToArea();
        }

        void Update()
        {
            if (map == null) return;
            if (flow == null) TryHookFlow();
            var player = map.Viewer as Component;
            interior = player != null ? MapInterior.At(player.transform.position, interior) : null;
            PlayerArea = interior != null ? interior.Area : zoneArea;
            map.Update();
        }

        void TryHookFlow()
        {
            var host = SceneFlowHost.Instance;
            if (host == null || host.Flow == null) return;
            flow = host.Flow;
            flow.SceneLoaded += OnSceneLoaded;
            if (flow.HasScene) zoneArea = flow.Current.Scene.ToArea();
        }

        void OnSceneLoaded(SceneId scene) { zoneArea = scene.ToArea(); }

        void OnDestroy()
        {
            if (flow != null) flow.SceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ saving the fog

        /// <summary>The explored fog of every area, ready to put in your save data.</summary>
        public ExplorationSnapshot SaveFog() { return map.Exploration.Save(); }

        /// <summary>Call before the areas load (or any time: areas pick their fog up when they register).</summary>
        public void LoadFog(ExplorationSnapshot snapshot) { map.Exploration.Load(snapshot); }

        public string SaveFogJson() { return JsonUtility.ToJson(SaveFog()); }

        public void LoadFogJson(string json) { LoadFog(string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ExplorationSnapshot>(json)); }
    }
}

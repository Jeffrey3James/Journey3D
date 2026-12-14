using System.Collections.Generic;
using Maps;
using SceneSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MapsUnity
{
    /// <summary>
    /// Put one in every scene that has a map. It says which area the scene is, how big it is, and what picture goes behind it.
    /// The object's position is the centre of the area (plus Centre Offset); Size is its width and depth in world units.
    /// Select it to see the area drawn in the Scene view.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapAreaAuthoring : MonoBehaviour
    {
        [Tooltip("Which scene this is. The map area uses the same number.")]
        [SerializeField] SceneId scene = SceneId.None;
        [Tooltip("Shown above the map. Empty = the scene's name.")]
        [SerializeField] string title = "";
        [SerializeField] MapPlane plane = MapPlane.XZ_3D;
        [Tooltip("Width and depth of the area in world units.")]
        [SerializeField] Vector2 size = new Vector2(200f, 200f);
        [SerializeField] Vector2 centreOffset = Vector2.zero;
        [Tooltip("Optional picture. Its bottom-left is the area's south-west corner, its top-right the north-east. Needs Read/Write off, nothing special.")]
        [SerializeField] Texture2D art;
        [Tooltip("Size of one fog cell in world units (4 is a good start). 0 = no fog: the whole area is always visible.")]
        [SerializeField] float fogCellSize = 0f;

        static readonly Dictionary<Scene, SceneId> scenes = new Dictionary<Scene, SceneId>();
        bool registered;

        public SceneId Id { get { return scene; } }

        MapVec Centre { get { return transform.position.ToMap(plane) + new MapVec(centreOffset.x, centreOffset.y); } }

        /// <summary>Which area a Unity scene is: the one with a MapAreaAuthoring in it. None if it has none.</summary>
        public static SceneId AreaOf(Scene unityScene)
        {
            SceneId id;
            if (scenes.TryGetValue(unityScene, out id)) return id;
            return SceneId.None;
        }

        void OnEnable()
        {
            if (scene == SceneId.None) { Debug.LogError("[Map] " + name + ": pick a Scene on the MapAreaAuthoring.", this); return; }
            scenes[gameObject.scene] = scene;
            TryRegister();
        }

        void Update() { if (!registered) TryRegister(); }

        void OnDisable() { Forget(); }

        void OnDestroy() { Forget(); }

        void Forget()
        {
            SceneId id;
            if (scenes.TryGetValue(gameObject.scene, out id) && id == scene) scenes.Remove(gameObject.scene);
        }

        void TryRegister()
        {
            var map = MapHost.Map;
            if (map == null || scene == SceneId.None) return;
            if (size.x <= 0f || size.y <= 0f) { Debug.LogError("[Map] " + name + ": Size must be above zero.", this); registered = true; return; }

            var bounds = MapRect.FromCenter(Centre, size.x, size.y);
            IMapArt picture = art != null ? new TextureMapArt(art) : null;
            map.Registry.AddArea(new MapAreaDef(scene.ToArea(), string.IsNullOrEmpty(title) ? scene.ToString() : title, bounds, picture, fogCellSize));
            registered = true;
        }

        void OnDrawGizmosSelected()
        {
            Vector3 c = transform.position;
            Vector3 o = plane == MapPlane.XZ_3D ? new Vector3(centreOffset.x, 0f, centreOffset.y) : new Vector3(centreOffset.x, centreOffset.y, 0f);
            Vector3 s = plane == MapPlane.XZ_3D ? new Vector3(size.x, 0.1f, size.y) : new Vector3(size.x, size.y, 0.1f);
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
            Gizmos.DrawWireCube(c + o, s);
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.12f);
            Gizmos.DrawCube(c + o, s);
        }
    }
}

using Characters;
using GameCore;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Follows GameEngine.ControllerMode. Put it in your scene, list what belongs to each mode
    /// (the 2D player and 2D camera in "only2D", the 3D player and orbit camera in "only3D") and it switches them on and
    /// off, and points EngineBootstrap.player at the right transform. It reacts again if you change the mode at runtime.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class ControllerModeSelector : MonoBehaviour
    {
        public GameObject[] only2D;
        public GameObject[] only3D;
        public Transform player2D;
        public Transform player3D;

        GameEngine engine;

        void Start()
        {
            engine = EngineBootstrap.Engine;
            if (engine == null)
            {
                Debug.LogError("ControllerModeSelector needs an EngineBootstrap in the scene.", this);
                return;
            }
            engine.ControllerModeChanged += Apply;
            Apply(engine.ControllerMode);
        }

        void OnDestroy()
        {
            if (engine != null) engine.ControllerModeChanged -= Apply;
        }

        void Apply(ControllerMode mode)
        {
            bool is3D = mode == ControllerMode.ThirdPerson3D;
            SetAll(only2D, !is3D);
            SetAll(only3D, is3D);

            var boot = EngineBootstrap.Instance;
            var p = is3D ? player3D : player2D;
            if (boot != null && p != null) boot.player = p;
        }

        static void SetAll(GameObject[] list, bool active)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
                if (list[i] != null) list[i].SetActive(active);
        }
    }

    /// <summary>
    /// Converts a Unity position to the engine's ground plane: (x, y) for the 2D controller, (x, z) for the 3D one.
    /// Interactables and the player must both go through this so distances agree.
    /// </summary>
    public static class GroundSpace
    {
        public static Vector2 Of(Vector3 p)
        {
            var e = EngineBootstrap.Engine;
            bool is3D = e != null && e.ControllerMode == ControllerMode.ThirdPerson3D;
            return is3D ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        }
    }
}

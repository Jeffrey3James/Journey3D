using MapsUnity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Keeps the minimap hidden until the player has the map item. Sits next to MinimapHud.
    /// Once seen, a flag is set, so stashing or dropping the map later does not take the minimap away.
    /// Turn this component off to have the map from the start.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(MinimapHud))]
    public sealed class MinimapUnlock : MonoBehaviour
    {
        const string Flag = "has_world_map";

        [Tooltip("The item that unlocks the minimap.")]
        [SerializeField] string itemId = "world_map";

        MinimapHud hud;

        void Awake() { hud = GetComponent<MinimapHud>(); }

        void OnDisable() { if (hud != null) hud.Locked = false; }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) { hud.Locked = true; return; }

            // Read from the engine every time: a new game or a loaded save replaces it.
            if (!engine.Facts.HasFlag(Flag) && engine.Inventory.Bag.CountOf(itemId) > 0)
                engine.Facts.SetFlag(Flag);
            hud.Locked = !engine.Facts.HasFlag(Flag);
        }
    }
}

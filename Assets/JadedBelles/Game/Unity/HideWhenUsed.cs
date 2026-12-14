using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Hides this object's renderers once its interactable has been used (a map or sword that was picked up).
    /// Works with any InteractableAuthoring that has "once" ticked, and it also holds after a scene reload,
    /// because "Used" is the state the engine restores. Same idea as HarvestAuthoring, without the loot table.
    /// </summary>
    [RequireComponent(typeof(InteractableAuthoring))]
    public sealed class HideWhenUsed : MonoBehaviour
    {
        InteractableAuthoring authoring;
        Renderer[] renderers;
        bool hidden;

        void Awake()
        {
            authoring = GetComponent<InteractableAuthoring>();
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            var it = engine.Interactions.Get(authoring.id);
            if (it == null) return;

            bool used = it.Used;
            if (used == hidden) return;
            hidden = used;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = !used;
        }
    }
}

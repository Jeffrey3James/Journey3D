using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Optional. Put it on a scene object (an NPC, a gate sprite) and set Id to an interactable registered in the engine;
    /// the engine's interact point then follows this object, so moving NPCs work and you can place things in the editor.
    /// </summary>
    public sealed class InteractableMarker : MonoBehaviour
    {
        public string id;
        public bool followTransform = true;

        void LateUpdate()
        {
            var e = EngineBootstrap.Engine;
            if (e == null || !followTransform) return;
            var it = e.Interactions.Get(id);
            if (it != null) { var g = GroundSpace.Of(transform.position); it.SetPosition(g.x, g.y); }
        }

        void OnDrawGizmosSelected()
        {
            var e = EngineBootstrap.Engine;
            var it = e != null ? e.Interactions.Get(id) : null;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, it != null ? it.Range : 1.7f);
        }
    }
}

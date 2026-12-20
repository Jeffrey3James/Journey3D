using System.Collections.Generic;
using UnityEngine;

namespace Journey3D.Towns
{
    /// <summary>
    /// Root of a town prefab. Drop the prefab in a scene and use this to find the town's gates, quest anchors and buildings.
    /// Everything is collected from the children, so you can move, delete or add gates/anchors by hand.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownRoot : MonoBehaviour
    {
        [Tooltip("Display name of the town.")]
        public string townName = "Town";
        [TextArea] public string description = "";
        [Tooltip("Rough footprint (width, depth) in metres, centred on this object. Used for gizmos and minimap setup.")]
        public Vector2 size = new Vector2(60f, 60f);

        public TownGate[] Gates { get { return GetComponentsInChildren<TownGate>(true); } }
        public TownAnchor[] Anchors { get { return GetComponentsInChildren<TownAnchor>(true); } }
        public TownBuilding[] Buildings { get { return GetComponentsInChildren<TownBuilding>(true); } }

        public TownGate GetGate(string gateId)
        {
            foreach (var g in Gates) if (g.gateId == gateId) return g;
            return null;
        }

        public TownAnchor GetAnchor(string anchorId)
        {
            foreach (var a in Anchors) if (a.anchorId == anchorId) return a;
            return null;
        }

        public List<TownAnchor> GetAnchors(TownAnchorRole role)
        {
            var list = new List<TownAnchor>();
            foreach (var a in Anchors) if (a.role == role) list.Add(a);
            return list;
        }

        /// <summary>Where the player should appear when arriving through the named gate (falls back to the first gate).</summary>
        public Transform GetArrivalPoint(string gateId)
        {
            var g = GetGate(gateId);
            if (g == null) { var all = Gates; if (all.Length > 0) g = all[0]; }
            return g == null ? transform : g.arrivalPoint != null ? g.arrivalPoint : g.transform;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 1f, 0f), new Vector3(size.x, 2f, size.y));
        }
    }
}

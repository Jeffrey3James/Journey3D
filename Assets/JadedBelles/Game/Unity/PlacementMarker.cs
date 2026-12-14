using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A labelled spot in the scene: where an animal spawns, a zone's outline, a building. It does nothing at runtime;
    /// it exists so you can see and move the layout. Your spawners and zones read its transform.
    /// </summary>
    public sealed class PlacementMarker : MonoBehaviour
    {
        public string id;
        public string kind;
        [Tooltip("Rectangle outline (zones). Leave at 0,0 for none.")]
        public Vector2 size;
        [Tooltip("Circle outline (trigger zones). Leave at 0 for none.")]
        public float radius;
        public Color gizmoColor = new Color(0.3f, 0.9f, 1f, 0.9f);

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;
            if (radius > 0f) Gizmos.DrawWireSphere(transform.position, radius);
            if (size.sqrMagnitude > 0f) Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.2f, id);
        }
#endif
    }
}

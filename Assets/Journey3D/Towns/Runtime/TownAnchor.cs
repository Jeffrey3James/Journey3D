using UnityEngine;

namespace Journey3D.Towns
{
    public enum TownAnchorRole
    {
        Generic, Plaza, Mayor, Elder, Inn, Market, Smith, Church, Guard, Barracks,
        Home, Farm, Storage, Camp, Mine, Ruin, Shrine, Keep, QuestGiver, QuestTarget, Spawn
    }

    /// <summary>
    /// An empty marker the town builder drops at every spot a quest might care about (the mayor's door, the inn, the market square...).
    /// Put an NPC, an InteractableMarker, a spawner or a quest objective on it, or read its position from code.
    /// anchorId is unique within the town and stable, so a quest can refer to it by name.
    /// </summary>
    public sealed class TownAnchor : MonoBehaviour
    {
        public string anchorId = "Anchor";
        public TownAnchorRole role = TownAnchorRole.Generic;
        [TextArea] public string note = "";

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.9f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.35f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.5f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.0f, role + ": " + anchorId);
#endif
        }
    }
}

using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A respawn location. Put it in a zone scene: once the player comes within Radius, dying brings them back here.
    /// No collider needed. The blue arrow is the way the player faces on respawn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Checkpoint : MonoBehaviour
    {
        [Tooltip("How close the player has to get to claim this checkpoint.")]
        public float radius = 4f;
        [Tooltip("Where the player reappears. Empty = this object's position.")]
        public Transform respawnAt;

        bool inside;

        Transform Spot { get { return respawnAt != null ? respawnAt : transform; } }

        void Update()
        {
            var player = PlayerCombat3D.Instance;
            if (player == null || player.IsDead) return;
            bool now = (player.transform.position - transform.position).sqrMagnitude <= radius * radius;
            if (now && !inside)
            {
                player.ReachCheckpoint(Grounded(Spot.position, player.transform), Spot.eulerAngles.y);
                var engine = EngineBootstrap.Engine;
                if (engine != null) engine.ShowToast("Checkpoint reached.");
            }
            inside = now;
        }

        // Drops the spot onto the floor below, so a marker placed a little high does not drop the player.
        static Vector3 Grounded(Vector3 from, Transform player)
        {
            var hits = Physics.RaycastAll(from + Vector3.up, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            var spot = from;
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(player) || hit.distance >= best) continue;
                best = hit.distance;
                spot = hit.point + Vector3.up * 0.1f;
            }
            return spot;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawRay(Spot.position + Vector3.up, Spot.forward * 1.5f);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("GameObject/Journey3D/Checkpoint", false, 10)]
        static void Create(UnityEditor.MenuCommand command)
        {
            var go = new GameObject("Checkpoint");
            go.AddComponent<Checkpoint>();
            UnityEditor.GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            var view = UnityEditor.SceneView.lastActiveSceneView;
            if (command.context == null && view != null) go.transform.position = view.pivot;
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Create Checkpoint");
            UnityEditor.Selection.activeGameObject = go;
        }
#endif
    }
}

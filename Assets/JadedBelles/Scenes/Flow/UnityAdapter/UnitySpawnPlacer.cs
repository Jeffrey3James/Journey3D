using UnityEngine;

namespace SceneSystem.Unity
{
    /// <summary>Teleports the persistent player object to the SpawnPoint with the requested id.</summary>
    public sealed class UnitySpawnPlacer : MonoBehaviour, ISpawnPlacer
    {
        [SerializeField] Transform player;

        public void Place(SpawnId id)
        {
            foreach (var sp in SpawnPoint.All)
            {
                if (sp.id != id) continue;

                // CharacterController fights direct position changes unless disabled first.
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.position = sp.transform.position;
                if (cc != null) cc.enabled = true;
                Physics.SyncTransforms();
                return;
            }
            Debug.LogError($"[SceneSystem] No SpawnPoint with id {id} found in the loaded scene.");
        }
    }
}

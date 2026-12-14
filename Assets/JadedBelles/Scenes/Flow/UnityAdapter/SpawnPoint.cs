using System.Collections.Generic;
using UnityEngine;

namespace SceneSystem.Unity
{
    /// <summary>
    /// Empty GameObject marking a named arrival point. Place it slightly INSIDE the zone,
    /// away from any exit trigger, so the player doesn't arrive standing in a trigger.
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        public static readonly List<SpawnPoint> All = new List<SpawnPoint>();

        public SpawnId id = SpawnId.Default;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}

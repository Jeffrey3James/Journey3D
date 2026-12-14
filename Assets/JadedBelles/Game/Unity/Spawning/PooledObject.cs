using Game.Spawning;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Put this on anything that lives in a pool and needs to reset itself between lives (an enemy, a pickup, a crate).
    /// OnSpawned runs every time the object is put into the world, including the first. OnDespawned runs just before
    /// it is parked. Awake and Start still run only once per object, so anything that must happen per life goes here.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawned(SpawnRequest request);
        void OnDespawned();
    }

    /// <summary>
    /// Added automatically to every pooled GameObject. Holds what the pool needs to know about it, and gives it one
    /// call to leave the world: PooledObject.ReleaseOrDestroy(gameObject).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        public SpawnKind Kind { get; internal set; }
        /// <summary>True while it is out in the world, false while it is parked in the pool.</summary>
        public bool IsSpawned { get; internal set; }

        internal IPoolable[] Poolables;
        internal Vector3 BasePosition;     // the prefab's own position: its height (3D) or depth (2D) is kept
        internal Quaternion BaseRotation;
        internal Vector3 BaseScale;
        Rigidbody2D rb2;
        Rigidbody rb3;
        TrailRenderer[] trails;
        CharacterController cc;

        internal void Cache()
        {
            Poolables = GetComponentsInChildren<IPoolable>(true);
            rb2 = GetComponent<Rigidbody2D>();
            rb3 = GetComponent<Rigidbody>();
            trails = GetComponentsInChildren<TrailRenderer>(true);
            cc = GetComponent<CharacterController>();
        }

        /// <summary>Wipes trails so a reused object doesn't streak from where it was last seen. Call it after you move a pooled object yourself.</summary>
        public void ClearTrails()
        {
            if (trails == null) return;
            for (int i = 0; i < trails.Length; i++) trails[i].Clear();
        }

        /// <summary>Moves the object and kills any speed left over from its last life.</summary>
        internal void Place(Vector3 position, Quaternion rotation)
        {
            // A CharacterController pulls the object back to where it last stood unless it is off while being moved.
            bool ccWasOn = cc != null && cc.enabled;
            if (ccWasOn) cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (ccWasOn) cc.enabled = true;
            transform.localScale = BaseScale;

            if (rb2 != null)
            {
                rb2.position = new Vector2(position.x, position.y);
                rb2.rotation = rotation.eulerAngles.z;
#if UNITY_6000_0_OR_NEWER
                rb2.linearVelocity = Vector2.zero;
#else
                rb2.velocity = Vector2.zero;
#endif
                rb2.angularVelocity = 0f;
            }
            if (rb3 != null && !rb3.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                rb3.linearVelocity = Vector3.zero;
#else
                rb3.velocity = Vector3.zero;
#endif
                rb3.angularVelocity = Vector3.zero;
            }
            ClearTrails();
        }

        /// <summary>Back to the pool. False if it isn't pooled or already went back.</summary>
        public bool Release(DespawnReason reason = DespawnReason.Died)
        {
            return SpawnWorld.Despawn(gameObject, reason);
        }

        /// <summary>
        /// The one call for "this thing is finished". Pooled things go back to the pool; anything else (an enemy placed
        /// by hand in the scene) is destroyed as before. Safe to call from a death event.
        /// </summary>
        public static void ReleaseOrDestroy(GameObject go, DespawnReason reason = DespawnReason.Died)
        {
            if (go == null) return;
            var po = go.GetComponent<PooledObject>();
            if (po != null && po.IsSpawned && SpawnWorld.Despawn(go, reason)) return;
            Destroy(go);
        }
    }
}

using UnityEngine;

namespace StroTheGoat.Distraction
{
    /// <summary>A carryable item that can also be thrown. Noise on the throw, and again when it hits an obstacle.</summary>
    public class ThrowableItem : HoldableItem, IThrowable
    {
        [Tooltip("Layers that make a noise when this item hits them.")]
        [SerializeField] LayerMask obstacleMask;

        public void Throw(Vector3 direction, float force)
        {
            Release();
            body.useGravity = true;
            body.AddForce(direction.normalized * force, ForceMode.Impulse);
            DistractionSounds.Emit(transform.position, data);
        }

        void OnCollisionEnter(Collision collision)
        {
            if ((obstacleMask.value & (1 << collision.gameObject.layer)) == 0) return;
            DistractionSounds.Emit(transform.position, data);
        }
    }
}

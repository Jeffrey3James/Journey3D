using UnityEngine;

namespace StroTheGoat.Distraction
{
    /// <summary>Something you can carry and drop. Dropping it makes the noise in its DistractionData.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class HoldableItem : MonoBehaviour, IHoldable
    {
        [SerializeField] protected DistractionData data;

        protected Rigidbody body;
        protected Collider hitbox;

        public bool IsHeld { get; private set; }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            hitbox = GetComponent<Collider>();
        }

        public void Pickup(Transform hand)
        {
            IsHeld = true;
            body.isKinematic = true;
            hitbox.enabled = false;

            transform.SetParent(hand);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop()
        {
            Release();
            DistractionSounds.Emit(transform.position, data);
        }

        /// <summary>Lets go of the item: unparent it and turn physics back on.</summary>
        protected void Release()
        {
            IsHeld = false;
            transform.SetParent(null);
            body.isKinematic = false;
            hitbox.enabled = true;
        }
    }
}

using UnityEngine;

namespace StroTheGoat.Distraction
{
    public interface IHoldable
    {
        void Pickup(Transform hand);
        void Drop();
    }

    public interface IThrowable : IHoldable
    {
        void Throw(Vector3 direction, float force);
    }
}

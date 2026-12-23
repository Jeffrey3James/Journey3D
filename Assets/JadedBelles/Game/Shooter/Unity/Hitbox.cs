using UnityEngine;

namespace GameUnity.Shooter
{
    /// <summary>
    /// A part of a target that takes more (or less) damage from shots: a head, a weak point, armour. Put it with a trigger
    /// collider on a child of anything a weapon can hit. Melee ignores triggers, so it changes nothing there.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hitbox : MonoBehaviour
    {
        public float multiplier = 2f;

        void Reset() { GetComponent<Collider>().isTrigger = true; }

        /// <summary>Adds a head sphere at the top of the target's CharacterController (or at a standing height without one).</summary>
        public static Hitbox AddHead(GameObject target, float multiplier = 2f)
        {
            var cc = target.GetComponent<CharacterController>();
            float top = cc != null ? cc.center.y + cc.height * 0.5f : 1.8f;
            float radius = cc != null ? Mathf.Clamp(cc.radius * 0.6f, 0.1f, 0.3f) : 0.2f;
            if (target.transform.childCount == 0)
                Debug.LogWarning("Hitbox: '" + target.name + "' has no visual child, so CombatPuppet may animate the hitbox. Put its mesh on a child.", target);

            var go = new GameObject("HeadHitbox");
            go.transform.SetParent(target.transform, false);
            go.transform.localPosition = new Vector3(0f, top - radius * 0.5f, 0f);
            var sphere = go.AddComponent<SphereCollider>();
            sphere.radius = radius;
            sphere.isTrigger = true;
            var box = go.AddComponent<Hitbox>();
            box.multiplier = multiplier;
            return box;
        }
    }
}

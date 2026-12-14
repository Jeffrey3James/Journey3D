using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Shows the weapon the player is holding. It listens to the weapon controller: equip a weapon from the bag and its model
    /// appears at the attachment point; take it off and the model goes away. PlayerCombat3D adds it by itself.
    ///
    /// The attachment point ("hand"):
    ///   - With a real model, drag the hand bone (or an empty child of it) into Hand.
    ///   - With none, a "WeaponSocket" object is created under the player's model, to the right and a little in front, so
    ///     it swings with the CombatPuppet motion. Move or rotate that object in the scene to taste (it keeps your changes).
    ///
    /// The model, per weapon:
    ///   - Add an entry to Visuals: the weapon's id (from your WeaponDatabase, e.g. 1 for Abraham's Blade) and its prefab.
    ///     Position / rotation / scale on the entry fine-tune how the prefab sits in the hand. Colliders on it are switched off.
    ///   - A weapon with no entry gets a simple placeholder shaped by its type (sword, axe, spear, staff...), when Placeholder is on,
    ///     so you can see something right away.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponSocket : MonoBehaviour
    {
        [System.Serializable]
        public class Visual
        {
            [Tooltip("The weapon's id in the WeaponDatabase.")]
            public int weaponId;
            public GameObject prefab;
            [Tooltip("How the prefab sits in the hand. Its up axis should point along the blade or shaft.")]
            public Vector3 localPosition;
            public Vector3 localEuler;
            public Vector3 localScale = Vector3.one;
        }

        [Header("Where it is held")]
        [Tooltip("The attachment point: a hand bone, or an empty object in the hand. Empty = one is created under the model.")]
        public Transform hand;
        [Tooltip("Used only when Hand is empty: where the created attachment point goes, in the model's space (x right, y up, z forward).")]
        public Vector3 defaultPosition = new Vector3(0.45f, 0.9f, 0.3f);
        [Tooltip("Used only when Hand is empty: tilts the weapon forward from straight up.")]
        public Vector3 defaultEuler = new Vector3(35f, 0f, 0f);

        [Header("What is shown")]
        public List<Visual> visuals = new List<Visual>();
        [Tooltip("A weapon with no entry above gets a simple shape for its type.")]
        public bool placeholder = true;

        WeaponController controller;
        GameObject shown;

        /// <summary>Called by the player's combat component. modelRoot is where the attachment point is created if Hand is empty.</summary>
        public void Bind(WeaponController weapon, Transform modelRoot)
        {
            if (controller != null) controller.WeaponChanged -= OnChanged;

            if (hand == null)
            {
                var parent = modelRoot != null ? modelRoot : transform;
                var existing = parent.Find("WeaponSocket");
                if (existing != null) hand = existing;
                else
                {
                    var go = new GameObject("WeaponSocket");
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = defaultPosition;
                    go.transform.localRotation = Quaternion.Euler(defaultEuler);
                    hand = go.transform;
                }
            }

            controller = weapon;
            controller.WeaponChanged += OnChanged;
            Show(controller.Weapon);
        }

        void OnDestroy()
        {
            if (controller != null) controller.WeaponChanged -= OnChanged;
        }

        void OnChanged(WeaponInstance oldWeapon, WeaponInstance newWeapon) { Show(newWeapon); }

        void Show(WeaponInstance weapon)
        {
            if (shown != null) Destroy(shown);
            shown = null;
            if (weapon == null || hand == null) return;

            var entry = Find(weapon.Data.Id);
            if (entry != null && entry.prefab != null)
            {
                shown = Instantiate(entry.prefab, hand);
                shown.transform.localPosition = entry.localPosition;
                shown.transform.localRotation = Quaternion.Euler(entry.localEuler);
                shown.transform.localScale = entry.localScale;
                foreach (var c in shown.GetComponentsInChildren<Collider>()) c.enabled = false;   // a held weapon must not push or block anything
            }
            else if (placeholder)
            {
                shown = BuildPlaceholder(weapon.Data.Type);
                shown.transform.SetParent(hand, false);
            }
        }

        Visual Find(int weaponId)
        {
            for (int i = 0; i < visuals.Count; i++)
                if (visuals[i] != null && visuals[i].weaponId == weaponId) return visuals[i];
            return null;
        }

        // ------------------------------------------------------------------ placeholder shapes (the up axis runs along the weapon)

        static GameObject BuildPlaceholder(WeaponType type)
        {
            var root = new GameObject("WeaponPlaceholder");
            var steel = new Color(0.78f, 0.8f, 0.85f);
            var wood = new Color(0.45f, 0.3f, 0.16f);
            var gold = new Color(0.85f, 0.7f, 0.25f);

            switch (type)
            {
                case WeaponType.Dagger:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.05f, 0.14f, 0.05f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(0.06f, 0.42f, 0.02f), steel);
                    break;
                case WeaponType.Axe:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.05f, 0.9f, 0.05f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.78f, 0.14f), new Vector3(0.04f, 0.3f, 0.28f), steel);
                    break;
                case WeaponType.Spear:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(0.04f, 1.6f, 0.04f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(0.07f, 0.22f, 0.02f), steel);
                    break;
                case WeaponType.Hammer:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.05f, 0.9f, 0.05f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(0.3f, 0.2f, 0.2f), steel);
                    break;
                case WeaponType.Staff:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), new Vector3(0.05f, 1.7f, 0.05f), wood);
                    Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.55f, 0f), new Vector3(0.18f, 0.18f, 0.18f), gold);
                    break;
                case WeaponType.Wand:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.03f, 0.45f, 0.03f), wood);
                    Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.43f, 0f), new Vector3(0.09f, 0.09f, 0.09f), gold);
                    break;
                case WeaponType.Bow:
                case WeaponType.Crossbow:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.04f, 1.0f, 0.06f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0.05f), new Vector3(0.01f, 0.95f, 0.01f), steel);   // the string
                    break;
                default:   // Sword
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.07f, 0f), new Vector3(0.05f, 0.16f, 0.05f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.17f, 0f), new Vector3(0.26f, 0.04f, 0.06f), gold);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(0.07f, 0.82f, 0.02f), steel);
                    break;
            }
            return root;
        }

        static void Part(GameObject root, PrimitiveType shape, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(shape);
            Destroy(go.GetComponent<Collider>());   // never a collider on a held weapon
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            var r = go.GetComponent<Renderer>();
            var m = r.sharedMaterial;
            string prop = m != null && m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            var block = new MaterialPropertyBlock();
            block.SetColor(prop, color);
            r.SetPropertyBlock(block);
        }
    }
}

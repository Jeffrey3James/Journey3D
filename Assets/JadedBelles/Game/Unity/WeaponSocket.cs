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
    ///   - Drag a hand bone (or an empty child of it) into Hand to choose it yourself.
    ///   - Left empty, it looks for the right-hand bone of the player's model (Hand Bone Name, "Hand_R" on the Synty rigs, or the
    ///     Humanoid right hand) and creates a "WeaponSocket" child on it. The grip is worked out from the finger and thumb bones, so
    ///     the blade comes out of the top of the fist and follows every animation. Tune it with Grip Offset / Grip Euler.
    ///   - With no hand bone to be found (a greybox model), a "WeaponSocket" object is created under the model, to the right and a
    ///     little in front, so it swings with the CombatPuppet motion. Move or rotate that object to taste (it keeps your changes).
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

        const string SocketName = "WeaponSocket";

        [Header("Where it is held")]
        [Tooltip("The attachment point: a hand bone, or an empty object in the hand. Empty = the model's right-hand bone is used (see Hand Bone Name), or one is created under the model if there is none.")]
        public Transform hand;
        [Tooltip("Used only when Hand is empty: the name of the bone that holds the weapon, searched under the model. Synty rigs call it Hand_R. If no bone has this name, the model's Humanoid right hand is used.")]
        public string handBoneName = "Hand_R";
        [Tooltip("Used only when the hand bone is found: slides the weapon in its own space, in metres (x across the blade, y along it, z through it). Zero puts the weapon's origin in the middle of the fist, which is where Synty weapon props have their pivot.")]
        public Vector3 gripOffset = Vector3.zero;
        [Tooltip("Used only when the hand bone is found: extra rotation in degrees on top of the worked-out grip, to tune how the blade sits in the fist.")]
        public Vector3 gripEuler = Vector3.zero;
        [Tooltip("Used only when no hand bone is found: where the created attachment point goes, in the model's space (x right, y up, z forward).")]
        public Vector3 defaultPosition = new Vector3(0.45f, 0.9f, 0.3f);
        [Tooltip("Used only when no hand bone is found: tilts the weapon forward from straight up.")]
        public Vector3 defaultEuler = new Vector3(35f, 0f, 0f);

        [Header("What is shown")]
        public List<Visual> visuals = new List<Visual>();
        [Tooltip("A weapon with no entry above gets a simple shape for its type.")]
        public bool placeholder = true;

        WeaponController controller;
        GameObject shown;
        bool fallbackSocket;   // true when there was no hand bone and the attachment point is the greybox one under the model

        // The socket this component made on the hand bone, and the grip it worked out, so Grip Offset / Grip Euler can be re-applied.
        Transform ownedSocket;
        Quaternion baseGrip = Quaternion.identity;
        Vector3 baseFist, basePalm;
        float baseToLocal = 1f;

        /// <summary>
        /// Called by the player's combat component. modelRoot is searched for the hand bone if Hand is empty, and is where the
        /// fallback attachment point is created if there is no hand bone.
        /// </summary>
        public void Bind(WeaponController weapon, Transform modelRoot)
        {
            if (controller != null) controller.WeaponChanged -= OnChanged;

            if (hand == null)
            {
                var parent = modelRoot != null ? modelRoot : transform;
                hand = CreateHandSocket(parent);
                fallbackSocket = hand == null;
                if (fallbackSocket) hand = CreateFallbackSocket(parent);
            }

            controller = weapon;
            controller.WeaponChanged += OnChanged;
            Show(controller.Weapon);
        }

        // ------------------------------------------------------------------ the attachment point

        /// <summary>The greybox fallback: an object under the model, to the right and a little in front.</summary>
        Transform CreateFallbackSocket(Transform parent)
        {
            var existing = parent.Find(SocketName);
            if (existing != null) return existing;

            var go = new GameObject(SocketName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = defaultPosition;
            go.transform.localRotation = Quaternion.Euler(defaultEuler);
            return go.transform;
        }

        /// <summary>
        /// A "WeaponSocket" on the model's hand bone, so the weapon follows every animation. Null if there is no hand bone, or if the
        /// bone has no thumb and fingers to read a grip from (the caller then uses the fallback).
        /// </summary>
        Transform CreateHandSocket(Transform modelRoot)
        {
            var bone = FindHandBone(modelRoot);
            if (bone == null) return null;

            var existing = bone.Find(SocketName);
            if (existing != null) return existing;   // one placed by hand keeps its own position and rotation

            Quaternion grip;
            Vector3 fist;
            Vector3 palmNormal;
            if (!TryReadGrip(bone, out grip, out fist, out palmNormal))
            {
                Debug.LogWarning("WeaponSocket: found the hand bone '" + bone.name + "' but not its thumb and finger bones, so the weapon is held at the model instead. Drag the hand into the Hand field to place it yourself.", this);
                return null;
            }

            // The rig's scale may not be 1 (a rig imported in centimetres, say). Counter it so the weapon is its normal size, and
            // turn the metre values below into the bone's own units.
            var s = bone.lossyScale;
            float scale = Mathf.Max(0.0001f, (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f);
            float toLocal = 1f / scale;

            var go = new GameObject(SocketName);
            go.transform.SetParent(bone, false);
            go.transform.localScale = Vector3.one * toLocal;

            ownedSocket = go.transform;
            baseGrip = grip;
            baseFist = fist;
            basePalm = palmNormal;
            baseToLocal = toLocal;
            ApplyGrip();
            return go.transform;
        }

        /// <summary>Puts the socket at the worked-out grip plus Grip Offset / Grip Euler. Only for a socket this component created.</summary>
        void ApplyGrip()
        {
            if (ownedSocket == null) return;
            ownedSocket.localRotation = baseGrip * Quaternion.Euler(gripEuler);
            // The fist: most of the way to the knuckles, nudged to the palm side. gripOffset then slides along the weapon's own axes.
            ownedSocket.localPosition = baseFist * 0.85f + basePalm * (0.015f * baseToLocal) + baseGrip * (gripOffset * baseToLocal);
        }

        // Editing Grip Offset / Grip Euler in the Inspector, including in Play mode, moves the weapon straight away.
        void OnValidate() { ApplyGrip(); }

        Transform FindHandBone(Transform modelRoot)
        {
            if (!string.IsNullOrEmpty(handBoneName))
            {
                var named = FindDeep(modelRoot, handBoneName);
                if (named != null) return named;
            }

            var animator = modelRoot.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman) return animator.GetBoneTransform(HumanBodyBones.RightHand);
            return null;
        }

        static Transform FindDeep(Transform root, string boneName)
        {
            if (string.Equals(root.name, boneName, System.StringComparison.OrdinalIgnoreCase)) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, boneName);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Works out how a weapon sits in this hand from where the thumb and fingers start, in the hand bone's own space. That does not
        /// depend on which way a given exporter pointed the bone's axes, or on the pose the model is in right now.
        ///
        /// The grip is the usual one with the thumb on top: the blade comes out of the top of the fist, on the thumb's side. The weapon's
        /// up axis (y) runs along the blade, its x axis along the fingers (the cutting edge, with the crossguard that way too) and its
        /// z axis out of the palm (through the flat of the blade).
        /// </summary>
        bool TryReadGrip(Transform bone, out Quaternion grip, out Vector3 fist, out Vector3 palmNormal)
        {
            grip = Quaternion.identity;
            fist = Vector3.zero;
            palmNormal = Vector3.up;

            Vector3 knuckles = Vector3.zero;
            Vector3 thumb = Vector3.zero;
            int fingers = 0;
            bool hasThumb = false;

            foreach (Transform child in bone)
            {
                string lower = child.name.ToLowerInvariant();
                if (lower.Contains("thumb")) { thumb = child.localPosition; hasThumb = true; }
                else if (lower.Contains("finger")) { knuckles += child.localPosition; fingers++; }
            }
            if (!hasThumb || fingers == 0) return false;

            knuckles /= fingers;
            if (knuckles.sqrMagnitude < 1e-10f) return false;
            Vector3 along = knuckles.normalized;                          // wrist -> fingers

            Vector3 up = thumb - along * Vector3.Dot(thumb, along);       // the thumb's side, square to the fingers
            if (up.sqrMagnitude < 1e-10f) return false;
            up.Normalize();

            // Out of the palm: fingers x thumb on a right hand, thumb x fingers on a left one.
            bool left = IsLeft(bone.name);
            palmNormal = left ? Vector3.Cross(up, along) : Vector3.Cross(along, up);

            grip = Quaternion.LookRotation(palmNormal, up);
            fist = knuckles;
            return true;
        }

        static bool IsLeft(string boneName)
        {
            return boneName.EndsWith("_L", System.StringComparison.OrdinalIgnoreCase)
                || boneName.IndexOf("left", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void OnDestroy()
        {
            if (controller != null) controller.WeaponChanged -= OnChanged;
        }

        void OnChanged(WeaponInstance oldWeapon, WeaponInstance newWeapon) { Show(newWeapon); }

        /// <summary>Shows another weapon in the hand (or nothing) without equipping it: the side blade while a boomerang is out.</summary>
        public void ShowInstead(WeaponInstance weapon) { Show(weapon); }

        void Show(WeaponInstance weapon)
        {
            if (shown != null) Destroy(shown);
            shown = null;
            if (weapon == null || hand == null) return;

            // This component's own Visuals win; then the shared catalog (Assets/Resources/WeaponVisuals.asset).
            var entry = Find(weapon.Data.Id);
            GameObject model = null;
            Material material = null;
            Vector3 pos = Vector3.zero, euler = Vector3.zero, scale = Vector3.one;
            if (entry != null && entry.prefab != null)
            {
                model = entry.prefab; pos = entry.localPosition; euler = entry.localEuler; scale = entry.localScale;
            }
            else
            {
                var fromCatalog = WeaponVisualCatalog.Find(weapon.Data.Id);
                if (fromCatalog != null && fromCatalog.prefab != null)
                {
                    model = fromCatalog.prefab; material = fromCatalog.material;
                    pos = fromCatalog.localPosition; euler = fromCatalog.localEuler; scale = fromCatalog.localScale;
                }
            }

            if (model != null)
            {
                shown = Instantiate(model, hand);
                shown.transform.localPosition = pos;
                shown.transform.localRotation = Quaternion.Euler(euler);
                shown.transform.localScale = scale;
                foreach (var c in shown.GetComponentsInChildren<Collider>()) c.enabled = false;   // a held weapon must not push or block anything
                if (material != null)
                    foreach (var r in shown.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) mats[i] = material;
                        r.sharedMaterials = mats;
                    }
            }
            else if (placeholder)
            {
                shown = BuildPlaceholder(weapon.Data.Type);
                shown.transform.SetParent(hand, false);
                // In a hand, slide the placeholder so its handle (not its end) is what sits in the fist.
                if (!fallbackSocket) shown.transform.localPosition = new Vector3(0f, -PlaceholderGripHeight(weapon.Data.Type), 0f);
            }
        }

        Visual Find(int weaponId)
        {
            for (int i = 0; i < visuals.Count; i++)
                if (visuals[i] != null && visuals[i].weaponId == weaponId) return visuals[i];
            return null;
        }

        // ------------------------------------------------------------------ placeholder shapes (the up axis runs along the weapon)

        /// <summary>How far up the placeholder the hand should hold it: the middle of its handle or shaft.</summary>
        static float PlaceholderGripHeight(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Dagger: return 0.06f;
                case WeaponType.Axe:
                case WeaponType.Hammer: return 0.3f;
                case WeaponType.Spear: return 0.45f;
                case WeaponType.Staff: return 0.55f;
                case WeaponType.Wand: return 0.1f;
                case WeaponType.Bow:
                case WeaponType.Crossbow: return 0.4f;
                case WeaponType.Boomerang: return 0.05f;
                case WeaponType.Gun: return 0.04f;
                default: return 0.07f;   // Sword
            }
        }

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
                case WeaponType.Boomerang:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.09f, 0.45f, 0.03f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0.18f, 0.42f, 0f), new Vector3(0.4f, 0.09f, 0.03f), wood);
                    break;
                case WeaponType.Gun:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.05f, 0.14f, 0.07f), wood);
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.08f), new Vector3(0.06f, 0.08f, 0.26f), steel);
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

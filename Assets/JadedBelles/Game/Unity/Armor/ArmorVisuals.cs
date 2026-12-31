using System.Collections.Generic;
using InventorySystem;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Shows what the player is wearing. Put it on the Player. It listens to Equipment.Changed and swaps skinned meshes
    /// onto the skeleton already in the scene, so the Animator, weapon sockets and prefab are never replaced.
    ///
    /// Synty POLYGON characters are ONE mesh for the whole body, so only one "body" shows at a time: the first worn item
    /// that has one, in the order Chest, Legs, Feet, Hands, Head. "Parts" (helmets, capes) stack from every slot.
    /// </summary>
    public sealed class ArmorVisuals : MonoBehaviour
    {
        static readonly ArmorSlot[] Order = { ArmorSlot.Chest, ArmorSlot.Legs, ArmorSlot.Feet, ArmorSlot.Hands, ArmorSlot.Head };

        public ArmorVisualCatalog catalog;
        [Tooltip("The character model holding the Hips bone. Empty = found under this object.")]
        public Transform model;

        readonly List<SkinnedMeshRenderer> baseBody = new List<SkinnedMeshRenderer>();
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly Dictionary<string, Transform> bonesByPath = new Dictionary<string, Transform>();
        readonly Dictionary<string, Transform> bonesByName = new Dictionary<string, Transform>();
        Transform hips, headBone;
        Equipment equipment;
        bool ready;

        // The character the player built: worn whenever no armor replaces the body.
        GameObject lookBody, lookHair;
        Material lookMaterial;
        readonly ArmorVisualCatalog.Part hairPart = new ArmorVisualCatalog.Part();
        readonly List<MeshRenderer> headMeshes = new List<MeshRenderer>();
        string[] shown = new string[0];
        Vector3 baseScale;

        public void SetLook(GameObject body, Material material, GameObject hair, Vector3 hairPosition, Vector3 hairRotation, float height)
        {
            if (!Init()) return;
            lookBody = body;
            lookMaterial = material;
            lookHair = hair;
            hairPart.position = hairPosition;
            hairPart.rotation = hairRotation;
            model.localScale = baseScale * height;
            foreach (var r in headMeshes) if (r != null) r.enabled = false;   // the old model's hair and hat
            Show(shown);
        }

        void Start()
        {
            if (!Init()) return;
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;   // no engine in this scene: the base body stays, Show() still works
            equipment = engine.Inventory.Equipment;
            equipment.Changed += OnChanged;
            Refresh();   // anything already worn (loaded save, scene change)
        }

        void OnDestroy()
        {
            if (equipment != null) equipment.Changed -= OnChanged;
        }

        void OnChanged(ArmorSlot slot, string before, string after)
        {
            if (slot != ArmorSlot.MainHand) Refresh();   // weapons are WeaponSocket's job
        }

        public void Refresh()
        {
            if (equipment == null) return;
            var worn = new List<string>();
            foreach (var slot in Order)
            {
                string id = equipment.Get(slot);
                if (id != null) worn.Add(id);
            }
            Show(worn.ToArray());
        }

        /// <summary>Dresses the model in these items (first body wins). Does not touch the inventory, so it also works as a preview.</summary>
        public void Show(params string[] itemIds)
        {
            if (!Init()) return;
            Clear();
            shown = itemIds;

            bool hasBody = false;
            foreach (var id in itemIds)
            {
                var entry = catalog == null ? null : catalog.Find(id);
                if (entry == null) continue;   // an item with no look is fine
                if (!hasBody && entry.body != null) hasBody = WearBody(entry.body);
                foreach (var part in entry.parts) Attach(part);
            }
            if (!hasBody && lookBody != null) hasBody = WearBody(lookBody, lookMaterial);
            if (lookHair != null) { hairPart.prefab = lookHair; Attach(hairPart); }
            foreach (var r in baseBody) r.enabled = !hasBody;
        }

        bool Init()
        {
            if (ready) return true;
            if (model == null)
            {
                var animator = GetComponentInChildren<Animator>();
                var found = FindDeep(transform, "Hips");
                if (found != null) model = found.parent != null && found.parent.name == "Root" ? found.parent.parent : found.parent;
                else if (animator != null) model = animator.transform;
            }
            hips = model != null ? FindDeep(model, "Hips") : null;
            // Rigs that name bones differently (Synty Sidekick) are found through the humanoid avatar.
            var rig = model != null ? model.GetComponentInChildren<Animator>() : null;
            if (rig == null && model != null) rig = model.GetComponentInParent<Animator>();
            bool human = rig != null && rig.isHuman;
            if (hips == null && human) hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null)
            {
                Debug.LogError("[Armor] No 'Hips' bone found. Assign the character model on ArmorVisuals.", this);
                return false;
            }

            baseScale = model.localScale;
            headBone = FindDeep(hips, "Head");
            if (headBone == null && human) headBone = rig.GetBoneTransform(HumanBodyBones.Head);
            if (headBone != null) headMeshes.AddRange(headBone.GetComponentsInChildren<MeshRenderer>());

            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.enabled) baseBody.Add(r);

            foreach (var bone in hips.GetComponentsInChildren<Transform>(true))
            {
                bonesByPath[PathFromHips(bone)] = bone;
                if (!bonesByName.ContainsKey(bone.name)) bonesByName.Add(bone.name, bone);
            }
            ready = true;
            return true;
        }

        void Clear()
        {
            foreach (var go in spawned)
            {
                if (go == null) continue;
                go.SetActive(false);   // Destroy waits until end of frame
                Destroy(go);
            }
            spawned.Clear();
            foreach (var r in baseBody) r.enabled = true;
        }

        bool WearBody(GameObject source, Material material = null)
        {
            // Synty character prefabs hold every character and switch one on. Some also switch on hair or a veil, which
            // can come first in the hierarchy, so take the mesh named after the prefab, or else the biggest one.
            SkinnedMeshRenderer body = null;
            foreach (var renderer in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null || !IsOn(renderer.transform, source.transform)) continue;
                if (renderer.name == source.name) { body = renderer; break; }
                if (body == null || renderer.sharedMesh.vertexCount > body.sharedMesh.vertexCount) body = renderer;
            }
            if (body == null)
            {
                Debug.LogWarning("[Armor] '" + source.name + "' has no active SkinnedMeshRenderer.", source);
                return false;
            }
            // A mesh made for another skeleton would collapse onto the hips, so leave the base body on.
            var sourceBones = body.bones;
            int known = 0;
            foreach (var bone in sourceBones) if (bone != null && bonesByName.ContainsKey(bone.name)) known++;
            if (known * 2 < sourceBones.Length)
            {
                Debug.LogWarning("[Armor] '" + source.name + "' is built for a different skeleton than the player.", source);
                return false;
            }

            bool polygon = false;
            foreach (var bone in sourceBones) if (bone != null && bone.name == "Hips") polygon = true;
            if (polygon) Copy(body, material);
            else   // Sidekick characters are made of several parts: wear them all
                foreach (var part in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (part.sharedMesh != null && IsOn(part.transform, source.transform)) Copy(part, material);
            return true;
        }

        void Attach(ArmorVisualCatalog.Part part)
        {
            if (part == null || part.prefab == null) return;

            var skinned = part.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinned.Length > 0)
            {
                foreach (var r in skinned)
                    if (IsOn(r.transform, part.prefab.transform)) Copy(r);
                return;
            }

            Transform bone;
            if (!bonesByName.TryGetValue(part.bone, out bone) && part.bone == "Head") bone = headBone;
            if (bone == null)
            {
                Debug.LogWarning("[Armor] No bone named '" + part.bone + "' for " + part.prefab.name + ".", this);
                return;
            }
            var go = Instantiate(part.prefab, bone);
            go.transform.localPosition = part.position;
            go.transform.localRotation = Quaternion.Euler(part.rotation);
            go.transform.localScale = part.scale == Vector3.zero ? Vector3.one : part.scale;   // the Inspector can add entries with 0 scale
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;   // armor must not push the player
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            spawned.Add(go);
        }

        /// <summary>Makes a renderer on this model that draws the source mesh with the player's own bones.</summary>
        void Copy(SkinnedMeshRenderer source, Material material = null)
        {
            var go = new GameObject("Armor_" + source.name);
            go.layer = gameObject.layer;
            go.transform.SetParent(model, false);

            var copy = go.AddComponent<SkinnedMeshRenderer>();
            copy.sharedMesh = source.sharedMesh;
            var materials = source.sharedMaterials;
            if (material != null) for (int i = 0; i < materials.Length; i++) materials[i] = material;
            copy.sharedMaterials = materials;

            var sourceBones = source.bones;
            var bones = new Transform[sourceBones.Length];
            for (int i = 0; i < bones.Length; i++) bones[i] = Match(sourceBones[i]);
            copy.bones = bones;
            copy.rootBone = Match(source.rootBone);
            copy.localBounds = source.localBounds;
            spawned.Add(go);
        }

        /// <summary>
        /// The player's bone for a source bone. By path first, because Synty reuses finger names on both hands.
        /// A bone the player lacks (a cape or hair bone) falls back to its closest parent that exists.
        /// </summary>
        Transform Match(Transform source)
        {
            for (var s = source; s != null; s = s.parent)
            {
                Transform bone;
                if (bonesByPath.TryGetValue(PathFromHips(s), out bone)) return bone;
                if (bonesByName.TryGetValue(s.name, out bone)) return bone;
            }
            return hips;
        }

        static string PathFromHips(Transform t)
        {
            string path = t.name;
            while (t.name != "Hips" && t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }

        static bool IsOn(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        static Transform FindDeep(Transform from, string name)
        {
            foreach (var t in from.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.gameObject.activeInHierarchy) return t;
            return null;
        }
    }
}

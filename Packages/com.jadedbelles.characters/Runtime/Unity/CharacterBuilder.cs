using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JadedBelles.Characters
{
    /// <summary>Turns a recipe into a GameObject. The caller says how an id becomes an asset.</summary>
    public static class CharacterBuilder
    {
        public static GameObject Build(CharacterRecipe recipe, Func<string, GameObject> prefab, Func<string, Material> material)
        {
            var source = prefab(recipe.bodyId);
            if (source == null) return null;

            var root = new GameObject(recipe.name);
            var model = Object.Instantiate(source, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;

            // Synty prefabs carry every character in the pack and switch one on. Keep only that one.
            var unused = new List<GameObject>();
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!IsOn(r.transform, model.transform)) unused.Add(r.gameObject);
            foreach (var go in unused)
                if (go != null) Object.DestroyImmediate(go);

            var skin = string.IsNullOrEmpty(recipe.materialId) ? null : material(recipe.materialId);
            if (skin != null)
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    r.sharedMaterial = skin;

            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(t.name)) bones.Add(t.name, t);

            foreach (var choice in recipe.parts)
            {
                if (string.IsNullOrEmpty(choice.partId)) continue;
                var art = prefab(choice.partId);
                Transform bone;
                if (art == null || !bones.TryGetValue(CharacterRules.BoneFor(choice.slot), out bone))
                {
                    Debug.LogWarning("[Characters] Could not attach " + choice.slot + " to " + recipe.name);
                    continue;
                }
                var part = Object.Instantiate(art, bone);
                part.name = choice.slot.ToString();
                part.transform.localPosition = new Vector3(choice.x, choice.y, choice.z);
                part.transform.localRotation = Quaternion.Euler(choice.pitch, choice.yaw, choice.roll);
                part.transform.localScale = art.transform.localScale * choice.size;
                foreach (var c in part.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }

            Transform head;
            if (bones.TryGetValue("Head", out head)) head.localScale *= recipe.headSize;
            model.transform.localScale = Vector3.Scale(model.transform.localScale,
                                                       new Vector3(recipe.width, recipe.height, recipe.width));
            root.AddComponent<CharacterIdentity>().recipe = JsonUtility.FromJson<CharacterRecipe>(JsonUtility.ToJson(recipe));
            return root;
        }

        static bool IsOn(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }
    }
}

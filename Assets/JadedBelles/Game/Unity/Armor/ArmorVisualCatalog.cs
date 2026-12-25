using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// What each armor item looks like on the player. One entry per item id (the same id Equipment uses, e.g. "pelt_vest").
    /// Create: Assets > Create > JadedBelles > Armor Visual Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "JadedBelles/Armor Visual Catalog", fileName = "ArmorVisuals")]
    public sealed class ArmorVisualCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Part
        {
            [Tooltip("A helmet, hat, cape... Skinned prefabs follow the player's skeleton; plain meshes stick to the bone below.")]
            public GameObject prefab;
            [Tooltip("Bone a plain (not skinned) mesh sticks to: Head, Spine_03, Hand_R...")]
            public string bone = "Head";
            public Vector3 position;
            public Vector3 rotation;
            public Vector3 scale = Vector3.one;
        }

        [Serializable]
        public sealed class Entry
        {
            public string itemId;
            [Tooltip("Optional. A Synty CHARACTER PREFAB (not the FBX). Its body replaces the player's body while this item is worn.")]
            public GameObject body;
            public List<Part> parts = new List<Part>();
        }

        public List<Entry> entries = new List<Entry>();

        public Entry Find(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null && entries[i].itemId == itemId) return entries[i];
            return null;
        }
    }
}

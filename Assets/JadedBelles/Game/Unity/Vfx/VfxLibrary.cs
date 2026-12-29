using System;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Which prefab each effect id looks like. Lives at Assets/Resources/VfxLibrary.asset (Tools > Game Engine > Create VFX library).
    /// An id with no entry here gets a simple built-in particle burst, so nothing has to be set up to see effects.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/VFX Library", fileName = "VfxLibrary")]
    public sealed class VfxLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("For example hit, fire, status.stilled, cast.ability.ground_slam")]
            public string id;
            public GameObject prefab;
            public Vector3 offset;
            [Tooltip("0 counts as 1.")]
            public float scale;
        }

        public Entry[] entries = new Entry[0];

        /// <summary>The most specific entry: the id itself, then each shorter dotted front of it.</summary>
        public bool TryGet(string id, out Entry entry)
        {
            while (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < entries.Length; i++)
                    if (entries[i].id == id && entries[i].prefab != null) { entry = entries[i]; return true; }
                int dot = id.LastIndexOf('.');
                id = dot > 0 ? id.Substring(0, dot) : null;
            }
            entry = default(Entry);
            return false;
        }
    }
}

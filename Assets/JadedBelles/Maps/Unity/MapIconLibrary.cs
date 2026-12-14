using System;
using System.Collections.Generic;
using Maps;
using UnityEngine;

namespace MapsUnity
{
    /// <summary>
    /// Optional icon art for marker types. Without one (or for a type with no entry) the map draws the type's own
    /// coloured shape, so the map works with no art at all. Create it: Assets > Create > Maps > Icon Library.
    /// </summary>
    [CreateAssetMenu(menuName = "Maps/Icon Library", fileName = "MapIcons")]
    public sealed class MapIconLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("A built-in type...")]
            public BuiltInMarker builtIn = BuiltInMarker.Quest;
            [Tooltip("...or, for a type you defined in code, its MarkerType.Id (100 and up). Leave 0 to use the built-in above.")]
            public int customTypeId = 0;
            public Sprite sprite;
            [Tooltip("Multiplies the sprite's colours. White = as drawn.")]
            public Color tint = Color.white;
            [Tooltip("Icon size in pixels on the minimap. 0 = the HUD's default.")]
            public float size = 0f;
        }

        [SerializeField] List<Entry> entries = new List<Entry>();
        Dictionary<int, Entry> lookup;

        public bool TryGet(MarkerType type, out Entry entry)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<int, Entry>();
                for (int i = 0; i < entries.Count; i++)
                    lookup[entries[i].customTypeId != 0 ? entries[i].customTypeId : (int)entries[i].builtIn] = entries[i];
            }
            return lookup.TryGetValue(type.Id, out entry) && entry.sprite != null;
        }

        void OnValidate() { lookup = null; }
    }
}

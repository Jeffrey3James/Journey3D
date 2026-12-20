using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Which model the player holds for each weapon. WeaponSocket loads the one asset at Assets/Resources/WeaponVisuals.asset,
    /// so no prefab has to be dragged onto the player (the player is built at runtime).
    ///
    /// Add a row per weapon: the weapon's id (WeaponDatabase), the model, and, if you want, a material to put on it.
    /// Position / Euler / Scale fine-tune how it sits in the hand: its up axis should run along the blade or shaft,
    /// and its origin should be where the fist closes. A row here is used only when the WeaponSocket has no Visual of its own for that weapon.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponVisuals", menuName = "Journey/Weapon Visuals")]
    public sealed class WeaponVisualCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The weapon's id in the WeaponDatabase (Dad's Axe is 4).")]
            public int weaponId;
            [Tooltip("The model that is held. A model file (.fbx) or a prefab.")]
            public GameObject prefab;
            [Tooltip("Optional: put this material on every renderer of the model (for a model file that has no material of its own).")]
            public Material material;
            public Vector3 localPosition;
            public Vector3 localEuler;
            public Vector3 localScale = Vector3.one;
        }

        public const string ResourceName = "WeaponVisuals";

        public List<Entry> entries = new List<Entry>();

        static WeaponVisualCatalog cached;
        static bool loaded;

        public static Entry Find(int weaponId)
        {
            if (!loaded) { cached = Resources.Load<WeaponVisualCatalog>(ResourceName); loaded = true; }
            if (cached == null) return null;
            for (int i = 0; i < cached.entries.Count; i++)
                if (cached.entries[i] != null && cached.entries[i].weaponId == weaponId) return cached.entries[i];
            return null;
        }
    }
}

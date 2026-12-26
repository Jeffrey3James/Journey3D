using System;
using System.Collections.Generic;

namespace JadedBelles.Characters
{
    public enum PartSlot { Hair, Headwear, Face, Back, Chest, RightHand, LeftHand, Other }

    [Serializable]
    public sealed class PartChoice
    {
        public PartSlot slot;
        public string partId = "";
        public float x, y, z;              // nudge from the bone
        public float pitch, yaw, roll;
        public float size = 1f;
    }

    /// <summary>Everything that makes one character. Pure C#: art is referred to by id.</summary>
    [Serializable]
    public sealed class CharacterRecipe
    {
        public string name = "New Character";
        public string bodyId = "";
        public string materialId = "";      // empty = the body's own material
        public float tintR = 1f, tintG = 1f, tintB = 1f;
        public float height = 1f, width = 1f, headSize = 1f;
        public List<PartChoice> parts = new List<PartChoice>();

        /// <summary>The choice for a slot, created empty if there is none.</summary>
        public PartChoice Part(PartSlot slot)
        {
            foreach (var p in parts)
                if (p.slot == slot) return p;
            var made = new PartChoice { slot = slot };
            parts.Add(made);
            return made;
        }

        public bool Tinted { get { return tintR < 0.999f || tintG < 0.999f || tintB < 0.999f; } }
    }
}

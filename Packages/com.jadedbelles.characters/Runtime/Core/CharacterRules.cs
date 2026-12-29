using System;
using System.Collections.Generic;

namespace JadedBelles.Characters
{
    public static class CharacterRules
    {
        /// <summary>Which slot a piece of art belongs in, going by its name.</summary>
        public static PartSlot SlotFor(string name)
        {
            string n = name.ToLowerInvariant();
            if (n.Contains("_wep_")) return n.Contains("shield") ? PartSlot.LeftHand : PartSlot.RightHand;
            if (Has(n, "hair")) return PartSlot.Hair;
            if (Has(n, "hat", "helmet", "hood", "crown", "veil", "feather")) return PartSlot.Headwear;
            if (Has(n, "mask", "fangs", "beard", "glasses")) return PartSlot.Face;
            if (Has(n, "cape", "wing", "backpack")) return PartSlot.Back;
            if (Has(n, "chest")) return PartSlot.Chest;
            return PartSlot.Other;
        }

        /// <summary>The bone each slot hangs from on a Synty skeleton.</summary>
        public static string BoneFor(PartSlot slot)
        {
            switch (slot)
            {
                case PartSlot.Back:
                case PartSlot.Chest: return "Spine_03";
                case PartSlot.RightHand: return "Hand_R";
                case PartSlot.LeftHand: return "Hand_L";
                default: return "Head";
            }
        }

        /// <summary>A random body, parts and proportions. Each slot is filled about half the time.</summary>
        public static void Randomize(CharacterRecipe recipe, IList<string> bodies,
                                     IDictionary<PartSlot, List<string>> parts, Random random)
        {
            if (bodies.Count > 0) recipe.bodyId = bodies[random.Next(bodies.Count)];
            recipe.materialId = "";
            recipe.tintR = recipe.tintG = recipe.tintB = 1f;
            recipe.height = 0.9f + (float)random.NextDouble() * 0.2f;
            recipe.width = 0.9f + (float)random.NextDouble() * 0.2f;
            recipe.headSize = 1f;
            recipe.parts.Clear();
            foreach (var pair in parts)
            {
                if (pair.Key == PartSlot.Other || pair.Value.Count == 0 || random.Next(2) == 0) continue;
                recipe.Part(pair.Key).partId = pair.Value[random.Next(pair.Value.Count)];
            }
        }

        static bool Has(string name, params string[] words)
        {
            foreach (var w in words)
                if (name.Contains(w)) return true;
            return false;
        }
    }
}

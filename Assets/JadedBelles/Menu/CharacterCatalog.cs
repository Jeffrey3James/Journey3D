using System;
using System.Collections.Generic;
using CharacterCreation;
using UnityEngine;

namespace GameMenus
{
    /// <summary>The art and sound behind each choice in the character builder. Lives in a Resources folder.</summary>
    public sealed class CharacterCatalog : ScriptableObject
    {
        [Serializable] public sealed class Outfit
        {
            public string id, label;
            public Sex sex;
            [Tooltip("A Synty CHARACTER PREFAB.")] public GameObject prefab;
            [Tooltip("Alternate colour materials for the same texture layout.")] public List<Material> colors = new List<Material>();
        }

        [Serializable] public sealed class Hair
        {
            public string id, label;
            public Sex sex;
            public GameObject prefab;
            public Vector3 position, rotation;
        }

        [Serializable] public sealed class Voice
        {
            public string id, label;
            public Sex sex;
            [Tooltip("Short sounds: effort, jump, attack. The first is the preview.")] public AudioClip[] clips;
            [Range(0.5f, 1.5f)] public float pitch = 1f;
        }

        public List<Outfit> outfits = new List<Outfit>();
        public List<Hair> hairs = new List<Hair>();
        public List<Voice> voices = new List<Voice>();
        public RuntimeAnimatorController maleIdle, femaleIdle;
        public AudioClip menuMusic;

        public static CharacterCatalog Load() { return Resources.Load<CharacterCatalog>("CharacterCatalog"); }

        public CharacterOptions Options()
        {
            var o = new CharacterOptions();
            foreach (var x in outfits) o.Outfits.Add(new CharacterOption(x.id, x.label, x.sex, x.colors.Count));
            foreach (var x in hairs) o.Hairs.Add(new CharacterOption(x.id, x.label, x.sex));
            foreach (var x in voices) o.Voices.Add(new CharacterOption(x.id, x.label, x.sex));
            return o;
        }

        public Outfit FindOutfit(string id) { return outfits.Find(x => x.id == id); }
        public Hair FindHair(string id) { return hairs.Find(x => x.id == id); }
        public Voice FindVoice(string id) { return voices.Find(x => x.id == id); }

        public static Material ColorFor(Outfit outfit, int color)
        {
            return outfit != null && color > 0 && color <= outfit.colors.Count ? outfit.colors[color - 1] : null;
        }
    }
}

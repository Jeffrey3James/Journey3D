using System;
using System.Collections.Generic;
using Cutscenes.Core;
using UnityEngine;

namespace Cutscenes.Runtime
{
    [CreateAssetMenu(menuName = "Cutscenes/Cutscene", fileName = "NewCutscene")]
    public sealed class CutsceneAsset : ScriptableObject
    {
        [Serializable]
        public sealed class CharacterEntry
        {
            public string displayName;
            public Sprite portrait;
            [Tooltip("Mirror the art so the character faces the middle.")]
            public bool flipX;
        }

        [Serializable]
        public sealed class LineEntry
        {
            public Speaker speaker;
            public string speakerNameOverride;
            [TextArea(3, 8)] public string text;
            public Sprite portraitOverride;
            public AudioClip voice;
        }

        [SerializeField] private CharacterEntry left = new CharacterEntry();
        [SerializeField] private CharacterEntry right = new CharacterEntry { flipX = true };
        [SerializeField] private AudioClip music;
        [SerializeField] private List<LineEntry> lines = new List<LineEntry>();

        /// <summary>Converts the asset into core data plus the lookups the Unity layer needs.</summary>
        public CutsceneContent Build()
        {
            var sprites = new Dictionary<string, Sprite>();
            var clips = new Dictionary<string, AudioClip>();

            // Unassigned or deleted assets get no key. "!= null" is Unity's destroyed-aware check.
            string AddSprite(string key, Sprite sprite)
            {
                if (sprite == null) return null;
                sprites[key] = sprite;
                return key;
            }

            string AddClip(string key, AudioClip clip)
            {
                if (clip == null) return null;
                clips[key] = clip;
                return key;
            }

            var coreLines = new List<CutsceneLine>();
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i] ?? new LineEntry();
                coreLines.Add(new CutsceneLine(
                    line.speaker,
                    line.text,
                    line.speakerNameOverride,
                    AddSprite($"line{i}.portrait", line.portraitOverride),
                    AddClip($"line{i}.voice", line.voice)));
            }

            var script = new CutsceneScript(
                new CutsceneCharacter(left.displayName, AddSprite("left", left.portrait)),
                new CutsceneCharacter(right.displayName, AddSprite("right", right.portrait)),
                coreLines,
                AddClip("music", music));

            return new CutsceneContent(script, sprites, clips, left.flipX, right.flipX);
        }
    }
}

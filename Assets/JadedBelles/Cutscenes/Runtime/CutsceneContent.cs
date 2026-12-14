using System.Collections.Generic;
using Cutscenes.Core;
using UnityEngine;

namespace Cutscenes.Runtime
{
    public sealed class CutsceneContent
    {
        private readonly Dictionary<string, Sprite> _sprites;
        private readonly Dictionary<string, AudioClip> _clips;

        public CutsceneScript Script { get; }
        public bool FlipLeft { get; }
        public bool FlipRight { get; }

        public CutsceneContent(CutsceneScript script, Dictionary<string, Sprite> sprites,
                               Dictionary<string, AudioClip> clips, bool flipLeft, bool flipRight)
        {
            Script = script;
            _sprites = sprites;
            _clips = clips;
            FlipLeft = flipLeft;
            FlipRight = flipRight;
        }

        public Sprite GetSprite(string key) =>
            key != null && _sprites.TryGetValue(key, out var sprite) ? sprite : null;

        public AudioClip GetClip(string key) =>
            key != null && _clips.TryGetValue(key, out var clip) ? clip : null;
    }
}

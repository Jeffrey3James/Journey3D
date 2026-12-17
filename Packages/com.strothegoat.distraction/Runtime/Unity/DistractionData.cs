using System;
using UnityEngine;

namespace StroTheGoat.Distraction
{
    /// <summary>What an item sounds like. Fill it in on the item in the inspector.</summary>
    [Serializable]
    public class DistractionData
    {
        [SerializeField] string name;
        [SerializeField] AudioClip sound;
        [SerializeField, Range(0f, 1f)] float loudness = 0.6f;
        [SerializeField] float radius = 10f;
        [SerializeField] float duration;

        public string Name => name;
        public AudioClip Sound => sound;
        public float Loudness => loudness;
        public float Radius => radius;
        public float Duration => duration;
    }
}

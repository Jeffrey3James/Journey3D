using System;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>Which ready-made brain a BrainHost builds. Use BrainFactory.Create(type) from code.</summary>
    /// Appended values only: the number is saved in scenes, so never reorder or remove.
    public enum BrainType { Enemy, Follow, Attack, Wander, Patrol, Flee, Stationary }

    /// <summary>
    /// What a brain wants to do this frame. Everything is on the ground plane: (x, y) in 2D, (x, z) in 3D,
    /// the same convention as the player controllers. The host decides how to actually move and swing.
    /// </summary>
    public struct BrainCommand
    {
        public Vec2 Move;       // desired velocity, units per second
        public Vec2 Face;       // direction to look; zero = keep the current facing
        public bool Attack;     // swing now (the weapon's own cooldown still applies)
        public Vec2 Aim;        // unit direction of the attack, valid when Attack is true

        public static BrainCommand None { get { return new BrainCommand(); } }
    }

    /// <summary>What kind of thing a brain perceived. Sight and Proximity both mean "I sense the target"; Sound is a noise somewhere.</summary>
    public enum PerceptKind { Sight, Sound, Proximity }

    /// <summary>
    /// What a brain can sense. The host refreshes one of these every frame and reuses it, so no allocations.
    /// </summary>
    public sealed class BrainContext
    {
        public float DeltaTime;
        public float Time;              // seconds the host has been running this brain
        public Vec2 Position;           // where I am
        public Vec2 Facing;             // where I am looking
        public Vec2 Home;               // where I spawned / where I return to
        public bool HasTarget;          // is there a living target to react to
        public Vec2 TargetPosition;
        public float SelfHealth01 = 1f; // my health as a 0..1 fraction
        public Random Random = new Random();

        // ---- perception. Every sense reaches the brain through Perceive; the host calls ClearPercepts after each Think,
        // so a percept counts for exactly one Think. A sense that keeps reporting (sight) is simply perceived again next frame.

        /// <summary>The host has a sight sensor: the brain then notices the target only by sight (and loses it when it cannot see it).
        /// Off = plain distance, as every enemy did before senses existed.</summary>
        public bool SightEnabled;

        bool targetSensed, sensedBySight, hasSound;
        Vec2 sensedPosition, soundPosition;
        float soundLoudness;

        /// <summary>Something sensed the target this frame (seen, or within range when there are no eyes).</summary>
        public bool SensesTarget { get { return targetSensed; } }
        public Vec2 SensedPosition { get { return sensedPosition; } }

        /// <summary>A noise reached me this frame; these describe the loudest one.</summary>
        public bool HasSound { get { return hasSound; } }
        public Vec2 SoundPosition { get { return soundPosition; } }
        public float SoundLoudness { get { return soundLoudness; } }

        /// <summary>The one function every sense talks through. Intensity is 0..1 (how loud, for a Sound).</summary>
        public void Perceive(PerceptKind kind, Vec2 position, float intensity)
        {
            switch (kind)
            {
                case PerceptKind.Sight:
                    targetSensed = true; sensedBySight = true; sensedPosition = position;
                    break;
                case PerceptKind.Proximity:
                    if (sensedBySight) break;       // an actual sighting is better than "it is close"
                    targetSensed = true; sensedPosition = position;
                    break;
                case PerceptKind.Sound:
                    if (hasSound && intensity < soundLoudness) break;   // the loudest wins
                    hasSound = true; soundPosition = position; soundLoudness = intensity;
                    break;
            }
        }

        /// <summary>Notices the target when it is within range. The host's built-in sense for agents that have no sight sensor.</summary>
        public void SenseByProximity(float range)
        {
            if (HasTarget && DistanceToTarget <= range) Perceive(PerceptKind.Proximity, TargetPosition, 1f);
        }

        public void ClearPercepts() { targetSensed = false; sensedBySight = false; hasSound = false; }

        public Vec2 ToTarget { get { return TargetPosition - Position; } }
        public float DistanceToTarget { get { return HasTarget ? ToTarget.Length : float.PositiveInfinity; } }
    }
}

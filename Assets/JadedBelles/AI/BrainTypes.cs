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

        public Vec2 ToTarget { get { return TargetPosition - Position; } }
        public float DistanceToTarget { get { return HasTarget ? ToTarget.Length : float.PositiveInfinity; } }
    }
}

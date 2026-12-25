using System;

namespace Characters
{
    /// <summary>Appended values only. Airborne is used by the 3D core; the 2D core never enters it.</summary>
    public enum PlayerState { Idle, Move, Attack, Roll, Hurt, Dead, Airborne }

    /// <summary>Which pure C# controller engine drives the player. Set it on the GameEngine; everything else follows.</summary>
    public enum ControllerMode { TopDown2D, ThirdPerson3D }

    /// <summary>
    /// One frame of player intent. Both cores read the same struct; the fields they ignore stay at their defaults,
    /// so existing 2D code (new PlayerInput { MoveX = 1f }) keeps working untouched.
    /// </summary>
    public struct PlayerInput
    {
        public float MoveX, MoveY;  // 2D: screen axes.  3D: MoveX = strafe right, MoveY = forward, relative to CameraYaw
        public bool Attack;         // held = keeps attacking, gated by the attack cooldown
        public bool Roll;

        // 3D only
        public bool Jump;           // pressed this frame (buffered by the core)
        public bool JumpHeld;       // still held: releasing early cuts the jump short
        public bool Sprint;         // held
        public bool Block;          // held: guard up
        public float CameraYaw;     // degrees, the camera's heading. 0 = looking along +Z, 90 = along +X
    }

    /// <summary>
    /// What the rest of the game needs from a player controller, whichever dimension it runs in.
    /// Ground-plane convention: FacingX / FacingY are the player's heading on the ground.
    /// In 2D that is screen X/Y; in 3D it is world X/Z (so FacingY == world Z).
    /// </summary>
    public interface ICharacterCore
    {
        PlayerState State { get; }
        bool Locked { get; set; }               // dialogue, menus, cutscenes
        float SpeedScale { get; set; }          // plug the Speed stat in here
        bool Invulnerable { get; }
        float FacingX { get; }
        float FacingY { get; }
        float RollCooldownLeft { get; }

        event Action<PlayerState, PlayerState> StateChanged;
        event Action<float, float> AttackStarted;   // facing on the ground plane
        event Action AttackHit;                     // mid-swing: do your hit check now
        event Action<float, float> RollStarted;     // direction on the ground plane

        void Update(float dt, PlayerInput input);

        /// <summary>
        /// Turn to look along this ground-plane direction (it does not need to be normalized). Works while Locked, which is the point:
        /// a dialogue interruption makes the player look at whoever is talking. A zero direction is ignored.
        /// The 2D core snaps; the 3D core turns at its TurnSpeed and keeps turning for as long as Locked stays true.
        /// </summary>
        void FaceToward(float dirX, float dirY);

        bool TryHit();
        void Kill();
        void Revive();
    }

    /// <summary>The single place that maps a ControllerMode to a core. GameEngine.CreatePlayerCore() calls this.</summary>
    public static class ControllerFactory
    {
        public static ICharacterCore Create(ControllerMode mode)
        {
            switch (mode)
            {
                case ControllerMode.ThirdPerson3D: return new PlayerCore3D();
                default: return new PlayerCore();
            }
        }
    }
}

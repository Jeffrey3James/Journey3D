using System;

namespace Characters
{
    /// <summary>
    /// Pure C# 3D character logic, the 3D sibling of PlayerCore. No UnityEngine anywhere: camera-relative movement,
    /// acceleration, smooth turning, sprint, jump (coyote time, jump buffer, variable height, optional air jumps),
    /// gravity, roll with dodge frames and sword timing. It keeps the same state machine and events as the 2D core,
    /// so combat, quests (Dodge events) and visuals work the same way.
    ///
    /// How to drive it, every frame:
    ///   core.Grounded = (your ground check);          // the wrapper owns collision, the core owns the rules
    ///   core.Update(dt, input);                       // input.CameraYaw makes movement camera-relative
    ///   move your body by (VelocityX, VelocityY, VelocityZ) * dt;   // Y is UP
    ///   rotate your model to YawDegrees.
    /// </summary>
    public sealed class PlayerCore3D : ICharacterCore
    {
        // ---- tuning (units per second / seconds / degrees)
        public float MoveSpeed = 4.25f;
        public float SprintMultiplier = 1.6f;
        public float FocusSprintMultiplier = 1.6f;  // sprint while locked on: Synty has no strafing sprint, so it stays modest
        public readonly Stamina Stamina = new Stamina();
        public float GroundAcceleration = 45f;
        public float AirAcceleration = 14f;
        public float TurnSpeed = 720f;              // degrees per second; 0 or less snaps instantly

        public float Gravity = 28f;                 // positive number, pulls down
        public float MaxFallSpeed = 40f;
        public float GroundStickSpeed = 2f;         // small constant push down while grounded, keeps slopes and steps grounded
        public float JumpHeight = 1.3f;             // world units; the jump speed is worked out from it and Gravity
        public float JumpCutFactor = 0.5f;          // releasing jump while rising multiplies upward speed by this, once
        public float CoyoteTime = 0.12f;            // can still jump this long after walking off a ledge
        public float JumpBufferTime = 0.12f;        // a jump pressed this early before landing still fires
        public int MaxAirJumps = 0;                 // 1 = double jump

        public float RollSpeedMultiplier = 2.4f;
        public float RollDuration = 0.4f;
        public float RollCooldown = 0.8f;
        public float AttackDuration = 0.22f;
        public float AttackCooldown = 0.3f;
        public float AttackBufferTime = 0.2f;        // a click this early still swings when the last one ends
        public float AttackMoveFactor = 0.35f;      // slower while swinging
        public float HurtDuration = 0.25f;
        public float BlockMoveFactor = 0.4f;        // slower while the guard is up

        public float SpeedScale { get; set; }       // plug the Speed stat in here: scales movement and cooldown recovery
        public bool Locked { get; set; }            // dialogue, menus, cutscenes: no input, but gravity still applies
        public bool Grounded { get; set; }          // written by the Unity wrapper each frame before Update

        // ---- target lock: while focused the body faces the target, and movement strafes around it
        public bool HasFocus { get; private set; }
        float focusX, focusZ;

        /// <summary>Keep facing this ground-plane direction (x, z). Call every frame while locked on.</summary>
        public void SetFocus(float dirX, float dirZ)
        {
            float len = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (len < 0.0001f) return;      // standing inside the target: keep the last direction
            HasFocus = true;
            focusX = dirX / len;
            focusZ = dirZ / len;
        }

        public void ClearFocus() { HasFocus = false; }

        // ---- outputs (world space, units per second)
        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }    // UP
        public float VelocityZ { get; private set; }
        public float YawDegrees { get; private set; }   // where the model should face; 0 = +Z, 90 = +X
        public float FacingX { get; private set; }      // ground-plane heading: world X ...
        public float FacingY { get; private set; }      // ... and world Z (the ICharacterCore convention)
        public bool IsSprinting { get; private set; }
        /// <summary>The guard is up: block held, on the ground, and not swinging, rolling or flinching.</summary>
        public bool IsBlocking { get; private set; }
        /// <summary>The game turns this off with nothing to block with, or while the guard is broken.</summary>
        public bool CanBlock = true;
        public PlayerState State { get; private set; }
        public bool Invulnerable { get { return State == PlayerState.Roll; } }
        public float RollCooldownLeft { get { return rollCd; } }
        public float HorizontalSpeed { get { return (float)Math.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ); } }

        public event Action<PlayerState, PlayerState> StateChanged;
        /// <summary>The game turns this off while nothing is wielded: no swing, no animation, no cooldown.</summary>
        public bool CanAttack = true;
        /// <summary>Attack was pressed (not held) while CanAttack is off. The game can show a hint.</summary>
        public event Action AttackBlocked;
        public event Action<float, float> AttackStarted;    // facing (x, z)
        public event Action AttackHit;                      // mid-swing: do your hit check now
        public event Action<float, float> RollStarted;      // direction (x, z)
        public event Action Jumped;
        public event Action<float> Landed;                  // downward speed at impact: hook fall damage here

        const double DegToRad = Math.PI / 180.0;
        const double RadToDeg = 180.0 / Math.PI;

        float attackLeft, rollLeft, hurtLeft, attackCd, rollCd, rollDx, rollDz;
        float coyote, jumpBuffer, fallPeak;
        int airJumpsLeft;
        bool hitFired, wasGrounded, jumpCut, attackHeld;
        float attackBuffer;
        bool sprintCarry;       // left the ground mid-sprint: keep that speed through the jump
        bool usingStamina;

        public PlayerCore3D()
        {
            SpeedScale = 1f;
            FacingX = 0f;
            FacingY = 1f;       // facing +Z
        }

        public void Update(float dt, PlayerInput input)
        {
            float cd = dt * SpeedScale;
            attackCd = Math.Max(0f, attackCd - cd);
            rollCd = Math.Max(0f, rollCd - cd);

            if (Grounded)
            {
                coyote = CoyoteTime;
                airJumpsLeft = MaxAirJumps;
                if (!wasGrounded)
                {
                    float impact = fallPeak;
                    fallPeak = 0f;
                    jumpCut = false;
                    if (impact > 0f && Landed != null) Landed(impact);
                }
            }
            else
            {
                coyote = Math.Max(0f, coyote - dt);
                if (-VelocityY > fallPeak) fallPeak = -VelocityY;
            }

            jumpBuffer = input.Jump ? JumpBufferTime : Math.Max(0f, jumpBuffer - dt);

            IsSprinting = false;
            usingStamina = false;
            Step(dt, input);
            Stamina.Tick(dt, usingStamina);
            wasGrounded = Grounded;
        }

        void Step(float dt, PlayerInput input)
        {
            IsBlocking = false;
            if (State == PlayerState.Dead)
            {
                StopHorizontal();
                ApplyVertical(dt);
                return;
            }

            if (Locked)
            {
                StopHorizontal();
                attackLeft = 0f;
                rollLeft = 0f;
                jumpBuffer = 0f;
                if (hasFaceOrder) TurnToward(faceOrderX, faceOrderZ, dt);   // dialogue: look at whoever is talking
                ApplyVertical(dt);
                SetState(Grounded ? PlayerState.Idle : PlayerState.Airborne);
                return;
            }
            hasFaceOrder = false;

            if (HasFocus) TurnToward(focusX, focusZ, dt);

            if (State == PlayerState.Hurt)
            {
                hurtLeft -= dt;
                StopHorizontal();
                ApplyVertical(dt);
                if (hurtLeft <= 0f) SetState(Grounded ? PlayerState.Idle : PlayerState.Airborne);
                return;
            }

            // Stick input (camera-relative) to a world-space ground direction.
            float mx = input.MoveX, my = input.MoveY;
            float mag = (float)Math.Sqrt(mx * mx + my * my);
            if (mag > 1f) { mx /= mag; my /= mag; mag = 1f; }
            bool moving = mag > 0.1f;

            double yaw = input.CameraYaw * DegToRad;
            float sin = (float)Math.Sin(yaw), cos = (float)Math.Cos(yaw);
            float wx = mx * cos + my * sin;
            float wz = -mx * sin + my * cos;
            float dirX = moving ? wx / mag : FacingX;
            float dirZ = moving ? wz / mag : FacingY;

            bool attackPressed = input.Attack && !attackHeld;
            attackHeld = input.Attack;
            // One click, one swing: remember an early click for a moment instead of dropping it, and don't repeat on hold.
            attackBuffer = attackPressed ? AttackBufferTime : attackBuffer - dt;

            // Roll can cancel an attack; attack cannot interrupt a roll. Both need the ground.
            if (input.Roll && Grounded && rollCd <= 0f && State != PlayerState.Roll)
                StartRoll(dirX, dirZ);
            else if (attackBuffer > 0f && CanAttack && Grounded && attackCd <= 0f && State != PlayerState.Roll && State != PlayerState.Attack)
            {
                attackBuffer = 0f;
                StartAttack();
            }
            else if (attackPressed && !CanAttack && State != PlayerState.Roll && AttackBlocked != null)
                AttackBlocked();

            // Jump: buffered press, coyote time, optional air jumps. Not during a roll or swing.
            bool busy = State == PlayerState.Roll || State == PlayerState.Attack;
            if (jumpBuffer > 0f && !busy)
            {
                if (coyote > 0f) DoJump();
                else if (airJumpsLeft > 0) { airJumpsLeft--; DoJump(); }
            }
            if (!input.JumpHeld && VelocityY > 0f && !jumpCut)
            {
                VelocityY *= JumpCutFactor;
                jumpCut = true;
            }

            float speed = MoveSpeed * SpeedScale;

            switch (State)
            {
                case PlayerState.Roll:
                    rollLeft -= dt;
                    VelocityX = rollDx * speed * RollSpeedMultiplier;
                    VelocityZ = rollDz * speed * RollSpeedMultiplier;
                    if (rollLeft <= 0f) SetState(Grounded ? (moving ? PlayerState.Move : PlayerState.Idle) : PlayerState.Airborne);
                    break;

                case PlayerState.Attack:
                    attackLeft -= dt;
                    if (!hitFired && attackLeft <= AttackDuration * 0.5f)
                    {
                        hitFired = true;
                        if (AttackHit != null) AttackHit();
                    }
                    VelocityX = wx * speed * AttackMoveFactor;
                    VelocityZ = wz * speed * AttackMoveFactor;
                    if (attackLeft <= 0f) SetState(Grounded ? (moving ? PlayerState.Move : PlayerState.Idle) : PlayerState.Airborne);
                    break;

                default:
                    IsBlocking = input.Block && CanBlock && Grounded;
                    // Guarding faces where the camera looks, so the shield can be aimed; otherwise face the way you walk.
                    if (IsBlocking) { if (!HasFocus) TurnToward(sin, cos, dt); }
                    else if (moving && !HasFocus) TurnToward(dirX, dirZ, dt);
                    bool wantsSprint = input.Sprint && moving && !IsBlocking;
                    IsSprinting = wantsSprint && Grounded && Stamina.CanSprint;
                    if (Grounded) sprintCarry = IsSprinting;
                    // Jumping mid-sprint keeps the speed, and keeps costing stamina so hopping is not free.
                    usingStamina = IsSprinting || (!Grounded && sprintCarry && wantsSprint && Stamina.CanSprint);
                    float sprint = HasFocus ? FocusSprintMultiplier : SprintMultiplier;
                    float top = speed * (usingStamina ? sprint : IsBlocking ? BlockMoveFactor : 1f);
                    Accelerate(wx * top, wz * top, (Grounded ? GroundAcceleration : AirAcceleration) * dt);
                    SetState(Grounded ? (moving ? PlayerState.Move : PlayerState.Idle) : PlayerState.Airborne);
                    break;
            }

            ApplyVertical(dt);
        }

        // A FaceToward order: while Locked the core keeps turning toward it, then forgets it the moment the player is free.
        bool hasFaceOrder;
        float faceOrderX, faceOrderZ;

        /// <summary>Look along this ground-plane direction (x, z). Turns at TurnSpeed while Locked; ignored once input is free again.</summary>
        public void FaceToward(float dirX, float dirZ)
        {
            float len = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (len < 0.0001f) return;
            hasFaceOrder = true;
            faceOrderX = dirX / len;
            faceOrderZ = dirZ / len;
        }

        /// <summary>
        /// Call when something hits the player. Returns false if the hit missed because of the roll's dodge frames
        /// (report that to your quest system as a Dodge event).
        /// </summary>
        public bool TryHit()
        {
            if (State == PlayerState.Dead || State == PlayerState.Roll) return false;
            hurtLeft = HurtDuration;
            attackLeft = 0f;
            StopHorizontal();
            SetState(PlayerState.Hurt);
            return true;
        }

        public void Kill() { StopHorizontal(); SetState(PlayerState.Dead); }
        public void Revive() { Stamina.Refill(); SetState(Grounded ? PlayerState.Idle : PlayerState.Airborne); }

        /// <summary>Teleports and respawns: clears momentum so you do not arrive carrying the old velocity.</summary>
        public void ResetMotion()
        {
            VelocityX = 0f; VelocityY = 0f; VelocityZ = 0f;
            fallPeak = 0f; jumpBuffer = 0f; coyote = 0f;
            sprintCarry = false;
        }

        // ------------------------------------------------------------------ internals

        void StopHorizontal() { VelocityX = 0f; VelocityZ = 0f; }

        void ApplyVertical(float dt)
        {
            if (Grounded && VelocityY <= 0f)
            {
                VelocityY = -GroundStickSpeed;
            }
            else
            {
                VelocityY -= Gravity * dt;
                if (VelocityY < -MaxFallSpeed) VelocityY = -MaxFallSpeed;
            }
        }

        void DoJump()
        {
            VelocityY = (float)Math.Sqrt(2f * Gravity * JumpHeight);
            jumpBuffer = 0f;
            coyote = 0f;
            jumpCut = false;
            Grounded = false;
            if (Jumped != null) Jumped();
        }

        void Accelerate(float targetX, float targetZ, float maxStep)
        {
            float dx = targetX - VelocityX, dz = targetZ - VelocityZ;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len <= maxStep || len < 0.00001f)
            {
                VelocityX = targetX;
                VelocityZ = targetZ;
            }
            else
            {
                VelocityX += dx / len * maxStep;
                VelocityZ += dz / len * maxStep;
            }
        }

        void TurnToward(float dirX, float dirZ, float dt)
        {
            double target = Math.Atan2(dirX, dirZ) * RadToDeg;
            double delta = Wrap180(target - YawDegrees);
            double step = TurnSpeed * dt;
            if (TurnSpeed <= 0f || Math.Abs(delta) <= step) YawDegrees = (float)target;
            else YawDegrees = (float)Wrap180(YawDegrees + (delta > 0 ? step : -step));
            double r = YawDegrees * DegToRad;
            FacingX = (float)Math.Sin(r);
            FacingY = (float)Math.Cos(r);
        }

        void SetFacingNow(float dirX, float dirZ)
        {
            YawDegrees = (float)(Math.Atan2(dirX, dirZ) * RadToDeg);
            FacingX = dirX;
            FacingY = dirZ;
        }

        static double Wrap180(double degrees)
        {
            degrees %= 360.0;
            if (degrees > 180.0) degrees -= 360.0;
            else if (degrees < -180.0) degrees += 360.0;
            return degrees;
        }

        void SetState(PlayerState s)
        {
            if (State == s) return;
            var old = State;
            State = s;
            if (StateChanged != null) StateChanged(old, s);
        }

        void StartRoll(float dx, float dz)
        {
            rollDx = dx; rollDz = dz;
            if (!HasFocus) SetFacingNow(dx, dz);
            rollLeft = RollDuration;
            rollCd = RollCooldown;
            SetState(PlayerState.Roll);
            if (RollStarted != null) RollStarted(dx, dz);
        }

        void StartAttack()
        {
            attackLeft = AttackDuration;
            attackCd = AttackCooldown;
            hitFired = false;
            if (HasFocus) SetFacingNow(focusX, focusZ);     // swing at the target, even mid-turn
            SetState(PlayerState.Attack);
            if (AttackStarted != null) AttackStarted(FacingX, FacingY);
        }
    }
}

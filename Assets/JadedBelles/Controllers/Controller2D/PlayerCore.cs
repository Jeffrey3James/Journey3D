using System;

namespace Characters
{
    /// <summary>
    /// Pure C# character logic: movement with the tilted-camera Y squash, roll with dodge frames, sword attack timing.
    /// Feed it input each frame and apply VelocityX/Y to your Rigidbody. Visuals just react to State.
    /// </summary>
    public sealed class PlayerCore : ICharacterCore
    {
        // tuning (units per second / seconds)
        public float MoveSpeed = 4.25f;
        public float Tilt = 0.72f;                  // ground Y squash: walking up/down covers less screen than sideways
        public float RollSpeedMultiplier = 2.6f;
        public float RollDuration = 0.25f;
        public float RollCooldown = 0.8f;
        public float AttackDuration = 0.22f;
        public float AttackCooldown = 0.35f;
        public float AttackMoveFactor = 0.35f;      // slower while swinging
        public float HurtDuration = 0.25f;

        public float SpeedScale { get; set; }       // plug the Speed stat in here: scales movement and cooldown recovery
        public bool Locked { get; set; }            // dialogue, menus, cutscenes

        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public float FacingX { get; private set; }
        public float FacingY { get; private set; }
        public PlayerState State { get; private set; }
        public bool Invulnerable { get { return State == PlayerState.Roll; } }
        public float RollCooldownLeft { get { return rollCd; } }

        public event Action<PlayerState, PlayerState> StateChanged;
        /// <summary>The game turns this off while nothing is wielded: no swing, no animation, no cooldown.</summary>
        public bool CanAttack = true;
        /// <summary>Attack was pressed (not held) while CanAttack is off. The game can show a hint.</summary>
        public event Action AttackBlocked;
        public event Action<float, float> AttackStarted;    // facing
        public event Action AttackHit;                      // mid-swing: do your hit check now
        public event Action<float, float> RollStarted;      // direction

        float attackLeft, rollLeft, hurtLeft, attackCd, rollCd, rollDx, rollDy;
        bool hitFired, attackHeld;

        public PlayerCore()
        {
            SpeedScale = 1f;
            FacingX = 1f;
        }

        public void Update(float dt, PlayerInput input)
        {
            float cd = dt * SpeedScale;
            attackCd = Math.Max(0f, attackCd - cd);
            rollCd = Math.Max(0f, rollCd - cd);

            if (State == PlayerState.Dead) { Stop(); return; }

            if (Locked)
            {
                Stop();
                attackLeft = 0f;
                rollLeft = 0f;
                if (State != PlayerState.Idle) SetState(PlayerState.Idle);
                return;
            }

            float mx = input.MoveX, my = input.MoveY;
            float mag = (float)Math.Sqrt(mx * mx + my * my);
            if (mag > 1f) { mx /= mag; my /= mag; mag = 1f; }
            bool moving = mag > 0.1f;

            if (State == PlayerState.Hurt)
            {
                hurtLeft -= dt;
                Stop();
                if (hurtLeft <= 0f) SetState(PlayerState.Idle);
                return;
            }

            bool attackPressed = input.Attack && !attackHeld;
            attackHeld = input.Attack;

            // Roll can cancel an attack; attack cannot interrupt a roll.
            if (input.Roll && rollCd <= 0f && State != PlayerState.Roll)
                StartRoll(moving ? mx / mag : FacingX, moving ? my / mag : FacingY);
            else if (input.Attack && CanAttack && attackCd <= 0f && State != PlayerState.Roll && State != PlayerState.Attack)
                StartAttack();
            else if (attackPressed && !CanAttack && State != PlayerState.Roll && AttackBlocked != null)
                AttackBlocked();

            float speed = MoveSpeed * SpeedScale;
            switch (State)
            {
                case PlayerState.Roll:
                    rollLeft -= dt;
                    VelocityX = rollDx * speed * RollSpeedMultiplier;
                    VelocityY = rollDy * speed * RollSpeedMultiplier * Tilt;
                    if (rollLeft <= 0f) SetState(moving ? PlayerState.Move : PlayerState.Idle);
                    break;

                case PlayerState.Attack:
                    attackLeft -= dt;
                    if (!hitFired && attackLeft <= AttackDuration * 0.5f)
                    {
                        hitFired = true;
                        if (AttackHit != null) AttackHit();
                    }
                    VelocityX = mx * speed * AttackMoveFactor;
                    VelocityY = my * speed * AttackMoveFactor * Tilt;
                    if (attackLeft <= 0f) SetState(moving ? PlayerState.Move : PlayerState.Idle);
                    break;

                default:
                    if (moving) { FacingX = mx / mag; FacingY = my / mag; }
                    VelocityX = mx * speed;
                    VelocityY = my * speed * Tilt;
                    SetState(moving ? PlayerState.Move : PlayerState.Idle);
                    break;
            }
        }

        /// <summary>
        /// Call when something hits the player. Returns false if the hit missed because of the roll's dodge frames
        /// (report that to your quest system as a Dodge event).
        /// </summary>
        public void FaceToward(float dirX, float dirY)
        {
            float len = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (len < 0.0001f) return;
            FacingX = dirX / len;
            FacingY = dirY / len;
        }

        public bool TryHit()
        {
            if (State == PlayerState.Dead || State == PlayerState.Roll) return false;
            hurtLeft = HurtDuration;
            attackLeft = 0f;
            Stop();
            SetState(PlayerState.Hurt);
            return true;
        }

        public void Kill() { Stop(); SetState(PlayerState.Dead); }
        public void Revive() { SetState(PlayerState.Idle); }

        void Stop() { VelocityX = 0f; VelocityY = 0f; }

        void SetState(PlayerState s)
        {
            if (State == s) return;
            var old = State;
            State = s;
            if (StateChanged != null) StateChanged(old, s);
        }

        void StartRoll(float dx, float dy)
        {
            rollDx = dx; rollDy = dy;
            FacingX = dx; FacingY = dy;
            rollLeft = RollDuration;
            rollCd = RollCooldown;
            SetState(PlayerState.Roll);
            if (RollStarted != null) RollStarted(dx, dy);
        }

        void StartAttack()
        {
            attackLeft = AttackDuration;
            attackCd = AttackCooldown;
            hitFired = false;
            SetState(PlayerState.Attack);
            if (AttackStarted != null) AttackStarted(FacingX, FacingY);
        }
    }
}

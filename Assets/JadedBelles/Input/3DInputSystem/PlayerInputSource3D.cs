using Characters;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The 3D counterpart of PlayerInputSource. Keyboard and mouse by default (WASD/arrows move, mouse looks,
    /// Space jumps, Shift sprints, Left Ctrl or E rolls, left mouse attacks, F interacts), plus public methods so
    /// on-screen sticks and buttons, or your own Input System bridge, can drive it:
    /// SetMove / SetLook for sticks, PressJump / PressRoll / PressInteract for buttons, SetJumpHeld / SetSprint / SetAttackHeld for holds.
    /// </summary>
    public sealed class PlayerInputSource3D : MonoBehaviour
    {
        public static bool MenuOpen;   // set by the HUD while a menu is up
        
        // Player settings (set by GameSettings).
        public static float LookScale = 1f;
        public static bool InvertY, ToggleSprint;
        bool sprintOn, sprintWasHeld;

        public KeyCode jumpKey = KeyCode.Space;
        public KeyCode sprintKey = KeyCode.LeftShift;
        public KeyCode rollKey = KeyCode.LeftControl;
        public KeyCode altRollKey = KeyCode.E;
        public KeyCode interactKey = KeyCode.F;
        public int attackMouseButton = 0;
        public int blockMouseButton = 1;        // right mouse, held
        public KeyCode lockOnKey = KeyCode.T;
        public int lockOnMouseButton = 2;       // middle click
        public KeyCode cycleTargetKey = KeyCode.Tab;

        [Header("Look")]
        public float mouseSensitivity = 2f;
        [Tooltip("Controller camera speed at full stick, in degrees per second (x = turn, y = up/down).")]
        public Vector2 stickLookSpeed = new Vector2(180f, 110f);
        public bool lockCursor = true;
        public KeyCode releaseCursorKey = KeyCode.Escape;

        Vector2 uiMove, uiLook;
        bool uiAttackHeld, uiJumpHeld, uiSprint, uiBlock, uiRoll, uiJump, uiInteract, uiLockOn, uiCycleTarget;

        public void SetMove(Vector2 move) { uiMove = move; }
        public void SetLook(Vector2 lookDelta) { uiLook = lookDelta; }
        public void SetAttackHeld(bool held) { uiAttackHeld = held; }
        public void SetJumpHeld(bool held) { uiJumpHeld = held; }
        public void SetSprint(bool held) { uiSprint = held; }
        public void SetBlockHeld(bool held) { uiBlock = held; }
        public void PressJump() { uiJump = true; }
        public void PressRoll() { uiRoll = true; }
        public void PressInteract() { uiInteract = true; }
        public void PressLockOn() { uiLockOn = true; }
        public void PressCycleTarget() { uiCycleTarget = true; }

        public bool ConsumeLockOn()
        {
            bool pressed = uiLockOn;
            uiLockOn = false;
            pressed |= !MenuOpen && GamepadInput.LockOn;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(lockOnKey) || Input.GetMouseButtonDown(lockOnMouseButton);
#endif
            return pressed;
        }

        public bool ConsumeCycleTarget()
        {
            bool pressed = uiCycleTarget;
            uiCycleTarget = false;
            pressed |= !MenuOpen && GamepadInput.NextTarget;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(cycleTargetKey);
#endif
            return pressed;
        }

        void Start() { ApplyCursor(lockCursor); }

    void Update () {
#if ENABLE_LEGACY_INPUT_MANAGER
      if(MenuOpen) return;      // don't grab the cursor while a menu is open
      if(Input.GetKeyDown(releaseCursorKey)) ApplyCursor(false);
      else if(lockCursor && Input.GetMouseButtonDown(attackMouseButton) && Cursor.lockState != CursorLockMode.Locked) ApplyCursor(true);
#endif
    }

    public static void ApplyCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        static Vector2 KeyboardMove()
        {
            return new Vector2(KeyAxis(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow),
                               KeyAxis(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow));
        }

        static float KeyAxis(KeyCode back, KeyCode altBack, KeyCode forward, KeyCode altForward)
        {
            float value = 0f;
            if (Input.GetKey(forward) || Input.GetKey(altForward)) value += 1f;
            if (Input.GetKey(back) || Input.GetKey(altBack)) value -= 1f;
            return value;
        }
#endif

        /// <summary>Movement and buttons for this frame. Call once per frame (PlayerController3D does).</summary>
        public PlayerInput Read()
        {
            Vector2 move = uiMove;
            bool attack = uiAttackHeld;
            bool roll = uiRoll;
            bool jump = uiJump;
            bool jumpHeld = uiJumpHeld;
            bool sprint = uiSprint;
            bool block = uiBlock;
            uiRoll = false;
            uiJump = false;

#if ENABLE_LEGACY_INPUT_MANAGER
            var k = KeyboardMove();   // keys only: the "Horizontal"/"Vertical" axes also read every joystick
            if (k.sqrMagnitude > 0.01f) move = k;

            bool mouseActive = !lockCursor || Cursor.lockState == CursorLockMode.Locked;
            attack |= mouseActive && Input.GetMouseButton(attackMouseButton);
            roll |= Input.GetKeyDown(rollKey) || Input.GetKeyDown(altRollKey);
            jump |= Input.GetKeyDown(jumpKey);
            jumpHeld |= Input.GetKey(jumpKey);
            sprint |= Input.GetKey(sprintKey);
            block |= mouseActive && Input.GetMouseButton(blockMouseButton);
#endif
            if (!MenuOpen)
            {
                var stick = GamepadInput.Move;
                if (stick.sqrMagnitude > 0.01f) move = stick;
                attack |= GamepadInput.AttackHeld;
                roll |= GamepadInput.Roll;
                jump |= GamepadInput.Jump;
                jumpHeld |= GamepadInput.JumpHeld;
                sprint |= GamepadInput.SprintHeld;
            }
            if (ToggleSprint)
            {
                if (sprint && !sprintWasHeld) sprintOn = !sprintOn;
                sprintWasHeld = sprint;
                if (move.sqrMagnitude < 0.01f) sprintOn = false;   // stopping ends the sprint
                sprint = sprintOn;
            }
            return new PlayerInput
            {
                MoveX = move.x,
                MoveY = move.y,
                Attack = attack,
                Roll = roll,
                Jump = jump,
                JumpHeld = jumpHeld || jump,
                Sprint = sprint,
                Block = block
            };
        }

        /// <summary>Look delta this frame, in degrees (x = turn right, y = look up). Sensitivity is already applied to the mouse.</summary>
        public Vector2 ReadLook()
        {
            Vector2 look = uiLook;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Cursor.lockState == CursorLockMode.Locked || !lockCursor)
                look += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * mouseSensitivity;
#endif
            if (!MenuOpen) look += Vector2.Scale(GamepadInput.Look, stickLookSpeed) * Time.deltaTime;
            look *= LookScale;
            if (InvertY) look.y = -look.y;
            return look;
        }

        public bool ConsumeInteract()
        {
            bool pressed = uiInteract;
            uiInteract = false;
            pressed |= !MenuOpen && GamepadInput.Interact;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(interactKey);
#endif
            return pressed;
        }
    }
}

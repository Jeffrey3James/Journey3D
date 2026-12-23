using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GameUnity
{
    /// <summary>
    /// The gamepad, read next to the keyboard wherever the game reads keys. Nothing to add to a scene, and with no pad
    /// plugged in everything here is false or zero. Change the mapping and feel in this one file.
    ///
    /// Buttons are named by position (Xbox / PlayStation): South = A / Cross, East = B / Circle,
    /// West = X / Square, North = Y / Triangle. Holding LB turns those four into ability slots 1-4.
    /// </summary>
    public static class Pad
    {
        public enum Button
        {
            South, East, West, North,
            LeftShoulder, RightShoulder, LeftTrigger, RightTrigger,
            LeftStickPress, RightStickPress,
            Start, Select,
            Up, Down, Left, Right
        }

        // ---- feel
        public static float StickDeadzone = 0.15f;
        public static float LookYawSpeed = 190f;        // degrees per second at full tilt
        public static float LookPitchSpeed = 130f;
        public static float LookCurve = 1.8f;           // above 1 = finer control near the centre
        public static float AimLookScale = 0.55f;       // look speed while the aim trigger is held
        public static bool InvertY;

        static int consumed;                            // face buttons the UI used; ignored by gameplay until released

        public static bool Connected
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Gamepad.current != null;
#else
                return false;
#endif
            }
        }

        /// <summary>True while the button is down.</summary>
        public static bool Held(Button b)
        {
#if ENABLE_INPUT_SYSTEM
            var c = Control(b);
            return c != null && c.isPressed;
#else
            return false;
#endif
        }

        /// <summary>True on the frame it goes down.</summary>
        public static bool Down(Button b)
        {
#if ENABLE_INPUT_SYSTEM
            var c = Control(b);
            return c != null && c.wasPressedThisFrame;
#else
            return false;
#endif
        }

        public static bool Up(Button b)
        {
#if ENABLE_INPUT_SYSTEM
            var c = Control(b);
            return c != null && c.wasReleasedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>
        /// A UI used this press (advanced a line, clicked a button, closed a menu): gameplay must not also jump or roll with it.
        /// </summary>
        public static void Consume(Button b) { consumed |= 1 << (int)b; }

        static bool Free(Button b) { return (consumed & (1 << (int)b)) == 0; }

#if ENABLE_INPUT_SYSTEM
        // A consumed button becomes usable again on the first input update where it is no longer down.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            consumed = 0;
            InputSystem.onAfterUpdate -= Release;
            InputSystem.onAfterUpdate += Release;
        }

        static void Release()
        {
            for (int i = 0; consumed != 0 && i <= (int)Button.Right; i++)
                if (!Held((Button)i)) consumed &= ~(1 << i);
        }
#endif

        /// <summary>For UI: pressed this frame and not already used by another UI, so one press never does two things.</summary>
        public static bool Fresh(Button b) { return Free(b) && Down(b); }

        static bool Modifier { get { return Held(Button.LeftShoulder); } }
        static bool Face(Button b) { return Free(b) && !Modifier && Down(b); }

        // ---- gameplay
        public static bool Jump { get { return Face(Button.South); } }
        public static bool JumpHeld { get { return Free(Button.South) && !Modifier && Held(Button.South); } }
        public static bool Roll { get { return Face(Button.East); } }
        public static bool Interact { get { return Face(Button.West); } }
        public static bool NextWeapon { get { return Face(Button.North); } }
        public static bool Attack { get { return Held(Button.RightTrigger); } }
        public static bool Aim { get { return Held(Button.LeftTrigger); } }
        public static bool Sprint { get { return Held(Button.LeftStickPress) || (sprintLatch && Move.sqrMagnitude > 0.25f); } }
        public static bool Reload { get { return !Modifier && Down(Button.RightShoulder); } }
        public static bool LockOn { get { return Down(Button.RightStickPress); } }
        public static bool CycleTarget { get { return Down(Button.Right); } }
        public static bool ToggleView { get { return Down(Button.Up); } }
        public static bool CycleCanister { get { return Down(Button.Left); } }
        public static bool MissionTab { get { return Down(Button.Down); } }
        public static bool Menu { get { return Down(Button.Start); } }
        public static bool Map { get { return Down(Button.Select); } }

        /// <summary>Ability slot 0-3 pressed (hold LB + a face button), or -1.</summary>
        public static int AbilityDown()
        {
            if (!Modifier) return -1;
            for (int i = 0; i < 4; i++)
                if (Down((Button)i))
                {
                    Consume((Button)i);     // so letting go of LB first does not turn the press into a jump
                    return i;
                }
            return -1;
        }

        public static bool AbilityReleased(int slot) { return slot >= 0 && slot < 4 && Up((Button)slot); }
        public static bool NextAbilityPage { get { return Modifier && Down(Button.RightShoulder); } }

        static bool sprintLatch;
        static int latchFrame = -1;

        /// <summary>Left stick. Clicking it also keeps you sprinting until you ease off.</summary>
        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var pad = Gamepad.current;
                if (pad == null) return Vector2.zero;
                var v = Shape(pad.leftStick.ReadValue(), 1f);
                if (latchFrame != Time.frameCount)
                {
                    latchFrame = Time.frameCount;
                    if (pad.leftStickButton.wasPressedThisFrame) sprintLatch = true;
                    else if (v.sqrMagnitude < 0.25f) sprintLatch = false;
                }
                return v;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>Camera turn for this frame in degrees (x = right, y = up), from the right stick.</summary>
        public static Vector2 LookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return Vector2.zero;
            var v = Shape(pad.rightStick.ReadValue(), LookCurve);
            float scale = Time.deltaTime * (Aim ? AimLookScale : 1f);
            return new Vector2(v.x * LookYawSpeed * scale, v.y * LookPitchSpeed * scale * (InvertY ? -1f : 1f));
#else
            return Vector2.zero;
#endif
        }

        // Radial deadzone, rescaled so movement starts at zero just past it.
        static Vector2 Shape(Vector2 v, float curve)
        {
            float m = v.magnitude;
            if (m <= StickDeadzone) return Vector2.zero;
            float t = Mathf.Clamp01((m - StickDeadzone) / (1f - StickDeadzone));
            return v / m * Mathf.Pow(t, curve);
        }

#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Controls.ButtonControl Control(Button b)
        {
            var p = Gamepad.current;
            if (p == null) return null;
            switch (b)
            {
                case Button.South: return p.buttonSouth;
                case Button.East: return p.buttonEast;
                case Button.West: return p.buttonWest;
                case Button.North: return p.buttonNorth;
                case Button.LeftShoulder: return p.leftShoulder;
                case Button.RightShoulder: return p.rightShoulder;
                case Button.LeftTrigger: return p.leftTrigger;
                case Button.RightTrigger: return p.rightTrigger;
                case Button.LeftStickPress: return p.leftStickButton;
                case Button.RightStickPress: return p.rightStickButton;
                case Button.Start: return p.startButton;
                case Button.Select: return p.selectButton;
                case Button.Up: return p.dpad.up;
                case Button.Down: return p.dpad.down;
                case Button.Left: return p.dpad.left;
                default: return p.dpad.right;
            }
        }
#endif
    }
}

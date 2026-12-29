using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace GameUnity
{
    /// <summary>
    /// Every controller binding in one place (Xbox names). All values are false / zero when no controller is plugged in.
    ///
    ///   Left stick   move                 Right stick  camera
    ///   A            jump / confirm       B            roll / close menu
    ///   X            attack               Y            interact
    ///   LT (hold)    sprint               RT           next target
    ///   R3           lock on              L3           fold the mission tab (hold: grimoire)
    ///   LB           next ability page    RB           next canister
    ///   D-pad        abilities 1-4 (up, right, down, left); in dialogue, up/down picks a choice
    ///   Menu         bag (hold: pause and save menu)                  View         full map (D-pad up/down zooms)
    /// </summary>
    public static class GamepadInput
    {
        static int confirmClaimed = -1, backClaimed = -1;

        /// <summary>A menu or dialogue used this A press, so it must not also jump.</summary>
        public static void ClaimConfirm() { confirmClaimed = Time.frameCount; }
        /// <summary>A menu used this B press, so it must not also roll.</summary>
        public static void ClaimBack() { backClaimed = Time.frameCount; }

        public static bool Jump { get { return Confirm && confirmClaimed != Time.frameCount; } }
        public static bool Roll { get { return Back && backClaimed != Time.frameCount; } }

#if ENABLE_INPUT_SYSTEM
        /// <summary>Set by co-op so the hero and menus read only player one's pad. Null = whichever pad was used last.</summary>
        public static System.Func<Gamepad> PrimaryPad;

        static Gamepad Pad { get { return PrimaryPad != null ? PrimaryPad() : Gamepad.current; } }

        static bool Hit(ButtonControl b) { return b.wasPressedThisFrame; }

        public static Vector2 Move { get { return Pad != null ? Pad.leftStick.ReadValue() : Vector2.zero; } }
        public static Vector2 Look { get { return Pad != null ? Pad.rightStick.ReadValue() : Vector2.zero; } }

        public static bool Confirm { get { return Pad != null && Hit(Pad.buttonSouth); } }
        public static bool JumpHeld { get { return Pad != null && Pad.buttonSouth.isPressed; } }
        public static bool Back { get { return Pad != null && Hit(Pad.buttonEast); } }
        public static bool AttackHeld { get { return Pad != null && Pad.buttonWest.isPressed; } }
        public static bool Interact { get { return Pad != null && Hit(Pad.buttonNorth); } }
        public static bool SprintHeld { get { return Pad != null && Pad.leftTrigger.isPressed; } }
        public static bool NextTarget { get { return Pad != null && Hit(Pad.rightTrigger); } }
        public static bool LockOn { get { return Pad != null && Hit(Pad.rightStickButton); } }
        public static bool MissionTab { get { return Pad != null && Hit(Pad.leftStickButton); } }
        public static bool MissionTabHeld { get { return Pad != null && Pad.leftStickButton.isPressed; } }   // hold: grimoire
        public static bool Unmake { get { return Pad != null && Hit(Pad.buttonWest); } }   // grimoire: refund
        public static bool NextAbilityPage { get { return Pad != null && Hit(Pad.leftShoulder); } }
        public static bool NextCanister { get { return Pad != null && Hit(Pad.rightShoulder); } }
        public static bool Bag { get { return Pad != null && Hit(Pad.startButton); } }
        public static bool MenuHeld { get { return Pad != null && Pad.startButton.isPressed; } }
        public static bool Map { get { return Pad != null && Hit(Pad.selectButton); } }
        public static bool DpadUp { get { return Pad != null && Hit(Pad.dpad.up); } }
        public static bool DpadDown { get { return Pad != null && Hit(Pad.dpad.down); } }
        public static bool DpadLeft { get { return Pad != null && Hit(Pad.dpad.left); } }
        public static bool DpadRight { get { return Pad != null && Hit(Pad.dpad.right); } }

        static ButtonControl Slot(int slot)
        {
            if (Pad == null) return null;
            switch (slot)
            {
                case 0: return Pad.dpad.up;
                case 1: return Pad.dpad.right;
                case 2: return Pad.dpad.down;
                case 3: return Pad.dpad.left;
                default: return null;
            }
        }

        public static bool AbilityPressed(int slot) { var b = Slot(slot); return b != null && b.wasPressedThisFrame; }
        public static bool AbilityReleased(int slot) { var b = Slot(slot); return b != null && b.wasReleasedThisFrame; }
#else
        public static Vector2 Move { get { return Vector2.zero; } }
        public static Vector2 Look { get { return Vector2.zero; } }
        public static bool Confirm { get { return false; } }
        public static bool JumpHeld { get { return false; } }
        public static bool Back { get { return false; } }
        public static bool AttackHeld { get { return false; } }
        public static bool Interact { get { return false; } }
        public static bool SprintHeld { get { return false; } }
        public static bool NextTarget { get { return false; } }
        public static bool LockOn { get { return false; } }
        public static bool MissionTab { get { return false; } }
        public static bool MissionTabHeld { get { return false; } }
        public static bool Unmake { get { return false; } }
        public static bool NextAbilityPage { get { return false; } }
        public static bool NextCanister { get { return false; } }
        public static bool Bag { get { return false; } }
        public static bool MenuHeld { get { return false; } }
        public static bool Map { get { return false; } }
        public static bool DpadUp { get { return false; } }
        public static bool DpadDown { get { return false; } }
        public static bool DpadLeft { get { return false; } }
        public static bool DpadRight { get { return false; } }
        public static bool AbilityPressed(int slot) { return false; }
        public static bool AbilityReleased(int slot) { return false; }
#endif
    }
}

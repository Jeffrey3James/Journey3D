using Characters;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Keyboard by default (WASD/arrows, Space attack, Shift or E roll, F interact) plus public methods
    /// for on-screen buttons and sticks: wire UI buttons to PressRoll / PressInteract / SetAttackHeld, a stick to SetMove.
    /// </summary>
    public sealed class PlayerInputSource : MonoBehaviour
    {
        public KeyCode attackKey = KeyCode.Space;
        public KeyCode rollKey = KeyCode.LeftShift;
        public KeyCode altRollKey = KeyCode.E;
        public KeyCode interactKey = KeyCode.F;

        Vector2 uiMove;
        bool uiAttackHeld, uiRoll, uiInteract;

        public void SetMove(Vector2 move) { uiMove = move; }
        public void SetAttackHeld(bool held) { uiAttackHeld = held; }
        public void PressRoll() { uiRoll = true; }
        public void PressInteract() { uiInteract = true; }

        public PlayerInput Read()
        {
            Vector2 move = uiMove;
            bool attack = uiAttackHeld;
            bool roll = uiRoll;
            uiRoll = false;

#if ENABLE_LEGACY_INPUT_MANAGER
            var k = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (k.sqrMagnitude > 0.01f) move = k;
            attack |= Input.GetKey(attackKey);
            roll |= Input.GetKeyDown(rollKey) || Input.GetKeyDown(altRollKey);
#endif
            var stick = Pad.Move;
            if (stick.sqrMagnitude > 0.0001f) move = stick;
            attack |= Pad.Attack || Pad.JumpHeld;     // 2.5D has no jump, so A swings too (like Space)
            roll |= Pad.Roll;
            return new PlayerInput { MoveX = move.x, MoveY = move.y, Attack = attack, Roll = roll };
        }

        public bool ConsumeInteract()
        {
            bool pressed = uiInteract;
            uiInteract = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(interactKey);
#endif
            pressed |= Pad.Interact;
            return pressed;
        }
    }
}

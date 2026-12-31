#if ENABLE_INPUT_SYSTEM
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace GameUnity
{
    /// <summary>
    /// The GameCube adapter (WUP-028, PC mode) is a plain joystick to Unity. This copies it onto a virtual Gamepad with a
    /// fixed mapping, so GamepadInput and cutscenes work unchanged. No setup needed.
    ///
    /// GameCube -> game: A jump/confirm, B roll/back, X interact, R attack, L lock-on, Y next ability page,
    /// D-pad menus (dialogue choices, map zoom), Start bag (hold it for the pause and save menu), C-stick camera.
    /// Hold Z and press: Y / X / A / B abilities 1-4, L sprint (keep holding), R next target, Start map,
    /// D-pad left mission tab. Tap Z for the next canister.
    /// </summary>
    public sealed class GameCubeBridge : MonoBehaviour
    {
        const string Product = "WUP-028";

        // ---- feel: change these if a stick is off
        const float StickRange = 0.75f;     // how far the sticks physically travel; this counts as full tilt
        const float CStickX = 1f;           // set to -1 if the camera turns the wrong way
        const float CStickY = -1f;          // set to 1 if up and down are reversed

        // GameCube control names on this adapter. The right side is what GamepadInput expects for each action.
        const string A = "button2", B = "button3", X = "trigger", Y = "button4", Z = "button8",
                     L = "button5", R = "button6", Start = "button10",
                     DUp = "button13", DRight = "button14", DDown = "button15", DLeft = "button16";

        sealed class Port
        {
            public Gamepad virtualPad;
            public GamepadState last;
        }

        readonly Dictionary<Joystick, Port> ports = new Dictionary<Joystick, Port>();
        readonly HashSet<Joystick> sprinting = new HashSet<Joystick>();   // Z + L started a sprint; it lasts while L is held

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("GameCubeBridge");
            DontDestroyOnLoad(go);
            go.AddComponent<GameCubeBridge>();
        }

        void OnEnable()
        {
            InputSystem.onBeforeUpdate += Mirror;
            InputSystem.onDeviceChange += DeviceChanged;
        }

        void OnDisable()
        {
            InputSystem.onBeforeUpdate -= Mirror;
            InputSystem.onDeviceChange -= DeviceChanged;
            foreach (var port in ports.Values) Remove(port);
            ports.Clear();
        }

        void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            var joystick = device as Joystick;
            if (joystick == null || (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)) return;
            Port port;
            if (!ports.TryGetValue(joystick, out port)) return;
            Remove(port);
            ports.Remove(joystick);
        }

        static void Remove(Port port)
        {
            if (port.virtualPad.added) InputSystem.RemoveDevice(port.virtualPad);
        }

        void Mirror()
        {
            if (InputState.currentUpdateType == InputUpdateType.BeforeRender) return;
            foreach (var joystick in Joystick.all)
            {
                if (joystick.description.product != Product) continue;

                var state = new GamepadState
                {
                    leftStick = Vector2.ClampMagnitude(new Vector2(Read(joystick, "stick/x"), Read(joystick, "stick/y")) / StickRange, 1f),
                  rightStick = Vector2.ClampMagnitude(new Vector2(Read(joystick, "rz") * CStickX, Read(joystick, "z") * CStickY) / StickRange, 1f)
                };
                bool shift = Down(joystick, Z);
                if (shift) state = state.WithButton(GamepadButton.RightShoulder);
                // With Z held the face buttons are sent by where they sit: Y top, X right, A bottom, B left.
                if (Down(joystick, A)) state = state.WithButton(GamepadButton.South);
                if (Down(joystick, B)) state = state.WithButton(shift ? GamepadButton.West : GamepadButton.East);
                if (Down(joystick, R))
                {
                    if (shift) state.rightTrigger = 1f;                                                                           // next target
                    else state = state.WithButton(GamepadButton.West);                                                            // attack
                }
                if (Down(joystick, X)) state = state.WithButton(shift ? GamepadButton.East : GamepadButton.North);                // ability 2 : interact
                if (Down(joystick, Y)) state = state.WithButton(shift ? GamepadButton.North : GamepadButton.LeftShoulder);        // ability 1 : ability page
                bool l = Down(joystick, L);
                if (!l) sprinting.Remove(joystick);
                else if (shift) sprinting.Add(joystick);
                if (sprinting.Contains(joystick)) state.leftTrigger = 1f;                                                         // sprint
                else if (l) state = state.WithButton(GamepadButton.RightStick);                                                   // lock-on
                if (Down(joystick, Start)) state = state.WithButton(shift ? GamepadButton.Select : GamepadButton.Start);          // map : bag
                if (Down(joystick, DUp)) state = state.WithButton(GamepadButton.DpadUp);
                if (Down(joystick, DRight)) state = state.WithButton(GamepadButton.DpadRight);
                if (Down(joystick, DDown)) state = state.WithButton(GamepadButton.DpadDown);
                if (Down(joystick, DLeft)) state = state.WithButton(shift ? GamepadButton.LeftStick : GamepadButton.DpadLeft);     // mission tab : d-pad
                bool pressed = state.buttons != 0 || state.rightTrigger > 0.5f || state.leftTrigger > 0.5f;

                Port port;
                if (!ports.TryGetValue(joystick, out port))
                {
                    // Wait for a real button press: the adapter's empty ports can report stray stick values.
                    if (!pressed) continue;
                    port = new Port { virtualPad = InputSystem.AddDevice<Gamepad>("GameCube" + joystick.deviceId) };
                    ports.Add(joystick, port);
                }
                else if (Same(state, port.last)) continue;   // idle ports never take Gamepad.current from another pad

                port.last = state;
                InputSystem.QueueStateEvent(port.virtualPad, state);
            }
        }

        static bool Same(GamepadState a, GamepadState b)
        {
            return a.buttons == b.buttons && a.leftStick == b.leftStick && a.rightStick == b.rightStick &&
                   a.leftTrigger == b.leftTrigger && a.rightTrigger == b.rightTrigger;
        }

        static bool Down(Joystick joystick, string control) { return Read(joystick, control) > 0.5f; }

        static float Read(Joystick joystick, string control)
        {
            var c = joystick.TryGetChildControl<AxisControl>(control);
            return c != null ? c.ReadValue() : 0f;
        }
    }
}
#endif

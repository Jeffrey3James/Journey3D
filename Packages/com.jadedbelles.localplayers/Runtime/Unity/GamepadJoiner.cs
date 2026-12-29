#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;

namespace JadedBelles.LocalPlayers
{
    /// <summary>
    /// Feeds gamepads into a PlayerRoster. Call Tick once per frame.
    /// Player one is the first pad that presses A or Start. Others join with Start and leave by holding Z/Select + Start.
    /// </summary>
    public sealed class GamepadJoiner
    {
        public readonly PlayerRoster Roster = new PlayerRoster();

        public void Tick()
        {
            // Drop seated pads that are gone.
            for (int i = 0; i < PlayerRoster.MaxPlayers; i++)
            {
                int id;
                if (Roster.TryGetDevice(i, out id) && Pad(i) == null) Roster.Disconnect(id);
            }

            foreach (var pad in Gamepad.all)
            {
                if (Roster.SlotOf(pad.deviceId) >= 0) continue;
                bool first = Roster.State(0) != SlotState.Active;
                if (pad.startButton.wasPressedThisFrame || first && pad.buttonSouth.wasPressedThisFrame)
                    Roster.Join(pad.deviceId);
            }
        }

        public Gamepad Pad(int slot)
        {
            int id;
            if (!Roster.TryGetDevice(slot, out id)) return null;
            foreach (var pad in Gamepad.all)
                if (pad.deviceId == id) return pad;
            return null;
        }
    }
}
#endif

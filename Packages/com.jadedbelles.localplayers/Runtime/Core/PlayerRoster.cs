using System;

namespace JadedBelles.LocalPlayers
{
    public enum SlotState { Empty, Active, Disconnected }

    /// <summary>
    /// Which device is which player. Pure C#: a device is just an int id.
    /// Slot 0 is player one. A player whose controller drops keeps the slot, and the next
    /// controller to join takes it back.
    /// </summary>
    public sealed class PlayerRoster
    {
        public const int MaxPlayers = 4;
        const int None = int.MinValue;

        readonly int[] devices = { None, None, None, None };
        readonly SlotState[] states = new SlotState[MaxPlayers];

        public event Action<int> Joined;        // slot
        public event Action<int> Disconnected;  // slot
        public event Action<int> Left;          // slot

        public SlotState State(int slot) { return states[slot]; }

        public bool TryGetDevice(int slot, out int deviceId)
        {
            deviceId = devices[slot];
            return states[slot] == SlotState.Active;
        }

        public int SlotOf(int deviceId)
        {
            for (int i = 0; i < MaxPlayers; i++)
                if (states[i] == SlotState.Active && devices[i] == deviceId) return i;
            return -1;
        }

        /// <summary>Seats a device: a dropped player's slot first, then the lowest empty one. -1 if full or already seated.</summary>
        public int Join(int deviceId)
        {
            if (SlotOf(deviceId) >= 0) return -1;
            int slot = Find(SlotState.Disconnected);
            if (slot < 0) slot = Find(SlotState.Empty);
            if (slot < 0) return -1;
            devices[slot] = deviceId;
            states[slot] = SlotState.Active;
            if (Joined != null) Joined(slot);
            return slot;
        }

        public void Disconnect(int deviceId)
        {
            int slot = SlotOf(deviceId);
            if (slot < 0) return;
            devices[slot] = None;
            states[slot] = SlotState.Disconnected;
            if (Disconnected != null) Disconnected(slot);
        }

        /// <summary>A guest drops out. Player one cannot leave.</summary>
        public void Leave(int slot)
        {
            if (slot <= 0 || slot >= MaxPlayers || states[slot] == SlotState.Empty) return;
            devices[slot] = None;
            states[slot] = SlotState.Empty;
            if (Left != null) Left(slot);
        }

        int Find(SlotState state)
        {
            for (int i = 0; i < MaxPlayers; i++)
                if (states[i] == state) return i;
            return -1;
        }
    }
}

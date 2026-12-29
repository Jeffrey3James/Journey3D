using System;
using System.Linq;

namespace SaveSystem
{
    public enum SlotState { Empty, Used, Damaged }

    /// <summary>Three fixed save slots on top of the save files: slot1, slot2, slot3.</summary>
    public sealed class SaveSlots
    {
        public const int Count = 3;
        readonly IDataService files;

        public SaveSlots(IDataService files)
        {
            if (files == null) throw new ArgumentNullException("files");
            this.files = files;
        }

        public static string NameFor(int slot)
        {
            if (slot < 1 || slot > Count) throw new ArgumentOutOfRangeException("slot");
            return "slot" + slot;
        }

        public SlotState Read(int slot, out GameData data)
        {
            data = null;
            string name = NameFor(slot);
            if (!files.ListSaves().Contains(name)) return SlotState.Empty;
            try { data = files.Load(name); }
            catch (Exception) { return SlotState.Damaged; }
            if (data == null || !data.hasSave || data.engine == null) { data = null; return SlotState.Damaged; }
            return SlotState.Used;
        }

        public void Write(int slot, GameData data)
        {
            data.playerName = NameFor(slot);
            data.hasSave = true;
            files.Save(data);
        }

        public void Delete(int slot) { files.Delete(NameFor(slot)); }
    }
}

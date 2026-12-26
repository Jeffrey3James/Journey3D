using System;
using System.IO;
using SaveSystem;
using UnityEngine;

namespace GameMenus
{
    public enum SlotPurpose { New, Load, Save }

    /// <summary>The three save slots, for starting, loading, saving and deleting.</summary>
    public static class SlotsScreen
    {
        public static void Show(MenuUi ui, SlotPurpose purpose, Action<int, GameData> picked, Action back)
        {
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 900,
                purpose == SlotPurpose.New ? "New game: choose a slot" : purpose == SlotPurpose.Load ? "Load game" : "Save game");
            Action again = () => Show(ui, purpose, picked, back);

            for (int i = 1; i <= SaveSlots.Count; i++)
            {
                int slot = i;
                GameData data;
                var state = GameSession.Slots.Read(slot, out data);
                var row = ui.Row(p, 72);
                bool canPick = purpose != SlotPurpose.Load || state == SlotState.Used;
                ui.Button(row, Describe(slot, state, data), () =>
                {
                    if (purpose != SlotPurpose.Load && state != SlotState.Empty)
                        ui.Confirm("Overwrite slot " + slot + "?", () => picked(slot, data), again);
                    else picked(slot, data);
                }, canPick);
                ui.Button(row, "Delete", () => ui.Confirm("Delete slot " + slot + "? This cannot be undone.",
                    () => { GameSession.Slots.Delete(slot); again(); }, again), state != SlotState.Empty);
            }
            ui.Button(p, "Back", back);
            ui.FocusFirst();
        }

        static string Describe(int slot, SlotState state, GameData data)
        {
            if (state == SlotState.Empty) return slot + ".  Empty";
            if (state == SlotState.Damaged) return slot + ".  Damaged save";
            var time = TimeSpan.FromSeconds(data.playSeconds);
            string name = data.character == null ? "" : data.character.name;
            int level = data.player == null ? 1 : Mathf.Max(1, data.player.Level);
            return slot + ".  " + name + "  |  Lv " + level + "  |  " + (int)time.TotalHours + "h " + time.Minutes + "m  |  " + data.savedAt;
        }
    }
}

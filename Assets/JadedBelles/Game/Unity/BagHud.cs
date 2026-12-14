using System;
using System.Collections.Generic;
using GameCore;
using InventorySystem;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A bare-bones bag screen (IMGUI, no prefabs). Add it to the same GameObject as EngineHud.
    /// Press the toggle key (default I) or the Bag button to open; Esc or the key closes it.
    /// Shows every bag slot, gold, and worn armor. Armor in the bag can be equipped, worn armor can be taken off.
    /// Self-contained: it only reads and writes engine.Inventory, so EngineHud needs no changes.
    /// </summary>
    public sealed class BagHud : MonoBehaviour
    {
        public KeyCode toggleKey = KeyCode.I;

        bool open;
        Vector2 scroll;
        string message;

        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e == null) return;

            if (open)
            {
                if (e.CutsceneActive) { Close(e); return; }                // the cutscene owns the screen; give input back or it stays frozen afterwards
                if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(KeyCode.Escape)) Close(e);
            }
            else if (Input.GetKeyDown(toggleKey))
            {
                TryOpen(e);
            }
        }

        void TryOpen(GameEngine e)
        {
            // Never open on top of a conversation, shop, stove menu or cutscene.
            if (e.UiBlocking || e.InteractionBusy || e.Conversation.Active) return;
            open = true;
            message = null;
            e.UiBlocking = true;        // freezes player input, same as the stove and shop panels
        }

        void Close(GameEngine e)
        {
            open = false;
            e.UiBlocking = false;
        }

        void OnGUI()
        {
            var e = EngineBootstrap.Engine;
            if (e == null || e.CutsceneActive) return;

            float s = Mathf.Max(1f, Screen.height / 540f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;

            if (!open)
            {
                if (!e.UiBlocking && !e.Conversation.Active &&
                    GUI.Button(new Rect(w - 68, 8, 60, 24), "Bag"))
                    TryOpen(e);
                return;
            }

            DrawBag(e, w, h);
        }

        void DrawBag(GameEngine e, float w, float h)
        {
            var inv = e.Inventory;
            var bag = inv.Bag;

            float pw = Mathf.Min(460f, w - 20f);
            float ph = Mathf.Min(380f, h - 20f);
            var r = new Rect(w * 0.5f - pw * 0.5f, h * 0.5f - ph * 0.5f, pw, ph);
            GUI.Box(r, "Bag");

            GUI.Label(new Rect(r.x + 12, r.y + 24, r.width - 24, 20), "Gold: " + inv.Gold);

            // ---- worn armor ----
            float y = r.y + 46;
            GUI.Label(new Rect(r.x + 12, y, r.width - 24, 20), "Worn");
            y += 20;
            bool anyWorn = false;
            foreach (ArmorSlot slot in InventorySystem.Equipment.Slots)
            {
                string worn = inv.Equipment.Get(slot);
                if (worn == null) continue;
                anyWorn = true;
                GUI.Label(new Rect(r.x + 12, y, r.width - 110, 22), slot + ": " + NameOf(e, worn));
                if (GUI.Button(new Rect(r.xMax - 92, y, 80, 22), "Take off"))
                {
                    message = slot == ArmorSlot.MainHand
                        ? (e.Gear.Player != null ? DescribeWeapon(e.Gear.UnequipToBag(e.Gear.Player)) : "")
                        : Describe(inv.UnequipToBag(slot));
                    break;   // the worn set just changed
                }
                y += 24;
            }
            if (!anyWorn) { GUI.Label(new Rect(r.x + 12, y, r.width - 24, 20), "(nothing)"); y += 22; }

            // ---- bag slots ----
            y += 6;
            GUI.Label(new Rect(r.x + 12, y, r.width - 24, 20), "Items");
            y += 20;

            var filled = new List<int>();
            for (int i = 0; i < bag.Capacity; i++)
                if (!bag[i].IsEmpty) filled.Add(i);

            float listH = r.yMax - 52 - y;
            var view = new Rect(r.x + 12, y, r.width - 24, Mathf.Max(40f, listH));
            var content = new Rect(0, 0, view.width - 18, Mathf.Max(filled.Count, 1) * 26f);

            scroll = GUI.BeginScrollView(view, scroll, content);
            if (filled.Count == 0)
                GUI.Label(new Rect(0, 0, content.width, 22), "The bag is empty.");

            for (int row = 0; row < filled.Count; row++)
            {
                int slotIndex = filled[row];
                var stack = bag[slotIndex];
                var def = e.ItemDb.Get(stack.ItemId);
                string name = def != null ? def.Name : stack.ItemId;
                string cat = def != null ? "  (" + def.Category + ")" : "";

                GUI.Label(new Rect(0, row * 26, content.width - 80, 22), name + "  x" + stack.Quantity + cat);

                if (def != null && def.Category == ItemCategory.Armor &&
                    GUI.Button(new Rect(content.width - 72, row * 26, 70, 22), "Equip"))
                {
                    message = Describe(inv.EquipFromBag(slotIndex));
                    break;   // the bag just changed; redraw next frame
                }
                if (def != null && def.Category == ItemCategory.Weapon && e.Gear.IsWeaponItem(stack.ItemId) && e.Gear.Player != null &&
                    GUI.Button(new Rect(content.width - 72, row * 26, 70, 22), "Equip"))
                {
                    var owned = e.Gear.InBag(stack.ItemId);
                    if (owned.Count > 0) message = DescribeWeapon(e.Gear.EquipFromBag(e.Gear.Player, owned[0]));
                    break;
                }
            }
            GUI.EndScrollView();

            if (!string.IsNullOrEmpty(message))
                GUI.Label(new Rect(r.x + 12, r.yMax - 50, r.width - 24, 20), message);

            if (GUI.Button(new Rect(r.x + 12, r.yMax - 28, r.width - 24, 22), "Close"))
                Close(e);
        }

        static string NameOf(GameEngine e, string id)
        {
            var def = e.ItemDb.Get(id);
            return def != null ? def.Name : id;
        }

        static string DescribeWeapon(global::Game.WeaponBridge.WeaponEquipResult r)
        {
            switch (r)
            {
                case global::Game.WeaponBridge.WeaponEquipResult.Success: return "";
                case global::Game.WeaponBridge.WeaponEquipResult.LevelTooLow: return "You aren't high enough level for that weapon.";
                case global::Game.WeaponBridge.WeaponEquipResult.BagFull: return "No room in the bag.";
                default: return "That can't be equipped.";
            }
        }

        static string Describe(EquipResult result)
        {
            switch (result)
            {
                case EquipResult.Success: return "";
                case EquipResult.BagFull: return "No room in the bag.";
                case EquipResult.NotArmor: return "That can't be worn.";
                case EquipResult.WrongSlot: return "Wrong slot.";
                case EquipResult.UnknownItem: return "Unknown item.";
                default: return "";
            }
        }
    }
}

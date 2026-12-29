using System;
using Settings;
using UnityEngine;

namespace GameMenus
{
    /// <summary>Sound, accessibility and display, shared by the main menu and the pause menu.</summary>
    public static class SettingsScreen
    {
        enum Tab { Sound, Accessibility, Display }

        public static void Show(MenuUi ui, Action back) { Show(ui, back, Tab.Sound); }

        static void Show(MenuUi ui, Action back, Tab tab)
        {
            ui.Clear();
            var d = GameSettings.Data;
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 860, "Settings");
            var tabs = ui.Row(p);
            foreach (Tab t in Enum.GetValues(typeof(Tab)))
            {
                var next = t;
                ui.Button(tabs, t == tab ? "[ " + t + " ]" : t.ToString(), () => Show(ui, back, next));
            }

            if (tab == Tab.Sound)
            {
                Percent(ui, p, "Master", () => d.master, v => d.master = v);
                Percent(ui, p, "Music", () => d.music, v => d.music = v);
                Percent(ui, p, "Effects", () => d.effects, v => d.effects = v);
                Percent(ui, p, "Voice", () => d.voice, v => d.voice = v);
            }
            else if (tab == Tab.Accessibility)
            {
                ui.Picker(p, "Color blind mode", () => d.colorBlind.ToString(), s => { d.colorBlind = (ColorBlindMode)(((int)d.colorBlind + s + 4) % 4); GameSettings.Apply(); });
                Percent(ui, p, "Correction strength", () => d.colorBlindStrength, v => d.colorBlindStrength = v);
                Number(ui, p, "Brightness", () => d.brightness, v => d.brightness = v, -1f, 1f, 0.1f, v => v.ToString("+0.0;-0.0;0"));
                // Text size and contrast redraw the screen so the change shows at once.
                ui.Picker(p, "Menu text size", () => Mathf.RoundToInt(d.textScale * 100) + "%", s => { d.textScale = Mathf.Clamp(d.textScale + s * 0.25f, 1f, 1.5f); GameSettings.Apply(); Show(ui, back, tab); });
                Toggle(ui, p, "High contrast menus", () => d.highContrast, v => { d.highContrast = v; Show(ui, back, tab); });
                Number(ui, p, "Camera sensitivity", () => d.cameraSensitivity, v => d.cameraSensitivity = v, 0.25f, 3f, 0.25f, v => v.ToString("0.00") + "x");
                Toggle(ui, p, "Invert camera up/down", () => d.invertY, v => d.invertY = v);
                Toggle(ui, p, "Sprint is a toggle", () => d.toggleSprint, v => d.toggleSprint = v);
            }
            else
            {
                Toggle(ui, p, "Fullscreen", () => d.fullscreen, v => d.fullscreen = v);
                Toggle(ui, p, "V-Sync", () => d.vsync, v => d.vsync = v);
                var names = QualitySettings.names;
                ui.Picker(p, "Quality", () => names[d.quality >= 0 && d.quality < names.Length ? d.quality : QualitySettings.GetQualityLevel()], s =>
                {
                    int now = d.quality >= 0 ? d.quality : QualitySettings.GetQualityLevel();
                    d.quality = (now + s + names.Length) % names.Length;
                    GameSettings.Apply();
                });
            }

            ui.Button(p, "Reset to defaults", () => { GameSettings.Reset(); Show(ui, back, tab); });
            ui.Button(p, "Back", () => { GameSettings.Save(); back(); });
            ui.FocusFirst();
        }

        static void Percent(MenuUi ui, Transform p, string name, Func<float> get, Action<float> set)
        {
            Number(ui, p, name, get, set, 0f, 1f, 0.1f, v => Mathf.RoundToInt(v * 100) + "%");
        }

        static void Number(MenuUi ui, Transform p, string name, Func<float> get, Action<float> set, float min, float max, float step, Func<float, string> text)
        {
            ui.Picker(p, name, () => text(get()), s =>
            {
                float v = Mathf.Round((get() + s * step) / step) * step;
                set(Mathf.Clamp(v, min, max));
                GameSettings.Apply();
            });
        }

        static void Toggle(MenuUi ui, Transform p, string name, Func<bool> get, Action<bool> set)
        {
            ui.Picker(p, name, () => get() ? "On" : "Off", s => { set(!get()); GameSettings.Apply(); });
        }
    }
}

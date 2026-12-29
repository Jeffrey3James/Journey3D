using System;
using GameUnity;
using UnityEngine;

namespace Settings
{
    [Serializable]
    public sealed class SettingsData
    {
        public float master = 1f, music = 0.8f, effects = 1f, voice = 1f;
        public ColorBlindMode colorBlind = ColorBlindMode.Off;
        public float colorBlindStrength = 1f;
        public float brightness = 0f;            // exposure, -1..1
        public float textScale = 1f;             // menu text, 1..1.5
        public bool highContrast;
        public float cameraSensitivity = 1f;
        public bool invertY;
        public bool toggleSprint;
        public bool fullscreen = true;
        public bool vsync = true;
        public int quality = -1;                 // -1 = leave the project's default
    }

    /// <summary>One set of settings for every save slot. Stored in PlayerPrefs.</summary>
    public static class GameSettings
    {
        const string Key = "journey3d.settings";
        static SettingsData data;

        public static event Action Changed;

        public static SettingsData Data
        {
            get
            {
                if (data == null)
                {
                    var json = PlayerPrefs.GetString(Key, "");
                    try { data = string.IsNullOrEmpty(json) ? new SettingsData() : JsonUtility.FromJson<SettingsData>(json); }
                    catch (ArgumentException) { data = new SettingsData(); }   // a damaged entry falls back to defaults
                }
                return data;
            }
        }

        /// <summary>Call after changing Data.</summary>
        public static void Apply()
        {
            var d = Data;
            AudioListener.volume = d.master;
            PlayerInputSource3D.LookScale = d.cameraSensitivity;
            PlayerInputSource3D.InvertY = d.invertY;
            PlayerInputSource3D.ToggleSprint = d.toggleSprint;
            QualitySettings.vSyncCount = d.vsync ? 1 : 0;
            if (d.quality >= 0 && d.quality < QualitySettings.names.Length && d.quality != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(d.quality, true);
            if (Screen.fullScreen != d.fullscreen) Screen.fullScreen = d.fullscreen;
            if (Changed != null) Changed();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            data = new SettingsData();
            Apply();
            Save();
        }
    }
}

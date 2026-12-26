using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Settings
{
    /// <summary>
    /// Created by itself and kept for the whole game: applies the colour-blind and brightness post-processing
    /// and picks up new AudioSources. Screen-space overlay UI is drawn after post-processing, so it is not filtered.
    /// </summary>
    public sealed class SettingsRunner : MonoBehaviour
    {
        ChannelMixer mixer;
        ColorAdjustments color;
        float nextScan;
        readonly HashSet<int> seen = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Settings");
            DontDestroyOnLoad(go);
            go.AddComponent<SettingsRunner>();
        }

        void Awake()
        {
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            mixer = profile.Add<ChannelMixer>(false);
            color = profile.Add<ColorAdjustments>(false);
            volume.sharedProfile = profile;
            GameSettings.Changed += ApplyPicture;
            GameSettings.Apply();
        }

        void OnDestroy() { GameSettings.Changed -= ApplyPicture; }

        void ApplyPicture()
        {
            var d = GameSettings.Data;
            bool on = d.colorBlind != ColorBlindMode.Off;
            var m = ColorBlindMath.Correction(d.colorBlind, d.colorBlindStrength);
            var rows = new[]
            {
                new[] { mixer.redOutRedIn, mixer.redOutGreenIn, mixer.redOutBlueIn },
                new[] { mixer.greenOutRedIn, mixer.greenOutGreenIn, mixer.greenOutBlueIn },
                new[] { mixer.blueOutRedIn, mixer.blueOutGreenIn, mixer.blueOutBlueIn },
            };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    rows[r][c].overrideState = on;
                    rows[r][c].value = Mathf.Clamp(m[r, c] * 100f, -200f, 200f);
                }
            color.postExposure.overrideState = !Mathf.Approximately(d.brightness, 0f);
            color.postExposure.value = d.brightness;
            nextScan = 0f;
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;

            var d = GameSettings.Data;
            var cam = Camera.main;
            if (cam != null && (d.colorBlind != ColorBlindMode.Off || !Mathf.Approximately(d.brightness, 0f)))
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!seen.Add(source.GetInstanceID())) continue;
                bool tagged = false;
                foreach (var c in source.GetComponents<AudioChannel>()) tagged |= c.source == source;
                if (!tagged) AudioChannel.Tag(source, source.loop ? Channel.Music : Channel.Effects);
            }
        }
    }
}

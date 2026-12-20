using System;
using Cutscenes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Cutscenes.Runtime
{
    /// <summary>Composition root: builds the pure C# player and connects it to the scene.</summary>
    public sealed class CutsceneBootstrapper : MonoBehaviour
    {
        private const string AudioPrefKey = "cutscenes.audioEnabled";

        [Header("Layer")]
        [SerializeField] private UnityCutsceneView view;
        [Tooltip("Optional. The UI Toolkit version of the view (Synty Interface look). When set it is used instead of the uGUI view above, and its own Skip / Audio buttons are wired.")]
        [SerializeField] private ToolkitCutsceneView toolkitView;
        [Tooltip("Optional. Leave empty for silent cutscenes.")]
        [SerializeField] private UnityCutsceneAudio audioOutput;

        [Header("Playback")]
        [SerializeField] private CutsceneAsset startingCutscene;
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private float charactersPerSecond = 40f;
        [Tooltip("Used until the player changes the toggle; after that their choice is saved.")]
        [SerializeField] private bool audioEnabledByDefault = true;

        [Header("Buttons (all optional)")]
        [SerializeField] private Button advanceButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button audioButton;
        [SerializeField] private TMP_Text audioButtonLabel;

        [SerializeField] private UnityEvent onCutsceneEnded = new UnityEvent();

        private CutscenePlayer _player;

        public event Action<CutsceneEndReason> CutsceneEnded;

        public bool IsPlaying => _player != null && _player.IsPlaying;

        public bool AudioEnabled
        {
            get => EnsurePlayer() != null ? _player.AudioEnabled : SavedAudioEnabled();
            set
            {
                if (EnsurePlayer() != null) _player.AudioEnabled = value;
                PlayerPrefs.SetInt(AudioPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
                RefreshAudioLabel(value);
            }
        }

        private void Awake()
        {
            EnsurePlayer();
            if (advanceButton != null) advanceButton.onClick.AddListener(Advance);
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
            if (audioButton != null) audioButton.onClick.AddListener(ToggleAudio);
            if (toolkitView != null)
            {
                toolkitView.AdvanceClicked += Advance;
                toolkitView.SkipClicked += Skip;
                toolkitView.AudioClicked += ToggleAudio;
            }
            RefreshAudioLabel(AudioEnabled);
        }

        private void Start()
        {
            // Don't interrupt a cutscene another script already started.
            if (playOnStart && startingCutscene != null && !IsPlaying) Play(startingCutscene);
        }

        private void Update() => _player?.Tick(Time.unscaledDeltaTime);

        private void OnDestroy()
        {
            if (advanceButton != null) advanceButton.onClick.RemoveListener(Advance);
            if (skipButton != null) skipButton.onClick.RemoveListener(Skip);
            if (audioButton != null) audioButton.onClick.RemoveListener(ToggleAudio);
            if (toolkitView != null)
            {
                toolkitView.AdvanceClicked -= Advance;
                toolkitView.SkipClicked -= Skip;
                toolkitView.AudioClicked -= ToggleAudio;
            }
        }

        public bool Play(CutsceneAsset asset)
        {
            if (asset == null)
            {
                Debug.LogWarning("Cutscene not played: no asset was given.", this);
                return false;
            }
            if (EnsurePlayer() == null) return false;

            var content = asset.Build();
            if (content.Script.Lines.Count == 0)
            {
                Debug.LogWarning($"Cutscene '{asset.name}' has no lines.", asset);
                return false;
            }

            if (toolkitView != null) toolkitView.SetContent(content);
            else view.SetContent(content);
            if (audioOutput != null) audioOutput.SetContent(content);
            return _player.Play(content.Script);
        }

        public void Advance() => _player?.Advance();
        public void Skip() => _player?.Skip();
        public void ToggleAudio() => AudioEnabled = !AudioEnabled;

        // Lazy, so Play() works even if called before this component's Awake.
        private CutscenePlayer EnsurePlayer()
        {
            if (_player != null) return _player;

            if (view == null && toolkitView == null)
            {
                Debug.LogError("CutsceneBootstrapper needs a UnityCutsceneView or a ToolkitCutsceneView.", this);
                return null;
            }
            ICutsceneView activeView = toolkitView != null ? (ICutsceneView)toolkitView : view;

            // Explicit check: an empty Unity reference is not always a true C# null.
            ICutsceneAudio audio = null;
            if (audioOutput != null) audio = audioOutput;

            _player = new CutscenePlayer(activeView, audio, SavedAudioEnabled())
            {
                CharactersPerSecond = charactersPerSecond
            };
            _player.Ended += HandleEnded;
            _player.AudioFailed += e => Debug.LogWarning($"Cutscene audio failed: {e.Message}", this);
            activeView.Hide();
            if (toolkitView != null && view != null) view.Hide();   // the old uGUI view stays out of the way
            return _player;
        }

        private bool SavedAudioEnabled() =>
            PlayerPrefs.GetInt(AudioPrefKey, audioEnabledByDefault ? 1 : 0) == 1;

        private void RefreshAudioLabel(bool enabledNow)
        {
            string label = enabledNow ? "Audio: On" : "Audio: Off";
            if (audioButtonLabel != null) audioButtonLabel.text = label;
            if (toolkitView != null) toolkitView.SetAudioLabel(label);
        }

        private void HandleEnded(CutsceneEndReason reason)
        {
            CutsceneEnded?.Invoke(reason);
            onCutsceneEnded.Invoke();
        }
    }
}

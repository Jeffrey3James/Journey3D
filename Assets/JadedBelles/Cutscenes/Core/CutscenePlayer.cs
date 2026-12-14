using System;

namespace Cutscenes.Core
{
    public enum CutsceneEndReason { Completed, Skipped, Stopped }

    /// <summary>Drives a cutscene: line order, typewriter reveal and audio. Call Tick every frame.</summary>
    public sealed class CutscenePlayer
    {
        private readonly ICutsceneView _view;
        private readonly ICutsceneAudio _audio;

        private CutsceneScript _script;
        private bool _audioEnabled;
        private double _revealed;

        public event Action<CutsceneEndReason> Ended;

        /// <summary>Raised if the audio backend throws. The cutscene keeps running.</summary>
        public event Action<Exception> AudioFailed;

        /// <summary>Typewriter speed. Zero or less shows each line instantly.</summary>
        public float CharactersPerSecond { get; set; } = 40f;

        public bool IsPlaying => _script != null;
        public int LineIndex { get; private set; } = -1;
        public int VisibleCharacters { get; private set; }

        public bool IsLineFullyRevealed =>
            IsPlaying && VisibleCharacters >= CurrentLine.Text.Length;

        public CutsceneLine CurrentLine => IsPlaying ? _script.Lines[LineIndex] : null;

        public CutscenePlayer(ICutsceneView view, ICutsceneAudio audio = null, bool audioEnabled = true)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _audio = audio ?? new NullCutsceneAudio();
            _audioEnabled = audioEnabled;
        }

        /// <summary>
        /// Turning audio off silences everything at once. Turning it on mid-scene restarts
        /// the music; voice resumes from the next line.
        /// </summary>
        public bool AudioEnabled
        {
            get => _audioEnabled;
            set
            {
                if (_audioEnabled == value) return;
                _audioEnabled = value;

                if (!value) StopAllAudio();
                else if (IsPlaying) StartMusic();
            }
        }

        /// <summary>Starts a cutscene, replacing any that is running. False if there is nothing to play.</summary>
        public bool Play(CutsceneScript script)
        {
            if (script == null || script.Lines.Count == 0) return false;

            if (IsPlaying)
            {
                End(CutsceneEndReason.Stopped);
                if (IsPlaying) return false; // an Ended handler started another one
            }

            _script = script;
            LineIndex = 0;
            _view.Show(script);
            if (_audioEnabled) StartMusic();
            EnterLine();
            return true;
        }

        public void Tick(float deltaTime)
        {
            // "!(x > 0)" also rejects NaN.
            if (!IsPlaying || IsLineFullyRevealed || !(deltaTime > 0f)) return;

            int length = CurrentLine.Text.Length;
            if (CharactersPerSecond > 0f)
                _revealed = Math.Min(length, _revealed + (double)deltaTime * CharactersPerSecond);
            else
                _revealed = length;

            SetVisible((int)_revealed);
        }

        /// <summary>First press completes the current line, the next press moves on.</summary>
        public void Advance()
        {
            if (!IsPlaying) return;

            if (!IsLineFullyRevealed)
            {
                _revealed = CurrentLine.Text.Length;
                SetVisible(CurrentLine.Text.Length);
            }
            else if (LineIndex + 1 < _script.Lines.Count)
            {
                LineIndex++;
                EnterLine();
            }
            else
            {
                End(CutsceneEndReason.Completed);
            }
        }

        public void Skip() => End(CutsceneEndReason.Skipped);

        public void Stop() => End(CutsceneEndReason.Stopped);

        private void EnterLine()
        {
            var line = CurrentLine;
            _revealed = 0;
            VisibleCharacters = 0;

            _view.ShowLine(_script, LineIndex);
            SetVisible(CharactersPerSecond > 0f ? 0 : line.Text.Length);

            // Always cut the previous voice, even if this line has none.
            Safely(_audio.StopVoice);
            if (_audioEnabled && !string.IsNullOrEmpty(line.VoiceKey))
                Safely(() => _audio.PlayVoice(line.VoiceKey));
        }

        private void End(CutsceneEndReason reason)
        {
            if (!IsPlaying) return;

            // Reset state before notifying, so a handler can safely start the next cutscene.
            _script = null;
            LineIndex = -1;
            VisibleCharacters = 0;

            StopAllAudio();
            _view.Hide();
            Ended?.Invoke(reason);
        }

        private void SetVisible(int count)
        {
            VisibleCharacters = count;
            _view.SetVisibleCharacters(count);
        }

        private void StartMusic()
        {
            var key = _script.MusicKey;
            if (!string.IsNullOrEmpty(key)) Safely(() => _audio.PlayMusic(key));
        }

        private void StopAllAudio()
        {
            Safely(_audio.StopVoice);
            Safely(_audio.StopMusic);
        }

        private void Safely(Action audioCall)
        {
            try { audioCall(); }
            catch (Exception e) { AudioFailed?.Invoke(e); }
        }
    }
}

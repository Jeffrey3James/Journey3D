namespace Cutscenes.Core
{
    public interface ICutsceneView
    {
        void Show(CutsceneScript script);
        void ShowLine(CutsceneScript script, int lineIndex);
        void SetVisibleCharacters(int count);
        void Hide();
    }

    /// <summary>Implementations must treat a null or unknown key as "play nothing".</summary>
    public interface ICutsceneAudio
    {
        void PlayMusic(string key);
        void StopMusic();
        void PlayVoice(string key);
        void StopVoice();
    }

    /// <summary>Used when there is no audio backend at all.</summary>
    public sealed class NullCutsceneAudio : ICutsceneAudio
    {
        public void PlayMusic(string key) { }
        public void StopMusic() { }
        public void PlayVoice(string key) { }
        public void StopVoice() { }
    }
}

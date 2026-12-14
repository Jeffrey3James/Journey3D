using System;

namespace SceneSystem
{
    /// <summary>Loads and unloads scenes additively. Callbacks fire when the operation is finished.</summary>
    public interface ISceneLoader
    {
        void Load(SceneId scene, Action onLoaded);
        void Unload(SceneId scene, Action onUnloaded);
    }

    /// <summary>Screen fade. Screen is assumed black after FadeOut and clear after FadeIn.</summary>
    public interface IScreenFader
    {
        void FadeOut(Action onDone);
        void FadeIn(Action onDone);
    }

    /// <summary>Moves the player to a named spawn point in the currently loaded scene.</summary>
    public interface ISpawnPlacer
    {
        void Place(SpawnId spawn);
    }
}

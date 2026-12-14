using System;
using System.Collections.Generic;

namespace SceneSystem
{
    /// <summary>
    /// Orchestrates scene transitions: fade out -> load new -> unload old -> place player -> fade in.
    /// Pure C#. All engine work happens through ISceneLoader / IScreenFader / ISpawnPlacer.
    /// </summary>
    public sealed class SceneFlow
    {
        readonly ISceneLoader _loader;
        readonly IScreenFader _fader;
        readonly ISpawnPlacer _placer;
        readonly Stack<SceneLocation> _returnStack = new Stack<SceneLocation>();

        public SceneLocation Current { get; private set; }
        public bool HasScene { get; private set; }
        public bool IsTransitioning { get; private set; }
        /// <summary>How many Enter transitions deep the player is (0 = in the overworld).</summary>
        public int ReturnDepth => _returnStack.Count;

        /// <summary>Raised just before the current scene goes away. Last chance to save per-scene state.</summary>
        public event Action<SceneId> SceneUnloading;
        /// <summary>Raised after the new scene is loaded and the player is placed, before fade-in. Snap the camera here.</summary>
        public event Action<SceneId> SceneLoaded;

        public SceneFlow(ISceneLoader loader, IScreenFader fader, ISpawnPlacer placer)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _fader = fader ?? throw new ArgumentNullException(nameof(fader));
            _placer = placer ?? throw new ArgumentNullException(nameof(placer));
        }

        // ---------- Boot / save-load ----------

        public void Boot(SceneLocation start, Action done = null)
            => Boot(new SceneFlowSnapshot(start, null), done);

        /// <summary>Loads the first scene (new game or from a save). Screen is assumed black until this finishes.</summary>
        public void Boot(SceneFlowSnapshot snapshot, Action done = null)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (IsTransitioning) return;
            IsTransitioning = true;

            _returnStack.Clear();
            foreach (var r in snapshot.Returns) _returnStack.Push(r); // bottom first -> top last

            SceneLocation start = snapshot.Current;
            _loader.Load(start.Scene, () =>
            {
                Current = start;
                HasScene = true;
                _placer.Place(start.Spawn);
                SceneLoaded?.Invoke(start.Scene);
                _fader.FadeIn(() =>
                {
                    IsTransitioning = false;
                    done?.Invoke();
                });
            });
        }

        public SceneFlowSnapshot Snapshot()
        {
            SceneLocation[] top = _returnStack.ToArray(); // top first
            Array.Reverse(top);                           // bottom first
            return new SceneFlowSnapshot(Current, top);
        }

        // ---------- Transitions ----------

        /// <summary>Starts a transition. Returns false (and does nothing) if one is already running or it is invalid.</summary>
        public bool Go(SceneTransition t)
        {
            if (!HasScene || IsTransitioning) return false;

            SceneLocation dest;
            if (t.Kind == TransitionKind.Exit)
            {
                if (_returnStack.Count == 0) return false;
                dest = _returnStack.Peek();
            }
            else
            {
                if (t.Target == SceneId.None) return false;
                dest = new SceneLocation(t.Target, t.TargetSpawn);
            }

            IsTransitioning = true;
            SceneId from = Current.Scene;
            bool sameScene = dest.Scene == from;

            RunFade(t.Style, true, () =>
            {
                if (!sameScene) SceneUnloading?.Invoke(from);

                Action finish = () =>
                {
                    // Commit the stack change only once we've actually arrived.
                    if (t.Kind == TransitionKind.Enter) _returnStack.Push(new SceneLocation(from, t.ReturnSpawn));
                    else if (t.Kind == TransitionKind.Exit) _returnStack.Pop();

                    Current = dest;
                    _placer.Place(dest.Spawn);
                    SceneLoaded?.Invoke(dest.Scene);
                    RunFade(t.Style, false, () => IsTransitioning = false);
                };

                if (sameScene) finish();
                else _loader.Load(dest.Scene, () => _loader.Unload(from, finish));
            });
            return true;
        }

        void RunFade(TransitionStyle style, bool fadeOut, Action next)
        {
            if (style == TransitionStyle.Cut) { next(); return; }
            if (fadeOut) _fader.FadeOut(next); else _fader.FadeIn(next);
        }
    }
}

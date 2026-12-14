using System;
using System.Collections.Generic;

namespace SceneSystem
{
    /// <summary>
    /// Per-scene persistent facts. Scenes reload fresh every visit, so anything that must
    /// persist (boss dead, chest opened, enemy respawn timer) is stored here, keyed by SceneId
    /// plus a stable int ObjectId that you assign to each placed object in the scene.
    /// </summary>
    public sealed class SceneStateStore
    {
        sealed class SceneState
        {
            public readonly HashSet<int> Cleared = new HashSet<int>();
            public readonly Dictionary<int, double> RespawnAt = new Dictionary<int, double>();
        }

        readonly Dictionary<SceneId, SceneState> _states = new Dictionary<SceneId, SceneState>();

        SceneState Get(SceneId scene)
        {
            if (!_states.TryGetValue(scene, out var s)) { s = new SceneState(); _states[scene] = s; }
            return s;
        }

        // ----- Permanent (boss dead, chest opened, door unlocked) -----

        public bool IsCleared(SceneId scene, int objectId) => Get(scene).Cleared.Contains(objectId);
        public void SetCleared(SceneId scene, int objectId) => Get(scene).Cleared.Add(objectId);

        // ----- Timed (enemy respawns). Times are in your own game-time units. -----

        public void StartRespawn(SceneId scene, int objectId, double readyAtGameTime)
            => Get(scene).RespawnAt[objectId] = readyAtGameTime;

        /// <summary>True if the object has no timer or its timer has elapsed (so it should spawn).</summary>
        public bool IsReady(SceneId scene, int objectId, double nowGameTime)
        {
            var s = Get(scene);
            if (!s.RespawnAt.TryGetValue(objectId, out double readyAt)) return true;
            if (nowGameTime < readyAt) return false;
            s.RespawnAt.Remove(objectId);
            return true;
        }

        // ----- Save / load (lists, not dictionaries, so JsonUtility can serialize it) -----

        [Serializable] public class TimerEntry { public int ObjectId; public double ReadyAt; }
        [Serializable]
        public class SceneEntry
        {
            public SceneId Scene;
            public List<int> Cleared = new List<int>();
            public List<TimerEntry> Timers = new List<TimerEntry>();
        }
        [Serializable] public class Snapshot { public List<SceneEntry> Scenes = new List<SceneEntry>(); }

        public Snapshot Export()
        {
            var snap = new Snapshot();
            foreach (var kv in _states)
            {
                var e = new SceneEntry { Scene = kv.Key };
                e.Cleared.AddRange(kv.Value.Cleared);
                foreach (var t in kv.Value.RespawnAt)
                    e.Timers.Add(new TimerEntry { ObjectId = t.Key, ReadyAt = t.Value });
                snap.Scenes.Add(e);
            }
            return snap;
        }

        public void Import(Snapshot snap)
        {
            _states.Clear();
            if (snap == null) return;
            foreach (var e in snap.Scenes)
            {
                var s = Get(e.Scene);
                foreach (int id in e.Cleared) s.Cleared.Add(id);
                foreach (var t in e.Timers) s.RespawnAt[t.ObjectId] = t.ReadyAt;
            }
        }
    }
}

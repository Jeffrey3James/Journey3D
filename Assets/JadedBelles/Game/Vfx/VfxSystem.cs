using System;
using System.Collections.Generic;

namespace Game.Vfx
{
    /// <summary>
    /// The one place effects are asked for. It decides whether an effect plays (known id, spam guard, budget), how long it lives,
    /// and when it goes. It never touches the engine: that is the IVfxBackend.
    ///
    /// Ids are dotted, and fall back toward the front: "hit.fire.big" uses the def "hit.fire.big", else "hit.fire", else "hit".
    /// So code can be specific today and art can catch up later.
    /// </summary>
    public sealed class VfxSystem
    {
        sealed class Live
        {
            public int Instance;
            public VfxDef Def;
            public string Id;
            public int Anchor;
            public float Age;
        }

        readonly Dictionary<string, VfxDef> defs = new Dictionary<string, VfxDef>();
        readonly List<Live> live = new List<Live>();   // oldest first
        readonly Dictionary<KeyValuePair<string, int>, float> lastPlayed = new Dictionary<KeyValuePair<string, int>, float>();
        readonly HashSet<string> reportedMissing = new HashSet<string>();
        IVfxBackend backend;
        float time;
        int next = 1;

        /// <summary>Most effects alive at once, all kinds together.</summary>
        public int Budget = 64;

        /// <summary>Raised once per id that has no def, so typos show up.</summary>
        public event Action<string> Missing;

        public VfxSystem(IVfxBackend backend = null) { this.backend = backend; }

        /// <summary>Changing the backend drops everything that was playing on the old one.</summary>
        public IVfxBackend Backend
        {
            get { return backend; }
            set { if (backend == value) return; StopAll(); backend = value; }
        }

        public int LiveCount { get { return live.Count; } }

        /// <summary>Adds an effect kind, replacing one with the same id.</summary>
        public void Register(VfxDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) throw new ArgumentException("A VfxDef needs an id.");
            defs[def.Id] = def;
        }

        public VfxDef Resolve(string id)
        {
            while (!string.IsNullOrEmpty(id))
            {
                VfxDef def;
                if (defs.TryGetValue(id, out def)) return def;
                int dot = id.LastIndexOf('.');
                id = dot > 0 ? id.Substring(0, dot) : null;
            }
            return null;
        }

        public VfxHandle Play(VfxRequest request)
        {
            if (backend == null || string.IsNullOrEmpty(request.Id)) return default(VfxHandle);

            var def = Resolve(request.Id);
            if (def == null)
            {
                if (reportedMissing.Add(request.Id) && Missing != null) Missing(request.Id);
                return default(VfxHandle);
            }
            if (request.Scale <= 0f) request.Scale = 1f;

            var key = new KeyValuePair<string, int>(request.Id, request.Anchor);
            float last;
            if (def.MinInterval > 0f && lastPlayed.TryGetValue(key, out last) && time - last < def.MinInterval) return default(VfxHandle);

            if (!MakeRoom(def)) return default(VfxHandle);

            int instance = next++;
            if (!backend.Spawn(instance, def, request)) return default(VfxHandle);
            live.Add(new Live { Instance = instance, Def = def, Id = request.Id, Anchor = request.Anchor });
            if (def.MinInterval > 0f) lastPlayed[key] = time;
            return new VfxHandle(instance);
        }

        public bool IsPlaying(VfxHandle handle) { return IndexOf(handle) >= 0; }

        public void Move(VfxHandle handle, VfxPoint position, VfxPoint direction)
        {
            if (IndexOf(handle) >= 0) backend.Move(handle.Value, position, direction);
        }

        public void Stop(VfxHandle handle, bool immediate = false)
        {
            int i = IndexOf(handle);
            if (i >= 0) RemoveAt(i, immediate);
        }

        /// <summary>Everything stuck to one anchor. loopsOnly leaves one-shots (a death burst) to finish.</summary>
        public void StopAnchor(int anchor, bool loopsOnly = false, bool immediate = false)
        {
            if (anchor == 0) return;
            for (int i = live.Count - 1; i >= 0; i--)
                if (live[i].Anchor == anchor && (!loopsOnly || live[i].Def.Loops)) RemoveAt(i, immediate);
        }

        public void StopAll()
        {
            for (int i = live.Count - 1; i >= 0; i--) RemoveAt(i, true);
            lastPlayed.Clear();
        }

        public void Tick(float dt)
        {
            time += dt;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                if (l.Def.Loops) continue;
                l.Age += dt;
                if (l.Age >= l.Def.Duration) RemoveAt(i, false);
            }
        }

        bool MakeRoom(VfxDef def)
        {
            if (def.MaxLive > 0)
            {
                int count = 0, oldest = -1;
                for (int i = 0; i < live.Count; i++)
                    if (live[i].Def == def) { count++; if (oldest < 0) oldest = i; }
                if (count >= def.MaxLive) RemoveAt(oldest, true);
            }
            if (live.Count < Budget) return true;

            int victim = -1;
            for (int i = 0; i < live.Count; i++)
                if (victim < 0 || live[i].Def.Priority < live[victim].Def.Priority) victim = i;
            if (victim < 0 || live[victim].Def.Priority > def.Priority) return false;
            RemoveAt(victim, true);
            return true;
        }

        int IndexOf(VfxHandle handle)
        {
            if (!handle.IsValid) return -1;
            for (int i = 0; i < live.Count; i++)
                if (live[i].Instance == handle.Value) return i;
            return -1;
        }

        void RemoveAt(int i, bool immediate)
        {
            int instance = live[i].Instance;
            live.RemoveAt(i);
            if (backend != null) backend.Release(instance, immediate);
        }
    }
}

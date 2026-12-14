using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Spawning
{
    /// <summary>
    /// What the game engine must provide so the spawn system can work with real objects. In Unity, T is a GameObject
    /// and the host instantiates, enables and disables it. In tests, T is a plain class.
    /// All four are called by SpawnSystem only; nothing else touches pooled instances.
    /// </summary>
    public interface ISpawnHost<T> where T : class
    {
        /// <summary>Build a new instance, ready to sleep. Return null if it can't be made.</summary>
        T Create(SpawnKind kind);
        /// <summary>Put it in the world: position, level, wake it up, reset everything left over from its last life.</summary>
        void Activate(T instance, SpawnRequest request);
        /// <summary>Put it to sleep (hide, stop, park). It will be reused.</summary>
        void Deactivate(T instance);
        /// <summary>Throw it away for good (pool overflow, shutdown).</summary>
        void Destroy(T instance);
        /// <summary>Where it is now, on the ground plane. Only used for DespawnRange.</summary>
        Vec2 GetPosition(T instance);
    }

    /// <summary>
    /// Spawns things from pools according to spawner rules. No UnityEngine: T is whatever your engine uses for a
    /// live object. Call Tick every frame with the player's position, and Despawn(instance, reason) when a spawned
    /// thing dies or is used up.
    /// </summary>
    public sealed class SpawnSystem<T> where T : class
    {
        sealed class Live
        {
            public SpawnKind Kind;
            public Spawner Source;
        }

        readonly ISpawnHost<T> host;
        readonly Random rng;
        readonly Dictionary<SpawnKind, ObjectPool<T>> pools = new Dictionary<SpawnKind, ObjectPool<T>>();
        readonly Dictionary<T, Live> live = new Dictionary<T, Live>(RefComparer<T>.Instance);
        readonly List<Spawner> spawners = new List<Spawner>();
        readonly List<Spawner> pendingAdd = new List<Spawner>();
        readonly List<Spawner> pendingRemove = new List<Spawner>();
        readonly List<T> scratch = new List<T>();
        bool ticking;
        float cullTimer;
        int spawnerAlive;   // how many live instances came from a spawner (what GlobalMaxAlive limits)

        /// <summary>
        /// Hard cap on instances alive at once that SPAWNERS made, across all spawners. 0 = no cap.
        /// Things spawned by hand (Spawn, e.g. loot drops and projectile visuals) are never refused and don't count toward it.
        /// </summary>
        public int GlobalMaxAlive;
        /// <summary>How often DespawnRange is checked, in seconds. Checking every frame is wasted work.</summary>
        public float CullInterval = 0.5f;

        public event Action<T, SpawnRequest> Spawned;
        public event Action<T, SpawnKind, DespawnReason> Despawned;

        public SpawnSystem(ISpawnHost<T> host, Random rng = null)
        {
            if (host == null) throw new ArgumentNullException("host");
            this.host = host;
            this.rng = rng ?? new Random();
        }

        public int AliveCount { get { return live.Count; } }
        public IList<Spawner> Spawners { get { return spawners; } }

        public bool IsAlive(T instance) { return instance != null && live.ContainsKey(instance); }

        public PoolStats GetStats(SpawnKind kind)
        {
            ObjectPool<T> pool;
            return pools.TryGetValue(kind, out pool) ? pool.Stats : new PoolStats();
        }

        /// <summary>Builds the kind's prewarm instances now (loading screen) instead of on first use.</summary>
        public void Prewarm(SpawnKind kind, int count = -1)
        {
            GetPool(kind).Prewarm(count >= 0 ? count : kind.Prewarm);
        }

        // ------------------------------------------------------------------ spawners

        public Spawner AddSpawner(Spawner spawner)
        {
            if (spawner == null) throw new ArgumentNullException("spawner");
            if (ticking) { pendingAdd.Add(spawner); return spawner; }
            if (!spawners.Contains(spawner)) spawners.Add(spawner);
            return spawner;
        }

        /// <summary>Stops the spawner. With despawnAlive, everything it made goes back to the pool too (reason Cleared, no replacements).</summary>
        public void RemoveSpawner(Spawner spawner, bool despawnAlive = false)
        {
            if (spawner == null) return;
            if (despawnAlive) DespawnWhere(delegate (Live l) { return l.Source == spawner; }, DespawnReason.Cleared);
            if (ticking) { pendingRemove.Add(spawner); return; }
            spawners.Remove(spawner);
        }

        // ------------------------------------------------------------------ spawn / despawn

        /// <summary>Spawns one thing by hand, no spawner involved (so the global cap doesn't apply). Null only if the host couldn't build it.</summary>
        public T Spawn(SpawnKind kind, Vec2 position, int level = 1)
        {
            if (kind == null) throw new ArgumentNullException("kind");
            return SpawnInternal(new SpawnRequest { Kind = kind, Position = position, Level = Math.Max(1, level), Source = null });
        }

        /// <summary>Sends a live instance back to the pool. False if it isn't one of ours or already went back (so calling it twice is safe).</summary>
        public bool Despawn(T instance, DespawnReason reason = DespawnReason.Died)
        {
            Live l;
            if (instance == null || !live.TryGetValue(instance, out l)) return false;

            live.Remove(instance);
            if (l.Source != null) spawnerAlive--;
            GetPool(l.Kind).Release(instance);      // host.Deactivate runs inside the pool
            if (l.Source != null) l.Source.InstanceLeft(reason);
            if (Despawned != null) Despawned(instance, l.Kind, reason);
            return true;
        }

        /// <summary>
        /// Everything alive goes back to the pool and nothing is replaced. Use it when leaving a level.
        /// With stopSpawners (the default) every spawner is also switched off, so a Trickle spawner doesn't start refilling.
        /// Turn them back on with spawner.Enabled = true (call spawner.Reset() for a fresh start).
        /// </summary>
        public void DespawnAll(bool stopSpawners = true)
        {
            if (stopSpawners)
                for (int i = 0; i < spawners.Count; i++) spawners[i].Enabled = false;
            DespawnWhere(delegate (Live l) { return true; }, DespawnReason.Cleared);
        }

        /// <summary>Destroys all sleeping instances (after a big wave, to give memory back). Active ones stay.</summary>
        public void TrimIdle()
        {
            foreach (var pool in pools.Values) pool.TrimIdle();
        }

        // ------------------------------------------------------------------ frame update

        public void Tick(float dt, Vec2 playerPosition, bool hasPlayer = true)
        {
            ticking = true;
            try
            {
                for (int i = 0; i < spawners.Count; i++)
                {
                    var s = spawners[i];
                    if (!s.IsActiveFor(playerPosition, hasPlayer)) continue;

                    int due = s.CollectDue(dt);
                    for (int n = 0; n < due; n++)
                    {
                        if (!SpawnFor(s, playerPosition, hasPlayer)) s.SpawnFailed();
                    }
                }

                cullTimer += dt;
                if (cullTimer >= CullInterval)
                {
                    cullTimer = 0f;
                    if (hasPlayer) CullDistant(playerPosition);
                }
            }
            finally
            {
                ticking = false;
                FlushPending();
            }
        }

        // ------------------------------------------------------------------ internals

        bool SpawnFor(Spawner s, Vec2 player, bool hasPlayer)
        {
            var entry = s.PickEntry(rng);
            if (entry == null) return false;

            Vec2 pos;
            if (!s.TryPickPosition(rng, player, hasPlayer, out pos)) return false;

            int level = entry.MaxLevel > entry.MinLevel ? rng.Next(entry.MinLevel, entry.MaxLevel + 1) : entry.MinLevel;
            var instance = SpawnInternal(new SpawnRequest { Kind = entry.Kind, Position = pos, Level = level, Source = s });
            return instance != null;
        }

        T SpawnInternal(SpawnRequest req)
        {
            if (req.Source != null && GlobalMaxAlive > 0 && spawnerAlive >= GlobalMaxAlive) return null;

            var pool = GetPool(req.Kind);
            var instance = pool.Acquire();
            if (instance == null) return null;

            live[instance] = new Live { Kind = req.Kind, Source = req.Source };
            if (req.Source != null) { spawnerAlive++; req.Source.Spawned(); }

            host.Activate(instance, req);
            if (Spawned != null) Spawned(instance, req);
            return instance;
        }

        ObjectPool<T> GetPool(SpawnKind kind)
        {
            ObjectPool<T> pool;
            if (pools.TryGetValue(kind, out pool)) return pool;

            pool = new ObjectPool<T>(
                delegate () { return host.Create(kind); },
                delegate (T item) { host.Deactivate(item); },
                delegate (T item) { host.Destroy(item); },
                kind.MaxIdle);
            pools[kind] = pool;
            return pool;
        }

        void CullDistant(Vec2 player)
        {
            scratch.Clear();
            foreach (var pair in live)
            {
                var src = pair.Value.Source;
                if (src == null || src.DespawnRange <= 0f) continue;
                if (Vec2.Distance(host.GetPosition(pair.Key), player) > src.DespawnRange) scratch.Add(pair.Key);
            }
            for (int i = 0; i < scratch.Count; i++) Despawn(scratch[i], DespawnReason.Recycled);
            scratch.Clear();
        }

        void DespawnWhere(Func<Live, bool> match, DespawnReason reason)
        {
            var found = new List<T>();   // not the shared scratch: a Despawned handler might call back into us
            foreach (var pair in live)
                if (match(pair.Value)) found.Add(pair.Key);
            for (int i = 0; i < found.Count; i++) Despawn(found[i], reason);
        }

        void FlushPending()
        {
            for (int i = 0; i < pendingAdd.Count; i++)
                if (!spawners.Contains(pendingAdd[i])) spawners.Add(pendingAdd[i]);
            pendingAdd.Clear();
            for (int i = 0; i < pendingRemove.Count; i++) spawners.Remove(pendingRemove[i]);
            pendingRemove.Clear();
        }
    }
}

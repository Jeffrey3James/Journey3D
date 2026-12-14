using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Spawning
{
    /// <summary>
    /// What can be spawned: a rabbit, a boar, a crate. A typed identity instead of a string, so a typo is a compile
    /// error and two kinds can never collide. Make one per thing and keep it (a static field, or let the Unity side
    /// make one per prefab). Two SpawnKinds are the same only if they are the same object.
    /// </summary>
    public sealed class SpawnKind
    {
        /// <summary>For logs and debug only. Never used to look anything up.</summary>
        public readonly string Name;
        /// <summary>Instances built before the first spawn, so play doesn't hitch.</summary>
        public int Prewarm;
        /// <summary>Sleeping instances kept for reuse. More than this are thrown away. 0 = keep all.</summary>
        public int MaxIdle = 32;

        public SpawnKind(string name, int prewarm = 0, int maxIdle = 32)
        {
            Name = name;
            Prewarm = prewarm;
            MaxIdle = maxIdle;
        }

        public override string ToString() { return Name ?? "SpawnKind"; }
    }

    public enum SpawnMode
    {
        /// <summary>Keeps MaxAlive populated. Each one that goes away is replaced after RespawnDelay seconds.</summary>
        Refill,
        /// <summary>Adds one every Interval seconds until MaxAlive are alive. Dead ones free up room, so it keeps trickling.</summary>
        Trickle
    }

    /// <summary>Why something went back to the pool. Decides whether its spawner brings a replacement.</summary>
    public enum DespawnReason
    {
        /// <summary>It was killed or used up. The spawner replaces it (after RespawnDelay) and it counts toward TotalLimit.</summary>
        Died,
        /// <summary>Taken away quietly because the player left (DespawnRange). Replaced as soon as the player returns, and not counted.</summary>
        Recycled,
        /// <summary>Removed on purpose (clearing the level, removing the spawner). No replacement.</summary>
        Cleared
    }

    /// <summary>Everything the host needs to put an instance into the world.</summary>
    public struct SpawnRequest
    {
        public SpawnKind Kind;
        public Vec2 Position;
        public int Level;
        /// <summary>The spawner that made it, or null for a manual Spawn call.</summary>
        public Spawner Source;
    }

    /// <summary>One thing a spawner may produce, and how likely it is relative to the others.</summary>
    public sealed class SpawnEntry
    {
        public SpawnKind Kind;
        public float Weight = 1f;
        public int MinLevel = 1;
        public int MaxLevel = 1;

        public SpawnEntry(SpawnKind kind, float weight = 1f, int minLevel = 1, int maxLevel = 1)
        {
            Kind = kind;
            Weight = weight;
            MinLevel = Math.Max(1, minLevel);
            MaxLevel = Math.Max(MinLevel, maxLevel);
        }
    }

    /// <summary>
    /// The rules for one spawn area. Pure data plus timers; SpawnSystem decides when to ask it for spawns.
    /// Timers only run while the player is inside ActivationRange, so walking away never builds up a backlog.
    /// </summary>
    public sealed class Spawner
    {
        // ---- what and where
        public readonly List<SpawnEntry> Entries = new List<SpawnEntry>();
        public Vec2 Center;
        /// <summary>Spawns land at a random spot within this distance of Center (or of a point, if Points is used).</summary>
        public float Radius = 2f;
        /// <summary>Optional fixed spots. When there are any, each spawn picks one (Radius is then a jitter around it).</summary>
        public readonly List<Vec2> Points = new List<Vec2>();

        // ---- how many and how fast
        public SpawnMode Mode = SpawnMode.Refill;
        public int MaxAlive = 3;
        /// <summary>Trickle: seconds between spawns.</summary>
        public float Interval = 5f;
        /// <summary>Refill: seconds before a lost one is replaced.</summary>
        public float RespawnDelay = 8f;
        /// <summary>Trickle: spawned at once when the spawner first becomes active. (Refill always starts full.)</summary>
        public int InitialCount;
        /// <summary>Stop for good after this many have been spawned and used up. 0 = never stops. Handy for raids and one-shots.</summary>
        public int TotalLimit;

        // ---- player distance
        /// <summary>Only spawns while the player is this close to Center. 0 = always on (unless DespawnRange is set, see below).</summary>
        public float ActivationRange;
        /// <summary>
        /// Instances farther than this from the player go back to the pool and return when the player does. 0 = never.
        /// It also limits spawning (nothing spawns while the player is beyond it), otherwise a new spawn would be culled at once.
        /// Make it bigger than Radius, and than how far Points are from Center.
        /// </summary>
        public float DespawnRange;
        /// <summary>Never spawns on top of the player: positions closer than this are rejected.</summary>
        public float MinPlayerDistance;

        public bool Enabled = true;

        /// <summary>For logs and debug only.</summary>
        public string Name;

        // ---- state (read-only to the outside)
        public int Alive { get; private set; }
        public int TotalSpawned { get; private set; }
        public bool Finished { get { return TotalLimit > 0 && TotalSpawned >= TotalLimit; } }

        bool started;
        float cooldown;
        int knownMax;                                      // Refill: the MaxAlive we have already opened slots for
        readonly List<float> waits = new List<float>();   // Refill: one timer per empty slot

        public Spawner(string name = null) { Name = name; }

        /// <summary>Forgets all progress, as if the spawner was just created. Alive instances are not touched here; use SpawnSystem.RemoveSpawner or DespawnAll for that.</summary>
        public void Reset()
        {
            started = false;
            cooldown = 0f;
            waits.Clear();
            knownMax = 0;
            Alive = 0;
            TotalSpawned = 0;
        }

        public bool IsActiveFor(Vec2 player, bool hasPlayer)
        {
            if (!Enabled || Finished) return false;

            float range = ActivationRange;
            if (DespawnRange > 0f) range = range > 0f ? Math.Min(range, DespawnRange) : DespawnRange;
            if (range <= 0f) return true;
            return hasPlayer && Vec2.Distance(Center, player) <= range;
        }

        // ------------------------------------------------------------------ used by SpawnSystem

        /// <summary>Advances the timers and returns how many spawns are due right now.</summary>
        internal int CollectDue(float dt)
        {
            int room = MaxAlive - Alive;
            if (TotalLimit > 0) room = Math.Min(room, TotalLimit - TotalSpawned);
            if (room < 0) room = 0;

            if (!started)
            {
                started = true;
                if (Mode == SpawnMode.Trickle)
                {
                    cooldown = Interval;
                    int burst = Math.Min(InitialCount, room);
                    if (burst > 0) return burst;
                }
            }

            int due = 0;
            if (Mode == SpawnMode.Refill)
            {
                if (MaxAlive > knownMax)   // first tick, or MaxAlive was raised at runtime: open the new slots
                    for (int i = knownMax; i < MaxAlive; i++) waits.Add(0f);
                knownMax = MaxAlive;
                for (int i = waits.Count - 1; i >= 0; i--)
                {
                    waits[i] -= dt;
                    if (waits[i] <= 0f && due < room)
                    {
                        waits.RemoveAt(i);
                        due++;
                    }
                }
            }
            else
            {
                if (room > 0)
                {
                    cooldown -= dt;
                    if (cooldown <= 0f) due = 1;
                }
            }
            return due;
        }

        /// <summary>A due spawn went through.</summary>
        internal void Spawned()
        {
            Alive++;
            TotalSpawned++;
            if (Mode == SpawnMode.Trickle) cooldown = Interval;
        }

        /// <summary>A due spawn could not happen (no free position, global cap, factory failed). Try again shortly.</summary>
        internal void SpawnFailed()
        {
            const float retry = 1f;
            if (Mode == SpawnMode.Refill) waits.Add(retry);
            else cooldown = retry;
        }

        internal void InstanceLeft(DespawnReason reason)
        {
            if (Alive > 0) Alive--;
            switch (reason)
            {
                case DespawnReason.Died:
                    if (Mode == SpawnMode.Refill) waits.Add(RespawnDelay);
                    break;
                case DespawnReason.Recycled:
                    TotalSpawned = Math.Max(0, TotalSpawned - 1);   // it didn't get used up, so it doesn't count
                    if (Mode == SpawnMode.Refill) waits.Add(0f);
                    break;
                case DespawnReason.Cleared:
                    break;   // its place stays closed: no wait is added (until Reset)
            }
        }

        internal SpawnEntry PickEntry(Random rng)
        {
            float total = 0f;
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i] != null && Entries[i].Kind != null && Entries[i].Weight > 0f) total += Entries[i].Weight;
            if (total <= 0f) return null;

            float roll = (float)rng.NextDouble() * total;
            SpawnEntry last = null;
            for (int i = 0; i < Entries.Count; i++)
            {
                var e = Entries[i];
                if (e == null || e.Kind == null || e.Weight <= 0f) continue;
                last = e;
                roll -= e.Weight;
                if (roll < 0f) return e;
            }
            return last;   // float rounding on the very last sliver
        }

        internal bool TryPickPosition(Random rng, Vec2 player, bool hasPlayer, out Vec2 position)
        {
            position = Center;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vec2 origin = Points.Count > 0 ? Points[rng.Next(Points.Count)] : Center;
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double dist = Radius * Math.Sqrt(rng.NextDouble());   // sqrt = even spread over the disc, not bunched at the middle
                position = new Vec2(origin.X + (float)(Math.Cos(angle) * dist), origin.Y + (float)(Math.Sin(angle) * dist));

                if (!hasPlayer || MinPlayerDistance <= 0f || Vec2.Distance(position, player) >= MinPlayerDistance)
                    return true;
            }
            return false;
        }
    }
}

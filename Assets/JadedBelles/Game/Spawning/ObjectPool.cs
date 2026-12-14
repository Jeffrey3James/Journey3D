using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Game.Spawning
{
    /// <summary>Compares by reference, so pooled objects that override Equals/GetHashCode still behave.</summary>
    public sealed class RefComparer<T> : IEqualityComparer<T> where T : class
    {
        public static readonly RefComparer<T> Instance = new RefComparer<T>();
        public bool Equals(T a, T b) { return ReferenceEquals(a, b); }
        public int GetHashCode(T o) { return RuntimeHelpers.GetHashCode(o); }
    }

    /// <summary>Snapshot of one pool, for debug HUDs and tests.</summary>
    public struct PoolStats
    {
        public int Created;   // ever built by the factory and not yet destroyed
        public int Idle;      // waiting in the pool
        public int Active;    // handed out
    }

    /// <summary>
    /// A plain object pool. It knows nothing about Unity: you give it four small functions (make one, wake one up,
    /// put one to sleep, throw one away) and it does the bookkeeping. Releasing something twice, or something this
    /// pool never made, is ignored instead of corrupting the pool.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        readonly Func<T> create;
        readonly Action<T> onRelease;
        readonly Action<T> onDestroy;
        readonly Stack<T> idle = new Stack<T>();
        readonly HashSet<T> active = new HashSet<T>(RefComparer<T>.Instance);
        int created;

        /// <summary>Idle items beyond this are destroyed on release instead of kept. 0 = keep everything.</summary>
        public int MaxIdle;

        public ObjectPool(Func<T> create, Action<T> onRelease, Action<T> onDestroy, int maxIdle = 0)
        {
            if (create == null) throw new ArgumentNullException("create");
            this.create = create;
            this.onRelease = onRelease;
            this.onDestroy = onDestroy;
            MaxIdle = maxIdle;
        }

        public int IdleCount { get { return idle.Count; } }
        public int ActiveCount { get { return active.Count; } }

        public PoolStats Stats
        {
            get { return new PoolStats { Created = created, Idle = idle.Count, Active = active.Count }; }
        }

        /// <summary>Builds items ahead of time so the first spawns don't hitch. Prewarmed items go straight to sleep.</summary>
        public void Prewarm(int count)
        {
            while (idle.Count < count)
            {
                var item = create();
                if (item == null) return;
                created++;
                if (onRelease != null) onRelease(item);
                idle.Push(item);
            }
        }

        /// <summary>A recycled item if there is one, else a new one. Null if the factory failed. The caller wakes it up.</summary>
        public T Acquire()
        {
            T item = idle.Count > 0 ? idle.Pop() : null;
            if (item == null)
            {
                item = create();
                if (item == null) return null;
                created++;
            }
            active.Add(item);
            return item;
        }

        /// <summary>Returns an item. False (and nothing happens) if it isn't currently handed out by this pool.</summary>
        public bool Release(T item)
        {
            if (item == null || !active.Remove(item)) return false;
            if (onRelease != null) onRelease(item);

            if (MaxIdle > 0 && idle.Count >= MaxIdle)
            {
                created--;
                if (onDestroy != null) onDestroy(item);
            }
            else idle.Push(item);
            return true;
        }

        public bool IsActive(T item) { return item != null && active.Contains(item); }

        /// <summary>Destroys every idle item. Active ones are left alone.</summary>
        public void TrimIdle()
        {
            while (idle.Count > 0)
            {
                created--;
                var item = idle.Pop();
                if (onDestroy != null) onDestroy(item);
            }
        }
    }
}

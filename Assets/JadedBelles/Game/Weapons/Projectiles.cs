using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    public interface IProjectileListener
    {
        void OnProjectileHit(Projectile projectile, IDamageable target);
    }

    public sealed class Projectile
    {
        public int Id;
        public IWielder Owner;
        public WeaponInstance Weapon;
        public IProjectileListener Listener;
        public Vec2 Position;
        public Vec2 Direction;
        public float Speed;
        public float Radius;
        public float RemainingRange;
        public int PierceLeft;
        public float DamageMultiplier;
        public float Knockback;
        public bool Alive = true;
        internal readonly HashSet<int> HitIds = new HashSet<int>();
    /// <summary>Lets this shot hit targets it has already hit, e.g. after a ward turns it round.</summary>
    public void ClearHits () { HitIds.Clear(); }
  }

    /// <summary>One shared instance per world. Call Tick every frame; render from Active.</summary>
    public sealed class ProjectileManager
    {
        private readonly ITargetQuery _query;
        private readonly List<Projectile> _active = new List<Projectile>();
        private readonly List<IDamageable> _buffer = new List<IDamageable>();
        private int _nextId = 1;

        public float QueryPadding = 1f;   // should be >= your largest target radius

        public event Action<Projectile> Spawned;
        public event Action<Projectile> Removed;

        public IList<Projectile> Active { get { return _active; } }

        /// <summary>Optional. Runs before each hit check; may turn a shot round or kill it.</summary>
        public Action<Projectile> Intercept;

        public ProjectileManager(ITargetQuery query) { _query = query; }

        public Projectile Spawn(IWielder owner, WeaponInstance weapon, Vec2 pos, Vec2 dir,
                                ProjectileData data, float damageMultiplier, float knockback,
                                IProjectileListener listener)
        {
            var p = new Projectile
            {
                Id = _nextId++,
                Owner = owner,
                Weapon = weapon,
                Listener = listener,
                Position = pos,
                Direction = dir.Normalized,
                Speed = data.Speed,
                Radius = data.Radius,
                RemainingRange = data.Range,
                PierceLeft = data.Pierce,
                DamageMultiplier = damageMultiplier,
                Knockback = knockback
            };
            _active.Add(p);
            if (Spawned != null) Spawned(p);
            return p;
        }

        public void Tick(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                float dist = Math.Min(p.Speed * dt, p.RemainingRange);
                float sub = Math.Max(p.Radius, 0.1f);   // substep so fast shots can't tunnel

                while (dist > 0f && p.Alive)
                {
                    float step = Math.Min(dist, sub);
                    p.Position = p.Position + p.Direction * step;
                    p.RemainingRange -= step;
                    dist -= step;
                    if (Intercept != null) Intercept(p);
                    if (p.Alive) CheckHits(p);
                }

                if (p.RemainingRange <= 0f) p.Alive = false;

                if (!p.Alive)
                {
                    _active.RemoveAt(i);
                    if (Removed != null) Removed(p);
                }
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                _active[i].Alive = false;
                if (Removed != null) Removed(_active[i]);
            }
            _active.Clear();
        }

        private void CheckHits(Projectile p)
        {
            _buffer.Clear();
            _query.QueryCircle(p.Position, p.Radius + QueryPadding, _buffer);

            for (int i = 0; i < _buffer.Count && p.Alive; i++)
            {
                var t = _buffer[i];
                if (t == null || !t.IsAlive) continue;
                if (t.Team == p.Owner.Team || t.EntityId == p.Owner.EntityId) continue;
                if (p.HitIds.Contains(t.EntityId)) continue;
                if (Vec2.Distance(p.Position, t.Position) > p.Radius + t.Radius) continue;

                p.HitIds.Add(t.EntityId);
                if (p.Listener != null) p.Listener.OnProjectileHit(p, t);

                if (p.PierceLeft <= 0) p.Alive = false;
                else p.PierceLeft--;
            }
        }
    }
}

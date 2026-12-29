using Game.Vfx;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The short way to play an effect from any Unity script.
    ///   Vfx.Play(VfxIds.Explosion, transform.position);
    ///   var burning = Vfx.Attach(VfxIds.Fire, barrel.transform);   ...   Vfx.Stop(burning);
    /// </summary>
    public static class Vfx
    {
        public static VfxHandle Play(string id, Vector3 position, Vector3 direction = default(Vector3), float scale = 1f)
        {
            var d = VfxDirector.EnsureExists();
            if (d == null) return default(VfxHandle);
            return d.Effects.Play(new VfxRequest { Id = id, Position = ToPoint(position), Direction = ToPoint(direction), Scale = scale });
        }

        /// <summary>Stays on the target as it moves. Also works for one-shots.</summary>
        public static VfxHandle Attach(string id, Transform target, float scale = 1f)
        {
            var d = VfxDirector.EnsureExists();
            if (d == null || target == null) return default(VfxHandle);
            return d.Effects.Play(new VfxRequest { Id = id, Position = ToPoint(target.position), Scale = scale, Anchor = d.Track(target) });
        }

        public static void Stop(VfxHandle handle, bool immediate = false)
        {
            if (VfxDirector.Instance != null) VfxDirector.Instance.Effects.Stop(handle, immediate);
        }

        public static VfxPoint ToPoint(Vector3 v) { return new VfxPoint(v.x, v.y, v.z); }
    }
}

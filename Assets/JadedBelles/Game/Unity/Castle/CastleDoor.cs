using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A barred doorway. It opens when a story flag is set, or, with no flag, when every guard is dead.
    /// Keep it on an object that stays active; Barrier is what gets switched off.
    /// </summary>
    public sealed class CastleDoor : MonoBehaviour
    {
        public GameObject barrier;
        public string flag = "";
        public EnemyController3D[] guards;

        bool open;

        void Update()
        {
            if (open || barrier == null) return;
            if (!string.IsNullOrEmpty(flag))
            {
                var e = EngineBootstrap.Engine;
                if (e == null || !e.Facts.HasFlag(flag)) return;
            }
            else
            {
                if (guards == null || guards.Length == 0) return;
                foreach (var g in guards)
                    if (g != null && !g.Dead) return;   // a destroyed guard is a dead one
            }
            open = true;
            barrier.SetActive(false);
        }
    }
}

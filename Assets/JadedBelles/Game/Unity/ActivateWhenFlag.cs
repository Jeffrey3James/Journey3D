using GameCore;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Switches another object on when a story flag is set. Chapter 2: the quest marker for Banyorp's castle is a child object with a
    /// MapTracker (marker kind Quest); it stays off until Simone sets "hideout_known", then it shows on the minimap and the full map.
    ///
    /// Put THIS component on an object that stays active (a parent), and drag the object to switch into Target.
    /// A MapTracker only shows while its object is active, so no map code is needed.
    /// </summary>
    public sealed class ActivateWhenFlag : MonoBehaviour
    {
        [Tooltip("The flag name, e.g. hideout_known.")]
        public string flag = "hideout_known";
        [Tooltip("The object to switch on (and off again, if the flag is cleared). Must not be this object.")]
        public GameObject target;

        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e == null || target == null || target == gameObject) return;
            bool on = e.Facts.HasFlag(flag);
            if (target.activeSelf != on) target.SetActive(on);
        }
    }
}

using GameCore;
using GameUnity;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Test helper for the equipment screen: one of every sample piece, straight into the bag.</summary>
    public static class SampleGearMenu
    {
        [MenuItem("Tools/Game Engine/Give sample gear (Play mode)")]
        public static void Give()
        {
            var engine = EngineBootstrap.Engine;
            if (!Application.isPlaying || engine == null) { Debug.LogWarning("Press Play first, then run this."); return; }
            int left = SampleArmor.GiveAll(engine);
            Debug.Log(left == 0 ? "Sample gear is in your bag." : "Sample gear added, but " + left + " piece(s) did not fit.");
        }
    }
}

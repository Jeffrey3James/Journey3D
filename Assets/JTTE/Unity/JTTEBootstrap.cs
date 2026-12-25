using GameCore;
using UnityEngine;

namespace GameUnity
{
    /// <summary>The bootstrap for Journey To The End and its Saturday tutorial. Put one in your scene.</summary>
    [DefaultExecutionOrder(-1000)]
    public class JTTEBootstrap : EngineBootstrap
    {
        [Tooltip("Builds the disguised tutorial, 'A Normal Saturday'. Turn off to build Journey To The End.")]
        public bool useSaturdayTutorial = true;

        protected override GameEngine CreateEngine()
        {
            if (useSaturdayTutorial) return SaturdayWorld.Create();
            return JourneyToTheEnd.Create();
        }
    }
}

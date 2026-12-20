using Game.Abilities;
using Game.Combat;
using Game.Progression;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Tools > Game Engine > Run ability self-test. Prints the report to the Console; it must end in ALL PASSED.</summary>
    public static class AbilitySelfTestMenu
    {
        [MenuItem("Tools/Game Engine/Run ability self-test")]
        static void Run()
        {
            string report = AbilitySelfTest.Run() + "\n" + CombatStatusSelfTest.Run() + "\n" + HemdawnTreeSelfTest.Run();
            if (report.Contains("FAIL")) Debug.LogError(report);
            else Debug.Log(report);
        }
    }
}

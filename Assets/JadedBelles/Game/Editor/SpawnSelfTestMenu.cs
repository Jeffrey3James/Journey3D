using Game.Spawning;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Tools > Game Engine > Run spawn self-test. Prints the report to the Console; it must end in ALL PASSED.</summary>
    public static class SpawnSelfTestMenu
    {
        [MenuItem("Tools/Game Engine/Run spawn self-test")]
        static void Run()
        {
            string report = SpawnSelfTest.Run();
            if (report.Contains("FAIL")) Debug.LogError(report);
            else Debug.Log(report);
        }
    }
}

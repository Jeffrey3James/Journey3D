using GameCore;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Tools > Game Engine > Run Winthorpe self-test. Prints the report to the Console; it must end in ALL PASSED.</summary>
    public static class WinthorpeSelfTestMenu
    {
        [MenuItem("Tools/Game Engine/Run Winthorpe self-test")]
        static void Run()
        {
            string report = WinthorpeSelfTest.Run();
            if (report.Contains("FAIL")) Debug.LogError(report);
            else Debug.Log(report);
        }
    }
}

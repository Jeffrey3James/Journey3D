using UnityEditor;
using UnityEngine;

namespace MapsEditor
{
    public static class MapMenu
    {
        [MenuItem("Tools/Engine/Run map self-tests")]
        static void RunSelfTests()
        {
            string report = Maps.MapSelfTest.Run();
            if (report.Contains("FAIL")) Debug.LogError(report); else Debug.Log(report);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Engine > Run self-tests: runs every self-test suite in the project, one log entry each.
/// A suite whose report has a FAIL line, or that throws, is logged as an error so it can't be missed, and the last line says
/// how many suites were clean. To add a suite, add one Add(...) line to Run.
/// The older "Run map self-tests" and "Run spawn self-test" items still work; this one includes them.
/// </summary>
public static class RunEngineTests {
  [MenuItem("Tools/Engine/Run self-tests")]
  static void Run () {
    var suites = new List<KeyValuePair<string, Func<string>>>();
    Add(suites, "Enemy tiers", Game.Combat.EnemyTierSelfTest.Run);
    Add(suites, "Quests", Quests.QuestSelfTest.Run);
    Add(suites, "Engine", GameCore.EngineSelfTest.Run);
    Add(suites, "Brain (AI)", JadedBelles.AI.BrainSelfTest.Run);
    Add(suites, "Hearing", StroTheGoat.Distraction.HearingSelfTest.Run);
    Add(suites, "Vision", StroTheGoat.Vision.VisionSelfTest.Run);
    Add(suites, "Trail", JadedBelles.Trail.TrailSelfTest.Run);
    Add(suites, "Maps", Maps.MapSelfTest.Run);
    Add(suites, "Spawning", Game.Spawning.SpawnSelfTest.Run);
    Add(suites, "Shooter", Game.Shooter.ShooterSelfTest.Run);
    Add(suites, "Skill tree", Game.Progression.SkillTreeSelfTest.Run);
    Add(suites, "Save (file data service)", SaveSystem.FileDataServiceSelfTest.Run);

    int clean = 0;
    foreach (var suite in suites) {
      string report;
      try { report = suite.Value(); }
      catch (Exception e) { report = "FAIL the suite threw instead of finishing:\n" + e; }

      string text = "[" + suite.Key + "]\n" + report;
      if (report.Contains("FAIL")) Debug.LogError(text);
      else { clean++; Debug.Log(text); }
    }

    string summary = "Self-tests: " + clean + " of " + suites.Count + " suites clean.";
    if (clean == suites.Count) Debug.Log(summary);
    else Debug.LogError(summary);
  }

  static void Add (List<KeyValuePair<string, Func<string>>> suites, string name, Func<string> run) {
    suites.Add(new KeyValuePair<string, Func<string>>(name, run));
  }
}

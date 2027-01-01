using System.Linq;
using CityLife;
using Quests;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Journey To The End > Bring The City Alive: type a city, see what the story says, build it.</summary>
public sealed class BringTheCityAliveWindow : EditorWindow {
  string city = "Stormfang";
  bool road = true;
  string report = "";
  Vector2 scroll;

  // [MenuItem("Tools/Journey To The End/Bring The City Alive...")]
  static void Open () { GetWindow<BringTheCityAliveWindow>("Bring The City Alive"); }

  void OnGUI () {
    city = EditorGUILayout.TextField("City name", city);
    road = EditorGUILayout.Toggle("Road from the gravel road", road);
    var site = CityMatcher.Resolve(city);
    EditorGUILayout.HelpBox(site != null ? "Matches: " + site.Name
      : "No match. Cities: " + string.Join(", ", CityMatcher.Cities.Select(c => c.Name)), site != null ? MessageType.Info : MessageType.Warning);

    using (new EditorGUI.DisabledScope(site == null)) {
      if (GUILayout.Button("What does the story say?")) report = CityMatcher.Plan(city, JourneyToTheEndQuest.JourneyToTheCapital()).Report();
      if (GUILayout.Button("Bring it alive")) CityLifeBuilder.Build(city, road);
    }
    scroll = EditorGUILayout.BeginScrollView(scroll);
    EditorGUILayout.LabelField(report, EditorStyles.wordWrappedLabel);
    EditorGUILayout.EndScrollView();
  }
}

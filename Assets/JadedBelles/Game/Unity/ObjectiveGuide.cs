using System;
using System.Collections.Generic;
using GameCore;
using GameModel;
using Maps;
using MapsUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Shows the player where to go. For every active quest step it finds the matching thing in the loaded scenes
    /// (pickup, NPC or Reach trigger) and pins a quest marker on the minimap. Quest pickups also get a floating glow.
    /// If the step names a scene ("map_area") and the thing isn't loaded, the marker points at the way into that scene.
    /// It creates itself at startup, so no scene setup is needed. It only reads the engine.
    /// </summary>
    public sealed class ObjectiveGuide : MonoBehaviour
    {
        const float RefreshSeconds = 0.5f;
        const float GlowHeight = 1.4f;

        struct Target { public Transform At; public bool Glow; }

        readonly List<Target> targets = new List<Target>();
        readonly List<MapMarker> markers = new List<MapMarker>();
        static readonly Color MainColour = new Color(1f, 0.85f, 0.2f);
        static readonly Color SideColour = new Color(1f, 0.35f, 0.75f);
        static readonly MarkerType SideMarker = MakeSideMarker();
        bool side;

        static MarkerType MakeSideMarker()
        {
            var t = MarkerType.Define("Side Quest", new MapColor(1f, 0.35f, 0.75f), MarkerShape.Diamond, 90);
            t.PinToEdge = true;
            return t;
        }
        readonly List<Transform> glows = new List<Transform>();
        MapSystem map;
        float nextRefresh;
        static Sprite glowSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("ObjectiveGuide");
            DontDestroyOnLoad(go);
            go.AddComponent<ObjectiveGuide>();
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshSeconds;
                Refresh();
            }
            Draw();
        }

        void Refresh()
        {
            targets.Clear();
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;

            side = engine.Tracking.Tracked() != null;
            foreach (var node in engine.Tracking.TrackedLeaves())
            {
                var condition = node.Def.Condition;
                if (condition == null) continue;

                int before = targets.Count;

                // The prison knows where its own steps happen.
                var prison = new List<Transform>();
                PrisonBreak.AddMarkers(node.Id, prison);
                if (prison.Count > 0)
                {
                    foreach (var t in prison) targets.Add(new Target { At = t });
                    continue;
                }

                // Library puzzles: mark each one that is still unsolved.
                if (node.Id == SkojoldborgModel.Steps.LibraryPuzzles.Value)
                {
                    foreach (var p in FindObjectsOfType<SkojoldborgPuzzle>())
                        if (p.eventKey == condition.Key && !p.Solved) targets.Add(new Target { At = p.transform, Glow = true });
                    if (targets.Count > before) continue;
                }

                if (condition.Type == ConditionTypes.Use)
                {
                    foreach (var u in FindObjectsOfType<InteractableAuthoring>())
                        if (u.id == condition.Key) targets.Add(new Target { At = u.transform });
                }
                else if (condition.Type == ConditionTypes.Collect)
                {
                    foreach (var p in FindObjectsOfType<PickAuthoring>())
                        if (p.itemId == condition.Key && !IsUsed(engine, p.id)) targets.Add(new Target { At = p.transform, Glow = true });
                }
                else if (condition.Type == ConditionTypes.Talk)
                {
                    foreach (var t in FindObjectsOfType<TalkAuthoring>())
                        if (t.id == condition.Key) targets.Add(new Target { At = t.transform });

                    // The tower talk is with the Christian standing in Hrafnsby. City people aren't TalkAuthoring.
                    if (node.Id == SkojoldborgModel.Steps.TalkChristianTowers.Value)
                        foreach (var a in FindObjectsOfType<InteractableAuthoring>())
                            if (a.id == condition.Key && a.transform.parent != null
                                && a.transform.parent.name == "CityLife_hrafsnby_village")
                                targets.Add(new Target { At = a.transform });
                }
                else if (condition.Type == ConditionTypes.Defeat)
                {
                    foreach (var enemy in FindObjectsOfType<EnemyController3D>())
                        if (enemy.key == condition.Key && !enemy.Dead) targets.Add(new Target { At = enemy.transform });
                }
                else if (condition.Type == ConditionTypes.Reach)
                {
                    foreach (var q in FindObjectsOfType<QuestEventEmitter>())
                        if (q.eventType == condition.Type && q.eventKey == condition.Key) targets.Add(new Target { At = q.transform });
                }

                else
                {
                    // Story steps done at a city prop ("Hunt Together"): the builder names it <city>_prop_<key>.
                    foreach (var a in FindObjectsOfType<InteractableAuthoring>())
                        if (a.id != null && a.id.EndsWith("_prop_" + condition.Key, StringComparison.Ordinal)
                            && IsStagedHere(condition.Key, a.id))
                            targets.Add(new Target { At = a.transform, Glow = true });
                }

                if (targets.Count == before) AddWayIn(node.Def.Meta);
            }
        }

        void AddWayIn(Dictionary<string, string> meta)
        {
            string name;
            SceneId scene;
            if (!meta.TryGetValue("map_area", out name) || !Enum.TryParse(name, out scene)) return;

            foreach (var t in FindObjectsOfType<SceneTransitionTrigger>())
                if (t.Target == scene) targets.Add(new Target { At = t.transform });
        }

        // The gate and towers of the Reach raid are fought in Hrafnsby. Skojoldborg Hall still has old copies of
        // those props, which must not take the marker.
        static bool IsStagedHere(string key, string propId)
        {
            bool raid = key == "skojoldborg_gate" || key.StartsWith("tower_", StringComparison.Ordinal);
            return !raid || propId.StartsWith("city_hrafsnby_village_", StringComparison.Ordinal);
        }

        static bool IsUsed(GameEngine engine, string id)
        {
            var it = engine.Interactions.Get(id);
            return it != null && it.Used;
        }

        void Draw()
        {
            // A new MapHost (a reloaded Bootstrap) starts with an empty registry.
            if (MapHost.Map != map)
            {
                map = MapHost.Map;
                markers.Clear();
            }

            int glowCount = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var at = targets[i].At;
                bool alive = at != null && at.gameObject.activeInHierarchy;

                if (map != null)
                {
                    if (i == markers.Count)
                    {
                        var m = new MapMarker(MarkerType.Quest, MapAreaId.None, default(MapVec));
                        map.Registry.Add(m);
                        markers.Add(m);
                    }
                    markers[i].Type = side ? SideMarker : MarkerType.Quest;
                    markers[i].IsVisible = alive;
                    if (alive) markers[i].Position = at.position.ToMap(MapPlane.XZ_3D);
                }

                if (alive && targets[i].Glow) PlaceGlow(glowCount++, at.position);
            }

            for (int i = targets.Count; i < markers.Count; i++) markers[i].IsVisible = false;
            for (int i = glowCount; i < glows.Count; i++) glows[i].gameObject.SetActive(false);
        }

        void PlaceGlow(int index, Vector3 at)
        {
            if (index == glows.Count)
            {
                var go = new GameObject("ObjectiveGlow");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = GlowSprite();
                sr.color = new Color(1f, 0.85f, 0.2f);   // same gold as the quest marker
                glows.Add(go.transform);
            }

            var glow = glows[index];
            glow.GetComponent<SpriteRenderer>().color = side ? SideColour : MainColour;
            glow.gameObject.SetActive(true);
            glow.position = at + Vector3.up * (GlowHeight + Mathf.Sin(Time.time * 3f) * 0.12f);
            glow.localScale = Vector3.one * (0.6f + Mathf.Sin(Time.time * 5f) * 0.05f);
            var cam = Camera.main;
            if (cam != null) glow.rotation = cam.transform.rotation;
        }

        // A solid diamond with a soft halo, built in code so no art or shader is needed.
        static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = (Mathf.Abs(x - c) + Mathf.Abs(y - c)) / c;   // 0 centre, 1 at the diamond's points
                    float a = d < 0.55f ? 1f : Mathf.Clamp01(1f - d) * 1.2f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            glowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return glowSprite;
        }
    }
}

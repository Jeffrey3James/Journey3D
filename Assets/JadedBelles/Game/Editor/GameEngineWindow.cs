using System;
using System.Collections.Generic;
using GameCore;
using GameUnity;
using Quests;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameEditor
{
    /// <summary>
    /// Tools > Game Engine > Tutorial Tool.
    /// Layout: scene checklist and one-click placeholder layout for the tutorial (the "places").
    /// Quests: the tutorial tree; in Play mode it is live, with buttons to skip steps.
    /// Debug: raise events, add items, start conversations, jump the player to any interactable, run self-tests.
    /// </summary>
    public sealed class TutorialWindow : EditorWindow
    {
        [MenuItem("Tools/Game Engine/Tutorial Tool")]
        static void Open()
        {
            var w = GetWindow<TutorialWindow>("Tutorial Tool");
            w.minSize = new Vector2(420, 360);
        }

        // ------------------------------------------------------------------ layout data (Unity units)

        sealed class Style
        {
            public Color color;
            public Vector2 size;
            public float lift;
            public Style(Color c, float w, float h, float lift = 0f) { color = c; size = new Vector2(w, h); this.lift = lift; }
        }

        static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>
        {
            { "npc",    new Style(new Color(0.37f, 0.50f, 0.66f), 0.7f, 1.1f) },
            { "gate",   new Style(new Color(0.66f, 0.45f, 0.18f), 1.2f, 0.8f) },
            { "door",   new Style(new Color(0.48f, 0.29f, 0.16f), 1.0f, 1.2f) },
            { "liquid_reservoir", new Style(new Color(0.55f, 0.75f, 0.90f), 1.0f, 0.5f) },
            { "stove",  new Style(new Color(0.23f, 0.23f, 0.27f), 0.9f, 0.9f) },
            { "plant",  new Style(new Color(0.30f, 0.70f, 0.35f), 0.5f, 0.5f) },
            { "cow",    new Style(new Color(0.95f, 0.95f, 0.95f), 1.4f, 0.9f) },
            { "bull",   new Style(new Color(0.35f, 0.22f, 0.16f), 1.6f, 1.1f) },
            { "rabbit", new Style(new Color(0.80f, 0.72f, 0.60f), 0.5f, 0.4f) },
            { "crow",   new Style(new Color(0.13f, 0.13f, 0.17f), 0.4f, 0.3f, 2.2f) },
            { "boar",   new Style(new Color(0.48f, 0.35f, 0.28f), 1.5f, 0.9f) },
            { "house",  new Style(new Color(0.72f, 0.60f, 0.43f), 3.5f, 2.8f) },
            { "barn",   new Style(new Color(0.66f, 0.25f, 0.18f), 4.0f, 3.2f) },
        };

        sealed class Spot
        {
            public string id, kind;
            public float x, y;
            public Spot(string id, string kind, float x, float y) { this.id = id; this.kind = kind; this.x = x; this.y = y; }
        }

        // Where the tutorial's animals and buildings go. Move them freely after generating.
        static readonly Spot[] Spots =
        {
            new Spot("farmhouse", "house", 0f, -4.25f),
            new Spot("barn", "barn", 10f, -1.5f),
            new Spot("cow_1", "cow", -10.75f, -1.5f), new Spot("cow_2", "cow", -9.5f, 0.25f),
            new Spot("cow_3", "cow", -11f, 1.75f),    new Spot("cow_4", "cow", -8.75f, -1f),
            new Spot("bull", "bull", 8.4f, 1.4f),
            new Spot("rabbit_1", "rabbit", 3.75f, 3f),  new Spot("rabbit_2", "rabbit", 5.5f, 4f),
            new Spot("rabbit_3", "rabbit", 6.75f, 2.75f), new Spot("rabbit_4", "rabbit", 4.5f, 5.25f),
            new Spot("rabbit_5", "rabbit", 6.25f, 5f),
            new Spot("crow_1", "crow", -1.25f, -4.25f), new Spot("crow_2", "crow", 0f, -4.4f),
            new Spot("crow_3", "crow", 1.25f, -4.25f),  new Spot("crow_4", "crow", -0.6f, -4.1f),
            new Spot("crow_5", "crow", 0.7f, -4.1f),
            new Spot("boar_spawn", "boar", 8.25f, 4.75f),
        };

        sealed class Zone
        {
            public string id;
            public float x, y, w, h;
            public Zone(string id, float x, float y, float w, float h) { this.id = id; this.x = x; this.y = y; this.w = w; this.h = h; }
        }

        static readonly Zone[] Zones =
        {
            new Zone("pasture", -11.25f, 0f, 7.5f, 8.5f),
            new Zone("turnip_field", 5.4f, 4f, 5.25f, 4f),
            new Zone("herb_garden", -3.1f, 2.5f, 5.25f, 2.5f),
        };

        // ------------------------------------------------------------------ window state

        int tab;
        Vector2 scroll;
        readonly HashSet<string> collapsed = new HashSet<string>();
        QuestNodeDef definition;
        Action pending;                   // button actions run after the GUI pass so the layout never changes mid-draw

        string eventType = "Defeat", eventKey = "rabbit";
        int eventAmount = 1;
        string itemName = "herb";
        int itemAmount = 1;
        int convoIndex, jumpIndex;
        string report = "";

        void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        void OnGUI()
        {
            tab = GUILayout.Toolbar(tab, new[] { "Layout", "Quests", "Debug" });
            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawLayoutTab(); break;
                case 1: DrawQuestsTab(); break;
                default: DrawDebugTab(); break;
            }
            EditorGUILayout.EndScrollView();

            if (pending != null)
            {
                var a = pending;
                pending = null;
                a();
                Repaint();
            }
        }

        // ------------------------------------------------------------------ Layout tab

        static T Find<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        void DrawLayoutTab()
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Scene setup", EditorStyles.boldLabel);

            var boot = Find<EngineBootstrap>();
            var player = Find<PlayerController>();
            var cam = Camera.main;

            Check(boot != null, "Engine object (EngineBootstrap)", "Create", delegate
            {
                var go = new GameObject("Engine");
                Undo.RegisterCreatedObjectUndo(go, "Create Engine object");
                go.AddComponent<EngineBootstrap>();
                go.AddComponent<EngineHud>();
            });
            Check(boot != null && boot.player != null, "Player assigned on EngineBootstrap", "Assign", delegate
            {
                if (boot == null || player == null) { ShowNotification(new GUIContent("Needs an Engine object and a PlayerController")); return; }
                Undo.RecordObject(boot, "Assign player");
                boot.player = player.transform;
            });
            bool hasFollow = cam != null && cam.GetComponent<CameraFollow2D>() != null;
            Check(hasFollow, "Camera follows the player (CameraFollow2D on Main Camera)", "Add", delegate
            {
                if (cam == null) { ShowNotification(new GUIContent("No camera tagged MainCamera")); return; }
                var f = Undo.AddComponent<CameraFollow2D>(cam.gameObject);
                f.target = player != null ? player.transform : (boot != null ? boot.player : null);
            });
            Check(Find<PlayerController>() != null, "Player (PlayerController) in the scene", null, null);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Tutorial layout", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "The engine knows where things are but draws nothing. This creates a TutorialWorld object with a labelled " +
                "placeholder for every interactable (Dad, gate, basin, stove, herbs...), animal spawn spot, building and zone. " +
                "Move them in the scene: interactables follow their object at runtime.", MessageType.Info);

            if (GUILayout.Button("Generate tutorial layout", GUILayout.Height(30))) GenerateLayout();

            var world = GameObject.Find("TutorialWorld");
            if (world != null) EditorGUILayout.LabelField("TutorialWorld in scene: " + world.transform.childCount + " objects");
        }

        void Check(bool ok, string label, string fixLabel, Action fix)
        {
            EditorGUILayout.BeginHorizontal();
            var old = GUI.color;
            GUI.color = ok ? new Color(0.5f, 0.9f, 0.5f) : new Color(1f, 0.7f, 0.4f);
            GUILayout.Label(ok ? "OK" : "!", GUILayout.Width(22));
            GUI.color = old;
            GUILayout.Label(label);
            GUILayout.FlexibleSpace();
            if (!ok && fix != null && GUILayout.Button(fixLabel, GUILayout.Width(70))) pending = fix;
            EditorGUILayout.EndHorizontal();
        }

        void GenerateLayout()
        {
            var existing = GameObject.Find("TutorialWorld");
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Tutorial layout",
                    "TutorialWorld already exists in this scene. Replace it? Anything you moved will be reset.", "Replace", "Cancel")) return;
                Undo.DestroyObjectImmediate(existing);
            }

            var sprite = EnsurePlaceholderSprite();
            var root = new GameObject("TutorialWorld");
            Undo.RegisterCreatedObjectUndo(root, "Generate tutorial layout");

            // A throwaway engine, only used to read where the interactables are defined.
            var engine = SaturdayWorld.Create();
            foreach (var it in engine.Interactions.All)
            {
                var go = new GameObject(it.Id);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(it.Kind.GetY(), it.Kind.GetY(), 0f);
                var marker = go.AddComponent<InteractableMarker>();
                marker.id = it.Id;
                //AddVisual(go.transform, sprite, it.Kind);
            }

            foreach (var s in Spots)
            {
                var go = new GameObject(s.id);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(s.x, s.y, 0f);
                var pm = go.AddComponent<PlacementMarker>();
                pm.id = s.id;
                pm.kind = s.kind;
                AddVisual(go.transform, sprite, s.kind);
            }

            foreach (var z in Zones)
            {
                var go = new GameObject(z.id);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(z.x, z.y, 0f);
                var pm = go.AddComponent<PlacementMarker>();
                pm.id = z.id;
                pm.kind = "zone";
                pm.size = new Vector2(z.w, z.h);
                pm.gizmoColor = new Color(0.4f, 1f, 0.5f, 0.8f);
            }

            // Cows entering this trigger count as herded. Give your cow objects the "Cow" tag, a Collider2D and a Rigidbody2D.
            EnsureTag("Cow");
            var barn = new GameObject("barn_zone");
            barn.transform.SetParent(root.transform, false);
            barn.transform.position = new Vector3(9.5f, 0.5f, 0f);
            var trigger = barn.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 2.4f;
            var emitter = barn.AddComponent<QuestEventEmitter>();
            emitter.eventType = TutorialEvents.Herd;
            emitter.eventKey = "cow";
            emitter.emitOnTrigger = true;
            emitter.once = false;
            emitter.onlyForTag = "Cow";
            var bm = barn.AddComponent<PlacementMarker>();
            bm.id = "barn_zone";
            bm.kind = "zone";
            bm.radius = 2.4f;
            bm.gizmoColor = new Color(1f, 0.6f, 0.2f, 0.9f);

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
        }

        static void AddVisual(Transform parent, Sprite sprite, string kind)
        {
            Style st;
            if (!Styles.TryGetValue(kind ?? "", out st)) st = new Style(Color.magenta, 0.8f, 0.8f);
            var v = new GameObject("Visual (placeholder)");
            v.transform.SetParent(parent, false);
            v.transform.localPosition = new Vector3(0f, st.lift + st.size.y * 0.5f, 0f);
            v.transform.localScale = new Vector3(st.size.x, st.size.y, 1f);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = st.color;
        }

        static void EnsureTag(string tag)
        {
            foreach (var t in UnityEditorInternal.InternalEditorUtility.tags) if (t == tag) return;
            UnityEditorInternal.InternalEditorUtility.AddTag(tag);
        }

        /// <summary>A plain white square saved once into the project so placeholder sprites survive scene saves.</summary>
        static Sprite EnsurePlaceholderSprite()
        {
            const string dir = "Assets/GameEngine/Generated";
            const string path = dir + "/placeholder_square.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(dir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/GameEngine")) AssetDatabase.CreateFolder("Assets", "GameEngine");
                AssetDatabase.CreateFolder("Assets/GameEngine", "Generated");
            }

            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var px = new Color32[16 * 16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 16f;
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ------------------------------------------------------------------ Quests tab

        void DrawQuestsTab()
        {
            EditorGUILayout.Space(4);
            var engine = EngineBootstrap.Engine;

            if (Application.isPlaying && engine != null)
            {
                EditorGUILayout.HelpBox("Live. Raise fires the step's own event for the remaining amount; Complete forces it done (its rewards fire).", MessageType.None);
                DrawNode(engine, engine.Quests.Root, 0);
                return;
            }

            if (definition == null) definition = TutorialQuests.ANormalSaturday();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("The tutorial quest tree (edit the content in TutorialQuests.cs)", EditorStyles.miniLabel);
            if (GUILayout.Button("Reload", GUILayout.Width(60))) definition = TutorialQuests.ANormalSaturday();
            EditorGUILayout.EndHorizontal();
            DrawDef(definition, 0);
        }

        static string Rules(QuestNodeDef d, Ordering ordering)
        {
            if (d.IsLeaf)
            {
                if (d.Condition == null) return "manual";
                return d.Condition.Type + " " + d.Condition.Key + (d.Condition.Count > 1 ? " x" + d.Condition.Count : "");
            }
            string order = ordering == Ordering.Sequential ? "in order" : "any order";
            string comp = d.Completion == CompletionRule.All ? "all" : "at least " + d.Threshold;
            return order + ", " + comp + (d.RequirePursue ? ", player picks" : "");
        }

        void DrawDetails(QuestNodeDef d, int depth)
        {
            string line;
            if (d.Meta.TryGetValue("line", out line))
            {
                string who;
                d.Meta.TryGetValue("speaker", out who);
                string teaches;
                d.Meta.TryGetValue("teaches", out teaches);
                DrawMini(depth, (who ?? "") + ": \"" + line + "\"" + (teaches != null ? "   (teaches: " + teaches + ")" : ""));
            }
            for (int i = 0; i < d.Rewards.Count; i++)
                DrawMini(depth, "reward: " + d.Rewards[i].Type.GetId() + " x" + d.Rewards[i].Amount);
        }

        static void DrawMini(int depth, string text)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(depth * 16 + 18);
            GUILayout.Label(text, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        void DrawDef(QuestNodeDef d, int depth)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(depth * 16);
            string head = d.Title + "   [" + Rules(d, d.Ordering) + "]";
            if (d.IsLeaf) GUILayout.Label("- " + head);
            else
            {
                bool open = !collapsed.Contains(d.Id);
                bool now = EditorGUILayout.Foldout(open, head, true);
                if (now != open) { if (now) collapsed.Remove(d.Id); else collapsed.Add(d.Id); }
            }
            EditorGUILayout.EndHorizontal();
            DrawDetails(d, depth);
            if (!d.IsLeaf && !collapsed.Contains(d.Id))
                for (int i = 0; i < d.Children.Count; i++) DrawDef(d.Children[i], depth + 1);
        }

        static Color StateColor(NodeState s)
        {
            switch (s)
            {
                case NodeState.Active: return new Color(0.55f, 1f, 0.55f);
                case NodeState.Available: return new Color(1f, 0.92f, 0.45f);
                case NodeState.Completed: return new Color(0.55f, 0.8f, 1f);
                case NodeState.LockedOut: return new Color(1f, 0.55f, 0.55f);
                default: return new Color(0.7f, 0.7f, 0.7f);
            }
        }

        void DrawNode(GameEngine engine, QuestNode n, int depth)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(depth * 16);

            var old = GUI.color;
            GUI.color = StateColor(n.State);
            string progress = (n.IsLeaf && n.Target <= 1) ? "" : "  " + n.Done + "/" + n.Target;
            string head = n.Def.Title + "   [" + n.State + progress + "; " + Rules(n.Def, n.Ordering) + "]";
            if (n.IsLeaf) GUILayout.Label("- " + head);
            else
            {
                bool open = !collapsed.Contains(n.Id);
                bool now = EditorGUILayout.Foldout(open, head, true);
                if (now != open) { if (now) collapsed.Remove(n.Id); else collapsed.Add(n.Id); }
            }
            GUI.color = old;

            GUILayout.FlexibleSpace();
            string id = n.Id;
            if (n.State == NodeState.Active)
            {
                if (n.IsLeaf && n.Def.Condition != null && GUILayout.Button("Raise", GUILayout.Width(52)))
                {
                    var c = n.Def.Condition;
                    int left = Mathf.Max(1, n.Target - n.Progress);
                    pending = delegate { engine.RaiseQuestEvent(c.Type, c.Key, left); };
                }
                if (GUILayout.Button("Complete", GUILayout.Width(70)))
                    pending = delegate { engine.Quests.Complete(id); };
            }
            else if (n.State == NodeState.Available && n.Parent != null && n.Parent.Def.RequirePursue)
            {
                if (GUILayout.Button("Pursue", GUILayout.Width(60)))
                    pending = delegate { engine.Quests.Pursue(id); };
            }
            EditorGUILayout.EndHorizontal();

            DrawDetails(n.Def, depth);
            if (!n.IsLeaf && !collapsed.Contains(n.Id))
                for (int i = 0; i < n.Children.Count; i++) DrawNode(engine, n.Children[i], depth + 1);
        }

        // ------------------------------------------------------------------ Debug tab

        void DrawDebugTab()
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Self-tests (work any time)", EditorStyles.boldLabel);
            /*if (GUILayout.Button("Run quest + engine self-tests"))
                report = QuestSelfTest.Run() + "\n" + EngineSelfTest.Run();*/
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.TextArea(report, GUILayout.MinHeight(110));

            EditorGUILayout.Space(8);
            var e = EngineBootstrap.Engine;
            if (!Application.isPlaying || e == null)
            {
                EditorGUILayout.HelpBox("Enter Play mode (with an EngineBootstrap in the scene) to use the live tools.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Raise a quest event", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            eventType = EditorGUILayout.TextField(eventType);
            eventKey = EditorGUILayout.TextField(eventKey);
            eventAmount = EditorGUILayout.IntField(eventAmount, GUILayout.Width(40));
            if (GUILayout.Button("Raise", GUILayout.Width(60)))
            {
                string t = eventType, k = eventKey;
                int a = Mathf.Max(1, eventAmount);
                pending = delegate { e.RaiseQuestEvent(t, k, a); };
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Items", EditorStyles.boldLabel);
            var sb = new System.Text.StringBuilder();
            foreach (var kv in e.Facts.Items) if (kv.Value > 0) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append("   ");
            EditorGUILayout.LabelField(sb.Length > 0 ? sb.ToString() : "(empty)");
            EditorGUILayout.BeginHorizontal();
            itemName = EditorGUILayout.TextField(itemName);
            itemAmount = EditorGUILayout.IntField(itemAmount, GUILayout.Width(40));
            if (GUILayout.Button("Give", GUILayout.Width(60)))
            {
                string n = itemName;
                int a = Mathf.Max(1, itemAmount);
                pending = delegate { e.Facts.Give(new GameModel.Item(n), a); };
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Conversations", EditorStyles.boldLabel);
            var convos = new List<Conversations.ConversationId>(e.ConversationLibrary.Keys);
            if (convos.Count > 0)
            {
                var convoNames = new string[convos.Count];
                for (int ci = 0; ci < convos.Count; ci++) convoNames[ci] = convos[ci].Value;
                convoIndex = Mathf.Clamp(convoIndex, 0, convos.Count - 1);
                EditorGUILayout.BeginHorizontal();
                convoIndex = EditorGUILayout.Popup(convoIndex, convoNames);
                if (GUILayout.Button("Start", GUILayout.Width(60)))
                {
                    var id = convos[convoIndex];
                    pending = delegate { e.StartConversation(id); };
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Jump the player to an interactable", EditorStyles.boldLabel);
            var ids = new List<string>();
            foreach (var it in e.Interactions.All) ids.Add(it.Id);
            if (ids.Count > 0)
            {
                jumpIndex = Mathf.Clamp(jumpIndex, 0, ids.Count - 1);
                EditorGUILayout.BeginHorizontal();
                jumpIndex = EditorGUILayout.Popup(jumpIndex, ids.ToArray());
                if (GUILayout.Button("Go", GUILayout.Width(60)))
                {
                    var target = e.Interactions.Get(ids[jumpIndex]);
                    var pc = Find<PlayerController>();
                    if (target != null && pc != null)
                        pending = delegate { pc.transform.position = new Vector3(target.Kind.GetX(), target.Kind.GetY() - 0.5f, pc.transform.position.z); };
                }
                EditorGUILayout.EndHorizontal();
            }
        }
    }

  public sealed class GameEngineWindow : EditorWindow {

    [MenuItem("Tools/Game Engine/sdsdf")]
    static void Open () {
      
    }
  }
  }

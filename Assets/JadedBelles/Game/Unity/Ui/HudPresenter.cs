using System.Collections.Generic;
using System.Text;
using Conversations;
using GameCore;
using GameModel;
using Quests;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Fills Hud.uxml from the engine: quest tracker, toast, interact prompt, conversation box with its choices, and the
    /// health / level / canister panel. It replaces the IMGUI bits of EngineHud and CombatHud and the uGUI interaction prompt.
    /// Presentation only: it reads engine state and calls Conversation.Advance() / Choose(). UiBootstrap ticks it once a frame.
    /// </summary>
    public sealed class HudPresenter
    {
        const float ToastSeconds = 6f;
        const float SlowTick = 0.25f;

        const string CollapsedPref = "hud.missionTabCollapsed";

        readonly string healthFlag;
        readonly MapsUnity.HudCorner statusCorner;
        readonly Vector2 statusOffset;
        readonly KeyCode missionTabKey;
        bool collapsed;
        GameEngine e;
        VisualElement root, tracker, trackerLines, status, healthBox, healthFill, toast, prompt, dialogue, choicesBox;
        Button trackerHandle;
        Label trackerTitle, healthText, metaLine, canisterLine, toastText, promptText, speaker, line, continueHint;

        string toastMessage;
        float toastUntil;
        float nextSlow;
        string trackerKey;
        Line shownLine;
        int shownChoices = -1;
        int shownFrame = -1;

        public HudPresenter(string healthFlag, MapsUnity.HudCorner statusCorner, Vector2 statusOffset, KeyCode missionTabKey)
        {
            this.healthFlag = healthFlag;
            this.statusCorner = statusCorner;
            this.statusOffset = statusOffset;
            this.missionTabKey = missionTabKey;
        }

        public VisualElement Root { get { return root; } }

        public void Bind(VisualElement root, GameEngine engine)
        {
            this.root = root;
            e = engine;
            tracker = root.Q<VisualElement>("tracker");
            trackerHandle = root.Q<Button>("tracker-handle");
            trackerTitle = root.Q<Label>("tracker-title");
            trackerLines = root.Q<VisualElement>("tracker-lines");
            status = root.Q<VisualElement>("status");
            healthBox = root.Q<VisualElement>("health-box");
            healthFill = root.Q<VisualElement>("health-fill");
            healthText = root.Q<Label>("health-text");
            metaLine = root.Q<Label>("meta-line");
            canisterLine = root.Q<Label>("canister-line");
            toast = root.Q<VisualElement>("toast");
            toastText = root.Q<Label>("toast-text");
            prompt = root.Q<VisualElement>("prompt");
            promptText = root.Q<Label>("prompt-text");
            dialogue = root.Q<VisualElement>("dialogue");
            speaker = root.Q<Label>("speaker");
            line = root.Q<Label>("line");
            choicesBox = root.Q<VisualElement>("choices");
            continueHint = root.Q<Label>("continue");

            collapsed = PlayerPrefs.GetInt(CollapsedPref, 0) == 1;
            tracker.EnableInClassList("collapsed", collapsed);
            trackerHandle.clicked += ToggleMissionTab;
            Layout();

            e.Toast += OnToast;
            dialogue.RegisterCallback<ClickEvent>(OnDialogueClick);
        }

        public void Unbind()
        {
            if (e != null) e.Toast -= OnToast;
            if (trackerHandle != null) trackerHandle.clicked -= ToggleMissionTab;
            if (dialogue != null) dialogue.UnregisterCallback<ClickEvent>(OnDialogueClick);
            e = null;
        }

        void OnToast(string message)
        {
            toastMessage = message;
            toastUntil = Time.time + ToastSeconds;
        }

        /// <summary>Once per frame.</summary>
        public void Tick()
        {
            if (e == null) return;

            // A cutscene has the screen.
            bool cutscene = e.CutsceneActive;
            root.style.display = cutscene ? DisplayStyle.None : DisplayStyle.Flex;
            if (cutscene) return;

            if ((Input.GetKeyDown(missionTabKey) || Pad.MissionTab) && !e.Conversation.Active && !e.UiBlocking) ToggleMissionTab();

            RefreshDialogue();
            RefreshPrompt();
            RefreshToast();

            if (Time.unscaledTime >= nextSlow)
            {
                nextSlow = Time.unscaledTime + SlowTick;
                Layout();
                RefreshTracker();
                RefreshStatus();
            }
        }

        // ------------------------------------------------------------------ placement and the mission tab

        void ToggleMissionTab()
        {
            collapsed = !collapsed;
            tracker.EnableInClassList("collapsed", collapsed);
            PlayerPrefs.SetInt(CollapsedPref, collapsed ? 1 : 0);
            UpdateHandle();
        }

        // The mission tab hangs under the minimap, on the same side of the screen; with no minimap it takes the top-right corner.
        // The status panel goes where the inspector says (UiBootstrap > Status Corner / Status Offset).
        void Layout()
        {
            MapsUnity.HudCorner corner;
            float margin, reserved;
            bool hasMap = MapsUnity.MinimapHud.TryGetPlacement(out corner, out margin, out reserved);
            if (!hasMap) { corner = MapsUnity.HudCorner.TopRight; margin = 16f; reserved = 0f; }

            bool right = corner == MapsUnity.HudCorner.TopRight || corner == MapsUnity.HudCorner.BottomRight;
            bool top = corner == MapsUnity.HudCorner.TopRight || corner == MapsUnity.HudCorner.TopLeft;
            Place(tracker, right, top, margin, margin + reserved + (hasMap ? 10f : 0f));
            tracker.EnableInClassList("at-left", !right);
            trackerAtRight = right;
            UpdateHandle();

            bool sRight = statusCorner == MapsUnity.HudCorner.TopRight || statusCorner == MapsUnity.HudCorner.BottomRight;
            bool sTop = statusCorner == MapsUnity.HudCorner.TopRight || statusCorner == MapsUnity.HudCorner.TopLeft;
            Place(status, sRight, sTop, statusOffset.x, statusOffset.y);
        }

        bool trackerAtRight = true;

        // The arrow points the way the tab will move: out of the screen edge when it is open, back in when it is folded away.
        void UpdateHandle()
        {
            trackerHandle.text = (trackerAtRight != collapsed) ? ">" : "<";
        }

        static void Place(VisualElement el, bool right, bool top, float horizontal, float vertical)
        {
            el.style.left = StyleKeyword.Null;
            el.style.right = StyleKeyword.Null;
            el.style.top = StyleKeyword.Null;
            el.style.bottom = StyleKeyword.Null;
            if (right) el.style.right = horizontal; else el.style.left = horizontal;
            if (top) el.style.top = vertical; else el.style.bottom = vertical;
        }

        // ------------------------------------------------------------------ conversation

        void RefreshDialogue()
        {
            var c = e.Conversation;
            bool on = c.Active && c.Current != null;
            SetShown(dialogue, on);
            if (!on) { shownLine = null; shownChoices = -1; return; }

            var node = c.Current;
            var choices = c.VisibleChoices;
            if (node != shownLine || choices.Count != shownChoices)
            {
                shownLine = node;
                shownChoices = choices.Count;
                padChoice = 0;
                shownFrame = Time.frameCount;

                speaker.text = node.Speaker.Name;
                SetShown(speaker, !string.IsNullOrEmpty(node.Speaker.Name));
                line.text = node.Text;

                choicesBox.Clear();
                for (int i = 0; i < choices.Count; i++)
                {
                    int index = i;
                    var button = new Button { text = (i + 1) + ".  " + choices[i].Text };
                    button.AddToClassList("btn");
                    button.AddToClassList("hud-choice");
                    button.clicked += () => e.Conversation.Choose(index);
                    choicesBox.Add(button);
                }
                SetShown(continueHint, choices.Count == 0);
            }

            // Keyboard works too: the mouse may be locked in 3D.
            if (Time.frameCount == shownFrame) return;
            if (PadDialogue(c, choices.Count)) return;
            if (choices.Count == 0)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) c.Advance();
            }
            else
            {
                for (int i = 0; i < choices.Count && i < 9; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { c.Choose(i); break; }
            }
        }

        int padChoice;

        // A advances; with choices, the d-pad or stick moves between them and A picks. True when the line moved on.
        bool PadDialogue(ConversationRunner c, int count)
        {
            if (!Pad.Connected) return false;
            if (count > 0)
            {
                if (Pad.Down(Pad.Button.Up)) padChoice--;
                if (Pad.Down(Pad.Button.Down)) padChoice++;
                padChoice = (padChoice % count + count) % count;
                for (int i = 0; i < choicesBox.childCount; i++)
                {
                    var button = choicesBox[i];
                    var colour = i == padChoice ? new StyleColor(new Color(1f, 0.82f, 0.15f)) : new StyleColor(StyleKeyword.Null);
                    button.style.borderLeftColor = button.style.borderRightColor = button.style.borderTopColor = button.style.borderBottomColor = colour;
                    var width = i == padChoice ? new StyleFloat(3f) : new StyleFloat(StyleKeyword.Null);
                    button.style.borderLeftWidth = button.style.borderRightWidth = button.style.borderTopWidth = button.style.borderBottomWidth = width;
                }
            }
            if (!Pad.Fresh(Pad.Button.South)) return false;
            Pad.Consume(Pad.Button.South);
            if (count > 0) c.Choose(padChoice);
            else c.Advance();
            return true;
        }

        void OnDialogueClick(ClickEvent evt)
        {
            if (e == null || Time.frameCount == shownFrame) return;
            var target = evt.target as VisualElement;
            if (target != null && (target is Button || target.GetFirstAncestorOfType<Button>() != null)) return;
            if (e.Conversation.Active && e.Conversation.VisibleChoices.Count == 0) e.Conversation.Advance();
        }

        // ------------------------------------------------------------------ prompt and toast

        void RefreshPrompt()
        {
            string text = null;
            var t = e.Interactions.Target;
            if (t != null && !e.Conversation.Active && !e.UiBlocking)
            {
                if (!string.IsNullOrEmpty(t.Prompt)) text = t.Prompt;
                else if (!CombatWorld.Is3D)   // the 2D scenes label what is under the cursor
                {
                    string who = string.IsNullOrEmpty(t.DisplayName) ? t.Kind.ToString() : t.DisplayName;
                    text = who + (e.Interactions.IsAvailable(t) ? "" : " (not yet)");
                }
            }
            SetShown(prompt, text != null);
            if (text != null && promptText.text != text) promptText.text = text;
        }

        void RefreshToast()
        {
            bool on = Time.time < toastUntil && !string.IsNullOrEmpty(toastMessage);
            SetShown(toast, on);
            if (on && toastText.text != toastMessage) toastText.text = toastMessage;
        }

        // ------------------------------------------------------------------ tracker and status (a few times a second)

        void RefreshTracker()
        {
            var entries = new List<string>();
            string head = null;
            foreach (var n in e.Quests.ActiveLeaves())
            {
                var chore = n;
                while (chore.Parent != null && chore.Parent.Parent != null) chore = chore.Parent;
                if (head == null) head = chore.Def.Title;

                var sb = new StringBuilder(n.Def.Title);
                if (n.Target > 1) sb.Append(" (").Append(n.Progress).Append("/").Append(n.Target).Append(")");
                if (n.Def.Condition != null && n.Def.Condition.Type == TutorialEvents.Draw)
                    sb.Append("   draw: ").Append(n.Def.Condition.Key);
                entries.Add(sb.ToString());
            }
            foreach (var c in e.Quests.Choices()) entries.Add(c.Def.Title + " (pick one)");

            string key = head + "|" + string.Join("|", entries.ToArray());
            if (key == trackerKey) return;
            trackerKey = key;

            SetShown(tracker, entries.Count > 0);
            trackerTitle.text = head ?? "";
            SetShown(trackerTitle, !string.IsNullOrEmpty(head));
            trackerLines.Clear();
            foreach (var text in entries)
            {
                var l = new Label("-  " + text);
                l.AddToClassList("hud-line-item");
                l.pickingMode = PickingMode.Ignore;
                trackerLines.Add(l);
            }
        }

        void RefreshStatus()
        {
            var p = PlayerCombatLink.Combatant;
            string canister = e.ActiveCanisterSummary();
            bool showCanister = canister != null && !e.Conversation.Active;
            bool showHealth = p != null && (string.IsNullOrEmpty(healthFlag) || e.Facts.HasFlag(healthFlag));

            SetShown(status, p != null || showCanister);
            SetShown(healthBox, showHealth);
            SetShown(metaLine, p != null);
            SetShown(canisterLine, showCanister);
            if (showCanister) canisterLine.text = canister;
            if (p == null) return;

            var health = p.Health;
            float f = Mathf.Clamp01(health.Fraction);
            healthFill.style.width = Length.Percent(f * 100f);
            healthFill.style.backgroundColor = Color.Lerp(new Color(0.85f, 0.15f, 0.15f), new Color(0.2f, 0.8f, 0.3f), f);
            healthText.text = Mathf.CeilToInt(health.Current) + " / " + Mathf.CeilToInt(health.Max);

            var wc = PlayerCombatLink.Weapon;
            var w = wc != null ? wc.Weapon : null;
            metaLine.text = "Lv " + p.Level + "   " + (w != null ? w.Data.DisplayName : "Unarmed");
        }

        static void SetShown(VisualElement el, bool on) { el.EnableInClassList("hidden", !on); }
    }
}

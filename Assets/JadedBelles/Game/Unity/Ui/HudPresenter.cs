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
        Label quickHealLine;

        string toastMessage;
        float toastUntil;
        float nextSlow;
        string trackerKey;
        Button mainTab, sideTab;
        bool showSide;
        Line shownLine;
        int shownChoices = -1;
        int shownFrame = -1;
        int padChoice = -1;   // choice highlighted with the D-pad; -1 = none yet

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
            quickHealLine = root.Q<Label>("quickheal-line");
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
            mainTab = root.Q<Button>("tab-main");
            sideTab = root.Q<Button>("tab-side");
            mainTab.focusable = sideTab.focusable = false;
            mainTab.clicked += OpenMain;
            sideTab.clicked += OpenSide;
            trackerKey = null;
            Layout();

            e.Toast += OnToast;
            dialogue.RegisterCallback<ClickEvent>(OnDialogueClick);
        }

        public void Unbind()
        {
            if (e != null) e.Toast -= OnToast;
            if (trackerHandle != null) trackerHandle.clicked -= ToggleMissionTab;
            if (mainTab != null) mainTab.clicked -= OpenMain;
            if (sideTab != null) sideTab.clicked -= OpenSide;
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

            if (!e.Conversation.Active && !e.UiBlocking)
            {
                // N, or hold LT and click L3: follow the next quest.
                bool padCycle = GamepadInput.MissionTab && GamepadInput.SprintHeld;
                if (Input.GetKeyDown(KeyCode.N) || padCycle) Track(null, true);
                else if (Input.GetKeyDown(missionTabKey) || GamepadInput.MissionTab) ToggleMissionTab();
            }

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
                shownFrame = Time.frameCount;
                padChoice = -1;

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
                    button.focusable = false;   // the D-pad highlight below does the selecting, so A is not handled twice
                    button.clicked += () => e.Conversation.Choose(index);
                    choicesBox.Add(button);
                }
                SetShown(continueHint, choices.Count == 0);
            }

            // Keyboard works too: the mouse may be locked in 3D.
            if (Time.frameCount == shownFrame) return;
            if (choices.Count == 0)
            {
                bool pad = GamepadInput.Confirm;
                if (pad) GamepadInput.ClaimConfirm();
                if (pad || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) c.Advance();
            }
            else
            {
                for (int i = 0; i < choices.Count && i < 9; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { c.Choose(i); return; }

                int step = GamepadInput.DpadDown ? 1 : GamepadInput.DpadUp ? -1 : 0;
                if (step != 0) Highlight(padChoice < 0 ? 0 : (padChoice + step + choices.Count) % choices.Count);
                if (GamepadInput.Confirm)
                {
                    GamepadInput.ClaimConfirm();
                    if (padChoice < 0) Highlight(0);          // first press only shows the highlight
                    else c.Choose(padChoice);
                }
            }
        }

        void Highlight(int index)
        {
            padChoice = index;
            for (int i = 0; i < choicesBox.childCount; i++)
            {
                var el = choicesBox[i];
                var colour = new StyleColor(new Color(1f, 0.82f, 0.3f));
                el.style.borderLeftWidth = i == index ? new StyleFloat(6f) : new StyleFloat(StyleKeyword.Null);
                el.style.borderLeftColor = i == index ? colour : new StyleColor(StyleKeyword.Null);
            }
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

        void OpenMain() { showSide = false; Track(null, false); }     // the Main tab follows the main quest again
        void OpenSide() { showSide = true; nextSlow = 0f; }

        void Track(string sideId, bool cycle)
        {
            if (cycle)
            {
                e.Tracking.Next();
                showSide = e.Tracking.SideId != null;
            }
            else e.Tracking.SideId = sideId;
            nextSlow = 0f;
        }

        string StepText(QuestNode n)
        {
            var sb = new StringBuilder(n.Def.Title);
            if (n.Target > 1) sb.Append(" (").Append(n.Progress).Append("/").Append(n.Target).Append(")");
            if (n.Def.Condition != null && n.Def.Condition.Type == TutorialEvents.Draw)
                sb.Append("   draw: ").Append(n.Def.Condition.Key);
            return sb.ToString();
        }

        void RefreshTracker()
        {
            var tracking = e.Tracking;
            var tracked = tracking.Tracked();
            var sides = tracking.ActiveSideQuests();
            var leaves = e.Quests.ActiveLeaves();

            // Each row: side quest id (null for a plain line) and its text.
            var rows = new List<KeyValuePair<string, string>>();
            string head = null;
            if (showSide)
            {
                foreach (var q in sides)
                {
                    rows.Add(new KeyValuePair<string, string>(q.Id, q.Def.Title));
                    foreach (var n in leaves)
                        if (tracking.SideOf(n) == q) rows.Add(new KeyValuePair<string, string>(null, "-  " + StepText(n)));
                }
                if (sides.Count == 0) rows.Add(new KeyValuePair<string, string>(null, "No side quests yet."));
            }
            else
            {
                foreach (var n in leaves)
                {
                    if (tracking.SideOf(n) != null) continue;
                    var chore = n;
                    while (chore.Parent != null && chore.Parent.Parent != null) chore = chore.Parent;
                    if (head == null) head = chore.Def.Title;
                    rows.Add(new KeyValuePair<string, string>(null, "-  " + StepText(n)));
                }
                foreach (var c in e.Quests.Choices()) rows.Add(new KeyValuePair<string, string>(null, "-  " + c.Def.Title + " (pick one)"));
            }

            var key = new StringBuilder().Append(showSide).Append(tracked != null ? tracked.Id : "").Append(sides.Count).Append(head);
            foreach (var r in rows) key.Append('|').Append(r.Key).Append(r.Value);
            if (key.ToString() == trackerKey) return;
            trackerKey = key.ToString();

            SetShown(tracker, leaves.Count > 0 || rows.Count > 0 && !showSide);
            mainTab.EnableInClassList("open", !showSide);
            sideTab.EnableInClassList("open", showSide);
            sideTab.text = "Side (" + sides.Count + ")";
            trackerTitle.text = head ?? "";
            SetShown(trackerTitle, !string.IsNullOrEmpty(head));
            trackerLines.Clear();
            foreach (var r in rows)
            {
                if (r.Key != null)
                {
                    string id = r.Key;
                    bool on = tracked != null && tracked.Id == id;
                    var button = new Button { text = (on ? "[Tracking] " : "") + r.Value };
                    button.AddToClassList("btn");
                    button.AddToClassList("hud-quest");
                    button.EnableInClassList("tracked", on);
                    button.focusable = false;
                    button.clicked += () => Track(on ? null : id, false);
                    trackerLines.Add(button);
                    continue;
                }
                var l = new Label(r.Value);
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

            SetShown(status, p != null || showCanister || (e.HasQuickHeal && !e.Conversation.Active));
            SetShown(healthBox, showHealth);
            SetShown(metaLine, p != null);
            SetShown(canisterLine, showCanister);
            if (showCanister) canisterLine.text = canister;
            bool showQuick = e.HasQuickHeal && !e.Conversation.Active;
            SetShown(quickHealLine, showQuick);
            if (showQuick) quickHealLine.text = "[H / D-pad down]  " + e.QuickHealName + "  x" + e.QuickHealCount;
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

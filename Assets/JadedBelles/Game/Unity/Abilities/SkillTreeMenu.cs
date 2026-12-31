using System.Collections.Generic;

using Game.Abilities;
using Game.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity
{
    /// <summary>
    /// The skill tree, drawn as a grimoire (UI/Resources/UI/Grimoire.uxml + GrimoireStyle.uss).
    /// Open: K, or hold L3 on a controller. GrimoireModel decides what the buttons do; this only reads input and draws.
    /// </summary>
    public sealed class SkillTreeMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public KeyCode toggleKey = KeyCode.K;
        public float holdToOpen = 0.5f;
        [Tooltip("Optional book-style font. Falls back to Resources/UI/GrimoireFont, then the panel's default.")]
        public Font font;

        static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };
        static readonly string[] SlotNames = { "Up / 1", "Right / 2", "Down / 3", "Left / 4" };

        GrimoireModel model;
        UIDocument document;
        VisualElement root, book, tiers, tabs;
        Texture2D parchment;
        readonly List<Label> sigils = new List<Label>();
        readonly Label[] slots = new Label[4];
        float held, nextStep;
        bool heldUsed, cursorWas, menuWas;
        CursorLockMode lockWas;

        void Update()
        {
            if (Time.timeScale == 0f) return;   // paused

            // Hold L3 (a tap still folds the mission tab).
            held = GamepadInput.MissionTabHeld ? held + Time.unscaledDeltaTime : 0f;
            if (held == 0f) heldUsed = false;
            bool padToggle = held >= holdToOpen && !heldUsed;
            if (padToggle) heldUsed = true;

            var engine = EngineBootstrap.Engine;
            bool busy = StatsMenu.IsOpen || engine != null && (engine.UiBlocking || engine.Conversation.Active);
            if ((Input.GetKeyDown(toggleKey) || padToggle) && (IsOpen || !busy)) SetOpen(!IsOpen);
            if (!IsOpen) return;

            var host = HemdawnSkillTreeHost.Instance;
            var abilities = PlayerAbilities.Instance;
            var player = PlayerCombatLink.Combatant;
            if (host == null || host.State == null || abilities == null || player == null || player.Levels.SkillPointsLocked)
            {
                SetOpen(false);   // the book stays shut until the tree opens (after the orbs)
                return;
            }
            if (model == null || model.State != host.State) { model = new GrimoireModel(host.State, host.Tree, abilities.Book); Refresh(); }
            Read();
        }

        void LateUpdate()
        {
            if (!IsOpen) return;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        void OnDisable() { if (IsOpen) SetOpen(false); }

        void SetOpen(bool open)
        {
            if (open && !Build()) return;
            if (open)
            {
                lockWas = UnityEngine.Cursor.lockState; cursorWas = UnityEngine.Cursor.visible;
                menuWas = PlayerInputSource3D.MenuOpen;
                PlayerInputSource3D.MenuOpen = true;   // keeps the pad from moving or attacking
                model = null;
            }
            else
            {
                UnityEngine.Cursor.lockState = lockWas; UnityEngine.Cursor.visible = cursorWas;
                PlayerInputSource3D.MenuOpen = menuWas;
            }
            IsOpen = open;
            if (root != null) root.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ------------------------------------------------------------------ input

        void Read()
        {
            bool changed = false;
            var stick = GamepadInput.Move;
            int dx = 0, dy = 0;
            if (stick.magnitude < 0.5f) nextStep = 0f;
            else if (Time.unscaledTime >= nextStep)
            {
                nextStep = Time.unscaledTime + (nextStep == 0f ? 0.35f : 0.12f);
                if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) dx = stick.x > 0 ? 1 : -1; else dy = stick.y > 0 ? -1 : 1;
            }

            // While preparing, the same buttons that cast in play pick the slot.
            int slot = -1;
            if (GamepadInput.AbilityPressed(0) || Input.GetKeyDown(KeyCode.Alpha1)) slot = 0;
            else if (GamepadInput.AbilityPressed(1) || Input.GetKeyDown(KeyCode.Alpha2)) slot = 1;
            else if (GamepadInput.AbilityPressed(2) || Input.GetKeyDown(KeyCode.Alpha3)) slot = 2;
            else if (GamepadInput.AbilityPressed(3) || Input.GetKeyDown(KeyCode.Alpha4)) slot = 3;

            if (slot >= 0 && model.Preparing) { model.Prepare(slot); changed = true; }
            else
            {
                if (GamepadInput.DpadLeft || Input.GetKeyDown(KeyCode.LeftArrow)) dx = -1;
                if (GamepadInput.DpadRight || Input.GetKeyDown(KeyCode.RightArrow)) dx = 1;
                if (GamepadInput.DpadUp || Input.GetKeyDown(KeyCode.UpArrow)) dy = -1;
                if (GamepadInput.DpadDown || Input.GetKeyDown(KeyCode.DownArrow)) dy = 1;
            }
            if (dx != 0 || dy != 0) { model.Move(dx, dy); changed = true; }

            if (GamepadInput.NextAbilityPage || Input.GetKeyDown(KeyCode.LeftBracket)) { model.TurnTo(model.Chapter - 1); changed = true; }
            if (GamepadInput.NextCanister || Input.GetKeyDown(KeyCode.RightBracket)) { model.TurnTo(model.Chapter + 1); changed = true; }
            if (GamepadInput.Confirm) { GamepadInput.ClaimConfirm(); model.Confirm(); changed = true; }
            if (Input.GetKeyDown(KeyCode.Return)) { model.Confirm(); changed = true; }
            if (GamepadInput.Unmake || Input.GetKeyDown(KeyCode.Backspace)) { model.Unmake(); changed = true; }

            bool back = GamepadInput.Back;
            if (back) GamepadInput.ClaimBack();
            if (back || Input.GetKeyDown(KeyCode.Escape))
            {
                if (model.Back()) changed = true;
                else { SetOpen(false); return; }
            }
            if (changed) Refresh();
        }

        // ------------------------------------------------------------------ drawing

        bool Build()
        {
            if (root != null && document != null && root.parent == document.rootVisualElement) return true;
            var tree = Resources.Load<VisualTreeAsset>("UI/Grimoire");
            if (document == null)
            {
                var existing = FindObjectOfType<UIDocument>();
                if (tree == null || existing == null || existing.panelSettings == null)
                {
                    Debug.LogWarning("Grimoire: needs Resources/UI/Grimoire.uxml and a UIDocument with Panel Settings in the scene.");
                    return false;
                }
                var go = new GameObject("Grimoire");
                go.transform.SetParent(transform, false);
                document = go.AddComponent<UIDocument>();
                document.panelSettings = existing.panelSettings;
                document.sortingOrder = 100;
            }

            root = tree.Instantiate();
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.top = 0; root.style.right = 0; root.style.bottom = 0;
            root.style.display = DisplayStyle.None;
            document.rootVisualElement.Add(root);

            var face = font != null ? font : Resources.Load<Font>("UI/GrimoireFont");
            if (face != null) root.style.unityFontDefinition = FontDefinition.FromFont(face);

            book = root.Q("book"); tiers = root.Q("tiers"); tabs = root.Q("tabs");
            // The book is laid out at one size and scaled to whatever screen it is on.
            root.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float scale = Mathf.Min(e.newRect.width / 1260f, e.newRect.height / 790f);
                book.style.scale = new Scale(new Vector3(scale, scale, 1f));
            });

            if (parchment == null) parchment = Parchment();
            foreach (var name in new[] { "left", "right" }) root.Q(name).style.backgroundImage = new StyleBackground(parchment);

            for (int i = 0; i < GrimoireModel.Chapters.Length; i++)
            {
                int chapter = i;
                var tab = new Label(GrimoireModel.Chapters[i].ToString());
                tab.AddToClassList("grim-tab");
                tab.RegisterCallback<ClickEvent>(_ => { model.TurnTo(chapter); Refresh(); });
                tabs.Add(tab);
            }

            sigils.Clear();
            for (int r = 0; r < GrimoireModel.Rows; r++)
            {
                var row = new VisualElement();
                row.AddToClassList("grim-tier");
                var numeral = new Label(Numerals[r]);
                numeral.AddToClassList("grim-numeral");
                row.Add(numeral);
                for (int c = 0; c < GrimoireModel.Cols; c++)
                {
                    int rr = r, cc = c;
                    var sigil = new Label();
                    sigil.AddToClassList("grim-sigil");
                    // First click selects, clicking the chosen sigil again acts.
                    sigil.RegisterCallback<ClickEvent>(_ =>
                    {
                        if (model.Row == rr && model.Col == cc) model.Confirm(); else model.Select(rr, cc);
                        Refresh();
                    });
                    row.Add(sigil);
                    sigils.Add(sigil);
                }
                tiers.Add(row);
            }

            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                var element = root.Q("slot-" + i);
                slots[i] = new Label();
                element.Add(slots[i]);
                element.RegisterCallback<ClickEvent>(_ => { model.Prepare(slot); Refresh(); });
            }
            return true;
        }

        void Set(string name, string text) { root.Q<Label>(name).text = text; }

        void Refresh()
        {
            if (model == null || root == null) return;
            var player = PlayerCombatLink.Combatant;

            for (int i = 0; i < tabs.childCount; i++) tabs[i].EnableInClassList("grim-tab--open", i == model.Chapter);
            Set("chapter", "The Book of " + GrimoireModel.Chapters[model.Chapter]);
            Set("points", "Unspent ink: " + (player != null ? player.Levels.SkillPoints : 0) + " skill points");

            for (int i = 0; i < sigils.Count; i++)
            {
                int r = i / GrimoireModel.Cols, c = i % GrimoireModel.Cols;
                var node = model.NodeAt(r, c);
                var sigil = sigils[i];
                sigil.visible = node != null;
                if (node == null) continue;
                var mark = model.Mark(node);
                bool pinnacle = i == GrimoireModel.Rows * GrimoireModel.Cols - 1;
                sigil.text = (c + 1).ToString();   // the pinnacle is marked by its ring; fonts often lack a star
                sigil.EnableInClassList("grim-sigil--passive", !pinnacle && string.IsNullOrEmpty(node.AbilityId));
                sigil.EnableInClassList("grim-sigil--pinnacle", pinnacle);
                sigil.EnableInClassList("grim-sigil--unwritten", mark == GrimoireMark.Unwritten);
                sigil.EnableInClassList("grim-sigil--ready", mark == GrimoireMark.Ready);
                sigil.EnableInClassList("grim-sigil--inscribed", mark == GrimoireMark.Inscribed);
                sigil.EnableInClassList("grim-sigil--chosen", r == model.Row && c == model.Col);
            }

            var chosen = model.Selected;
            if (chosen != null)
            {
                AbilityDef spell = null;
                bool isSpell = !string.IsNullOrEmpty(chosen.AbilityId) && AbilityLibrary.Shared.TryGet(chosen.AbilityId, out spell);
                Set("name", chosen.Name);
                Set("kind", isSpell ? "Spell · " + spell.ManaCost.ToString("0") + " mana · " + spell.Cooldown.ToString("0") + "s" : "Passive");
                Set("text", chosen.Description);
                Set("state", model.Preparing ? "Choose a slot: hold RB (Z) and press a face button (or 1-4)" : model.Explain(chosen));
            }

            for (int i = 0; i < slots.Length; i++)
            {
                AbilityDef def;
                slots[i].text = SlotNames[i] + "\n" + (AbilityLibrary.Shared.TryGet(model.Book.SlotAt(i), out def) ? def.Name : "—");
                slots[i].parent.EnableInClassList("grim-slot--calling", model.Preparing);
            }

            var bonds = new List<string>();
            foreach (var pair in Resonances.All)
                if (Resonances.IsActive(model.State, model.Tree, pair)) bonds.Add(pair.Name);
            Set("bonds", bonds.Count > 0 ? "Resonance: " + string.Join(", ", bonds) : "");

            Set("prompts", "A / Enter  inscribe or prepare      X / Backspace  unmake      LB RB / [ ]  turn chapter      B / Esc  close");
        }

        // Aged paper made at run time, so no art asset is needed.
        static Texture2D Parchment()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var paper = new Color(0.86f, 0.78f, 0.61f);
            var stain = new Color(0.60f, 0.45f, 0.27f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float blotch = Mathf.PerlinNoise(x * 0.025f, y * 0.025f) * 0.5f + Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.12f;
                    float edge = Mathf.Max(Mathf.Abs(x / (size - 1f) - 0.5f), Mathf.Abs(y / (size - 1f) - 0.5f)) * 2f;
                    texture.SetPixel(x, y, Color.Lerp(paper, stain, Mathf.Clamp01(blotch * 0.5f + Mathf.Pow(edge, 6f) * 0.7f)));
                }
            texture.Apply();
            return texture;
        }
    }
}

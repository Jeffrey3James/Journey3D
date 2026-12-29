using Game.Abilities;
using Game.Progression;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// K opens the skill tree: pick a branch and tier, buy nodes, and put unlocked abilities on keys 1-4.
    /// Placeholder IMGUI look. Without a HemdawnSkillTreeHost it can still list and assign whatever is unlocked.
    /// </summary>
    public sealed class SkillTreeMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public KeyCode toggleKey = KeyCode.K;

        int _branch, _tier;
        Vector2 _scroll;
        CursorLockMode _lock;
        bool _cursor;

        void Update()
        {
            if (Time.timeScale == 0f) return;   // paused
            if (Input.GetKeyDown(toggleKey) && !StatsMenu.IsOpen) SetOpen(!IsOpen);
            else if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) SetOpen(false);
        }

        void LateUpdate()
        {
            if (!IsOpen) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDisable() { if (IsOpen) SetOpen(false); }

        void SetOpen(bool open)
        {
            if (open) { _lock = Cursor.lockState; _cursor = Cursor.visible; }
            else { Cursor.lockState = _lock; Cursor.visible = _cursor; }
            IsOpen = open;
        }

        void OnGUI()
        {
            var abilities = PlayerAbilities.Instance;
            if (!IsOpen || abilities == null) return;
            var host = HemdawnSkillTreeHost.Instance;
            var state = host != null ? host.State : null;

            float w = Mathf.Min(720f, Screen.width - 20f), h = Screen.height - 120f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, 20f, w, h), GUI.skin.box);

            var player = PlayerCombatLink.Combatant;
            GUILayout.Label("SKILL TREE   (K or Esc closes)" + (state != null && player != null ? "   Skill points: " + player.Levels.SkillPoints : ""));
            if (player != null && player.Levels.SkillPointsLocked)
            {
                GUILayout.Label("Locked. The skill tree opens after the orbs.");
                GUILayout.EndArea();
                return;
            }
            _branch = GUILayout.Toolbar(_branch, System.Enum.GetNames(typeof(AuraBranch)));
            _tier = GUILayout.Toolbar(_tier, new[] { "Tier I", "Tier II", "Tier III", "Tier IV", "Tier V" });

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (state == null)
            {
                GUILayout.Label("No skill tree loaded, so nothing can be bought. Unlocked abilities:");
                foreach (var def in AbilityLibrary.Shared.All)
                    if (abilities.Book.Has(def.Id)) Row(abilities, def.Name, def.Description, def.Id);
            }
            else
            {
                var branch = (AuraBranch)System.Enum.GetValues(typeof(AuraBranch)).GetValue(_branch);
                foreach (var node in host.Tree.InBranch(branch))
                {
                    int number = int.Parse(node.Id.Value.Substring(node.Id.Value.LastIndexOf('_') + 1));
                    if ((number - 1) / 10 != _tier) continue;

                    GUILayout.BeginHorizontal(GUI.skin.box);
                    GUILayout.Label(node.Name + "\n" + node.Description, GUILayout.Width(w - 270f));
                    if (state.RankOf(node.Id) > 0 || (!string.IsNullOrEmpty(node.AbilityId) && abilities.Book.Has(node.AbilityId)))
                    {
                        if (string.IsNullOrEmpty(node.AbilityId)) GUILayout.Label("Owned");
                        else SlotButtons(abilities, node.AbilityId);
                    }
                    else
                    {
                        var block = state.CanInvest(node.Id);
                        GUI.enabled = block == SkillBlock.None;
                        if (GUILayout.Button(block == SkillBlock.None ? "Buy" : block == SkillBlock.ComingSoon ? "Coming soon" : block.ToString(), GUILayout.Width(180f)))
                            state.Invest(node.Id);
                        GUI.enabled = true;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();

            for (int i = 0; i < abilities.Book.SlotCount; i++)
            {
                AbilityDef slotted;
                GUILayout.Label("Key " + (i + 1) + ": " + (AbilityLibrary.Shared.TryGet(abilities.Book.SlotAt(i), out slotted) ? slotted.Name : "empty"));
            }
            GUILayout.EndArea();
        }

        static void Row(PlayerAbilities abilities, string name, string text, string id)
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label(name + "\n" + text);
            SlotButtons(abilities, id);
            GUILayout.EndHorizontal();
        }

        static void SlotButtons(PlayerAbilities abilities, string id)
        {
            for (int i = 0; i < abilities.Book.SlotCount; i++)
                if (GUILayout.Button((i + 1).ToString(), GUILayout.Width(40f))) abilities.Book.Assign(i, id);
        }
    }
}

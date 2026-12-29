using Game.Combat;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// P opens the stats screen. Placeholder IMGUI look, like the skill tree. PlayerAbilities adds it by itself.
    /// </summary>
    public sealed class StatsMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public KeyCode toggleKey = KeyCode.P;

        Vector2 _scroll;
        CursorLockMode _lock;
        bool _cursor;

        void Update()
        {
            if (Time.timeScale == 0f) return;   // paused
            if (Input.GetKeyDown(toggleKey) && !SkillTreeMenu.IsOpen) SetOpen(!IsOpen);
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
            if (!IsOpen) return;
            var player = PlayerCombatLink.Combatant;
            if (player == null) return;

            var weapon = PlayerCombatLink.Weapon;
            var abilities = PlayerAbilities.Instance;
            var mana = abilities != null ? abilities.Mana : null;
            var rows = StatReport.Build(player, weapon != null ? weapon.StatsWithWeapon : null,
                mana != null ? mana.Current : -1f, mana != null ? mana.Max : 0f);

            float w = Mathf.Min(720f, Screen.width - 20f), h = Screen.height - 120f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, 20f, w, h), GUI.skin.box);
            GUILayout.Label("STATS   (P or Esc closes)");
            _scroll = GUILayout.BeginScrollView(_scroll);
            string section = null;
            foreach (var row in rows)
            {
                if (row.Section != section)
                {
                    section = row.Section;
                    GUILayout.Space(8f);
                    GUILayout.Label(section.ToUpperInvariant());
                }
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label(row.Name, GUILayout.Width(w * 0.28f));
                GUILayout.Label(row.Value, GUILayout.Width(w * 0.24f));
                GUILayout.Label(row.Detail);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}

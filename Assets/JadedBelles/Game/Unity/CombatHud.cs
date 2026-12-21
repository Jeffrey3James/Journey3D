using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Player health bar, level and held weapon (IMGUI, no prefabs). Add it next to EngineHud.
    /// Reads the player's combat through PlayerCombatLink (2D PlayerCombat or 3D PlayerCombat3D), so it does nothing until the player has one.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [Tooltip("The health bar stays hidden until the story sets this flag (a quest node's .Sets(flag)). Leave empty to always show it.")]
        public string showHealthWhenFlag = "hud_health";

        void OnGUI()
        {
            if (GameUnity.Ui.UiBootstrap.HudOwned) return;   // the UI Toolkit HUD draws the health panel
            var e = EngineBootstrap.Engine;
            var p = PlayerCombatLink.Combatant;
            if (e == null || p == null || e.CutsceneActive) return;

            float s = Mathf.Max(1f, Screen.height / 540f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float h = Screen.height / s;

            var health = p.Health;
            var bar = new Rect(10, h - 56, 200, 16);

            // Not shown until the story reveals it. The level and weapon line below always shows.
            if (string.IsNullOrEmpty(showHealthWhenFlag) || e.Facts.HasFlag(showHealthWhenFlag))
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(0.85f, 0.15f, 0.15f), new Color(0.2f, 0.8f, 0.3f), health.Fraction);
                GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * Mathf.Clamp01(health.Fraction), bar.height - 2), Texture2D.whiteTexture);
                GUI.color = old;

                GUI.Label(new Rect(bar.x + 4, bar.y - 1, bar.width, bar.height + 2),
                          Mathf.CeilToInt(health.Current) + " / " + Mathf.CeilToInt(health.Max));
            }

            var wc = PlayerCombatLink.Weapon;
            var w = wc != null ? wc.Weapon : null;
            GUI.Label(new Rect(bar.x, bar.y + 18, 300, 20),
                      "Lv " + p.Level + "   " + (w != null ? w.Data.DisplayName : "Unarmed"));
        }
    }
}

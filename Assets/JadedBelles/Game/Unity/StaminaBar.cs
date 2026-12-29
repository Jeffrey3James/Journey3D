using Characters;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A small stamina meter over one hero's head, shown only while it is not full. Added by code, so no scene setup.
    /// Red means run dry: sprint is locked until it recovers a bit.
    /// </summary>
    public sealed class StaminaBar : MonoBehaviour
    {
        public PlayerCore3D core;
        const float Width = 46f, Height = 6f, AboveHead = 0.35f;
        CharacterController cc;

        void Awake() { cc = GetComponent<CharacterController>(); }

        void OnGUI()
        {
            if (core == null || core.Stamina.Fraction >= 0.999f) return;
            var e = EngineBootstrap.Engine;
            if (PlayerInputSource3D.MenuOpen || SkillTreeMenu.IsOpen || StatsMenu.IsOpen) return;
            if (e != null && (e.CutsceneActive || e.UiBlocking || e.Conversation.Active)) return;
            var cam = Camera.main;
            if (cam == null) return;

            float top = cc != null ? cc.center.y + cc.height * 0.5f : 1.8f;
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * (top + AboveHead));
            if (screen.z <= 0f) return;

            float s = Mathf.Max(1f, Screen.height / 540f);
            var bar = new Rect(screen.x - Width * s * 0.5f, Screen.height - screen.y, Width * s, Height * s);

            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = core.Stamina.Exhausted ? new Color(0.9f, 0.25f, 0.2f) : new Color(0.95f, 0.8f, 0.2f);
            GUI.DrawTexture(new Rect(bar.x + s, bar.y + s, (bar.width - 2f * s) * core.Stamina.Fraction, bar.height - 2f * s), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

using System.Collections.Generic;
using Game.Shooter;
using UnityEngine;

namespace GameUnity.Shooter
{
    /// <summary>Crosshair, draw meter, ammo, hit markers and damage numbers (IMGUI, no prefabs). ShooterController adds it.</summary>
    [RequireComponent(typeof(ShooterController))]
    public sealed class ShooterHud : MonoBehaviour
    {
        class Number { public Vector3 at; public string text; public float born; public bool head; }

        ShooterController shooter;
        readonly List<Number> numbers = new List<Number>();
        float markerUntil;
        Color markerColor = Color.white;

        void Awake() { shooter = GetComponent<ShooterController>(); }
        void OnEnable() { shooter.HitLanded += OnHit; }
        void OnDisable() { shooter.HitLanded -= OnHit; }

        void OnHit(Vector3 at, float amount, bool head, bool killed)
        {
            markerUntil = Time.time + (killed ? 0.35f : 0.15f);
            markerColor = killed ? new Color(1f, 0.2f, 0.2f) : head ? new Color(1f, 0.82f, 0.15f) : Color.white;
            numbers.Add(new Number { at = at, text = Mathf.CeilToInt(amount).ToString(), born = Time.time, head = head });
        }

        void OnGUI()
        {
            var e = EngineBootstrap.Engine;
            if (!shooter.enabled || PlayerInputSource3D.MenuOpen || SkillTreeMenu.IsOpen || (e != null && (e.UiBlocking || e.CutsceneActive))) return;
            var cam = Camera.main;
            var old = GUI.color;
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            float s = Mathf.Max(1f, Screen.height / 540f);
            var profile = shooter.Profile;

            if (profile != null || shooter.view == ViewMode.FirstPerson)
            {
                float spread = profile != null && profile.Kind == RangedKind.Gun
                    ? (profile.SpreadDegrees + shooter.Core.Bloom) * (shooter.Aiming ? profile.AimSpreadScale : 1f) : 0f;
                float gap = (3f + spread * 3f) * s, len = 6f * s, w = 2f * s;
                GUI.color = new Color(1f, 1f, 1f, 0.85f);
                Box(cx - gap - len, cy - w * 0.5f, len, w);
                Box(cx + gap, cy - w * 0.5f, len, w);
                Box(cx - w * 0.5f, cy - gap - len, w, len);
                Box(cx - w * 0.5f, cy + gap, w, len);
            }

            if (shooter.Core.State == RangedState.Drawing)
            {
                float charge = shooter.Core.Charge;
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                Box(cx - 40f * s, cy + 28f * s, 80f * s, 5f * s);
                GUI.color = charge >= 1f ? new Color(1f, 0.82f, 0.15f) : Color.white;
                Box(cx - 40f * s, cy + 28f * s, 80f * s * charge, 5f * s);
            }

            if (Time.time < markerUntil)
            {
                GUI.color = markerColor;
                float d = 9f * s, b = 4f * s;
                Box(cx - d, cy - d, b, b); Box(cx + d - b, cy - d, b, b);
                Box(cx - d, cy + d - b, b, b); Box(cx + d - b, cy + d - b, b, b);
            }

            if (cam != null)
            {
                for (int i = numbers.Count - 1; i >= 0; i--)
                {
                    var n = numbers[i];
                    float age = Time.time - n.born;
                    if (age > 0.8f) { numbers.RemoveAt(i); continue; }
                    var p = cam.WorldToScreenPoint(n.at + Vector3.up * age);
                    if (p.z <= 0f) continue;
                    GUI.color = n.head ? new Color(1f, 0.82f, 0.15f, 1f - age) : new Color(1f, 1f, 1f, 1f - age);
                    GUI.Label(new Rect(p.x - 20f, Screen.height - p.y - 10f, 80f, 24f), n.head ? n.text + "!" : n.text);
                }
            }

            if (profile != null)
            {
                string text = null;
                if (profile.Kind == RangedKind.Gun)
                    text = shooter.Core.State == RangedState.Reloading ? "Reloading..."
                         : shooter.Core.Loaded + " / " + Mathf.Max(0, shooter.Core.Reserve - shooter.Core.Loaded);
                else if (profile.Kind == RangedKind.Bow) text = "Arrows " + shooter.Core.Reserve;
                else if (shooter.Core.State == RangedState.Thrown) text = "Boomerang out";

                if (text != null)
                {
                    GUI.color = Color.white;
                    GUI.Label(new Rect(Screen.width - 160f, Screen.height - 40f, 150f, 24f), text);
                }
            }
            GUI.color = old;
        }

        static void Box(float x, float y, float w, float h) { GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); }
    }
}

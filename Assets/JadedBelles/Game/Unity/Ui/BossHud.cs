using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>The big boss health bar across the top of the screen, one section per phase. UiBootstrap adds it.</summary>
    [RequireComponent(typeof(UiToolkitBackend))]
    public sealed class BossHud : MonoBehaviour
    {
        UiToolkitBackend backend;
        VisualElement root, panel, track;
        Label title;
        readonly List<VisualElement> fills = new List<VisualElement>();
        BossEncounter shown;

        void Awake() { backend = GetComponent<UiToolkitBackend>(); }

        void LateUpdate()
        {
            if (root == null || root.panel == null)
            {
                if (root != null) backend.UnmountHud(root);
                root = backend.MountHud("UI/BossHud", new[] { "UI/BossHudStyle" });
                if (root == null) { enabled = false; return; }
                panel = root.Q("boss-panel");
                track = root.Q("boss-track");
                title = root.Q<Label>("boss-name");
                shown = null;
            }

            var boss = BossEncounter.Current;
            panel.style.display = boss == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (boss == null) { shown = null; return; }

            if (boss != shown)
            {
                shown = boss;
                title.text = boss.Def.Name;
                track.Clear();
                fills.Clear();
                for (int i = 0; i < boss.Def.Sections; i++)
                {
                    var section = new VisualElement();
                    section.AddToClassList("boss-section");
                    var fill = new VisualElement();
                    fill.AddToClassList("boss-fill");
                    section.Add(fill);
                    // Left to right is last phase to first, each as wide as its share of the health.
                    section.style.flexBasis = 0f;
                    section.style.flexGrow = Top(boss, boss.Def.Sections - 1 - i) - boss.Def.FloorOf(boss.Def.Sections - 1 - i);
                    track.Add(section);
                    fills.Add(fill);
                }
            }

            // The bar empties from the right, so the rightmost section is phase 1.
            for (int i = 0; i < fills.Count; i++)
            {
                int phase = fills.Count - 1 - i;
                float lo = boss.Def.FloorOf(phase), hi = Top(boss, phase);
                fills[i].style.width = Length.Percent(Mathf.Clamp01((boss.Fraction - lo) / (hi - lo)) * 100f);
            }
        }

        static float Top(BossEncounter boss, int phase) { return phase == 0 ? 1f : boss.Def.FloorOf(phase - 1); }

        void OnDisable() { if (root != null) backend.UnmountHud(root); root = null; }
    }
}

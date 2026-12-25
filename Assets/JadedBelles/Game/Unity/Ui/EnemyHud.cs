using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Enemy health bars and damage numbers in UI Toolkit, both pooled. UiBootstrap adds it; nothing to set up in a scene.
    /// Runs after the cameras (order 1000) so the bars don't trail a moving camera by a frame.
    /// </summary>
    [RequireComponent(typeof(UiToolkitBackend))]
    [DefaultExecutionOrder(1000)]
    public sealed class EnemyHud : MonoBehaviour
    {
        const float BarWidth = 90f, PopupWidth = 120f;

        [Tooltip("Enemies farther from the camera than this show no bar or numbers.")]
        public float maxDistance = 35f;
        [Tooltip("Off: a bar appears once the enemy is hurt. On: every enemy in range has one.")]
        public bool showAtFullHealth = false;
        public float popupSeconds = 0.8f;
        public float popupRise = 60f;
        public int maxPopups = 40;

        sealed class Bar
        {
            public DamageableBehaviour Owner;
            public CombatantBase Combatant;
            public Action<float> OnDamaged;
            public VisualElement Element, Fill, Trail;
            public float Height;      // metres above the pivot; 0 = not measured yet
            public float Shown = 1f;  // the trailing "damage just taken" strip
        }

        sealed class Popup
        {
            public Label Element;
            public DamageableBehaviour Owner;
            public Vector3 World;
            public float Age, Amount, Drift;
        }

        readonly Dictionary<DamageableBehaviour, Bar> bars = new Dictionary<DamageableBehaviour, Bar>();
        readonly List<Popup> popups = new List<Popup>();
        ObjectPool<VisualElement> barPool;
        ObjectPool<Popup> popupPool;
        UiToolkitBackend backend;
        VisualElement root;
        Camera cam;

        void Awake() { backend = GetComponent<UiToolkitBackend>(); }

        void OnEnable()
        {
            DamageableBehaviour.Entered += Track;
            DamageableBehaviour.Left += Untrack;
            for (int i = 0; i < DamageableBehaviour.Live.Count; i++) Track(DamageableBehaviour.Live[i]);
        }

        void OnDisable()
        {
            DamageableBehaviour.Entered -= Track;
            DamageableBehaviour.Left -= Untrack;
            foreach (var owner in new List<DamageableBehaviour>(bars.Keys)) Untrack(owner);
            Unmount();
        }

        void Track(DamageableBehaviour owner)
        {
            var c = owner.Damageable as CombatantBase;
            if (c == null || c.Team != CombatWorld.TeamEnemy || bars.ContainsKey(owner)) return;

            var bar = new Bar { Owner = owner, Combatant = c, Shown = c.Health.Fraction };
            bar.OnDamaged = amount => OnDamaged(bar, amount);
            c.Health.Damaged += bar.OnDamaged;
            bars.Add(owner, bar);
        }

        void Untrack(DamageableBehaviour owner)
        {
            Bar bar;
            if (!bars.TryGetValue(owner, out bar)) return;
            bar.Combatant.Health.Damaged -= bar.OnDamaged;
            ReleaseBar(bar);
            bars.Remove(owner);
        }

        // ------------------------------------------------------------------ mounting and pools

        bool Mount()
        {
            if (root != null && root.panel != null) return true;
            Unmount();   // the UIDocument rebuilt its root: the old elements went with it

            root = backend.MountHud("UI/EnemyHud", new[] { "UI/EnemyHudStyle" });
            if (root == null) { enabled = false; return false; }   // the backend already logged why
            root.SendToBack();   // under the player's HUD

            barPool = new ObjectPool<VisualElement>(CreateBar,
                e => e.style.display = DisplayStyle.Flex,
                e => e.style.display = DisplayStyle.None);
            popupPool = new ObjectPool<Popup>(CreatePopup,
                p => p.Element.style.display = DisplayStyle.Flex,
                p => { p.Element.style.display = DisplayStyle.None; p.Owner = null; });
            return root.panel != null;
        }

        void Unmount()
        {
            foreach (var bar in bars.Values) { bar.Element = null; bar.Fill = null; bar.Trail = null; }
            popups.Clear();
            barPool = null;
            popupPool = null;
            if (root != null) backend.UnmountHud(root);
            root = null;
        }

        VisualElement CreateBar()
        {
            var e = New("enemy-bar");
            e.usageHints = UsageHints.DynamicTransform;
            e.Add(New("enemy-bar__trail"));
            e.Add(New("enemy-bar__fill"));
            root.Add(e);
            return e;
        }

        static VisualElement New(string className)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(className);
            return e;
        }

        Popup CreatePopup()
        {
            var label = new Label { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            label.AddToClassList("damage-popup");
            root.Add(label);
            return new Popup { Element = label };
        }

        void ReleaseBar(Bar bar)
        {
            if (bar.Element == null) return;
            barPool.Release(bar.Element);
            bar.Element = null;
        }

        // ------------------------------------------------------------------ damage numbers

        void OnDamaged(Bar bar, float amount)
        {
            if (!isActiveAndEnabled || !Mount()) return;

            // Hits landing almost together (two effects on one swing, fast ticks) add into one number.
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var last = popups[i];
                if (last.Owner != bar.Owner || last.Age > 0.12f) continue;
                last.Amount += amount;
                SetText(last);
                return;
            }

            if (popups.Count >= maxPopups) ReleasePopup(0);   // oldest goes first
            var p = popupPool.Get();
            p.Owner = bar.Owner;
            p.World = Head(bar);
            p.Age = 0f;
            p.Amount = amount;
            p.Drift = UnityEngine.Random.Range(-24f, 24f);
            SetText(p);
            p.Element.style.opacity = 0f;   // placed and shown in LateUpdate
            popups.Add(p);
        }

        static void SetText(Popup p) { p.Element.text = Mathf.Max(1, Mathf.RoundToInt(p.Amount)).ToString(); }

        void ReleasePopup(int i)
        {
            popupPool.Release(popups[i]);
            popups.RemoveAt(i);
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            if (!Mount()) return;
            cam = Camera.main;
            var e = EngineBootstrap.Engine;
            bool hidden = cam == null || e == null || e.CutsceneActive || e.UiBlocking || e.Conversation.Active || MapsUnity.MinimapHud.FullMapOpen;
            root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (hidden) return;

            foreach (var bar in bars.Values) UpdateBar(bar);

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.Age += Time.deltaTime;
                float t = p.Age / popupSeconds;
                if (t >= 1f) { ReleasePopup(i); continue; }

                Vector2 at;
                if (!ToPanel(p.World, out at)) { p.Element.style.opacity = 0f; continue; }
                float ease = 1f - (1f - t) * (1f - t);
                p.Element.style.translate = new Translate(at.x - PopupWidth * 0.5f + p.Drift * ease, at.y - 34f - popupRise * ease);
                p.Element.style.opacity = t < 0.6f ? 1f : (1f - t) / 0.4f;
            }
        }

        void UpdateBar(Bar bar)
        {
            var health = bar.Combatant.Health;
            float f = Mathf.Clamp01(health.Fraction);
            Vector2 at = Vector2.zero;
            bool show = health.IsAlive && (showAtFullHealth || f < 0.999f) && ToPanel(Head(bar), out at);
            if (!show) { ReleaseBar(bar); bar.Shown = f; return; }

            if (bar.Element == null)
            {
                bar.Element = barPool.Get();
                bar.Trail = bar.Element[0];
                bar.Fill = bar.Element[1];
            }
            bar.Shown = f > bar.Shown ? f : Mathf.MoveTowards(bar.Shown, f, Time.deltaTime * 0.6f);
            bar.Element.style.translate = new Translate(at.x - BarWidth * 0.5f, at.y - 10f);
            bar.Fill.style.width = Length.Percent(f * 100f);
            bar.Trail.style.width = Length.Percent(bar.Shown * 100f);
        }

        // Just above the top of the collider, measured the first time it is switched on.
        static Vector3 Head(Bar bar)
        {
            var t = bar.Owner.transform;
            if (bar.Height <= 0f)
            {
                var c3 = bar.Owner.GetComponentInChildren<Collider>();
                var c2 = bar.Owner.GetComponentInChildren<Collider2D>();
                if (c3 != null && c3.enabled) bar.Height = c3.bounds.max.y - t.position.y;
                else if (c2 != null && c2.enabled) bar.Height = c2.bounds.max.y - t.position.y;
            }
            return t.position + Vector3.up * ((bar.Height > 0f ? bar.Height : 1.8f) + 0.15f);
        }

        bool ToPanel(Vector3 world, out Vector2 at)
        {
            at = Vector2.zero;
            var view = cam.WorldToViewportPoint(world);
            if (view.z <= 0f || view.z > maxDistance || view.x < -0.05f || view.x > 1.05f || view.y < -0.05f || view.y > 1.05f) return false;
            at = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, cam);
            return true;
        }
    }
}

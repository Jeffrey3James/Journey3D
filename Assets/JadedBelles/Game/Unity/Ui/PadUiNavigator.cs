using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Moves around an open UI Toolkit menu with the d-pad or left stick, A to click. It can select every Button, and
    /// anything else a presenter marks with the "pad-target" class. A yellow frame shows where you are.
    /// </summary>
    public sealed class PadUiNavigator
    {
        public const string TargetClass = "pad-target";

        readonly List<VisualElement> targets = new List<VisualElement>();
        VisualElement current, frame;
        Vector2 lastCentre;
        float repeatAt;
        Vector2 heldDirection;

        public void Hide()
        {
            current = null;
            heldDirection = Vector2.zero;
            if (frame != null) frame.RemoveFromHierarchy();
        }

        public void Update(VisualElement documentRoot)
        {
            if (!Pad.Connected || documentRoot == null) { Hide(); return; }

            var layer = documentRoot.Q<VisualElement>("ui-layer");
            if (layer == null) { Hide(); return; }
            targets.Clear();
            layer.Query<VisualElement>().ForEach(el =>
            {
                if ((el is Button || el.ClassListContains(TargetClass)) && Usable(el)) targets.Add(el);
            });
            if (targets.Count == 0) { Hide(); return; }

            // Menus rebuild their rows after a click, so fall back to whatever is nearest to where we were.
            if (current == null || !targets.Contains(current)) current = Nearest(current == null && lastCentre == Vector2.zero ? targets[0].worldBound.center : lastCentre);

            var direction = Direction();
            if (direction != Vector2.zero) Step(direction);

            if (Pad.Fresh(Pad.Button.South))
            {
                Pad.Consume(Pad.Button.South);
                lastCentre = current.worldBound.center;
                Click(current);
            }

            if (current == null || current.panel == null) return;   // the click closed or rebuilt the menu
            lastCentre = current.worldBound.center;
            Draw(documentRoot);
        }

        static bool Usable(VisualElement el)
        {
            if (el.panel == null || !el.enabledInHierarchy) return false;
            if (el.worldBound.width < 1f || el.worldBound.height < 1f) return false;
            for (var v = el; v != null; v = v.parent)
                if (v.resolvedStyle.display == DisplayStyle.None || v.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        // A d-pad press moves once; holding it (or the stick) repeats. Unscaled, because a menu may pause time.
        Vector2 Direction()
        {
            var stick = Pad.Move;
            Vector2 d = Vector2.zero;
            if (Pad.Held(Pad.Button.Left) || stick.x < -0.6f) d = Vector2.left;
            else if (Pad.Held(Pad.Button.Right) || stick.x > 0.6f) d = Vector2.right;
            else if (Pad.Held(Pad.Button.Up) || stick.y > 0.6f) d = Vector2.down;      // UI y grows downwards
            else if (Pad.Held(Pad.Button.Down) || stick.y < -0.6f) d = Vector2.up;

            if (d == Vector2.zero) { heldDirection = d; return d; }
            float now = Time.unscaledTime;
            if (d != heldDirection) { heldDirection = d; repeatAt = now + 0.4f; return d; }
            if (now < repeatAt) return Vector2.zero;
            repeatAt = now + 0.12f;
            return d;
        }

        void Step(Vector2 direction)
        {
            var from = current.worldBound.center;
            VisualElement best = null;
            float bestScore = float.MaxValue;
            foreach (var t in targets)
            {
                if (t == current) continue;
                var to = t.worldBound.center - from;
                float along = Vector2.Dot(to, direction);
                if (along <= 1f) continue;
                float across = Mathf.Abs(to.x * direction.y - to.y * direction.x);
                float score = along + across * 2.5f;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            if (best == null) return;
            current = best;
            var scroll = current.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) scroll.ScrollTo(current);
        }

        VisualElement Nearest(Vector2 point)
        {
            VisualElement best = targets[0];
            foreach (var t in targets)
                if ((t.worldBound.center - point).sqrMagnitude < (best.worldBound.center - point).sqrMagnitude) best = t;
            return best;
        }

        static void Click(VisualElement el)
        {
            if (el is Button)
            {
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = el; el.SendEvent(submit); }
            }
            else
            {
                using (var click = ClickEvent.GetPooled()) { click.target = el; el.SendEvent(click); }
            }
        }

        void Draw(VisualElement documentRoot)
        {
            if (frame == null)
            {
                frame = new VisualElement { name = "pad-frame", pickingMode = PickingMode.Ignore };
                frame.style.position = Position.Absolute;
                var yellow = new Color(1f, 0.82f, 0.15f);
                frame.style.borderLeftColor = frame.style.borderRightColor = frame.style.borderTopColor = frame.style.borderBottomColor = yellow;
                frame.style.borderLeftWidth = frame.style.borderRightWidth = frame.style.borderTopWidth = frame.style.borderBottomWidth = 3f;
            }
            if (frame.parent != documentRoot) documentRoot.Add(frame);
            frame.BringToFront();

            var r = current.worldBound;
            var origin = documentRoot.worldBound.position;
            frame.style.left = r.x - origin.x - 3f;
            frame.style.top = r.y - origin.y - 3f;
            frame.style.width = r.width + 6f;
            frame.style.height = r.height + 6f;
        }
    }
}

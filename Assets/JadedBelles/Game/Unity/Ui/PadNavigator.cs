using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>What a controller can do with an element that is not a Button.</summary>
    public static class PadElements
    {
        internal sealed class Actions { public Action Click; public Action Hint; }
        internal static readonly ConditionalWeakTable<VisualElement, Actions> Table = new ConditionalWeakTable<VisualElement, Actions>();

        /// <summary>Mouse click and controller A both run this.</summary>
        public static void PadClick(this VisualElement el, Action click)
        {
            el.RegisterCallback<ClickEvent>(evt => click());
            el.PadTarget(click);
        }

        /// <summary>Controller A only, for elements that handle the mouse click themselves.</summary>
        public static void PadTarget(this VisualElement el, Action click) { Table.GetOrCreateValue(el).Click = click; }

        /// <summary>Runs when the controller highlight lands on the element (the mouse's hover text).</summary>
        public static void PadHint(this VisualElement el, Action hint) { Table.GetOrCreateValue(el).Hint = hint; }
    }

    /// <summary>
    /// Moves a highlight around the open menu with the left stick or D-pad; A presses what is highlighted.
    /// Targets are every visible, enabled Button plus anything wired with PadClick / PadTarget.
    /// B and Start still close the menu (UiBootstrap).
    /// </summary>
    public sealed class PadNavigator
    {
        const string Highlight = "pad-selected";
        const float Tilt = 0.5f, FirstRepeat = 0.35f, Repeat = 0.12f;

        readonly List<VisualElement> targets = new List<VisualElement>();
        VisualElement root, current;
        Vector2 lastPos;
        Vector2 held;
        float nextMove;
        bool active;   // false until the controller is used, so mouse players never see the highlight

        public void Tick(VisualElement top)
        {
            if (top != root)
            {
                Select(null);
                root = top;
                lastPos = Vector2.zero;   // a new screen starts top left
                return;                   // the press that opened it must not also click in it
            }
            if (root == null) return;

            var dir = Direction();
            bool confirm = GamepadInput.Confirm;
            if (dir != Vector2.zero || confirm) active = true;
            if (!active) return;

            Collect();
            if (current == null || !targets.Contains(current))
            {
                Select(Nearest(lastPos));   // lists are rebuilt after most actions: stay where we were
                if (dir != Vector2.zero) dir = Vector2.zero;
            }
            if (current == null) return;
            lastPos = current.worldBound.center;

            if (dir != Vector2.zero) Move(dir);
            if (confirm)
            {
                GamepadInput.ClaimConfirm();
                Press(current);
            }
        }

        // One step per flick, then repeats while held. Screen space: +y is down.
        Vector2 Direction()
        {
            var stick = GamepadInput.Move;
            var dir = Vector2.zero;
            if (GamepadInput.DpadUp) dir = new Vector2(0, -1);
            else if (GamepadInput.DpadDown) dir = new Vector2(0, 1);
            else if (GamepadInput.DpadLeft) dir = new Vector2(-1, 0);
            else if (GamepadInput.DpadRight) dir = new Vector2(1, 0);
            if (dir != Vector2.zero) return dir;

            if (stick.magnitude >= Tilt)
                dir = Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, -Mathf.Sign(stick.y));

            if (dir == Vector2.zero) { held = dir; return dir; }
            float now = Time.unscaledTime;
            if (dir != held) { held = dir; nextMove = now + FirstRepeat; return dir; }
            if (now < nextMove) return Vector2.zero;
            nextMove = now + Repeat;
            return dir;
        }

        void Collect()
        {
            targets.Clear();
            root.Query<VisualElement>().ForEach(el =>
            {
                PadElements.Actions a;
                bool clickable = el is Button || (PadElements.Table.TryGetValue(el, out a) && a.Click != null);
                if (!clickable || !el.enabledInHierarchy || !Shown(el)) return;
                if (el.GetFirstAncestorOfType<Scroller>() != null) return;   // scrollbar arrows
                el.focusable = false;   // or UI Toolkit's own navigation would press it a second time
                targets.Add(el);
            });
        }

        static bool Shown(VisualElement el)
        {
            if (el.worldBound.width <= 0f || el.worldBound.height <= 0f || el.resolvedStyle.visibility != Visibility.Visible) return false;
            for (var e = el; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        VisualElement Nearest(Vector2 point)
        {
            VisualElement best = null;
            float bestScore = float.MaxValue;
            foreach (var t in targets)
            {
                float score = (t.worldBound.center - point).sqrMagnitude;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            return best;
        }

        // The closest target in that direction, preferring ones in line with the current one.
        void Move(Vector2 dir)
        {
            VisualElement best = null;
            float bestScore = float.MaxValue;
            var from = current.worldBound.center;
            foreach (var t in targets)
            {
                if (t == current) continue;
                var d = t.worldBound.center - from;
                float along = Vector2.Dot(d, dir);
                if (along <= 1f) continue;
                float across = Mathf.Abs(d.x * dir.y - d.y * dir.x);
                float score = along + across * 2f;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            if (best != null) Select(best);
        }

        void Select(VisualElement el)
        {
            if (current != null) current.RemoveFromClassList(Highlight);
            current = el;
            if (el == null) return;
            el.AddToClassList(Highlight);
            lastPos = el.worldBound.center;
            var scroll = el.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) scroll.ScrollTo(el);
            PadElements.Actions a;
            if (PadElements.Table.TryGetValue(el, out a) && a.Hint != null) a.Hint();
        }

        static void Press(VisualElement el)
        {
            PadElements.Actions a;
            if (PadElements.Table.TryGetValue(el, out a) && a.Click != null) { a.Click(); return; }
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = el;
                el.SendEvent(submit);
            }
        }
    }
}

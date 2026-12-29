using System;
using GameUnity;
using Maps;
using UnityEngine;
using UnityEngine.UIElements;

namespace MapsUnity
{
    public enum HudCorner { TopRight, TopLeft, BottomRight, BottomLeft }

    /// <summary>
    /// The minimap in a corner of the screen, and the full map on a key. Drawn with UI Toolkit into the UIDocument it sits on,
    /// so put it on your existing "UI" object (next to UiToolkitBackend). It draws frames from MapHost.Map and owns no map logic.
    ///   M            open / close the full map          wheel / + -   zoom        drag (full map)   pan
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MinimapHud : MonoBehaviour
    {
        [Tooltip("Optional icon art. Empty = coloured shapes.")]
        [SerializeField] MapIconLibrary icons;
        [SerializeField] HudCorner corner = HudCorner.TopRight;
        [Tooltip("Width and height of the minimap in UI pixels (the panel scales with the screen).")]
        [SerializeField] float size = 200f;
        [SerializeField] float margin = 16f;
        [Tooltip("Default icon size in pixels.")]
        [SerializeField] float pipSize = 14f;
        [SerializeField] KeyCode fullMapKey = KeyCode.M;
        [SerializeField] KeyCode zoomInKey = KeyCode.Equals;
        [SerializeField] KeyCode zoomOutKey = KeyCode.Minus;

        /// <summary>True while the full map is open. Hook it to free the mouse, as the other menus do (see the README).</summary>
        public static bool FullMapOpen { get; private set; }

        public static void CloseFullMap()
        {
            if (current != null && FullMapOpen && MapHost.Map != null) current.SetFullMap(MapHost.Map, false);
        }
        public static event Action<bool> FullMapToggled;

        /// <summary>While true there is no minimap and the full map key does nothing (the player has no map yet).</summary>
        public bool Locked { get; set; }

        UIDocument document;
        VisualElement hudRoot;
        VisualElement miniBox, scrim;
        MapElement mini, full;
        Label miniTitle, fullTitle;
        bool dragging;

        static MinimapHud current;

        void OnEnable() { current = this; }

        /// <summary>
        /// Where the minimap sits, so other HUD pieces can hang off it (the mission tracker folds under it).
        /// reservedHeight is the map square plus its title. False when there is no minimap on screen right now.
        /// </summary>
        public static bool TryGetPlacement(out HudCorner corner, out float margin, out float reservedHeight)
        {
            corner = HudCorner.TopRight; margin = 16f; reservedHeight = 0f;
            var m = current;
            if (m == null || m.miniBox == null || m.Locked || m.miniBox.style.display == DisplayStyle.None) return false;
            corner = m.corner; margin = m.margin; reservedHeight = m.size + 30f;
            return true;
        }

        void OnDisable()
        {
            if (current == this) current = null;
            if (FullMapOpen) { FullMapOpen = false; if (FullMapToggled != null) FullMapToggled(false); }
            Teardown();
        }

        void Update()
        {
            var map = MapHost.Map;
            if (map == null) return;
            if (!EnsureBuilt(map)) return;

            if (Locked)
            {
                if (FullMapOpen) SetFullMap(map, false);
                miniBox.style.display = DisplayStyle.None;
                return;
            }

            HandleInput(map);

            if (FullMapOpen)
            {
                var f = map.BuildFullMap();
                float side = Mathf.Min(hudRoot.resolvedStyle.width, hudRoot.resolvedStyle.height) * 0.78f;
                if (!float.IsNaN(side) && side > 64f) { full.style.width = side; full.style.height = side; }
                fullTitle.text = f.HasArea ? f.Area.Title : "";
                full.Render(f, icons, pipSize * 1.3f);
            }
            else
            {
                var f = map.BuildMinimap();
                miniBox.style.display = f.HasArea ? DisplayStyle.Flex : DisplayStyle.None;
                miniTitle.text = f.HasArea ? f.Area.Title : "";
                mini.Render(f, icons, pipSize);
            }
        }

        // ------------------------------------------------------------------ input

        void HandleInput(MapSystem map)
        {
            if (Time.timeScale == 0f) return;   // the pause menu has the controller
            if (Input.GetKeyDown(fullMapKey) || GamepadInput.Map) SetFullMap(map, !FullMapOpen);
            else if (FullMapOpen && Input.GetKeyDown(KeyCode.Escape)) SetFullMap(map, false);
            else if (FullMapOpen && GamepadInput.Back) { GamepadInput.ClaimBack(); SetFullMap(map, false); }

            var view = FullMapOpen ? map.FullMap : map.Minimap;
            if ((FullMapOpen && GamepadInput.DpadUp) || Input.GetKeyDown(zoomInKey) || Input.GetKeyDown(KeyCode.KeypadPlus)) view.ZoomIn();
            else if ((FullMapOpen && GamepadInput.DpadDown) || Input.GetKeyDown(zoomOutKey) || Input.GetKeyDown(KeyCode.KeypadMinus)) view.ZoomOut();
        }

        void SetFullMap(MapSystem map, bool open)
        {
            if (open == FullMapOpen) return;
            FullMapOpen = open;
            if (open) { map.FullMap.AreaOverride = MapAreaId.None; map.FullMap.Recenter(); }
            scrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            miniBox.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            dragging = false;
            if (FullMapToggled != null) FullMapToggled(open);
        }

        // ------------------------------------------------------------------ building the UI

        // The document's root is rebuilt whenever the UIDocument is enabled again, so check every frame that ours is still in it.
        bool EnsureBuilt(MapSystem map)
        {
            if (document == null) document = GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            if (root == null) return false;
            if (hudRoot != null && hudRoot.parent == root) return true;

            Teardown();
            hudRoot = new VisualElement { name = "map-hud", pickingMode = PickingMode.Ignore };
            Fill(hudRoot);

            // minimap
            miniBox = new VisualElement { pickingMode = PickingMode.Ignore };
            miniBox.style.position = Position.Absolute;
            if (corner == HudCorner.TopRight || corner == HudCorner.BottomRight) miniBox.style.right = margin; else miniBox.style.left = margin;
            if (corner == HudCorner.TopRight || corner == HudCorner.TopLeft) miniBox.style.top = margin; else miniBox.style.bottom = margin;
            miniBox.style.alignItems = Align.Center;

            mini = new MapElement(map.Minimap.Settings.Shape);
            mini.style.width = size; mini.style.height = size;
            mini.pickingMode = PickingMode.Ignore;
            miniTitle = MakeLabel(13f);
            miniBox.Add(mini); miniBox.Add(miniTitle);

            // full map (hidden until opened)
            scrim = new VisualElement { name = "map-full" };
            Fill(scrim);
            scrim.style.backgroundColor = new Color(0f, 0f, 0f, 0.65f);
            scrim.style.alignItems = Align.Center;
            scrim.style.justifyContent = Justify.Center;
            scrim.style.display = DisplayStyle.None;

            fullTitle = MakeLabel(22f);
            full = new MapElement(map.FullMap.Settings.Shape);
            full.style.width = 400f; full.style.height = 400f;
            var hint = MakeLabel(13f);
            hint.text = "Wheel: zoom     Drag: pan     " + fullMapKey + ": close";
            scrim.Add(fullTitle); scrim.Add(full); scrim.Add(hint);

            full.RegisterCallback<WheelEvent>(OnWheel);
            full.RegisterCallback<PointerDownEvent>(OnPointerDown);
            full.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            full.RegisterCallback<PointerUpEvent>(OnPointerUp);

            hudRoot.Add(miniBox);
            hudRoot.Add(scrim);
            root.Add(hudRoot);
            hudRoot.SendToBack();   // the bag / crafting menus draw over the map, not under it
            FullMapOpenSync();
            return true;
        }

        void FullMapOpenSync()
        {
            scrim.style.display = FullMapOpen ? DisplayStyle.Flex : DisplayStyle.None;
            miniBox.style.display = FullMapOpen ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void Teardown()
        {
            if (mini != null) mini.Release();
            if (full != null) full.Release();
            if (hudRoot != null) hudRoot.RemoveFromHierarchy();
            hudRoot = null; mini = null; full = null;
        }

        static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0f; e.style.right = 0f; e.style.top = 0f; e.style.bottom = 0f;
        }

        static Label MakeLabel(float fontSize)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = fontSize;
            l.style.color = new Color(1f, 0.95f, 0.8f, 1f);
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.marginTop = 4f; l.style.marginBottom = 4f;
            return l;
        }

        // ------------------------------------------------------------------ full map mouse

        void OnWheel(WheelEvent e)
        {
            var map = MapHost.Map;
            if (map == null) return;
            if (e.delta.y > 0f) map.FullMap.ZoomOut(); else if (e.delta.y < 0f) map.FullMap.ZoomIn();
            e.StopPropagation();
        }

        void OnPointerDown(PointerDownEvent e)
        {
            dragging = true;
            full.CapturePointer(e.pointerId);
            e.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent e)
        {
            var map = MapHost.Map;
            if (!dragging || map == null) return;
            // the view is 2 * radius world units across and `side` pixels wide
            float side = full.resolvedStyle.width;
            if (float.IsNaN(side) || side < 1f) return;
            float worldPerPixel = 2f * map.FullMap.ViewRadius / side;
            // dragging right shows more of the west (camera x goes down); dragging down shows more of the north (camera y goes up)
            map.FullMap.Pan(new MapVec(-e.deltaPosition.x * worldPerPixel, e.deltaPosition.y * worldPerPixel));
            e.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent e)
        {
            dragging = false;
            if (full.HasPointerCapture(e.pointerId)) full.ReleasePointer(e.pointerId);
        }
    }
}

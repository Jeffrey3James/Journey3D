using System.Collections.Generic;
using Gestures;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Collects a pattern drawn on screen and hands it to the engine. Strokes must start in the draw zone
    /// (right part of the screen) so the left side stays free for a stick. Mouse and touch both work with the
    /// legacy Input Manager; with the new Input System, call BeginStroke / ContinueStroke / EndStroke yourself.
    /// </summary>
    public sealed class GestureInput : MonoBehaviour
    {
        public Camera cam;
        public LineRenderer trail;                         // optional, shows the stroke while drawing
        public float minPointSpacing = 6f;                 // pixels between recorded points
        [Range(0f, 1f)] public float drawZoneMinX = 0.5f;

        readonly List<GPoint> stroke = new List<GPoint>();
        Vector2 last;
        bool drawing;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        void Update()
        {
            if (Input.GetMouseButtonDown(0)) BeginStroke(Input.mousePosition);
            else if (drawing && Input.GetMouseButton(0)) ContinueStroke(Input.mousePosition);
            if (drawing && Input.GetMouseButtonUp(0)) EndStroke();
        }
#endif

        public void BeginStroke(Vector2 screenPos)
        {
            var e = EngineBootstrap.Engine;
            if (e == null || e.Conversation.Active || e.UiBlocking || e.InteractionBusy) return;
            if (screenPos.x < Screen.width * drawZoneMinX) return;
            drawing = true;
            stroke.Clear();
            if (trail != null) trail.positionCount = 0;
            Add(screenPos);
        }

        public void ContinueStroke(Vector2 screenPos)
        {
            if (drawing) Add(screenPos);
        }

        public void EndStroke()
        {
            if (!drawing) return;
            drawing = false;
            var e = EngineBootstrap.Engine;
            if (e != null) e.SubmitStroke(stroke);
            if (trail != null) trail.positionCount = 0;
        }

        void Add(Vector2 p)
        {
            if (stroke.Count > 0 && Vector2.Distance(p, last) < minPointSpacing) return;
            stroke.Add(new GPoint(p.x, p.y));
            last = p;
            if (trail != null && cam != null)
            {
                trail.positionCount = stroke.Count;
                trail.SetPosition(stroke.Count - 1, cam.ScreenToWorldPoint(new Vector3(p.x, p.y, 10f)));
            }
        }
    }
}

using System.Collections.Generic;
using Game.CastleRiddles;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A puzzle in Banyorp's castle. It sits at the middle of its room and builds itself from primitives.
    /// Solving it sets a story flag (which is saved), and the CastleDoor waiting on that flag opens.
    /// </summary>
    public abstract class CastlePuzzle : MonoBehaviour
    {
        public string flag = "";
        public string hint = "";
        public float hintRange = 11f;

        protected bool Solved { get; private set; }
        bool built, hinted;

        protected static readonly Color Dead = new Color(0.12f, 0.1f, 0.09f);
        protected static readonly Color Flame = new Color(1f, 0.4f, 0.02f);
        protected static readonly Color Stone = new Color(0.45f, 0.45f, 0.48f);

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            if (!built)
            {
                built = true;
                Solved = engine.Facts.HasFlag(flag);
                Build(Solved);
            }
            if (engine.UiBlocking || engine.Conversation.Active) return;

            if (!hinted && !Solved)
                foreach (var p in Players())
                    if (Flat(p.transform.position, transform.position) <= hintRange) { hinted = true; engine.ShowToast(hint); break; }

            Tick();
        }

        protected abstract void Build(bool alreadySolved);
        protected abstract void Tick();

        protected void Solve(string message)
        {
            if (Solved) return;
            Solved = true;
            var engine = EngineBootstrap.Engine;
            engine.Facts.SetFlag(flag);
            engine.ShowToast(message);
        }

        protected static PlayerCombat3D[] Players() { return FindObjectsByType<PlayerCombat3D>(FindObjectsSortMode.None); }

        protected static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        protected Renderer Shape(PrimitiveType type, Vector3 offset, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            var c = go.GetComponent<Collider>();
            c.enabled = false;
            Destroy(c);
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + offset;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            Paint(r, color);
            return r;
        }

        protected static void Paint(Renderer r, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }

        /// <summary>A rune plate that fires once each time somebody steps onto it.</summary>
        protected sealed class Plate
        {
            public Vector3 At;
            bool held;

            public bool Pressed()
            {
                bool on = false;
                foreach (var p in Players())
                    if (!p.IsDead && Flat(p.transform.position, At) <= 0.9f) on = true;
                bool pressed = on && !held;
                held = on;
                return pressed;
            }
        }

        protected Plate AddPlate(Vector3 offset)
        {
            Shape(PrimitiveType.Cylinder, offset + Vector3.up * 0.04f, new Vector3(1.8f, 0.03f, 1.8f), Stone);
            return new Plate { At = transform.position + offset };
        }
    }
}

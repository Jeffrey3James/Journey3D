using System;
using System.Collections.Generic;

namespace Interactions
{
  /// <summary>Anything the player can walk up to and use: NPCs, gates, plants, stoves.</summary>
  public sealed class Interactable
    {
        public readonly string Id;
        public IInteractable Kind;          // what sort of thing this is (Npc, Gate, Plant...), for your view layer;                 // free-form tag for your view layer: "npc", "gate", "plant"...
        public InteractionAction Action;    // what pressing the button does (with its typed data); null = nothing
        public string Prompt;
        public string DisplayName;   // under the Identity header

    public float X, Y;
        public float Range = 1.7f;
        public bool Once;                   // disappears from interaction after one successful use
        public bool Used;
        public bool Enabled = true;
        public string RequiresActive;       // quest node that must be Active for this to work
        public string RequiresStarted;      // quest node that must be Active or Completed
        public readonly Dictionary<string, string> Meta = new Dictionary<string, string>();

        public Interactable(string id) { Id = id; }

        public void SetPosition(float x, float y) { X = x; Y = y; }
    }

    /// <summary>
    /// Picks the nearest usable interactable in range and runs it on request.
    /// The Gate is an extra rule (set by the engine to check quest state); a gated press tells the player "not now".
    /// </summary>
    public sealed class InteractionSystem
    {
        readonly Dictionary<string, Interactable> byId = new Dictionary<string, Interactable>();
        readonly List<Interactable> all = new List<Interactable>();

        public Func<Interactable, bool> Gate;
        public Interactable Target { get; private set; }

        public event Action<Interactable> TargetChanged;   // argument may be null
        public event Action<Interactable> Interacted;
        public event Action<Interactable> Rejected;        // in range but gated

        public Interactable Register(Interactable it)
        {
            byId[it.Id] = it;
            if (!all.Contains(it)) all.Add(it);
            return it;
        }

        public bool Remove(string id)
        {
            Interactable it;
            if (!byId.TryGetValue(id, out it)) return false;
            byId.Remove(id);
            all.Remove(it);
            if (Target == it) { Target = null; if (TargetChanged != null) TargetChanged(null); }
            return true;
        }

        public Interactable Get(string id)
        {
            Interactable it;
            return byId.TryGetValue(id, out it) ? it : null;
        }

        public Interactable Get(GameModel.InteractableId id) { return Get(id.Value); }

        public IList<Interactable> All { get { return all; } }

        /// <summary>True when the gate allows it right now (use to grey out a prompt).</summary>
        public bool IsAvailable(Interactable it)
        {
            return Gate == null || Gate(it);
        }

        public void Update(float playerX, float playerY)
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var it = all[i];
                if (!it.Enabled || (it.Once && it.Used)) continue;
                float dx = it.X - playerX, dy = it.Y - playerY;
                float d = dx * dx + dy * dy;
                if (d < it.Range * it.Range && d < bestDist) { bestDist = d; best = it; }
            }
            if (best != Target)
            {
                Target = best;
                if (TargetChanged != null) TargetChanged(best);
            }
        }

        /// <summary>Returns true when a target consumed the press (even if it was rejected as "not now").</summary>
        public bool Interact()
        {
            var t = Target;
            if (t == null) return false;
            if (!IsAvailable(t))
            {
                if (Rejected != null) Rejected(t);
                return true;
            }
            if (t.Once) t.Used = true;
            if (Interacted != null) Interacted(t);
            return true;
        }
    }
}

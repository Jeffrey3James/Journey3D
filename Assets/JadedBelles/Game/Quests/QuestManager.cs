using System;
using System.Collections.Generic;

namespace Quests
{
    /// <summary>Runtime state of one definition node.</summary>
    public sealed class QuestNode
    {
        public readonly QuestNodeDef Def;
        public readonly QuestNode Parent;
        public readonly List<QuestNode> Children = new List<QuestNode>();

        public NodeState State { get; internal set; }
        public int Progress { get; internal set; }          // leaf progress toward Condition.Count
        public Ordering Ordering { get; internal set; }     // runtime copy, can change mid-quest

        internal QuestNode(QuestNodeDef def, QuestNode parent)
        {
            Def = def;
            Parent = parent;
            Ordering = def.Ordering;
            State = NodeState.Locked;
        }

        public string Id { get { return Def.Id; } }
        public bool IsLeaf { get { return Children.Count == 0; } }

        /// <summary>How many children must complete (composite), or the condition count (leaf).</summary>
        public int Target
        {
            get
            {
                if (IsLeaf) return Def.Condition != null ? Math.Max(1, Def.Condition.Count) : 1;
                return Needed;
            }
        }

        public int Needed
        {
            get
            {
                if (Def.Completion == CompletionRule.All) return Children.Count;
                return Math.Min(Math.Max(1, Def.Threshold), Children.Count);
            }
        }

        /// <summary>Leaf: Progress. Composite: number of completed children.</summary>
        public int Done
        {
            get
            {
                if (IsLeaf) return Progress;
                int n = 0;
                for (int i = 0; i < Children.Count; i++)
                    if (Children[i].State == NodeState.Completed) n++;
                return n;
            }
        }
    }

    [System.Serializable]
    public sealed class NodeSave
    {
        public string Id;
        public NodeState State;
        public int Progress;
        public Ordering Ordering;
    }

    /// <summary>Plain data; serialize it with whatever you like (JsonUtility, Newtonsoft, binary).</summary>
    [System.Serializable]
    public sealed class QuestSave
    {
        public List<NodeSave> Nodes = new List<NodeSave>();
    }

    /// <summary>
    /// Pure C# quest engine. No UnityEngine, no I/O, no statics.
    /// The game raises QuestEvents; the tree decides what completes, what unlocks, what locks out, and what rewards fire.
    /// </summary>
    public sealed class QuestManager
    {
        readonly Dictionary<string, QuestNode> byId = new Dictionary<string, QuestNode>();
        readonly List<QuestNode> all = new List<QuestNode>();

        public QuestNode Root { get; private set; }

        public event Action<QuestNode, NodeState, NodeState> StateChanged;  // node, old, new
        public event Action<QuestNode> ProgressChanged;                      // leaf progress moved
        public event Action<QuestNode, Reward> RewardGranted;                // fires the moment a node completes

        public QuestManager(QuestNodeDef rootDef)
        {
            if (rootDef == null) throw new ArgumentNullException("rootDef");
            rootDef.Validate();
            Root = Build(rootDef, null);
        }

        QuestNode Build(QuestNodeDef def, QuestNode parent)
        {
            var n = new QuestNode(def, parent);
            byId[def.Id] = n;
            all.Add(n);
            for (int i = 0; i < def.Children.Count; i++)
                n.Children.Add(Build(def.Children[i], n));
            return n;
        }

        readonly Dictionary<string, QuestNode> sideQuests = new Dictionary<string, QuestNode>();

        // ------------------------------------------------------------------ public API

        /// <summary>
        /// Adds an optional quest beside the main tree. It stays Locked (and out of the tracker) until an
        /// Accept event carries its id. Add it before Start() or Load() so saves restore it.
        /// </summary>
        public void AddSideQuest(QuestNodeDef def)
        {
            if (def == null) throw new ArgumentNullException("def");
            def.Validate();
            CheckNewIds(def);
            sideQuests[def.Id] = Build(def, null);
        }

        void CheckNewIds(QuestNodeDef def)
        {
            if (byId.ContainsKey(def.Id)) throw new ArgumentException("A quest step with id '" + def.Id + "' already exists.");
            for (int i = 0; i < def.Children.Count; i++) CheckNewIds(def.Children[i]);
        }

        /// <summary>Begin the root quest. Skip this when restoring a save with Load().</summary>
        public void Start()
        {
            if (Root.State == NodeState.Locked) Activate(Root);
        }

        /// <summary>Report something that happened in the game.</summary>
        public void Raise(QuestEvent e)
        {
            if (e == null) return;

            if (e.Type == GameModel.ConditionTypes.Accept)
            {
                QuestNode side;
                if (e.Key != null && sideQuests.TryGetValue(e.Key, out side) && side.State == NodeState.Locked) Activate(side);
                return;
            }

            // Snapshot first: completing a node changes states while we iterate.
            List<QuestNode> hits = null;
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (n.State == NodeState.Active && n.IsLeaf && n.Def.Condition != null && n.Def.Condition.Matches(e))
                {
                    if (hits == null) hits = new List<QuestNode>();
                    hits.Add(n);
                }
            }
            if (hits == null) return;

            for (int i = 0; i < hits.Count; i++)
            {
                var n = hits[i];
                if (n.State != NodeState.Active) continue; // closed off by an earlier hit in this same event

                n.Progress = Math.Min(n.Target, n.Progress + Math.Max(0, e.Amount));
                if (ProgressChanged != null) ProgressChanged(n);
                if (n.Progress >= n.Target) CompleteNode(n);
            }
        }

        public void Raise(string type, string key, int amount = 1)
        {
            Raise(new QuestEvent(type, key, amount));
        }

        public bool Pursue(GameModel.QuestId id) { return id.IsValid && Pursue(id.Value); }

        public bool Complete(GameModel.QuestId id) { return id.IsValid && Complete(id.Value); }

        /// <summary>The step with this id, or null when the tree has none.</summary>
        public QuestNode Get(GameModel.QuestId id) { return id.IsValid ? Get(id.Value) : null; }

        /// <summary>Player chooses to start an Available node (needed under parents with RequirePursue).</summary>
        public bool Pursue(string id)
        {
            QuestNode n;
            if (!byId.TryGetValue(id, out n)) return false;
            if (n.State != NodeState.Available || n.Parent == null || n.Parent.State != NodeState.Active) return false;
            Activate(n);
            return true;
        }

        /// <summary>Complete an Active node directly (manual story beats, designer overrides).</summary>
        public bool Complete(string id)
        {
            QuestNode n;
            if (!byId.TryGetValue(id, out n) || n.State != NodeState.Active) return false;
            CompleteNode(n);
            return true;
        }

        /// <summary>Switch a composite node between sequential and branching mid-quest.</summary>
        public bool SetOrdering(string id, Ordering ordering)
        {
            QuestNode n;
            if (!byId.TryGetValue(id, out n) || n.IsLeaf) return false;
            n.Ordering = ordering;
            if (n.State == NodeState.Active) Refresh(n);
            return true;
        }

        public QuestNode Get(string id)
        {
            QuestNode n;
            return byId.TryGetValue(id, out n) ? n : null;
        }

        /// <summary>Everything the player is working on right now (Active leaves), in tree order.</summary>
        public List<QuestNode> ActiveLeaves()
        {
            var list = new List<QuestNode>();
            for (int i = 0; i < all.Count; i++)
                if (all[i].State == NodeState.Active && all[i].IsLeaf) list.Add(all[i]);
            return list;
        }

        /// <summary>Nodes waiting for the player to pick them (Available under a RequirePursue parent).</summary>
        public List<QuestNode> Choices()
        {
            var list = new List<QuestNode>();
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (n.State == NodeState.Available && n.Parent != null && n.Parent.Def.RequirePursue) list.Add(n);
            }
            return list;
        }

        /// <summary>"Gather herbs (2/3)" for leaves, "The Meadow (1/2)" for groups.</summary>
        public string Describe(QuestNode n)
        {
            return n.Def.Title + " (" + n.Done + "/" + n.Target + ")";
        }

        // ------------------------------------------------------------------ save / load

        public QuestSave Save()
        {
            var s = new QuestSave();
            for (int i = 0; i < all.Count; i++)
                s.Nodes.Add(new NodeSave { Id = all[i].Id, State = all[i].State, Progress = all[i].Progress, Ordering = all[i].Ordering });
            return s;
        }

        /// <summary>Restores states silently: no events, no rewards. Call instead of Start().</summary>
        public void Load(QuestSave save)
        {
            if (save == null) return;
            var saved = new HashSet<string>();
            for (int i = 0; i < save.Nodes.Count; i++)
            {
                saved.Add(save.Nodes[i].Id);
                QuestNode n;
                if (!byId.TryGetValue(save.Nodes[i].Id, out n)) continue; // quest changed since the save; ignore
                n.State = save.Nodes[i].State;
                n.Progress = save.Nodes[i].Progress;
                n.Ordering = save.Nodes[i].Ordering;
            }
            SkipNewStepsAlreadyPassed(saved);
            AdoptNewGroups(saved);
            OpenNewParallelSteps(saved);
        }

        /// <summary>A step added to a parallel group an older save is in the middle of opens now, not when a sibling finishes.</summary>
        void OpenNewParallelSteps(HashSet<string> saved)
        {
            if (saved.Count == 0) return;
            foreach (var p in all)
                if (!p.IsLeaf && p.Ordering == Ordering.Parallel && p.State == NodeState.Active &&
                    p.Children.Exists(c => !saved.Contains(c.Id) && c.State == NodeState.Locked))
                    Refresh(p);
        }

        /// <summary>
        /// A step added to an existing sequence, ahead of steps an older save already reached, counts as done.
        /// Otherwise it would open later and hold up everything behind it.
        /// </summary>
        void SkipNewStepsAlreadyPassed(HashSet<string> saved)
        {
            if (saved.Count == 0) return;
            foreach (var p in all)
            {
                if (p.IsLeaf || p.Ordering != Ordering.Sequential || !saved.Contains(p.Id)) continue;
                for (int i = 0; i < p.Children.Count; i++)
                {
                    var c = p.Children[i];
                    if (!c.IsLeaf || saved.Contains(c.Id) || c.State != NodeState.Locked) continue;
                    bool passed = p.State == NodeState.Completed;
                    for (int j = i + 1; j < p.Children.Count && !passed; j++)
                        passed = p.Children[j].State == NodeState.Active || p.Children[j].State == NodeState.Completed;
                    if (!passed) continue;
                    c.State = NodeState.Completed;
                    c.Progress = c.Target;
                }
            }
        }

        /// <summary>
        /// A group added around steps that already existed is not in an older save. If anything inside it had started,
        /// the group is switched on, so its other (new) children open and its parent can still finish.
        /// </summary>
        void AdoptNewGroups(HashSet<string> saved)
        {
            if (saved.Count == 0) return;
            for (int i = all.Count - 1; i >= 0; i--)    // deepest first
            {
                var n = all[i];
                if (n.IsLeaf || saved.Contains(n.Id) || n.State != NodeState.Locked) continue;
                bool started = n.Children.Exists(c => c.State == NodeState.Active || c.State == NodeState.Completed);
                if (!started) continue;
                n.State = NodeState.Active;
                Refresh(n);
            }
        }

        // ------------------------------------------------------------------ engine

        void SetState(QuestNode n, NodeState s)
        {
            if (n.State == s) return;
            var old = n.State;
            n.State = s;
            if (StateChanged != null) StateChanged(n, old, s);
        }

        void Activate(QuestNode n)
        {
            SetState(n, NodeState.Active);
            if (!n.IsLeaf) Refresh(n);
        }

        /// <summary>Re-evaluates an Active composite: completes it if done, otherwise opens the right children.</summary>
        void Refresh(QuestNode p)
        {
            if (p.State != NodeState.Active) return;
            if (CheckComplete(p)) return;

            bool gate = false; // sequential: once one child is open, later ones wait
            for (int i = 0; i < p.Children.Count; i++)
            {
                if (p.State != NodeState.Active) return; // completed during this loop (re-entrancy)

                var c = p.Children[i];
                if (c.State == NodeState.Completed || c.State == NodeState.LockedOut) continue;

                if (p.Ordering == Ordering.Sequential && gate)
                {
                    // Switching Parallel -> Sequential slides not-yet-started children back to Locked.
                    if (c.State == NodeState.Available) SetState(c, NodeState.Locked);
                    continue;
                }

                gate = true;
                if (c.State == NodeState.Locked) SetState(c, NodeState.Available);
                if (c.State == NodeState.Available && !p.Def.RequirePursue) Activate(c);
            }
        }

        bool CheckComplete(QuestNode p)
        {
            if (p.IsLeaf) return false;
            if (p.Done >= p.Needed)
            {
                CompleteNode(p);
                return true;
            }
            return false;
        }

        void CompleteNode(QuestNode n)
        {
            if (n.State == NodeState.Completed || n.State == NodeState.LockedOut) return;

            LockOutChildren(n); // threshold reached: whatever was not pursued/finished closes off
            SetState(n, NodeState.Completed);

            // Rewards fire immediately for this node, not deferred to a parent.
            for (int i = 0; i < n.Def.Rewards.Count; i++)
                if (RewardGranted != null) RewardGranted(n, n.Def.Rewards[i]);

            if (n.Parent != null) Refresh(n.Parent);
        }

        void LockOutChildren(QuestNode n)
        {
            for (int i = 0; i < n.Children.Count; i++)
            {
                var c = n.Children[i];
                if (c.State == NodeState.Completed || c.State == NodeState.LockedOut) continue;
                LockOutChildren(c);
                SetState(c, NodeState.LockedOut);
            }
        }
    }
}

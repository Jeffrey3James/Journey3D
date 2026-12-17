using System;
using System.Collections.Generic;
using GameModel;

namespace Quests
{

    public enum NodeState
    {
        Locked,     // waiting its turn (sequential) or parent not active yet
        Available,  // can be started; when the parent RequirePursue, the player must Pursue() it
        Active,     // in progress (leaf nodes receive events only while Active)
        Completed,
        LockedOut   // closed off because a threshold parent finished without it
    }

    public enum Ordering { Sequential, Parallel }

    public enum CompletionRule { All, Threshold }

    /// <summary>A fact from the game: "the player defeated a slime". The game raises these; the quest system never polls.</summary>
    public sealed class QuestEvent
    {
        public readonly string Type;
        public readonly string Key;
        public readonly int Amount;

        public QuestEvent(string type, string key, int amount = 1)
        {
            Type = type;
            Key = key;
            Amount = amount;
        }
    }
    /// <summary>
    /// What a finished node hands out: a reward object (Experience.XP, an Item...) and how many.
    /// The quest system never interprets it; the receiver does (GameEngine.OnReward).
    /// </summary>
    public sealed class Reward
    {
        public readonly IReward Type;
        public readonly int Amount;

        public Reward(IReward type, int amount)
        {
            if (type == null) throw new ArgumentNullException("type");
            Type = type;
            Amount = amount;
        }
    }

    /// <summary>Leaf condition. Key "*" (or empty) matches any key.</summary>
    public sealed class ConditionDef
    {
        public string Type;
        public string Key;
        public int Count = 1;

        public bool Matches(QuestEvent e)
        {
            if (e.Type != Type) return false;
            return string.IsNullOrEmpty(Key) || Key == "*" || Key == e.Key;
        }
    }

    /// <summary>
    /// One node of the quest tree. The same shape is used at every scale: the whole game is the root node,
    /// a chapter is a child, a single "defeat 5 slimes" is a leaf. Rules are per node.
    /// </summary>
    public sealed class QuestNodeDef
    {
        public string Id;
        public string Title;
        public string Description;

        public ConditionDef Condition;                          // leaf nodes only; null leaf = completed manually
        public readonly List<QuestNodeDef> Children = new List<QuestNodeDef>();

        public Ordering Ordering = Ordering.Sequential;         // initial; can change at runtime
        public CompletionRule Completion = CompletionRule.All;
        public int Threshold = 1;                               // used when Completion == Threshold
        public bool RequirePursue;                              // player must choose which children to start

        public readonly List<Reward> Rewards = new List<Reward>();
        public readonly Dictionary<string, string> Meta = new Dictionary<string, string>();

        public QuestNodeDef(string id, string title)
        {
            Id = id;
            Title = title;
        }

        public bool IsLeaf { get { return Children.Count == 0; } }

        // ---- fluent builder ----
        public QuestNodeDef Describe(string text) { Description = text; return this; }
        public QuestNodeDef Sequential() { Ordering = Ordering.Sequential; return this; }
        public QuestNodeDef Parallel() { Ordering = Ordering.Parallel; return this; }
        public QuestNodeDef AllOf() { Completion = CompletionRule.All; return this; }
        public QuestNodeDef AtLeast(int n) { Completion = CompletionRule.Threshold; Threshold = n; return this; }
        public QuestNodeDef Choice() { RequirePursue = true; return this; }

        public QuestNodeDef Grants(IReward reward, int amount = 1)
        {
            Rewards.Add(new Reward(reward, amount));
            return this;
        }

        /// <summary>When this node completes, turn this flag on (conversations can test it with Condition.HasFlag).</summary>
        public QuestNodeDef Sets(Flag flag)
        {
            Rewards.Add(new Reward(new FlagReward(flag, true), 1));
            return this;
        }

        /// <summary>When this node completes, turn this flag off.</summary>
        public QuestNodeDef Clears(Flag flag)
        {
            Rewards.Add(new Reward(new FlagReward(flag, false), 1));
            return this;
        }

        /// <summary>
        /// When this node completes, release the lock on a door, gate or window (the engine calls UnlockOpening for you).
        /// Q.Collect(...).UnlocksOpening(Openings.PropertyGate)
        /// </summary>
        public QuestNodeDef UnlocksOpening(InteractableId opening)
        {
            Rewards.Add(new Reward(new OpeningUnlock(opening), 1));
            return this;
        }

        /// <summary>Same, by the id typed in the scene (the id on the opening's OpeningAuthoring).</summary>
        public QuestNodeDef UnlocksOpening(string openingId)
        {
            return UnlocksOpening(new InteractableId(openingId));
        }

        public QuestNodeDef With(string key, string value) { Meta[key] = value; return this; }

        public QuestNodeDef Add(params QuestNodeDef[] children)
        {
            Children.AddRange(children);
            return this;
        }

        /// <summary>Throws ArgumentException describing the first problem found anywhere in the tree.</summary>
        public void Validate()
        {
            ValidateInto(new HashSet<string>());
        }

        void ValidateInto(HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(Id)) throw new ArgumentException("Quest node with empty Id (title: " + Title + ")");
            if (!seen.Add(Id)) throw new ArgumentException("Duplicate quest node Id: " + Id);

            if (IsLeaf)
            {
                if (Condition != null && Condition.Count < 1)
                    throw new ArgumentException("Leaf '" + Id + "' has a Count below 1");
            }
            else
            {
                if (Condition != null)
                    throw new ArgumentException("Node '" + Id + "' has children and a Condition; use a leaf for conditions");
                if (Completion == CompletionRule.Threshold && (Threshold < 1 || Threshold > Children.Count))
                    throw new ArgumentException("Node '" + Id + "' threshold " + Threshold + " is outside 1.." + Children.Count);
            }

            foreach (var c in Children) c.ValidateInto(seen);
        }
    }

    /// <summary>
    /// Short helpers for the common atomic leaf types. Every helper takes the step's id as a QuestId (declared once, so
    /// conversations and triggers can point at the same value) or as plain text (older content, tests).
    /// </summary>
    public static class Q
    {
        // A default(QuestId) has no text; fail here, with the step named, instead of later in Validate().
        static string Text(QuestId id)
        {
            if (!id.IsValid) throw new ArgumentException("A quest step needs an id.", "id");
            return id.Value;
        }

        public static QuestNodeDef Group(QuestId id, string title) { return Group(Text(id), title); }

        public static QuestNodeDef Leaf(QuestId id, string title, string type, string key, int count = 1) { return Leaf(Text(id), title, type, key, count); }

        public static QuestNodeDef Defeat(QuestId id, string title, string enemy, int count) { return Defeat(Text(id), title, enemy, count); }

        public static QuestNodeDef Collect(QuestId id, string title, Item item, int count) { return Collect(Text(id), title, item, count); }

        public static QuestNodeDef Collect(QuestId id, string title, string item, int count) { return Collect(Text(id), title, item, count); }

        public static QuestNodeDef Talk(QuestId id, string title, InteractableId npc) { return Talk(Text(id), title, npc); }

        public static QuestNodeDef Talk(QuestId id, string title, string npc) { return Talk(Text(id), title, npc); }

        public static QuestNodeDef Reach(QuestId id, string title, string place) { return Reach(Text(id), title, place); }

        public static QuestNodeDef Cutscene(QuestId id, string title, string cutsceneId) { return Cutscene(Text(id), title, cutsceneId); }

        public static QuestNodeDef Manual(QuestId id, string title) { return Manual(Text(id), title); }

        public static QuestNodeDef Group(string id, string title)
        {
            return new QuestNodeDef(id, title);
        }

        public static QuestNodeDef Leaf(string id, string title, string type, string key, int count = 1)
        {
            var n = new QuestNodeDef(id, title);
            n.Condition = new ConditionDef { Type = type, Key = key, Count = count };
            return n;
        }

        public static QuestNodeDef Defeat(string id, string title, string enemy, int count)
        {
            return Leaf(id, title, ConditionTypes.Defeat, enemy, count);
        }

        public static QuestNodeDef Collect(string id, string title, Item item, int count)
        {
            return Leaf(id, title, ConditionTypes.Collect, item.Id, count);
        }

        public static QuestNodeDef Collect(string id, string title, string item, int count)
        {
            return Leaf(id, title, ConditionTypes.Collect, item, count);
        }

        public static QuestNodeDef Talk(string id, string title, InteractableId npc)
        {
            return Leaf(id, title, ConditionTypes.Talk, npc.Value, 1);
        }

        public static QuestNodeDef Talk(string id, string title, string npc)
        {
            return Leaf(id, title, ConditionTypes.Talk, npc, 1);
        }

        public static QuestNodeDef Reach(string id, string title, string place)
        {
            return Leaf(id, title, ConditionTypes.Reach, place, 1);
        }

        /// <summary>Completed when the cutscene with this id has finished (watched or skipped).</summary>
        public static QuestNodeDef Cutscene(string id, string title, string cutsceneId)
        {
            return Leaf(id, title, ConditionTypes.Cutscene, cutsceneId, 1);
        }

        /// <summary>Completed by calling QuestManager.Complete(id), for story beats the game decides itself.</summary>
        public static QuestNodeDef Manual(string id, string title)
        {
            return new QuestNodeDef(id, title);
        }
    }
}

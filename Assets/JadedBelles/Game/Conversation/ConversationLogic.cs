using System;
using System.Collections.Generic;
using GameModel;

namespace Conversations
{
    /// <summary>
    /// A yes/no question about the game. Build them with the factory methods
    /// (Condition.HasFlag(flag), Condition.HasItem(item), Condition.QuestActive(id)...).
    /// The host (GameEngine) answers them; an unknown kind throws instead of quietly answering "no".
    /// </summary>
    public abstract class Condition
    {
        internal Condition() { }

        public static Condition HasFlag(Flag flag) { return new FlagCondition(flag); }
        public static Condition HasItem(Item item, int amount = 1) { return new ItemCondition(item, amount); }
        public static Condition QuestActive(string nodeId) { return new QuestActiveCondition(nodeId); }
        public static Condition QuestDone(string nodeId) { return new QuestDoneCondition(nodeId); }

        /// <summary>The same checks by QuestId: declare the step once (JourneyToTheEndModel.Steps) and a typo can't compile.</summary>
        public static Condition QuestActive(QuestId step) { return new QuestActiveCondition(step.Value); }
        public static Condition QuestDone(QuestId step) { return new QuestDoneCondition(step.Value); }

        /// <summary>Holds when every condition holds. Same as a &amp; b &amp; c.</summary>
        public static Condition All(params Condition[] parts) { return new AllCondition(parts); }

        /// <summary>Holds when at least one condition holds. Same as a | b | c.</summary>
        public static Condition Any(params Condition[] parts) { return new AnyCondition(parts); }

        public Condition Not() { return new NegatedCondition(this); }

        // Combine with & | ! (not && ||, which need true/false operators and would only add confusion):
        //   Condition.QuestActive("x") & !Condition.HasFlag(met)
        public static Condition operator &(Condition a, Condition b) { return new AllCondition(new[] { a, b }); }

        public static Condition operator |(Condition a, Condition b) { return new AnyCondition(new[] { a, b }); }

        public static Condition operator !(Condition a)
        {
            if (a == null) throw new ArgumentNullException("a");
            return a.Not();
        }

        /// <summary>Short readable text ("flag met_abraham", "quest 'x' active and not flag y"), used by traces and diagrams.</summary>
        public abstract string Describe();

        // Compound parts are wrapped in brackets so "a and (b or c)" stays readable.
        internal static string DescribePart(Condition c)
        {
            return c is CompoundCondition ? "(" + c.Describe() + ")" : c.Describe();
        }
    }

    public sealed class FlagCondition : Condition
    {
        public readonly Flag Flag;

        public FlagCondition(Flag flag)
        {
            if (flag == null) throw new ArgumentNullException("flag");
            Flag = flag;
        }

        public override string Describe() { return "flag " + Flag.Name; }
    }

    public sealed class ItemCondition : Condition
    {
        public readonly Item Item;
        public readonly int Amount;

        public ItemCondition(Item item, int amount)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (amount < 1) throw new ArgumentOutOfRangeException("amount", "Amount must be at least 1.");
            Item = item;
            Amount = amount;
        }

        public override string Describe() { return "has " + Amount + "x " + Item.Id; }
    }

    public sealed class QuestActiveCondition : Condition
    {
        public readonly string NodeId;

        public QuestActiveCondition(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) throw new ArgumentException("A quest node id is required.", "nodeId");
            NodeId = nodeId;
        }

        public override string Describe() { return "quest '" + NodeId + "' active"; }
    }

    public sealed class QuestDoneCondition : Condition
    {
        public readonly string NodeId;

        public QuestDoneCondition(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) throw new ArgumentException("A quest node id is required.", "nodeId");
            NodeId = nodeId;
        }

        public override string Describe() { return "quest '" + NodeId + "' done"; }
    }

    public sealed class NegatedCondition : Condition
    {
        public readonly Condition Inner;

        public NegatedCondition(Condition inner)
        {
            if (inner == null) throw new ArgumentNullException("inner");
            Inner = inner;
        }

        public override string Describe() { return "not " + DescribePart(Inner); }
    }

    /// <summary>Shared shape of All / Any: two or more conditions the host evaluates itself (see GameEngine.Host.Check).</summary>
    public abstract class CompoundCondition : Condition
    {
        public readonly List<Condition> Parts = new List<Condition>();

        internal CompoundCondition(Condition[] parts, string what)
        {
            if (parts == null || parts.Length < 2) throw new ArgumentException(what + " needs at least two conditions.", "parts");
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) throw new ArgumentNullException("parts", "A condition in the list is null.");
                Parts.Add(parts[i]);
            }
        }

        protected string Join(string word)
        {
            var text = DescribePart(Parts[0]);
            for (int i = 1; i < Parts.Count; i++) text += " " + word + " " + DescribePart(Parts[i]);
            return text;
        }
    }

    /// <summary>Holds when every part holds.</summary>
    public sealed class AllCondition : CompoundCondition
    {
        public AllCondition(Condition[] parts) : base(parts, "All") { }

        public override string Describe() { return Join("and"); }
    }

    /// <summary>Holds when at least one part holds.</summary>
    public sealed class AnyCondition : CompoundCondition
    {
        public AnyCondition(Condition[] parts) : base(parts, "Any") { }

        public override string Describe() { return Join("or"); }
    }

    /// <summary>
    /// Something a conversation makes happen. Build them with the factory methods
    /// (Effect.SetFlag(flag), Effect.Give(item), Effect.Raise(type, key)...).
    /// </summary>
    public abstract class Effect
    {
        internal Effect() { }

        /// <summary>Tells the quests something happened (Talk/"dad"). Only counts while a matching step is Active.</summary>
        public static Effect Raise(string eventType, string key, int amount = 1) { return new RaiseEffect(eventType, key, amount); }
        public static Effect Raise(string eventType, InteractableId key, int amount = 1) { return new RaiseEffect(eventType, key.Value, amount); }
        public static Effect SetFlag(Flag flag) { return new SetFlagEffect(flag); }
        public static Effect ClearFlag(Flag flag) { return new ClearFlagEffect(flag); }
        public static Effect Give(Item item, int amount = 1) { return new GiveEffect(item, amount); }
        public static Effect Take(Item item, int amount = 1) { return new TakeEffect(item, amount); }
        public static Effect CompleteQuest(string nodeId) { return new CompleteQuestEffect(nodeId); }
        public static Effect CompleteQuest(QuestId step) { return new CompleteQuestEffect(step.Value); }

        /// <summary>Plays a cutscene. It starts once the conversation has ended, then play returns to the game.</summary>
        public static Effect PlayCutscene(string cutsceneId) { return new PlayCutsceneEffect(cutsceneId); }
    }

    public sealed class RaiseEffect : Effect
    {
        public readonly string EventType;
        public readonly string Key;
        public readonly int Amount;

        public RaiseEffect(string eventType, string key, int amount)
        {
            if (string.IsNullOrEmpty(eventType)) throw new ArgumentException("An event type is required.", "eventType");
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("An event key is required.", "key");
            EventType = eventType;
            Key = key;
            Amount = amount;
        }
    }

    public sealed class SetFlagEffect : Effect
    {
        public readonly Flag Flag;

        public SetFlagEffect(Flag flag)
        {
            if (flag == null) throw new ArgumentNullException("flag");
            Flag = flag;
        }
    }

    public sealed class ClearFlagEffect : Effect
    {
        public readonly Flag Flag;

        public ClearFlagEffect(Flag flag)
        {
            if (flag == null) throw new ArgumentNullException("flag");
            Flag = flag;
        }
    }

    public sealed class GiveEffect : Effect
    {
        public readonly Item Item;
        public readonly int Amount;

        public GiveEffect(Item item, int amount)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (amount < 1) throw new ArgumentOutOfRangeException("amount", "Amount must be at least 1.");
            Item = item;
            Amount = amount;
        }
    }

    public sealed class TakeEffect : Effect
    {
        public readonly Item Item;
        public readonly int Amount;

        public TakeEffect(Item item, int amount)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (amount < 1) throw new ArgumentOutOfRangeException("amount", "Amount must be at least 1.");
            Item = item;
            Amount = amount;
        }
    }

    public sealed class CompleteQuestEffect : Effect
    {
        public readonly string NodeId;

        public CompleteQuestEffect(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) throw new ArgumentException("A quest node id is required.", "nodeId");
            NodeId = nodeId;
        }
    }

    public sealed class PlayCutsceneEffect : Effect
    {
        public readonly string CutsceneId;

        public PlayCutsceneEffect(string cutsceneId)
        {
            if (string.IsNullOrEmpty(cutsceneId)) throw new ArgumentException("A cutscene id is required.", "cutsceneId");
            CutsceneId = cutsceneId;
        }
    }

    /// <summary>The conversation system never touches game state directly; the host answers and applies.</summary>
    public interface IConversationHost
    {
        bool Check(Condition condition);
        void Apply(Effect effect);
    }
}

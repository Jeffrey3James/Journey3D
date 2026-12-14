using System;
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

        public Condition Not() { return new NegatedCondition(this); }
    }

    public sealed class FlagCondition : Condition
    {
        public readonly Flag Flag;

        public FlagCondition(Flag flag)
        {
            if (flag == null) throw new ArgumentNullException("flag");
            Flag = flag;
        }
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
    }

    public sealed class QuestActiveCondition : Condition
    {
        public readonly string NodeId;

        public QuestActiveCondition(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) throw new ArgumentException("A quest node id is required.", "nodeId");
            NodeId = nodeId;
        }
    }

    public sealed class QuestDoneCondition : Condition
    {
        public readonly string NodeId;

        public QuestDoneCondition(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) throw new ArgumentException("A quest node id is required.", "nodeId");
            NodeId = nodeId;
        }
    }

    public sealed class NegatedCondition : Condition
    {
        public readonly Condition Inner;

        public NegatedCondition(Condition inner)
        {
            if (inner == null) throw new ArgumentNullException("inner");
            Inner = inner;
        }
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

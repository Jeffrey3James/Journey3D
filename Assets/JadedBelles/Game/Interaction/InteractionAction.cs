using System;
using Conversations;
using GameModel;

namespace Interactions
{
    /// <summary>Menus an interactable can ask the game to open.</summary>
    public enum UiPanel
    {
        Craft,
        Shop,
        Stash     // appended: panel numbers are saved in scenes, never reorder
    }

    /// <summary>
    /// What pressing the interact button on something does, together with everything it needs to do it.
    /// Each kind carries its own typed data (a ConversationId, an Item, a UiPanel...), so there is no shared
    /// string whose meaning depends on which action it sits beside. Build them with the factory methods:
    /// InteractionAction.Talk(id), .Use(), .Pick(item), .Pursue(nodeId), .Open(panel), .Custom(callback).
    /// </summary>
    public abstract class InteractionAction
    {
        internal InteractionAction() { }

        /// <summary>Starts a conversation.</summary>
        public static InteractionAction Talk(ConversationId conversation) { return new TalkAction(conversation); }

        /// <summary>Raises the quest event Use with this interactable's own id as the key.</summary>
        public static InteractionAction Use() { return new UseAction(null); }

        /// <summary>Raises the quest event Use with an explicit key (when the quest step names something else).</summary>
        public static InteractionAction Use(string eventKey) { return new UseAction(eventKey); }

        /// <summary>Draws liquid (water, milk...) from the LiquidSupply registered under this interactable's own id: a well, a cow.</summary>
        public static InteractionAction Draw() { return new DrawAction(null); }

        /// <summary>Same, from a supply registered under another id (two cows sharing one supply, say).</summary>
        public static InteractionAction Draw(string supplyId) { return new DrawAction(supplyId); }

        /// <summary>Puts the item in the bag and tells the quests it was collected.</summary>
        public static InteractionAction Pick(Item item) { return new PickAction(item); }

        /// <summary>Chooses a quest node the player can pursue.</summary>
        public static InteractionAction Pursue(string questNodeId) { return new PursueAction(questNodeId); }

        /// <summary>A door, gate or window: opens, can be locked, can need a key or a passcode. See Opening.</summary>
        public static InteractionAction Operate(Opening opening) { return new OpeningAction(opening, null); }

        /// <summary>Same, raising the quest event Use with an explicit key when it opens.</summary>
        public static InteractionAction Operate(Opening opening, string eventKey) { return new OpeningAction(opening, eventKey); }

        /// <summary>Asks the game to open a menu.</summary>
        public static InteractionAction Open(UiPanel panel) { return new OpenAction(panel, null); }

        /// <summary>Asks the game to open a menu about something specific: Open(UiPanel.Shop, "blacksmith").</summary>
        public static InteractionAction Open(UiPanel panel, string target) { return new OpenAction(panel, target); }

        /// <summary>Plays a cutscene, then hands control back to the player.</summary>
        public static InteractionAction Cutscene(string cutsceneId) { return new CutsceneAction(cutsceneId); }

        /// <summary>Runs your own code. For one-off behavior that doesn't deserve its own kind.</summary>
        public static InteractionAction Custom(Action<Interactable> run) { return new CustomAction(run); }
    }

    public sealed class TalkAction : InteractionAction
    {
        public readonly ConversationId Conversation;

        public TalkAction(ConversationId conversation)
        {
            if (!conversation.IsValid) throw new ArgumentException("Talk needs a conversation id.", "conversation");
            Conversation = conversation;
        }
    }

    public sealed class UseAction : InteractionAction
    {
        /// <summary>Null means "use the interactable's own id".</summary>
        public readonly string EventKey;

        public UseAction(string eventKey)
        {
            if (eventKey != null && eventKey.Length == 0) throw new ArgumentException("An event key can't be empty. Use InteractionAction.Use() to default to the interactable's id.", "eventKey");
            EventKey = eventKey;
        }
    }

    public sealed class DrawAction : InteractionAction
    {
        /// <summary>Null means "the supply registered under the interactable's own id".</summary>
        public readonly string SupplyId;

        public DrawAction(string supplyId)
        {
            if (supplyId != null && supplyId.Length == 0) throw new ArgumentException("A supply id can't be empty. Use InteractionAction.Draw() to default to the interactable's id.", "supplyId");
            SupplyId = supplyId;
        }
    }

    public sealed class PickAction : InteractionAction
    {
        public readonly Item Item;

        public PickAction(Item item)
        {
            if (item == null) throw new ArgumentNullException("item");
            Item = item;
        }
    }

    public sealed class PursueAction : InteractionAction
    {
        public readonly string QuestNodeId;

        public PursueAction(string questNodeId)
        {
            if (string.IsNullOrEmpty(questNodeId)) throw new ArgumentException("Pursue needs a quest node id.", "questNodeId");
            QuestNodeId = questNodeId;
        }
    }

    public sealed class OpenAction : InteractionAction
    {
        public readonly UiPanel Panel;
        /// <summary>What the panel is about (the shop id for UiPanel.Shop). Null for panels that need nothing.</summary>
        public readonly string Target;

        public OpenAction(UiPanel panel, string target = null)
        {
            if (panel == UiPanel.Shop && string.IsNullOrEmpty(target))
                throw new ArgumentException("A shop panel needs a shop id.", "target");
            Panel = panel;
            Target = target;
        }
    }

    public sealed class CutsceneAction : InteractionAction
    {
        public readonly string CutsceneId;

        public CutsceneAction(string cutsceneId)
        {
            if (string.IsNullOrEmpty(cutsceneId)) throw new ArgumentException("Cutscene needs a cutscene id.", "cutsceneId");
            CutsceneId = cutsceneId;
        }
    }

    public sealed class CustomAction : InteractionAction
    {
        public readonly Action<Interactable> Run;

        public CustomAction(Action<Interactable> run)
        {
            if (run == null) throw new ArgumentNullException("run");
            Run = run;
        }
    }
}

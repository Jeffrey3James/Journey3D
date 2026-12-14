using Conversations;
using CraftingSystem;
using GameCore;
using GameModel;
using Interactions;
using Quests;

namespace GameCore
{
    /// <summary>Ids of the Saturday tutorial's conversations. Declared once; reused by the world, the quests and the tests.</summary>
    public static class SaturdayConvos
    {
        public static readonly ConversationId Dad = new ConversationId("dad");
        public static readonly ConversationId Knock = new ConversationId("knock");
    }

    public static class SaturdayCast
    {
        public static readonly Speaker Dad = new Speaker("Dad");
    }

    /// <summary>
    /// Content for the disguised tutorial ("A Normal Saturday"): where things are, what Dad says, what the stove can make.
    /// Positions are in Unity units; Scale converts the prototype's coordinates. Replace or extend freely.
    /// </summary>
    public static class SaturdayWorld
    {
        const float S = 0.025f;

        public static GameEngine Create()
        {
            var e = new GameEngine(TutorialQuests.ANormalSaturday());
            AddContent(e);
            return e;
        }

        /// <summary>
        /// Adds the Saturday's interactables, conversations, recipes and hooks to any engine.
        /// Use this when your quest tree contains TutorialQuests.ANormalSaturday() as one chapter of a bigger game.
        /// </summary>
        public static void AddContent(GameEngine e)
        {

            Item flour = new Item("flour", "flour");
            Item jar = new Item("jar", "jar");
            AddInteractables(e);
            AddConversations(e);
            AddRecipes(e);

            e.Facts.Give(flour, 2);
            e.Facts.Give(jar, 2);

            // The knock at the gate is a story beat: a short conversation, then the quest completes itself.
            e.Quests.StateChanged += delegate (QuestNode n, NodeState oldState, NodeState to)
            {
                if (n.Id == "evening_knock" && to == NodeState.Active) e.StartConversation(SaturdayConvos.Knock);
            };
            // While the dishes chore is active, the four ability patterns wash dishes instead of casting.
            e.GestureInterceptor = delegate (int slot)
            {
                var dishes = e.Quests.Get("chore_dishes");
                if (dishes == null || dishes.State != NodeState.Active) return false;

                QuestNode step = null;
                foreach (var n in e.Quests.ActiveLeaves())
                    if (n.Def.Condition != null && n.Def.Condition.Type == TutorialEvents.Draw) { step = n; break; }

                if (step == null) e.ShowToast("Fill the basin first.");
                else if (step.Def.Condition.Key == GameEngine.SlotNames[slot]) e.RaiseQuestEvent(TutorialEvents.Draw, GameEngine.SlotNames[slot]);
                else e.ShowToast("Not that way.");
                return true;
            };
        }

    static Interactable Add ( GameEngine e, string id, IInteractable kind, InteractionAction action, string prompt = null, float range = 1.7f, bool once = false, string requiresActive = null, string requiresStarted = null ) {
            var it = new Interactable(id)
            {
                Kind = kind,
                Action = action,
                Prompt = prompt,
                Range = range,
                Once = once,
                RequiresActive = requiresActive,
                RequiresStarted = requiresStarted
            };
            it.SetPosition(kind.GetX() * S, kind.GetY() * S);
            return e.Interactions.Register(it);
        }

        static void AddInteractables(GameEngine e)
        {
            // Create A class that can encompass NPC, Door = "Opening", LiquidReservoir (well, basin, cow), Stove (Crafting Table)
            Npc Dad = new Npc(60,-90);
            Gate cattleGate = new Gate(-300, 0);
            Door barnDoor = new Door(380, -50);
            LiquidReservoir washBasin = new LiquidReservoir(-60,-90);
            Stove stove = new Stove(125, -95);
            Item herb = new Item("herb", "herb");
 
            Add(e, "dad", Dad, InteractionAction.Talk(SaturdayConvos.Dad), prompt: "Talk");

            Add(e, "pasture_gate", cattleGate, InteractionAction.Use(), prompt: "Open", 1.5f, true, "cattle_gate");

            Add(e, "barn_door", barnDoor, InteractionAction.Use(), prompt: "Open", 1.5f, true, "cattle_barn");

            Add(e, "wash_basin", washBasin, InteractionAction.Use(), prompt: "Wash", 1.7f, true, "dishes_start");

            Add(e, "stove", stove, InteractionAction.Open(UiPanel.Craft));
     
                  float[][] plants =
      {
          new[] { -200f, 70f }, new[] { -160f, 100f }, new[] { -120f, 70f },
          new[] { -80f, 100f }, new[] { -40f, 70f }, new[] { -200f, 130f }
      };
      for (int i = 0; i < plants.Length; i++)
          Add(e, "herb_" + i, new Plant((int)plants[i][0], (int)plants[i][1]), InteractionAction.Pick(herb), prompt: "Pick");
              }

        static void AddConversations(GameEngine e)
              {
                  var dad = SaturdayCast.Dad;

                  // One conversation, different lines depending on which chore is active.
                  var cattle = Line.Of(dad, "Morning. The cows need bringing in before noon.");
                  cattle.Say(dad, "Open the pasture gate, then walk them to the barn. Stay close and they will follow.");

                  var hunt = Line.Of(dad, "Rabbits are in the turnips again, and the crows are on the roof.");
                  hunt.Say(dad, "Take my old blade. Swing at whatever bolts.");

                  var serve = Line.Of(dad, "Smells good. Sit, sit.");
                  serve.Say(dad, "Not bad, kid. Not bad at all.");

                  var idle = Line.Of(dad, "Go on, I have stew to watch.");

                  var start = new Branch()
                      .If(Condition.QuestActive("cattle_dad"), cattle)
                      .If(Condition.QuestActive("hunt_talk"), hunt)
                      .If(Condition.QuestActive("supper_serve"), serve)
                      .Else(idle);

                  e.Register(new ConversationDef(SaturdayConvos.Dad, start)
                      .Then(Effect.Raise(ConditionTypes.Talk, "dad")));

                  var knock = Line.Of(dad, "Someone is at the gate.");
                  knock.Say(dad, "Stay here, kid.");

                  e.Register(new ConversationDef(SaturdayConvos.Knock, knock)
                      .Then(Effect.CompleteQuest("evening_knock")));
              }

        static void AddRecipes(GameEngine e)
              {

                  Item rabbitMeat = new Item("rabbit_meat", "rabbit_meat");
                  Item jar = new Item("jar", "jar");
                  Item herb = new Item("herb", "herb");
                  Item flour = new Item("flour", "flour");

                  e.Recipes.Add(new Recipe("rabbit_stew", "Rabbit stew", "supper_stew").Need(rabbitMeat, 1).Need(herb, 1));
                  e.Recipes.Add(new Recipe("bread", "Bread", "side_bread").Need(flour, 2));
                  e.Recipes.Add(new Recipe("pickles", "Pickles", "side_pickles").Need(herb, 1).Need(jar, 1));
                  e.Recipes.Add(new Recipe("salad", "Salad", "side_salad").Need(herb, 2));
              }
        }
}


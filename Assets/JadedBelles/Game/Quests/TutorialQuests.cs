using GameModel;
namespace Quests
{


    /// <summary>
    /// Extra event kinds the tutorial chores rely on. Your game raises these (Raise("Draw", "swipe")...).
    /// </summary>
    public static class TutorialEvents
    {
        public const string Herd = "Herd";     // an animal reached where it belongs; Key = animal id
        public const string Dodge = "Dodge";   // rolled through an incoming attack; Key = what attacked
        public const string Draw = "Draw";     // finished a pattern stroke; Key = swipe | v | l | z
        public const string Cast = "Cast";     // cast an ability; Key = ability id
        public const string Craft = "Craft";   // finished crafting; Key = recipe id
    }

  public static class TutorialItems {
    public static readonly Item starterSword = new Item("starter_sword", "Abraham's Blade");
    public static readonly Item rabbitMeat = new Item("rabbit_meat", "Rabbit Meat");
    public static readonly Item basicHerb = new Item("basic_herb","Basic Herb");
    public static readonly Item potato = new Item("potato", "Potato");
    public static readonly Item water = new Item("water", "Water");
  }

  /// <summary>
  /// "A Normal Saturday": four ordinary chores that quietly teach the whole game.
  /// Nothing here says "tutorial". Meta carries the in-world line a character says when a step starts
  /// ("speaker", "line") and a design/analytics tag ("teaches") the player never sees.
  /// </summary>
  public static class TutorialQuests
    {
        // Content owns its own reward objects. Equality is by id, so a copy made elsewhere is the same item.
        public static readonly Item OldSword = new Item("old_sword", "Old Sword");
        public static readonly StoryChapter Chapter1 = new StoryChapter("chapter_1", "Chapter 1");

        static QuestNodeDef Hint(QuestNodeDef n, string speaker, string line, string teaches)
        {
            return n.With("speaker", speaker).With("line", line).With("teaches", teaches);
        }

        public static QuestNodeDef ANormalSaturday()
        {
         
            return Q.Group("saturday", "A Normal Saturday").Sequential().Add(
                CattleChore(),
                DishesChore(),
                HuntingChore(),
                SupperChore(),

                // Story beat the game completes itself; the reward hands off to the story engine.
                Q.Manual("evening_knock", "Someone is at the gate").Grants(Chapter1, 1));
        }

        // ------------------------------------------------------------ 1. controls
        static QuestNodeDef CattleChore()
        {
            return Q.Group("chore_cattle", "Bring the Cattle In").Sequential().Grants(Experience.XP, 15).Add(
                Hint(Q.Talk("cattle_dad", "Hear what Dad needs", "dad"),
                    "Dad", "Cows need bringing in before noon. Go on, I will be in the kitchen.", "interact"),

                Hint(Q.Leaf("cattle_gate", "Open the pasture gate", ConditionTypes.Use, "pasture_gate"),
                    "Dad", "That gate sticks. Just give it a good shove.", "interact"),

                Hint(Q.Leaf("cattle_herd", "Walk the cows to the barn", TutorialEvents.Herd, "cow", 4),
                    "Dad", "Stay behind them and they will follow. Do not rush, they spook easy.", "movement"),

                Hint(Q.Leaf("cattle_bull", "Get past the grumpy bull", TutorialEvents.Dodge, "bull", 2),
                    "Dad", "Old Biscuit hates being stared at. When he paws the ground, step out of his way.", "dodge roll"),

                Hint(Q.Leaf("cattle_barn", "Latch the barn door", ConditionTypes.Use, "barn_door"),
                    "Dad", "Latch it behind them. Good.", "interact"));
        }

        // ------------------------------------------------------------ 2. pattern system
        // The four strokes are exactly the four slot patterns used later to cast abilities.
        static QuestNodeDef DishesChore()
        {
            return Q.Group("chore_dishes", "Wash the Breakfast Dishes").Sequential().Grants(Experience.XP, 15).Add(
                Hint(Q.Leaf("dishes_start", "Fill the wash basin", ConditionTypes.Use, "wash_basin"),
                    "Dad", "Sleeves up. Plates first.", "interact"),

                Q.Group("dish_steps", "Do the washing up").Sequential().Add(
                    Hint(Q.Leaf("dish_wipe", "Wipe the plates", TutorialEvents.Draw, "swipe", 3),
                        "Dad", "Wipe each one clean. One long stroke, side to side.", "pattern: swipe"),
                    Hint(Q.Leaf("dish_rinse", "Rinse the bowls", TutorialEvents.Draw, "v", 3),
                        "Dad", "Rinse the bowls. Down and up, like a scoop.", "pattern: V"),
                    Hint(Q.Leaf("dish_scrape", "Scrape the pots", TutorialEvents.Draw, "l", 3),
                        "Dad", "Pots need scraping. Down the side, then across the bottom.", "pattern: L"),
                    Hint(Q.Leaf("dish_polish", "Polish the good cups", TutorialEvents.Draw, "z", 2),
                        "Dad", "Last, the good cups. Corner to corner, zig and zag.", "pattern: Z")));
        }

        // ------------------------------------------------------------ 3. combat
        static QuestNodeDef HuntingChore()
        {
            return Q.Group("chore_hunt", "Thin Out the Pests").Sequential().Grants(Experience.XP, 20).Add(
                Hint(Q.Talk("hunt_talk", "Talk to Dad", "dad").Grants(OldSword, 1),
                    "Dad", "Rabbits are in the turnips again. Take my old blade.", "equip weapon"),

                // Parallel: chase the rabbits and pick up what they drop, in whatever order it happens.
                Q.Group("hunt_rabbits", "Chase the rabbits out").Parallel().Add(
                    Hint(Q.Defeat("rabbits_chase", "Chase off the rabbits", "rabbit", 3),
                        "Dad", "Swing as they bolt. Do not think, just swing.", "basic attack"),
                    Hint(Q.Collect("rabbits_meat", "Pick up what they leave behind", TutorialItems.rabbitMeat, 2),
                        "Dad", "Supper needs meat. Bring some home.", "loot")),

                Hint(Q.Defeat("hunt_crows", "Scare the crows off the roof", "crow", 3),
                    "Dad", "Crows are out of reach. Same wrist as the dishes, kid. Wipe them off.", "casting patterns"),

                Hint(Q.Defeat("hunt_boar", "Drive the boar out of the turnips", "boar", 1),
                    "Dad", "Watch it wind up. Same trick as old Biscuit.", "telegraph + dodge + attack"));
        }

        // ------------------------------------------------------------ 4. crafting
        static QuestNodeDef SupperChore()
        {
            return Q.Group("chore_supper", "Cook Supper").Sequential().Grants(Experience.XP, 20).Add(
                Hint(Q.Collect("supper_herbs", "Pick herbs from the kitchen garden", TutorialItems.basicHerb, 2),
                    "Dad", "Two sprigs from the garden for the stew.", "gathering"),

                Hint(Q.Leaf("supper_stew", "Make the rabbit stew", TutorialEvents.Craft, "rabbit_stew"),
                    "Dad", "Rabbit, herbs, into the pot. You know the rest.", "crafting basics"),

                // Pick any 2 of 3: the engine's threshold choice, disguised as "no time for everything".
                Hint(Q.Group("supper_sides", "Make two sides").Parallel().AtLeast(2).Choice().Add(
                        Q.Leaf("side_bread", "Bake bread", TutorialEvents.Craft, "bread"),
                        Q.Leaf("side_pickles", "Jar pickles", TutorialEvents.Craft, "pickles"),
                        Q.Leaf("side_salad", "Toss a salad", TutorialEvents.Craft, "salad")),
                    "Dad", "Only time for two sides. Your pick.", "choices + crafting"),

                Hint(Q.Talk("supper_serve", "Serve supper", "dad"),
                    "Dad", "Supper is on. Sit, sit.", "interact"));
        }
    }
}

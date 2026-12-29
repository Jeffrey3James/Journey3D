using GameModel;
using static GameModel.JourneyToTheEndModel;

namespace Quests {
  public static class JourneyToTheEndQuest {

    // Opens canister loadout slot 1 so the Standard Pot can be equipped. This id is what
    // InventorySystem.CanisterLoadout.UnlockId(0) returns; Quests can't reference the Inventory
    // assembly, so it is spelled out here. Slots 2 and 3 are "canister_slot_2" / "canister_slot_3".
    static readonly Unlock CanisterSlotOne = new Unlock("canister_slot_1", "Canister Slot 1");
    static readonly Unlock CanisterSlotTwo = new Unlock("canister_slot_2", "Canister Slot 2");
    static readonly Unlock CanisterSlotThree = new Unlock("canister_slot_3", "Canister Slot 3");


    public static QuestNodeDef JourneyToTheCapital () {
      return Q.Group(Steps.JourneyToTheCapital, "Journey To The Capital").Sequential().Add(
        Chapter1(),
        Chapter2(),
        Chapter3(),

        // Opens when Banyorp's fate is decided. The cave dungeon is a side quest: it runs beside the campaign.
        Q.Group(DireWolfDenModel.Steps.AfterBanyorp, "After Banyorp").Parallel().Add(
          MainStory(),
          DireWolfDenQuest.TheDenBelow())
        );
    }

    /// <summary>The numbered tabs of the story doc, in order. Tab 4 lives inside WinthorpeQuest.Campaign().</summary>
    public static QuestNodeDef MainStory () {
      return Q.Group(new QuestId("main_story"), "The Resistance").Sequential().Add(
        SkojoldborgQuest.Campaign(),              // 1, 2
        BouncingBobbiQuest.Mission(),             // 3
        WinthorpeQuest.Campaign(),                // 4, 5
        LaterStoryQuest.Campaign());              // 6, 7, 8
    }

    /// <summary>
    /// Chapter 1, in story order:
    ///   1. Dad's errand. Gather the map and list at home, and go to the end of the back rock for Dad's axe.
    ///   2. Picking up the axe sets AxeCollected, which switches on the Wolf Spawn in the DireWolfCave scene. The player has to fight.
    ///   3. Back home: Dad sends him to make rations. Water, potato + rabbit meat, then cook the rabbit stew at the stove.
    ///   4. Dad: "Alright, you ready?" Then chapter 2.
    /// </summary>
    public static QuestNodeDef Chapter1 () {
      return Q.Group(Steps.Chapter1, "Chapter 1").Sequential()
        .Add(

          Q.Talk(Steps.TalkAbraham, "Talk To Dad", Who.Abraham),

          Q.Group(Steps.CollectItems, "Gather Items").Parallel().Add(
            Q.Collect(Steps.GetMap,"Pick Up the Map",OneTimeItems.worldMap, 1),
            Q.Collect(Steps.GetList, "Collect Dad's List", OneTimeItems.dadsList, 1),

            Q.Group(Steps.GetDadsAxe,"Get Dad's Axe").Sequential().Add(
              Q.Collect(Steps.GetStarterAxe,"Collect Dad's Old Axe", OneTimeItems.starterAxe, 1)
                .With("map_area", "DireWolfCave")
                .Sets(Flags.AxeCollected)     // switches on the cave's Wolf Spawn
                .Sets(Flags.HudHealth)        // the fight starts here, so the health bar appears
                .UnlocksOpening(Openings.RabbitGate),

              // Active the moment the axe is picked up, which is also when the wolves start spawning, so every kill counts.
              // The cave's spawner has Total Limit 8, so this can never ask for more than it will ever spawn.

              Q.Defeat(Steps.DefeatDireWolves, "Defeat The Dire Wolves", EnemyKeys.DireWolf, 3))),

          MakeRations());
    }

    /// <summary>After the wolves: back home, Dad asks for rations, the player gathers and cooks the stew, Dad says he is ready.</summary>
    public static QuestNodeDef MakeRations () {
      return Q.Group(Steps.MakeRations, "Make Some Food").Sequential().Add(
        Q.Talk(Steps.TalkAbrahamRations, "Talk To Dad", Who.Abraham)
        .With("map_area", "Home")
        .Grants(OneTimeItems.CanisterOne, 1)
        .Grants(CanisterSlotOne),

        Q.Group(Steps.GatherFood, "Gather Ingredients").Parallel().Add(
          Q.Leaf(Steps.GetWater, "Collect Water From The Well", JourneyEvents.Liquid, "water"),
          Q.Collect(Steps.GetPotato, "Collect A Potato", Items.potato, 3),
          Q.Collect(Steps.GetRabbitMeat, "Collect Some Rabbit Meat", Items.rabbitMeat, 1),

        Q.Leaf(Steps.MakeStew, "Make The Rabbit Stew", JourneyEvents.Craft, "rabbit_stew")),

        // Outside the parallel group: Dad only asks "you ready?" once the food is gathered and cooked.
        Q.Talk(Steps.TalkAbrahamReady, "Talk To Dad", Who.Abraham).With("map_area", "Home"));
    }

    /// <summary>
    /// Chapter 2: the road, the ambush, Simone, and the Hemdawn Aura.
    /// Cutscene 1 (ambush) plays from a quest trigger; cutscene 2 (waking at Simone's) plays after the scene loads,
    /// started by SceneTransitionOnCutscene. The first fight is scripted to be lost: ScriptedLoss raises Spar/lost.
    /// The orbs do not let him pick an affinity: all five reject him because he is Dawnbreak, the anomaly.
    /// </summary>
    public static QuestNodeDef Chapter2 () {
      return Q.Group(Steps.Chapter2, "Chapter 2").Sequential()
        .Add(
          Q.Reach(Steps.TravelToCapital, "Travel To The Capital", Location.BanditPass.Value)
            .With("map_area", "OpenWorld"),

          Q.Cutscene(Steps.BanditAmbush, "Ambushed", CutsceneIds.BanditAmbush)
            .Sets(Flags.AmbushSurvived),

          Q.Cutscene(Steps.SimoneWake, "Wake Up", CutsceneIds.SimoneWake),

          Q.Group(Steps.ProveYourself, "Prove Yourself").Sequential().Add(
            Q.Leaf(Steps.SparLoss, "Fight Simone's Kids", StoryEvents.Spar, StoryEvents.SparLost),

            Q.Cutscene(Steps.KidsBeatYou, "Beaten", CutsceneIds.KidsBeatYou),

            // The five orbs reject him one by one (each reacts differently, one throws him back).
            // Then the orb cutscene shows why: he is the anomaly, Dawnbreak, with no branch of his own.
            // That cutscene is what opens the skill tree (all five branches, for him) and the mana bar.
            Q.Group(Steps.TryTheOrbs, "Try The Orbs").Parallel().Add(
              Q.Talk(Steps.OrbDawnward, "Touch The Dawnward Orb", Who.OrbDawnward),
              Q.Talk(Steps.OrbDawnshift, "Touch The Dawnshift Orb", Who.OrbDawnshift),
              Q.Talk(Steps.OrbDawnreach, "Touch The Dawnreach Orb", Who.OrbDawnreach),
              Q.Talk(Steps.OrbDawnforge, "Touch The Dawnforge Orb", Who.OrbDawnforge),
              Q.Talk(Steps.OrbDawnbind, "Touch The Dawnbind Orb", Who.OrbDawnbind)),

            Q.Cutscene(Steps.OrbReveal, "The Anomaly", CutsceneIds.OrbReveal)
              .Sets(Flags.DawnbreakRevealed)
              .Sets(Flags.SkillTreeUnlocked)
              .Sets(Flags.HudMana),

            // The twins, one fight each. Carter (Dawnbind) and Carson (Dawnreach).
            Q.Group(Steps.BeatKids, "Fight Them Again").Parallel().Add(
              Q.Defeat(Steps.BeatCarter, "Defeat Carter", EnemyKeys.Carter, 1),
              Q.Defeat(Steps.BeatCarson, "Defeat Carson", EnemyKeys.Carson, 1)),

            Q.Talk(Steps.TalkSimoneHideout, "Talk To Simone", Who.Simone)));
    }

    /// <summary>
    /// Chapter 3: the castle. Elites, then Penelope (mini boss), then Banyorp (boss), then the choice.
    /// The choice is a conversation (JourneyToTheEndConversations.BanyorpAftermathConversation): picking an option raises one of the
    /// two Ending events, the matching step completes, and the group (at least 1) locks the other out.
    /// </summary>
    public static QuestNodeDef Chapter3 () {
      return Q.Group(Steps.Chapter3, "Chapter 3").Sequential()
        .Add(
          // Part 1: the road and the yard. Ends on the elites.
          Q.Group(Steps.CastlePart1, "The Road to the Keep").Sequential().Add(
            Q.Reach(Steps.TravelToCastle, "Travel To Banyorp's Castle", Location.BanyorpCastle.Value),
            Q.Defeat(Steps.DefeatElites, "Defeat Banyorp's Elites", EnemyKeys.BanyorpElite, 3)
              .Sets(Flags.CastleGateOpen)),

          // Part 2: the dungeon. Ends on the mini boss.
          Q.Group(Steps.CastlePart2, "Under the Keep").Sequential().Add(
            Q.Reach(Steps.ReachChapel, "Find a Way Through the Dungeon", Location.PenelopeChapel.Value),
            Q.Defeat(Steps.DefeatPenelope, "Defeat Penelope", EnemyKeys.Penelope, 1)
              .Sets(Flags.CastleInnerOpen)),

          // Finale.
          Q.Group(Steps.CastleFinale, "Banyorp").Sequential().Add(
            Q.Reach(Steps.ReachThrone, "Cross to the Throne Hall", Location.BanyorpThrone.Value),
            Q.Defeat(Steps.DefeatBanyorp, "Defeat Banyorp", EnemyKeys.Banyorp, 1)),

          Q.Group(Steps.BanyorpFate, "What Now?").Parallel().AtLeast(1).Add(
            Q.Leaf(Steps.TakeTheMoney, "Take Banyorp's Money And Go Home", StoryEvents.Ending, StoryEvents.TakeMoney)
              .Sets(Flags.TookTheMoney),
            Q.Leaf(Steps.SeekTheTruth, "Find Out Why You Were Jumped", StoryEvents.Ending, StoryEvents.SeekTruth)
              .Sets(Flags.SeekingTruth)));
    }
  }

  public static class JourneyEvents {
    public const string Herd = "Herd";     // an animal reached where it belongs; Key = animal id
    public const string Dodge = "Dodge";   // rolled through an incoming attack; Key = what attacked
    public const string Draw = "Draw";     // finished a pattern stroke; Key = swipe | v | l | z
    public const string Cast = "Cast";     // cast an ability; Key = ability id
    public const string Craft = "Craft";   // finished crafting; Key = recipe id
    public const string Liquid = "Liquid"; // drew liquid into a canister; Key = liquid id
  }
}
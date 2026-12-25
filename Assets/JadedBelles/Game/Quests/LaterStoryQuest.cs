using GameModel;
using static GameModel.LaterStoryModel;

namespace Quests {
  public static class LaterStoryQuest {

    static QuestId Id (string id) { return new QuestId(id); }
    static QuestNodeDef Group (string id, string title) { return Q.Group(Id(id), title); }
    static QuestNodeDef Story (string id, string title, string key) { return Q.Leaf(Id(id), title, Events.Story, key); }
    static QuestNodeDef Puzzle (string id, string title, string key) { return Q.Leaf(Id(id), title, Events.Puzzle, key); }
    static QuestNodeDef Minigame (string id, string title, string key) { return Q.Leaf(Id(id), title, Events.Minigame, key); }
    static QuestNodeDef Fight (string id, string title, string enemy, int count = 1) { return Q.Defeat(Id(id), title, enemy, count); }
    static QuestNodeDef Go (string id, string title, string place) { return Q.Reach(Id(id), title, place); }
    static QuestNodeDef Talk (string id, string title, InteractableId who) { return Q.Talk(Id(id), title, who); }
    static QuestNodeDef Scene (string id, string title) { return Q.Cutscene(Id(id), title, id); }   // cutscene id = step id

    /// <summary>The main story after Winthorpe Valley.</summary>
    public static QuestNodeDef Campaign () {
      return Group("later_campaign", "The Artifact").Sequential().Add(ThiefInTheNight(), ExtractTheMole(), LateNightRequest());
    }

    public static QuestNodeDef ThiefInTheNight () {
      return Group("tn", "Thief in the Night").Sequential().Add(
        Story("tn_mole_letter", "Read Montaclay's Message", "artifact_letter"),
        Go("tn_dock", "Find the Ferryman", "bjorndale_dock"),
        Talk("tn_bjorndale", "Talk to Bjorndale", Who.Bjorndale),
        Story("tn_dbt_choice", "Deal With DBT", "dbt_decided"),

        // Only one of these gets done: the fight (intimidate) or settled by dialogue (bribe, barter).
        Group("tn_dbt_outcome", "Clear the Ferryman's Trouble").Parallel().AtLeast(1).Add(
          Fight("tn_beat_dbt", "Beat Up DBT", EnemyKeys.Dbt),
          Story("tn_dbt_settled", "Settle It", "dbt_settled")),
        Go("tn_cross", "Cross the Vee Eye River", "capital_backside"),
        Group("tn_1_1", "Sneak and Peek").Sequential().Add(
          Checkpoint(1), Checkpoint(2), Checkpoint(3), Checkpoint(4)),
        Group("tn_1_2", "The Door").Sequential().Add(
          Go("tn_artifact_room", "Reach the Intel Location", "intel_room"),
          Q.Leaf(Id("tn_clues"), "Search for Clues", Events.Story, "artifact_clue", 5),
          Go("tn_find_door", "Find the Locked Door", "artifact_door")),
        Group("tn_2_1", "The Key").Sequential().Add(
          Checkpoint(5), Checkpoint(6),
          Minigame("tn_forge_key", "Copy the Key", "key_copy"),
          Q.Collect(Id("tn_take_key"), "Take the Copied Key", Items.creationKey, 1)),
        Group("tn_2_2", "The Code").Sequential().Add(
          Go("tn_quarters", "Search the Resistance Quarters", "resistance_quarters"),
          Q.Collect(Id("tn_photo"), "Find the Photo", Items.codePhoto, 1)),
        Puzzle("tn_dial", "Solve the Four Shape Dial", "shape_dial"),
        Group("tn_finale", "Finale").Sequential().Add(
          Scene("tn_bells", "The Bells"),
          Go("tn_run", "Run for the Gate", "artifact_gate"),
          Fight("tn_ebony", "Fight Ebony, First General", EnemyKeys.Ebony),
          Story("tn_leave_artifact", "Leave the Artifact or Be Captured", "artifact_left").Sets(Flags.ArtifactLeft)),
        Go("tn_return", "Return to the Dock", "bjorndale_dock"),
        Talk("tn_return_talk", "Check on Bjorndale", Who.Bjorndale),
        Group("tn_dock_again", "Back at the Dock").Parallel().AtLeast(1).Add(
          Fight("tn_dbt_rematch", "Whoop DBT", EnemyKeys.Dbt),
          Story("tn_dock_quiet", "All Quiet", "dock_quiet")));
    }

    /// <summary>Each stealth checkpoint is its own quest, so it saves as one.</summary>
    static QuestNodeDef Checkpoint (int n) {
      return Group("tn_checkpoint_quest_" + n, "Checkpoint " + n).Sequential().Add(
        Go("tn_checkpoint_" + n, "Get Past the Guards", "stealth_checkpoint_" + n));
    }

    public static QuestNodeDef ExtractTheMole () {
      return Group("em", "Extract the Mole").Sequential().Add(
        Story("em_letter", "A Letter With No Code Word", "em_letter"),
        Group("em_1_1", "The Back Way In").Sequential().Add(
          Talk("em_ferry", "Ride With Bjorndale", Who.Bjorndale),
          Go("em_patrols", "Get Past the Patrols", "capital_patrols"),
          Puzzle("em_cargo", "Get Past the Cargo Check", "cargo_check"),
          Go("em_inside", "Get Inside the Capital", "capital_inner")),
        Group("em_1_2", "Make Contact").Sequential().Add(
          Q.Leaf(Id("em_signs"), "Follow Montaclay's Signs", Events.Story, "mole_sign", 3),
          Fight("em_cover", "Fight Montaclay Without Blowing Her Cover", "montaclay_cover")),
        // Story/records_route or Story/leave_route comes from the choice conversation.
        Group("em_2_1", "One More File").Parallel().AtLeast(1).Add(
          Group("em_records", "Get the File").Sequential().Add(
            Story("em_choose_file", "Go After the File", "records_route"),
            Go("em_records_room", "Sneak to the Records Room", "records_room"),
            Puzzle("em_file", "Take the File", "records_file")),
          Group("em_leave", "Leave Now").Sequential().Add(
            Story("em_choose_leave", "Clear a Way Out", "leave_route"),
            Go("em_barracks", "Sneak Through the Barracks", "capital_barracks"),
            Fight("em_barracks_fight", "Clear the Escape Route", "capital_soldier", 4))),   // PLACEHOLDER count
        Group("em_2_2", "The Break").Sequential().Add(
          Go("em_docks", "Reach the Cargo Docks", "cargo_docks")),
        Fight("em_royal_guard", "Defeat the Royal Guard Watcher", "PLACEHOLDER_royal_guard_watcher")
          .Sets(MainStoryModel.Flags.MontaclayExtracted));
    }

    public static QuestNodeDef LateNightRequest () {
      return Group("ln", "The Late Night Request").Sequential().Add(
        Talk("ln_get_up", "Get Up", SkojoldborgModel.Who.Jedburg),
        Go("ln_ironfjord", "Dash to Ironfjord", "ironfjord"),
        Group("ln_1_1", "The Damage").Sequential().Add(
          Go("ln_streets", "Cross the Crushed Streets", "ironfjord_streets"),
          Fight("ln_soldiers", "Fight the Soldiers", "queen_soldier", 6),   // PLACEHOLDER count
          Go("ln_survivors", "Reach the Survivors", "ironfjord_survivors")),
        Group("ln_1_2", "Get Them Out").Parallel().Add(
          Puzzle("ln_miners", "Rescue the Trapped Miners", "rescue_miners"),
          Puzzle("ln_wounded", "Rescue the Wounded", "rescue_wounded"),
          Puzzle("ln_families", "Rescue the Families at the Lift", "rescue_lift")),
        Group("ln_2_1", "Set the Trap").Sequential().Add(
          Q.Leaf(Id("ln_supports"), "Rig the Mine Supports", Events.Puzzle, "mine_support", 3),
          Go("ln_lure", "Lure Helga to the Trap", "helga_arena")),
        Fight("ln_helga", "Defeat Helga, 5th General", "helga")
          .Sets(MainStoryModel.Flags.IronfjordMineLost));
    }

    public static QuestNodeDef SinessasSession () {
      return Group("ss", "Sinessa's Session").Sequential().Add(
        Talk("ss_find_sinessa", "Find Sinessa in Ironfjord", SkojoldborgModel.Who.Sinessa),
        Group("ss_1_1", "First Mine").Sequential().Add(
          Go("ss_mine", "Go Deep Into the Mine", "ironfjord_deep_mine"),
          Fight("ss_demons", "Fight Your Way Out", EnemyKeys.MineDemon, 6),   // PLACEHOLDER count
          Puzzle("ss_swap_1", "Work Together: First Puzzle", "swap_1"),
          Puzzle("ss_swap_2", "Work Together: Second Puzzle", "swap_2"),
          Scene("ss_time_passes", "Time Goes By")),
        Group("ss_1_2", "The Arrival").Sequential().Add(
          Talk("ss_stranger", "The Stranger in the Dark", Who.Desmon),
          Fight("ss_desmon", "Fight Desmon Diallo", EnemyKeys.Desmon),
          Scene("ss_curse", "The Curse").Sets(Flags.XterditeCurse)));
    }

    public static QuestNodeDef PenelopeCure () {
      return Group("pc", "The Penelope Cure").Sequential().Add(
        Talk("pc_banyorp", "Visit Banyorp's Hideout", JourneyToTheEndModel.Who.Banyorp),
        Group("pc_1_1", "The Medic").Sequential().Add(
          Go("pc_thornwatch", "Travel to Thornwatch", "thornwatch"),
          Talk("pc_wesleyan", "Talk to Wesleyan", Who.Wesleyan),
          Go("pc_escort", "Escort Penelope Under the Full Moon", "wesleyan_clinic")),
        Group("pc_1_2", "Ember Berries").Sequential().Add(
          Go("pc_cave", "Go to the Cave", "ember_cave"),
          Fight("pc_cave_fight", "Clear the Cave", EnemyKeys.CaveMonster, 5),   // PLACEHOLDER count
          Q.Collect(Id("pc_berries"), "Collect Ember Berries", Items.emberBerry, 5),
          Talk("pc_deliver", "Bring Them to Wesleyan", Who.Wesleyan)),
        Story("pc_choice", "Decide With Banyorp", "banyorp_decided"),
        Group("pc_2_1", "The Answer to It").Parallel().AtLeast(1).Add(
          Group("pc_raid", "Raid the Scientist's Lab").Sequential().Add(
            Go("pc_lab", "Break Into the Lab", "scientist_lab"),
            Story("pc_destroy", "Destroy the Lab", "lab_destroyed"),
            Story("pc_expose", "Publicly Humiliate the Doctor", "doctor_exposed")),
          Story("pc_talked_down", "Banyorp Joins the Resistance", "banyorp_joins")));
    }

    /// <summary>Played as Christian. In story order this comes before Bouncing Bobbi.</summary>
    public static QuestNodeDef ChristianRaid () {
      return Group("cr", "Christian and Jebediah's Raid").Sequential().Add(
        Fight("cr_spar", "Box Jebediah", EnemyKeys.JebediahSpar),
        Group("cr_2_1", "Through the Town").Sequential().Add(
          Fight("cr_orcs", "Cut Through the Orcs", EnemyKeys.Orc, 8),   // PLACEHOLDER count
          Go("cr_back", "Make It to the Back", "raid_town_back"),
          Scene("cr_rock", "The Rock")),
        Group("cr_2_2", "Split Up").Sequential().Add(
          Puzzle("cr_puzzle_1", "Solve the Puzzle", "raid_1"),
          Fight("cr_wave_1", "First Ambush", EnemyKeys.Orc, 6),
          Fight("cr_wave_2", "Second Ambush", EnemyKeys.Orc, 6),
          Minigame("cr_minigame", "Get Through", "raid_minigame"),
          Fight("cr_elites", "Defeat the Elites", EnemyKeys.RaidElite, 3)),
        Group("cr_2_3", "The Gate").Sequential().Add(
          Go("cr_gate", "Reunite at the Gate", "raid_town_gate"),
          Fight("cr_miniboss", "Fight the Miniboss", EnemyKeys.RaidMiniBoss),
          Scene("cr_river", "Into the River")),
        Group("cr_3_1", "Track It Down").Sequential().Add(
          Fight("cr_fest_1", "Survive the Swarm", EnemyKeys.Orc, 12),
          Puzzle("cr_puzzle_2", "Find the Trail", "raid_2"),
          Fight("cr_fest_2", "Survive Another Swarm", EnemyKeys.Orc, 12),
          Puzzle("cr_puzzle_3", "Open the Boss Room", "raid_3")),
        Fight("cr_boss", "Finish It", EnemyKeys.RaidBoss)
          .Sets(Flags.ChristianSecondGear).Sets(Flags.JebediahPresumedDead));
    }
  }
}

using Conversations;
using GameModel;
using Quests;
using WSteps = GameModel.WinthorpeModel.Steps;
using WItems = GameModel.WinthorpeModel.Items;
using WFlags = GameModel.WinthorpeModel.Flags;
using WWho = GameModel.WinthorpeModel.Who;
using WPlace = GameModel.WinthorpeModel.Location;
using WEnemy = GameModel.WinthorpeModel.EnemyKeys;
using WPuzzle = GameModel.WinthorpeModel.PuzzleKeys;
using WEvents = GameModel.WinthorpeModel.StoryEvents;

namespace GameCore
{
  /// <summary>
  /// Registers the Winthorpe beat's conversations and the interruptions that start them.
  /// Nothing calls it yet: where the campaign's engine is built, add
  ///     WinthorpeContent.AddContent(e);
  /// and attach the quests with WinthorpeQuest.Campaign() right after BouncingBobbiQuest.Mission().
  /// Conversations that an NPC speaks when you walk up to it are NOT interrupted from here; their id goes in the NPC's
  /// TalkAuthoring.conversation (the table is in Docs/Winthorpe-Valley.md).
  /// </summary>
  public static class WinthorpeContent
  {
    public static void AddContent (GameEngine e) {
      AddConversations(e);
      AddInterruptions(e);
    }

    public static void AddConversations (GameEngine e) {
      // Embers on the Road
      e.Register(WinthorpeConversations.SmokeSightedConversation());
      e.Register(WinthorpeConversations.GarrickIntroConversation());
      e.Register(WinthorpeConversations.GarrickConversation());
      e.Register(WinthorpeConversations.DilysConversation());
      e.Register(WinthorpeConversations.AnselmConversation());
      e.Register(WinthorpeConversations.HollisConversation());
      e.Register(WinthorpeConversations.PerrinConversation());
      e.Register(WinthorpeConversations.TamsinConversation());
      e.Register(WinthorpeConversations.MaudConversation());
      e.Register(WinthorpeConversations.BobbiNotHomeConversation());
      e.Register(WinthorpeConversations.JedburgLeaveOfferConversation());

      // Winthorpe Valley
      e.Register(WinthorpeConversations.WinthorpeLoreConversation());
      e.Register(WinthorpeConversations.BobbiArrivesConversation());
      e.Register(WinthorpeConversations.NoticeMarketConversation());
      e.Register(WinthorpeConversations.NoticeSchoolConversation());
      e.Register(WinthorpeConversations.NoticeWatchPostConversation());
      e.Register(WinthorpeConversations.MuggingConversation());
      e.Register(WinthorpeConversations.ThiefCaughtConversation());
      e.Register(WinthorpeConversations.InesConversation());
      e.Register(WinthorpeConversations.ShelterArrivalConversation());
      e.Register(WinthorpeConversations.SylvesterConversation());
      e.Register(WinthorpeConversations.MartaConversation());
      e.Register(WinthorpeConversations.TobiasConversation());
      e.Register(WinthorpeConversations.WrenConversation());
      e.Register(WinthorpeConversations.GraceConversation());
      e.Register(WinthorpeConversations.BobbiSquareConversation());
      e.Register(WinthorpeConversations.QuartersArrivalConversation());
      e.Register(WinthorpeConversations.LucilleConversation());
      e.Register(WinthorpeConversations.BanishLucilleConversation());
      e.Register(WinthorpeConversations.GraceProclaimedConversation());
    }

    /// <summary>
    /// Forced conversations: a quest step reaching a state starts one, once. The speaker (an InteractableId) is who the player
    /// turns to look at when they are close; no speaker means a voice or narration.
    /// </summary>
    public static void AddInterruptions (GameEngine e) {
      var bobbi = BouncingBobbiModel.Who.Bobbi;
      var jedburg = SkojoldborgModel.Who.Jedburg;

      // ---- Embers on the Road ----
      e.InterruptWhen(WSteps.FollowSmoke, NodeState.Active, WinthorpeConversations.Convos.SmokeSighted, bobbi);
      e.InterruptWhen(WSteps.FightFire, NodeState.Active, WinthorpeConversations.Convos.GarrickIntro, WWho.Garrick);
      e.InterruptWhen(WSteps.BobbiOpensUp, NodeState.Completed, WinthorpeConversations.Convos.JedburgLeaveOffer, jedburg);

      // ---- Winthorpe Valley: arriving and part 1.1 ----
      e.InterruptWhen(WSteps.TravelToWinthorpe, NodeState.Active, WinthorpeConversations.Convos.WinthorpeLore, bobbi, facing: InterruptFacing.Never);
      e.InterruptWhen(WSteps.TravelToWinthorpe, NodeState.Completed, WinthorpeConversations.Convos.BobbiArrives, bobbi);
      e.InterruptWhen(WSteps.NoticeMarket, NodeState.Completed, WinthorpeConversations.Convos.NoticeMarket, facing: InterruptFacing.Never);
      e.InterruptWhen(WSteps.NoticeSchool, NodeState.Completed, WinthorpeConversations.Convos.NoticeSchool, facing: InterruptFacing.Never);
      e.InterruptWhen(WSteps.NoticeWatchPost, NodeState.Completed, WinthorpeConversations.Convos.NoticeWatchPost, facing: InterruptFacing.Never);
      // Seeing all three places is the group "See How the Valley Is Doing": the mugging starts when it completes.
      e.InterruptWhen(WSteps.NoticeTown, NodeState.Completed, WinthorpeConversations.Convos.Mugging, WWho.Sylvester);
      e.InterruptWhen(WSteps.CatchThief, NodeState.Completed, WinthorpeConversations.Convos.ThiefCaught, WWho.Fenn);

      // ---- parts 1.3 and 2.1 ----
      e.InterruptWhen(WSteps.ReachShelter, NodeState.Completed, WinthorpeConversations.Convos.ShelterArrival, facing: InterruptFacing.Never);
      e.InterruptWhen(WSteps.ReachQuarters, NodeState.Completed, WinthorpeConversations.Convos.QuartersArrival, facing: InterruptFacing.Never);

      // ---- part 2.2: the doors open, then the Valley chooses ----
      e.InterruptWhen(WSteps.ConfrontLucille, NodeState.Completed, WinthorpeConversations.Convos.BanishLucille, WWho.Tobias);
      e.InterruptWhen(WSteps.BanishLucille, NodeState.Completed, WinthorpeConversations.Convos.GraceProclaimed, WWho.Grace);
    }
  }
}

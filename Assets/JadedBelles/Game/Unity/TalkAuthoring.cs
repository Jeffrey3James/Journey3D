using Conversations;
using GameCore;
using GameModel;
using Interactions;
using Quests;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Pressing the button starts a conversation (an NPC).
///
/// Optionally, a cutscene can stand in for the conversation: fill in "Cutscene Id" and, if it should only happen at a certain
/// point in the story, "Cutscene While Active" (a quest node id). While that quest node is Active, pressing the button plays the
/// cutscene instead of the conversation. Afterwards the NPC's Talk event is raised, so the "talk to X" quest step completes
/// exactly as it would have after the conversation. At any other time the normal conversation runs.
/// Leave both empty and nothing changes from before.
/// </summary>
public class TalkAuthoring : InteractableAuthoring {
  [Header("Talk")]
  [FormerlySerializedAs("actionArg")]
  public string conversation;             // id of a registered conversation, e.g. JourneyToTheEnd.Convos.Abraham.Value

  [Header("Cutscene instead of the conversation (optional)")]
  [Tooltip("Must match an id your cutscene bridge knows, e.g. \"abraham_errand\". Empty = always use the conversation.")]
  public string cutsceneId;
  [Tooltip("Quest node id. The cutscene plays only while this node is Active; otherwise the conversation runs. Empty = always play the cutscene.")]
  public string cutsceneWhileActive;

  GameEngine engine;
  string talkKey;

  protected override InteractionAction BuildAction () {
    var talk = new ConversationId(conversation);          // throws, as before, when no conversation is set
    if(string.IsNullOrEmpty(cutsceneId)) return InteractionAction.Talk(talk);
    return InteractionAction.Custom(Run);
  }

  protected override void OnRegistered ( GameEngine e ) {
    base.OnRegistered(e);
    engine = e;
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(!e.HasConversation(new ConversationId(conversation)))
      Debug.LogError($"'{name}' talks to conversation '{conversation}', but no conversation with that id is registered.", this);

    if(string.IsNullOrEmpty(cutsceneId)) return;
    CheckQuestNode(e, "cutsceneWhileActive", cutsceneWhileActive);

    GameUnity.ICutsceneLibrary bridge = null;
    foreach(var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
      if(behaviour is GameUnity.ICutsceneLibrary library && behaviour.enabled) { bridge = library; break; }
    if(bridge == null)
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but there is no cutscene bridge in the scene.", this);
    else if(!bridge.Has(cutsceneId))
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but the cutscene bridge has nothing with that id.", this);
  }

  void Run ( Interactable it ) {
    if(engine == null) return;
    if(CutsceneApplies()) {
      if(engine.CutsceneBusy) return;                     // one is already on its way; ignore the second press
      talkKey = it.Id;
      engine.CutsceneEnded -= OnCutsceneEnded;            // never subscribe twice
      engine.CutsceneEnded += OnCutsceneEnded;
      engine.PlayCutscene(cutsceneId);
      return;
    }
    if(!engine.StartConversation(new ConversationId(conversation)))
      Debug.LogWarning($"'{name}': there is no conversation '{conversation}' to start.", this);
  }

  bool CutsceneApplies () {
    if(string.IsNullOrEmpty(cutsceneWhileActive)) return true;
    var node = engine.Quests.Get(cutsceneWhileActive);
    return node != null && node.State == NodeState.Active;
  }

  // The conversation raises Talk when it ends; the cutscene does the same when it ends (also when it was skipped).
  void OnCutsceneEnded ( string endedId, bool skipped ) {
    if(endedId != cutsceneId || engine == null) return;
    engine.CutsceneEnded -= OnCutsceneEnded;
    engine.RaiseQuestEvent(ConditionTypes.Talk, talkKey);
  }
}

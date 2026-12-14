using GameCore;
using Interactions;
using UnityEngine;

// Appended values only: the numbers are saved in scenes, so never reorder or remove.
public enum InteractableKind { Npc, Gate, Door, LiquidReservoir, Stove, Plant, ItemInteractable, Shop, Window }

/// <summary>
/// Common settings for anything the player can walk up to and press the button on. Add one of the concrete components
/// instead (TalkAuthoring, UseAuthoring, PickAuthoring, PursueAuthoring, OpenAuthoring): each one holds only the data
/// its action needs, and registers itself with the engine when the scene starts.
/// </summary>
public abstract class InteractableAuthoring : MonoBehaviour {
  [Header("Identity")]
  public string id;                       // unique, e.g. "abraham"
  public InteractableKind kind;           // a label for your visuals; the engine doesn't branch on it
  public string displayName;   // under the Identity header

  [Header("Interaction")]
  public string prompt = "Interact";
  public float range = 1.7f;
  public bool once;

  [Header("Quest gating (optional)")]
  public string requiresActive;           // quest node that must be Active, otherwise F says "Not now."
  public string requiresStarted;          // quest node that must be Active or Completed

  [Header("Brain")]
  [Tooltip("Every interactable gets a brain. On: if there is no BrainHost on this object, a stationary one is added (it stands still; the interaction works as before). Add your own BrainHost for a companion (Follow), a patrolling guard, and so on.")]
  public bool autoBrain = true;

  const float S = 0.025f;                 // keep in sync with your engine scale

  /// <summary>What pressing the button does. Throw ArgumentException when the component isn't filled in yet.</summary>
  protected abstract InteractionAction BuildAction ();

  /// <summary>True when the id above must be declared as an InteractableId. A pickup turns this off: it only needs a unique id.</summary>
  protected virtual bool RequiresDeclaredId { get { return true; } }

  /// <summary>Checks this component's settings against what the engine actually has. Runs once, right after registering.</summary>
  protected virtual void Validate ( GameEngine e ) {
    CheckQuestNode(e, "requiresActive", requiresActive);
    CheckQuestNode(e, "requiresStarted", requiresStarted);
  }

  /// <summary>Runs once the interactable is registered with the engine. For components that also need something in the engine (a liquid supply).</summary>
  protected virtual void OnRegistered ( GameEngine e ) { }

  protected void CheckQuestNode ( GameEngine e, string field, string nodeId ) {
    if(!string.IsNullOrEmpty(nodeId) && e.Quests.Get(nodeId) == null)
      Debug.LogError($"'{name}' has {field} = '{nodeId}', but there is no quest node with that id.", this);
  }

  IInteractable BuildKind () {
    int x = Mathf.RoundToInt(transform.position.x / S);
    int y = Mathf.RoundToInt(GameUnity.GroundSpace.Of(transform.position).y / S);  // x/z in 3D mode, x/y in 2D mode
    switch(kind) {
    case InteractableKind.Npc: return new Npc(x, y);
    case InteractableKind.Gate: return new Gate(x, y);
    case InteractableKind.Door: return new Door(x, y);
    case InteractableKind.LiquidReservoir: return new LiquidReservoir(x, y);
    case InteractableKind.Stove: return new Stove(x, y);
    case InteractableKind.Plant: return new Plant(x, y);
    case InteractableKind.ItemInteractable : return new ItemInteractable(x, y);
    case InteractableKind.Shop: return new Shop(x, y);
    case InteractableKind.Window: return new Window(x, y);
    default: return null;
    }
  }

  /// <summary>Registers with the engine. Returns null (and logs why) when the component isn't filled in.</summary>
  public Interactable Register ( GameEngine e ) {
    InteractionAction action;
    try {
      action = BuildAction();
    } catch(System.ArgumentException ex) {
      Debug.LogError($"'{name}' ({GetType().Name}) isn't set up: {ex.Message}", this);
      return null;
    }

    var it = new Interactable(id) {
      Kind = BuildKind(),
      Action = action,
      Prompt = prompt,
      DisplayName = displayName,
      Range = range,
      Once = once,
      RequiresActive = requiresActive,
      RequiresStarted = requiresStarted
    };
    var ground = GameUnity.GroundSpace.Of(transform.position);
    it.SetPosition(ground.x, ground.y); // already world units, so no * S; ground plane follows the controller mode
    var registered = e.AddInteractable(it);   // not Interactions.Register: AddInteractable also restores used / open / locked state when a scene comes back
    if(RequiresDeclaredId && !GameModel.InteractableIds.IsDeclared(id))
      Debug.LogError($"'{name}' has id '{id}', but no InteractableId with that value is declared. Add it to a class marked [InteractableIds] (see Who in JourneyToTheEndModel.cs).", this);
    Validate(e);
    if(registered != null) OnRegistered(e);
    if(registered != null) EnsureBrain();
    return registered;
  }

  void EnsureBrain () {
    if(!autoBrain || GetComponent<GameUnity.BrainHost>() != null) return;
    var host = gameObject.AddComponent<GameUnity.BrainHost>();
    host.type = JadedBelles.AI.BrainType.Stationary;
    host.Rebuild();
  }

  void OnDrawGizmosSelected () {
    Gizmos.color = Color.yellow;
    Gizmos.DrawWireSphere(transform.position, range);
  }
}

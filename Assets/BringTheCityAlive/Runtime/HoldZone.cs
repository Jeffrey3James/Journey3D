using GameUnity;
using Quests;
using UnityEngine;

/// <summary>
/// Stand in here long enough while the quest step is Active and it counts. A stand-in for a "capture this place" minigame:
/// a real one only has to raise the same quest event.
/// </summary>
public sealed class HoldZone : MonoBehaviour {
  public string stepId, eventType, key, title;
  public float seconds = 45f;
  public float radius = 7f;

  float held;
  bool showing;

  void Update () {
    showing = false;
    var e = EngineBootstrap.Engine;
    var step = e == null ? null : e.Quests.Get(stepId);
    if (step == null || step.State != NodeState.Active) { held = 0f; return; }
    var player = EngineBootstrap.Instance.player;
    if (player == null) return;
    var to = player.position - transform.position;
    to.y = 0f;
    if (to.magnitude > radius) return;
    showing = true;
    if (e.UiBlocking || e.Conversation.Active) return;
    held += Time.deltaTime;
    if (held >= seconds) { e.RaiseQuestEvent(eventType, key); held = 0f; }
  }

  void OnGUI () {
    if (showing) GUI.Box(new Rect(Screen.width / 2 - 160, 60, 320, 28), title + ": hold for " + Mathf.CeilToInt(seconds - held) + "s");
  }

  void OnDrawGizmos () {
    Gizmos.color = Color.red;
    Gizmos.DrawWireSphere(transform.position, radius);
  }
}

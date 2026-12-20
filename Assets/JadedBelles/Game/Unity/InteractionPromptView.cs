using Interactions;
using UnityEngine;
using GameCore;
using TMPro;

public class InteractionPromptView : MonoBehaviour {
  [SerializeField] TMP_Text label;
  GameEngine engine;

  public void Init ( GameEngine e ) {
    engine = e;
    if(GameUnity.Ui.UiBootstrap.HudOwned) { label.gameObject.SetActive(false); return; }   // the UI Toolkit HUD draws the prompt
    engine.Interactions.TargetChanged += OnTargetChanged;
    label.gameObject.SetActive(false);
  }

  void OnDestroy () {
    if(engine != null) engine.Interactions.TargetChanged -= OnTargetChanged;
  }

  void OnTargetChanged ( Interactable it ) {
    if(it == null || string.IsNullOrEmpty(it.Prompt)) {
      label.gameObject.SetActive(false);
      return;
    }

    label.text = it.Prompt;
    label.gameObject.SetActive(true);
  }
}
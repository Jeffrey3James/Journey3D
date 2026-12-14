using GameCore;
using Interactions;
using UnityEngine;

/// <summary>Pressing the button asks the game to open a menu (the stove opens Craft, a blacksmith opens Shop).</summary>
public class OpenAuthoring : InteractableAuthoring {
  [Header("Open")]
  public UiPanel panel;
  [Tooltip("Only for the Shop panel: which shop opens, e.g. \"blacksmith\".")]
  public string shopId;
  [Tooltip("Only for the Craft panel: which kind of table this is: stove, workbench, alchemy, or one you registered with engine.Stations. Empty = the stove.")]
  public string stationId;

  protected override InteractionAction BuildAction () {
    return InteractionAction.Open(panel, panel == UiPanel.Craft ? stationId : shopId);
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(panel == UiPanel.Shop && !string.IsNullOrEmpty(shopId) && !e.Shops.ContainsKey(shopId))
      Debug.LogError($"'{name}' opens shop '{shopId}', but the engine has no shop with that id. Add it with engine.RegisterShop.", this);
    if(panel == UiPanel.Craft && !string.IsNullOrEmpty(stationId) && e.Stations.Get(stationId) == null)
      Debug.LogWarning($"'{name}' opens crafting table '{stationId}', but no table with that id is registered (engine.Stations). It will open as a stove.", this);
  }
}

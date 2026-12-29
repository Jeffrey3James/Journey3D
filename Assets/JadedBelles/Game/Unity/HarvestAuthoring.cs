using GameModel;
using GameUnity;
using Interactions;
using UnityEngine;
/// <summary>
/// A plant (or anything) the player harvests with the interact button. It rolls a LootTable and leaves the result on
/// the ground as WorldPickups. Put it on the plant, set "Loot table" to a name from LootTables (e.g. HerbPlant).
/// The plant's renderers switch off while it is harvested, and come back after "Regrow Seconds" (0 = never).
/// </summary>
public class HarvestAuthoring : InteractableAuthoring {
  [Header("Harvest")]
  [Tooltip("The name of a table in LootTables, exactly as written there, e.g. HerbPlant.")]
  public string lootTable = "HerbPlant";
  [Tooltip("Optional art for the dropped items. Empty = a small coloured dot.")]
  public GameObject pickupPrefab;
  [Tooltip("Seconds until the plant can be harvested again. 0 = harvested for good.")]
  public float regrowSeconds = 0f;

  Renderer[] renderers;
  bool hidden;
  float regrowAt;

  // Adding the component gives you a sensible plant straight away.
  void Reset () {
    kind = InteractableKind.Plant;
    prompt = "Harvest";
    once = true;
  }

  protected override bool RequiresDeclaredId { get { return false; } }

  protected override InteractionAction BuildAction () {
    var table = LootTables.Find(lootTable);
    if(table == null)
      throw new System.ArgumentException($"no loot table named '{lootTable}'. Add it to LootTables.cs.");
    return InteractionAction.Custom(it => Harvest(table));
  }

  void Harvest ( LootTable table ) {
    foreach(var drop in table.Roll())
      WorldPickup.Spawn(drop.Key, drop.Value, transform.position, pickupPrefab);
    if(regrowSeconds > 0f) regrowAt = Time.time + regrowSeconds;
  }

  void Awake () {
    renderers = GetComponentsInChildren<Renderer>(true);
  }

  void Update () {
    var engine = EngineBootstrap.Engine;
    if(engine == null) return;
    var it = engine.Interactions.Get(id);
    if(it == null) return;

    // "Used" is also what a reloaded scene restores, so this hides a plant you already harvested.
    if(it.Used && !hidden) SetShown(false);
    else if(!it.Used && hidden) SetShown(true);

    // A reloaded scene restores "Used" but not the timer, so start it again.
    if(it.Used && regrowSeconds > 0f && regrowAt <= 0f) regrowAt = Time.time + regrowSeconds;

    if(it.Used && regrowSeconds > 0f && Time.time >= regrowAt) {
      it.Used = false;
      regrowAt = 0f;
    }
  }

  void SetShown ( bool shown ) {
    hidden = !shown;
    for(int i = 0; i < renderers.Length; i++)
      if(renderers[i] != null) renderers[i].enabled = shown;
  }
}

using CraftingSystem.Cooking.Liquids;
using GameCore;
using GameModel;
using Interactions;
using UnityEngine;

/// <summary>
/// A source of liquid the player draws from with the interact button: a well (water), a cow (milk), a stream, a wash basin.
/// Put it on the object, type the liquid's id exactly as declared (a Liquid in a class marked [InteractableIds], e.g. "water",
/// "salt_water" or "milk"), and say how much it holds. The engine keeps the supply, so what a cow has left survives
/// leaving and re-entering the scene.
///
///   Well:  liquidId = water, capacity = 0 (never runs out)
///   Cow:   liquidId = milk,  capacity = 2, refillSeconds = 120 (empty after two draws, one unit back every two minutes)
///
/// The liquid goes into the canister in the player's selected loadout slot, and only when that canister is empty or already
/// holds the same liquid at the same quality; otherwise the press is refused and nothing is spent. Listen to
/// GameEngine.LiquidDrawn for sounds and visuals.
/// </summary>
public class ReservoirAuthoring : InteractableAuthoring {
  [Header("Liquid")]
  [Tooltip("A Liquid id exactly as declared, e.g. water, salt_water, milk.")]
  public string liquidId = "water";
  [Tooltip("Only matters for water: Dirty, SemiDirty, SemiClean or Clean. Other liquids ignore it.")]
  public WaterQuality quality = WaterQuality.Clean;

  [Header("Supply")]
  [Tooltip("Units handed over per press. One unit = half a canister = one water in a recipe.")]
  public int unitsPerDraw = 1;
  [Tooltip("How many units it holds. 0 = never runs out (a well).")]
  public int capacity = 0;
  [Tooltip("Seconds to regain one unit. 0 = never refills. Ignored when capacity is 0.")]
  public float refillSeconds = 0f;

  // Adding the component gives you a sensible well straight away.
  void Reset () {
    kind = InteractableKind.LiquidReservoir;
    prompt = "Draw";
  }

  protected override InteractionAction BuildAction () {
    if(string.IsNullOrEmpty(liquidId)) throw new System.ArgumentException("liquidId is empty.");
    if(InteractableIds.FindLiquid(liquidId) == null)
      throw new System.ArgumentException($"no Liquid with id '{liquidId}' is declared. Add it to a class marked [InteractableIds] (see Liquid, or JourneyLiquids in JourneyToTheEndModel.cs).");
    if(unitsPerDraw < 1) throw new System.ArgumentException("unitsPerDraw must be at least 1.");
    if(capacity < 0) throw new System.ArgumentException("capacity can't be negative (0 = never runs out).");
    if(refillSeconds < 0f) throw new System.ArgumentException("refillSeconds can't be negative (0 = never refills).");
    return InteractionAction.Draw();
  }

  protected override void OnRegistered ( GameEngine e ) {
    // Keeps an existing supply (a scene that comes back must not refill the cow), so edits to these fields apply on a fresh start.
    e.TryRegisterSupply(id, new LiquidSupply(InteractableIds.FindLiquid(liquidId), quality, unitsPerDraw, capacity, refillSeconds));
  }
}

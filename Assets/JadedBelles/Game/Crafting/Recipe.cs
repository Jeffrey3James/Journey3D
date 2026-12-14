
using System;
using System.Collections;
using System.Collections.Generic;
using CraftingSystem.Cooking.Liquids;
using GameModel;

namespace CraftingSystem {
  /// <summary>
  /// Shared data and functionality for every recipe.
  /// </summary>
  public abstract class RecipeBase {
    public readonly string Id;
    public readonly string Name;
    public readonly string QuestNodeId;

    public readonly Dictionary<Item, int> Needs =
        new Dictionary<Item, int>();

    public readonly Dictionary<Item, int> Gives =
        new Dictionary<Item, int>();

    public readonly Dictionary<Liquid, int> LiquidNeeds =
        new Dictionary<Liquid, int>();

    public string Station { get; protected set; }

    protected RecipeBase (
        string id,
        string name,
        string questNodeId = null ) {
      if(string.IsNullOrEmpty(id))
        throw new ArgumentException("A recipe needs an id.", "id");

      Id = id;
      Name = string.IsNullOrEmpty(name) ? id : name;
      QuestNodeId = questNodeId;
    }

    public bool WantsLiquid ( Liquid liquid, int units ) {
      int amount;

      return LiquidNeeds.TryGetValue(liquid, out amount)
          && amount == units;
    }

    public IReadOnlyDictionary<string, int> NeedIds {
      get {
        var map = new Dictionary<string, int>();

        foreach(var kv in Needs)
          map[kv.Key.Id] = kv.Value;

        return map;
      }
    }

    public virtual string Category {
      get { return "Craft"; }
    }
  }

  /// <summary>
  /// Generic fluent recipe implementation.
  /// </summary>
  public abstract class Recipe<TRecipe> : RecipeBase
      where TRecipe : Recipe<TRecipe> {
    protected Recipe (
        string id,
        string name,
        string questNodeId = null )
        : base(id, name, questNodeId) {
    }

    protected abstract TRecipe Self { get; }

    public TRecipe Need ( Item item, int amount ) {
      if(item == null)
        throw new ArgumentNullException("item");

      if(amount <= 0)
        throw new ArgumentOutOfRangeException("amount");

      Needs[item] = amount;
      return Self;
    }

    public TRecipe Need ( string itemId, int amount ) {
      return Need(new Item(itemId), amount);
    }

    public TRecipe Give ( Item item, int amount ) {
      if(item == null)
        throw new ArgumentNullException("item");

      if(amount <= 0)
        throw new ArgumentOutOfRangeException("amount");

      Gives[item] = amount;
      return Self;
    }

    public TRecipe Give ( string itemId, int amount ) {
      return Give(new Item(itemId), amount);
    }

    public TRecipe At ( string station ) {
      Station = station;
      return Self;
    }

    public TRecipe NeedLiquid ( Liquid liquid, int units ) {
      if(units <= 0)
        throw new ArgumentOutOfRangeException("units");

      LiquidNeeds[liquid] = units;
      return Self;
    }
  }

  /// <summary>
  /// Ordinary recipe without specialized mechanics.
  /// </summary>
  public sealed class Recipe : Recipe<Recipe> {
    protected override Recipe Self {
      get { return this; }
    }

    public Recipe (
        string id,
        string name,
        string questNodeId = null )
        : base(id, name, questNodeId) {
    }
  }

  /// <summary>
  /// Central registry for all recipe types.
  /// </summary>
  public sealed class RecipeBook : IReadOnlyList<RecipeBase> {
    readonly List<RecipeBase> recipes =
        new List<RecipeBase>();

    public int Count {
      get { return recipes.Count; }
    }

    public RecipeBase this[int index] {
      get { return recipes[index]; }
    }

    public IReadOnlyList<RecipeBase> All {
      get { return recipes; }
    }

    public void Add ( RecipeBase recipe ) {
      if(recipe == null)
        throw new ArgumentNullException("recipe");

      recipes.Add(recipe);
    }

    public RecipeBase Get ( string id ) {
      for(int i = 0; i < recipes.Count; i++) {
        if(recipes[i].Id == id)
          return recipes[i];
      }

      return null;
    }

    public List<RecipeBase> ForStation ( string station ) {
      var list = new List<RecipeBase>();

      for(int i = 0; i < recipes.Count; i++) {
        if(recipes[i].Station == null ||
            recipes[i].Station == station)
          list.Add(recipes[i]);
      }

      return list;
    }

    public IEnumerator<RecipeBase> GetEnumerator () {
      return recipes.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator () {
      return GetEnumerator();
    }
  }
}



namespace CraftingSystem.Cooking.Kitchen {
}

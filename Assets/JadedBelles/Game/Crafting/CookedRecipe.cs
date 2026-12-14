using System.Collections.Generic;
using CraftingSystem.Cooking.Liquids;

namespace CraftingSystem.Cooking.Kitchen {
  public sealed class CookedRecipe : Recipe<CookedRecipe> {
    protected override CookedRecipe Self {
      get { return this; }
    }

    public float CookSeconds { get; private set; }
    public float BurnWindowSeconds { get; private set; }

    public QualityTable<int> Heal { get; private set; }

    public IReadOnlyDictionary<string, int> Ingredients {
      get { return NeedIds; }
    }

    public CookedRecipe (
        string id,
        string name,
        float cookSeconds,
        float burnWindowSeconds,
        QualityTable<int> heal,
        string questNodeId = null )
        : base(id, name, questNodeId) {
      CookSeconds = cookSeconds;
      BurnWindowSeconds = burnWindowSeconds;
      Heal = heal;

      At("stove");
    }

    public override string Category {
      get { return "Cooked"; }
    }
  }
}

using System.Reflection;
using static GameModel.JourneyToTheEndModel;

namespace GameModel {
  /// <summary>
  /// Every creature's drops in one place. One shared table per kind of creature (Roll() never changes a table, so sharing is safe).
  /// Add a line per creature as the game grows, then on the creature:  enemy.Loot = LootTables.Rabbit;
  ///
  ///   .Always(item, min, max)          drops every time, min to max of them
  ///   .Maybe(item, chance, min, max)   drops some of the time (chance 0..1), then min to max of them
  /// </summary>
  public static class LootTables {
    
    // 1 to 3 rabbit meat, every time.
    public static readonly LootTable Rabbit = new LootTable()
        .Always(Items.rabbitMeat, 1, 3)
        .Maybe(Items.rabbitfur, 1, 1);

    // 1 to 2 herbs from a harvested plant patch.
    public static readonly LootTable HerbPlant = new LootTable()
        .Always(Items.basicHerb, 1, 2);

    public static readonly LootTable PotatoPlant = new LootTable()
      .Always(Items.potato,1, 3);

    public static readonly LootTable DireWolfDrops = new LootTable()
      .Maybe(Items.direWolfPelt, 1, 2)
      .Maybe(Items.direWolfMeat, 2, 4);

    public static readonly LootTable ChickenDrops = new LootTable()
      .Always(Items.chickenMeat, 1, 3)
      .Maybe(Items.chickenFeather, 1, 1);

    public static readonly LootTable WheatDrops = new LootTable()
      .Always(Items.wheat,1,3);

    /// <summary>Finds a table by its field name ("Rabbit", "HerbPlant"), so an Inspector field can name one. Null if there is none.</summary>
    public static LootTable Find ( string name ) {
      if(string.IsNullOrEmpty(name)) return null;
      var f = typeof(LootTables).GetField(name, BindingFlags.Public | BindingFlags.Static);
      return f == null ? null : f.GetValue(null) as LootTable;
    }

    // A new creature or plant is one more block like this:
    // public static readonly LootTable Boar = new LootTable()
    //     .Always(Items.boarMeat, 1, 2)
    //     .Maybe(Items.boarTusk, 0.15f);
  }
}
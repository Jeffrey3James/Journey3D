using static GameModel.JourneyToTheEndModel;

namespace GameModel {
  /// <summary>
  /// Every creature's drops in one place. One shared table per kind of creature (Roll() never changes a table, so sharing is safe).
  /// Add a line per creature as the game grows, then on the creature:  enemy.Loot = LootTables.Rabbit;
  ///
  ///   .Always(item, min, max)          drops every time, min to max of them
  ///   .Maybe(item, chance, min, max)   drops some of the time (chance 0..1), then min to max of them
  /// </summary>
  [LootTables]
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

    // A new creature or plant is one more block like this:
    // public static readonly LootTable Boar = new LootTable()
    //     .Always(Items.boarMeat, 1, 2)
    //     .Maybe(Items.boarTusk, 0.15f);
  }
}
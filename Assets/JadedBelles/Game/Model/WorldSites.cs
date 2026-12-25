namespace GameModel {
  /// <summary>
  /// Where the towns, dens and roads are on the open world map. Plain data, no Unity.
  /// Points are pixels on OpenWorld_map.png (1024 x 1024, origin top-left). The editor builder turns them into world space.
  /// To move a town or bend a road, edit it here and run Tools > Journey3D > Build Roads And Triggers.
  /// </summary>
  public static class WorldSites {
    public const float MapPixels = 1024f;

    public enum SiteKind { City, Den }

    public sealed class Site {
      public readonly string Id;     // the quest Reach key its trigger raises
      public readonly string Name;
      public readonly SiteKind Kind;
      public readonly float X, Y;
      public Site(string id, string name, SiteKind kind, float x, float y) { Id = id; Name = name; Kind = kind; X = x; Y = y; }
    }

    static Site City(string id, string name, float x, float y) { return new Site(id, name, SiteKind.City, x, y); }
    static Site Den(int n, float x, float y) { return new Site("den_a" + n.ToString("00"), "Den A-" + n.ToString("00"), SiteKind.Den, x, y); }

    public static readonly Site[] All = {
      City("ravnholm_castle", "Ravnholm Castle", 345, 142),
      City("skojoldborg_hall", "Skojoldborg Hall", 939, 673),
      // Ids the quests already listen for are reused, so these triggers can complete those steps.
      City(SkojoldborgModel.Location.StormfangCity.Value, "Stormfang", 789, 792),
      City(WinthorpeModel.Location.WinthorpeGate.Value, "Winthorpe Valley", 528, 774),
      City(BouncingBobbiModel.Location.HrafsnbyVillage.Value, "Hrafnsby", 336, 727),
      City("ironfjord", "Ironfjord", 347, 602),
      City("wolfmoor", "Wolfmoor", 145, 489),
      City("thornwatch", "Thornwatch", 567, 398),
      City("ironroth", "Ironroth", 633, 901),
      City("ice_outpost", "Ice Outpost", 582, 231),

      // The orange triangles, A-01 to A-24.
      Den(1, 917, 877), Den(2, 852, 514), Den(3, 898, 1008), Den(4, 778, 934), Den(5, 646, 386), Den(6, 584, 462),
      Den(7, 559, 555), Den(8, 467, 344), Den(9, 485, 523), Den(10, 505, 609), Den(11, 468, 936), Den(12, 313, 418),
      Den(13, 408, 516), Den(14, 349, 542), Den(15, 404, 558), Den(16, 327, 852), Den(17, 186, 65), Den(18, 295, 267),
      Den(19, 281, 304), Den(20, 267, 352), Den(21, 281, 389), Den(22, 143, 246), Den(23, 42, 128), Den(24, 16, 326),
    };

    /// <summary>Road centre lines as x,y pairs. The first three are traced from the roads already on the map.</summary>
    public static readonly float[][] Roads = {
      new float[] { 345,142, 300,161, 240,173, 180,164, 120,130, 60,73 },                       // Ravnholm - Fjordgate
      new float[] { 10,225, 80,229, 145,247, 215,281, 280,330, 340,386, 400,450, 470,525, 540,590, 600,636, 660,653, 740,663, 820,667, 939,672 }, // west gate - Skojoldborg
      new float[] { 345,142, 355,220, 380,310, 420,402, 470,482, 525,556, 560,601, 620,665, 690,731, 789,798, 850,845, 917,877 }, // Ravnholm - Stormfang
      new float[] { 420,402, 495,428, 567,398 },                                                // Thornwatch
      new float[] { 470,525, 415,575, 347,602 },                                                // Ironfjord
      new float[] { 347,602, 358,668, 336,727 },                                                // Hrafnsby
      new float[] { 347,602, 265,552, 200,508, 145,489 },                                       // Wolfmoor
      new float[] { 600,636, 556,700, 528,774 },                                                // Winthorpe Valley
      new float[] { 690,731, 648,812, 633,901 },                                                // Ironroth
      new float[] { 420,402, 440,335, 515,280, 582,231 },                                       // Ice Outpost (causeway over the inlet)
    };
  }
}

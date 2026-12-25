using System;
using System.Collections.Generic;
using System.Reflection;

namespace GameModel {
  /// <summary>Put this on a static class of Items to have every GameEngine put them in its item database.</summary>
  [AttributeUsage(AttributeTargets.Class)]
  public sealed class BagItemsAttribute : Attribute { }

  /// <summary>Put this on a static class of LootTable fields so a scene can name one of them.</summary>
  [AttributeUsage(AttributeTargets.Class)]
  public sealed class LootTablesAttribute : Attribute { }

  /// <summary>Finds the game's content classes, so the engine never has to name them.</summary>
  public static class ContentTables {
    /// <summary>Every class in any loaded assembly that carries the attribute, sorted by full name.</summary>
    public static List<Type> Marked<T>() where T : Attribute {
      var found = new List<Type>();
      foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
        if (assembly.IsDynamic) continue;
        Type[] types;
        try { types = assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { types = ex.Types; }
        catch (Exception) { continue; }
        foreach (var type in types)
          if (type != null && type.IsDefined(typeof(T), false)) found.Add(type);
      }
      found.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
      return found;
    }

    /// <summary>The loot table with this field name ("Rabbit", "HerbPlant") in any [LootTables] class. Null if there is none.</summary>
    public static LootTable FindLootTable(string name) {
      if (string.IsNullOrEmpty(name)) return null;
      foreach (var holder in Marked<LootTablesAttribute>()) {
        var field = holder.GetField(name, BindingFlags.Public | BindingFlags.Static);
        if (field != null) return field.GetValue(null) as LootTable;
      }
      return null;
    }
  }
}

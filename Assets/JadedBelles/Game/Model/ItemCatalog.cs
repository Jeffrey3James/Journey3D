using System;
using System.Collections.Generic;
using System.Reflection;

namespace GameModel
{
    /// <summary>Lists the Items declared as static readonly fields of a class, e.g. ItemCatalog.In(typeof(JourneyToTheEndModel.Items)).</summary>
    public static class ItemCatalog
    {
        public static List<Item> In(Type holder)
        {
            var found = new List<Item>();
            var fields = holder.GetFields(BindingFlags.Public | BindingFlags.Static);
            for (int i = 0; i < fields.Length; i++)
                if (fields[i].FieldType == typeof(Item)) found.Add((Item)fields[i].GetValue(null));
            return found;
        }
    }
}

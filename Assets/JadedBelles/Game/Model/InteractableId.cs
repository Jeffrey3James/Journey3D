using System;
using System.Collections.Generic;
using System.Reflection;

namespace GameModel
{
    /// <summary>
    /// Names something in the world the player can walk up to (an NPC, a gate, a plant). Declare each one once
    /// (static readonly, inside a class marked [InteractableIds]) and pass the value around, so quests and
    /// conversations stop retyping "abraham". The scene still holds the id as text in the Inspector, because the
    /// scene creates the object; InteractableAuthoring checks that text against the declared ids when the scene starts.
    /// </summary>
    public readonly struct InteractableId : IEquatable<InteractableId>
    {
        public readonly string Value;

        public InteractableId(string value)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException("An interactable needs an id.", "value");
            Value = value;
        }

        public bool IsValid { get { return !string.IsNullOrEmpty(Value); } }

        /// <summary>The same name as an item, for a pickup in the scene that you refer to by its item (no second declaration).</summary>
        public static InteractableId Of(Item item)
        {
            if (item == null) throw new ArgumentNullException("item");
            return new InteractableId(item.Id);
        }

        public bool Equals(InteractableId other) { return string.Equals(Value, other.Value); }

        public override bool Equals(object obj) { return obj is InteractableId && Equals((InteractableId)obj); }

        public override int GetHashCode() { return Value == null ? 0 : Value.GetHashCode(); }

        public override string ToString() { return Value ?? string.Empty; }

        public static bool operator ==(InteractableId a, InteractableId b) { return a.Equals(b); }

        public static bool operator !=(InteractableId a, InteractableId b) { return !a.Equals(b); }
    }

    /// <summary>Put this on a static class that declares InteractableIds (or Items, like JourneyToTheEndModel.Items) so the engine can list them all.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class InteractableIdsAttribute : Attribute { }

    /// <summary>Every InteractableId declared in a class marked [InteractableIds], found once by reflection.</summary>
    public static class InteractableIds
    {
        static List<InteractableId> all;
        static Dictionary<string, Item> items;
        static Dictionary<string, Liquid> liquids;

        public static IList<InteractableId> All
        {
            get
            {
                if (all == null) all = Scan();
                return all;
            }
        }

        /// <summary>The Item declared (in a class marked [InteractableIds]) with this id, or null. Lets a scene pickup name its item by id alone.</summary>
        public static Item FindItem(string id)
        {
            if (all == null) all = Scan();
            Item item;
            return id != null && items.TryGetValue(id, out item) ? item : null;
        }

        /// <summary>The Liquid declared (in a class marked [InteractableIds], e.g. Liquid itself or JourneyLiquids) with this id, or null.</summary>
        public static Liquid FindLiquid(string id)
        {
            if (all == null) all = Scan();
            Liquid liquid;
            return id != null && liquids.TryGetValue(id, out liquid) ? liquid : null;
        }

        public static bool IsDeclared(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Value == id) return true;
            return false;
        }

        static List<InteractableId> Scan()
        {
            var found = new List<InteractableId>();
            items = new Dictionary<string, Item>();
            liquids = new Dictionary<string, Liquid>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic) continue;
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch (Exception) { continue; }

                for (int t = 0; t < types.Length; t++)
                {
                    var type = types[t];
                    if (type == null || !type.IsDefined(typeof(InteractableIdsAttribute), false)) continue;
                    var fields = type.GetFields(BindingFlags.Public | BindingFlags.Static);
                    for (int f = 0; f < fields.Length; f++)
                    {
                        var fieldType = fields[f].FieldType;
                        if (fieldType == typeof(InteractableId)) found.Add((InteractableId)fields[f].GetValue(null));
                        else if (fieldType == typeof(Item))
                        {
                            var item = (Item)fields[f].GetValue(null);
                            found.Add(InteractableId.Of(item));   // items count too, so Items needs no copy
                            items[item.Id] = item;
                        }
                        else if (fieldType == typeof(Liquid))
                        {
                            var liquid = (Liquid)fields[f].GetValue(null);
                            liquids[liquid.Id] = liquid;   // liquids are found by id only: they are not interactables themselves
                        }
                    }
                }
            }
            return found;
        }
    }
}

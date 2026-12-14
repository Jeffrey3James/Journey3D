using System.Collections.Generic;

namespace Maps
{
    /// <summary>How a marker is drawn when there is no icon art for its type.</summary>
    public enum MarkerShape { Dot, Square, Diamond, Arrow }

    /// <summary>
    /// What KIND of thing a marker is (the player, a quest goal, an NPC...). A typed object, compared by reference:
    /// MarkerType.Quest, never "quest". Make your own once and keep it in a static field:
    ///   public static readonly MarkerType Herb = MarkerType.Define("Herb", new MapColor(0.3f, 0.9f, 0.4f), MarkerShape.Diamond);
    /// The built-ins have fixed ids 1-8 (the Unity BuiltInMarker enum mirrors them); your own start at 100.
    /// </summary>
    public sealed class MarkerType
    {
        static readonly Dictionary<int, MarkerType> byId = new Dictionary<int, MarkerType>();
        static int nextCustomId = 100;

        public readonly int Id;
        /// <summary>For tooltips and legends only. Never used to look anything up.</summary>
        public readonly string Label;
        public MapColor Color;
        public MarkerShape Shape;
        /// <summary>Higher draws on top.</summary>
        public int Order;
        /// <summary>Off-screen markers of this type stick to the rim of the map (quest goals) instead of disappearing.</summary>
        public bool PinToEdge;
        /// <summary>The icon turns to match the marker's heading (the player, an enemy).</summary>
        public bool ShowsHeading;
        /// <summary>Hidden until the player has explored the spot it stands on (needs fog on the area).</summary>
        public bool HiddenInFog;
        public bool ShowOnMinimap = true;
        public bool ShowOnFullMap = true;

        MarkerType(int id, string label, MapColor color, MarkerShape shape, int order)
        {
            Id = id; Label = label; Color = color; Shape = shape; Order = order;
            byId[id] = this;
        }

        public static MarkerType Define(string label, MapColor color, MarkerShape shape = MarkerShape.Dot, int order = 10)
        {
            return new MarkerType(nextCustomId++, label, color, shape, order);
        }

        /// <summary>The type with this id, or null. Used by the Unity layer to turn an Inspector dropdown into a type.</summary>
        public static MarkerType Get(int id)
        {
            MarkerType t;
            return byId.TryGetValue(id, out t) ? t : null;
        }

        public static readonly MarkerType Player = new MarkerType(1, "You", new MapColor(1f, 1f, 1f), MarkerShape.Arrow, 100) { ShowsHeading = true };
        public static readonly MarkerType Quest = new MarkerType(2, "Quest", new MapColor(1f, 0.85f, 0.2f), MarkerShape.Diamond, 90) { PinToEdge = true };
        public static readonly MarkerType Npc = new MarkerType(3, "Person", new MapColor(0.45f, 0.8f, 1f), MarkerShape.Dot, 50);
        public static readonly MarkerType Shop = new MarkerType(4, "Shop", new MapColor(0.95f, 0.65f, 0.2f), MarkerShape.Square, 50);
        public static readonly MarkerType Gate = new MarkerType(5, "Exit", new MapColor(0.8f, 0.5f, 1f), MarkerShape.Square, 60);
        public static readonly MarkerType Enemy = new MarkerType(6, "Enemy", new MapColor(1f, 0.3f, 0.3f), MarkerShape.Dot, 40) { HiddenInFog = true };
        public static readonly MarkerType Item = new MarkerType(7, "Item", new MapColor(0.5f, 1f, 0.5f), MarkerShape.Diamond, 30) { HiddenInFog = true };
        public static readonly MarkerType Landmark = new MarkerType(8, "Landmark", new MapColor(0.85f, 0.85f, 0.85f), MarkerShape.Square, 20);

        public override string ToString() { return Label; }
    }

    /// <summary>
    /// Anything that can appear on the map. Implement this on your own class (an NPC, an enemy, a pickup) and
    /// registry.Add(it): the map reads Position and Heading live, so it moves with the thing.
    /// </summary>
    public interface IMapMarker
    {
        /// <summary>Which area it is in. MapAreaId.None = shown in every area.</summary>
        MapAreaId Area { get; }
        MapVec Position { get; }
        /// <summary>Degrees clockwise from north. Only used when the type ShowsHeading.</summary>
        float Heading { get; }
        MarkerType Type { get; }
        bool IsVisible { get; }
    }

    /// <summary>A plain marker you move yourself. Use it for fixed things (a shop, a signpost) or when you have no class of your own.</summary>
    public sealed class MapMarker : IMapMarker
    {
        public MapAreaId Area { get; set; }
        public MapVec Position { get; set; }
        public float Heading { get; set; }
        public MarkerType Type { get; set; }
        public bool IsVisible { get; set; }

        public MapMarker(MarkerType type, MapAreaId area, MapVec position)
        {
            Type = type; Area = area; Position = position; IsVisible = true;
        }
    }

    /// <summary>The thing the map is centred on: normally the player (or the camera, for a camera-relative minimap).</summary>
    public interface IMapViewer
    {
        MapAreaId Area { get; }
        MapVec Position { get; }
        /// <summary>Degrees clockwise from north that "up" should point on a rotating minimap.</summary>
        float Heading { get; }
    }
}

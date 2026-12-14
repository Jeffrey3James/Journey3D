namespace Interactions
{
    /// <summary>
    /// What sort of thing an Interactable is: an NPC, a gate, a plant. View layers key off it (sprites, colours,
    /// prompts); the engine itself never branches on it. Implementations live in this assembly.
    /// </summary>
    public interface IInteractable
    {
        string GetId();
        int GetX();
        int GetY();
    }

    /// <summary>
    /// Shared plumbing. Two kinds are the same kind when they are the same type, so new Npc() made in two
    /// places is still "an NPC". Use  it.Kind is Npc  to test.
    /// </summary>
    public abstract class InteractableBase : IInteractable
    {
      readonly string Id;
      public readonly int LocationX;
      public readonly int LocationY;

      protected InteractableBase(string id, int locationX, int locationY) { 
          this.Id = id;
          LocationX = locationX;
          LocationY = locationY;
    }

        public string GetId() { return Id; }
        public int GetX() { return LocationX; }
        public int GetY() { return LocationY; }

        public override string ToString() { return Id; }

        public override bool Equals(object obj) { return obj != null && obj.GetType() == GetType(); }

        public override int GetHashCode() { return GetType().GetHashCode(); }
    }

    public sealed class Npc : InteractableBase { 
    public Npc(int x, int y) : base("npc", x,y) { } }
    
    public sealed class ItemInteractable : InteractableBase {
    public ItemInteractable(int x, int y) : base("item", x,y) { } }

    /// <summary>A way through: Gate, Door, Window. They look different, but they all run the same rules (see Opening).</summary>
    public abstract class OpeningKind : InteractableBase
    {
        protected OpeningKind(string id, int x, int y) : base(id, x, y) { }
    }

    public sealed class Gate : OpeningKind { 
    public Gate(int x, int y) : base("gate", x, y) { } }

    public sealed class Door : OpeningKind 
    { public Door( int x, int y ) : base("door", x, y) { } }

    public sealed class Window : OpeningKind
    { public Window( int x, int y ) : base("window", x, y) { } }

    /// <summary>
    /// Anything that holds a liquid the player can draw from: a well, a wash basin, a cow (milk), a stream.
    /// What it holds and how much is a LiquidSupply registered under the same id (see InteractionAction.Draw).
    /// </summary>
    public sealed class LiquidReservoir : InteractableBase 
    { public LiquidReservoir( int x, int y ) : base("liquid_reservoir", x, y) { } }

    public sealed class Stove : InteractableBase 
    { public Stove( int x, int y ) : base("stove", x, y) { } }

    public sealed class Plant : InteractableBase 
    { public Plant( int x, int y ) : base("plant", x, y) { } }

    public sealed class Shop : InteractableBase 
    { public Shop( int x, int y ) : base("shop", x, y) { } }

}

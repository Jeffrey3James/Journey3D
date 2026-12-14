namespace GameModel
{
    /// <summary>
    /// A named yes/no fact about the world ("met_abraham"). Declare each flag once (static readonly) and pass the
    /// value around, so a typo is a compile error instead of a flag that never turns on.
    /// Two flags with the same name are the same flag.
    /// </summary>
    public sealed class Flag
    {
        public readonly string Name;

        public Flag(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new System.ArgumentException("A flag needs a name.");
            Name = name;
        }

        public override string ToString() { return Name; }

        public override bool Equals(object obj)
        {
            var other = obj as Flag;
            return other != null && other.Name == Name;
        }

        public override int GetHashCode() { return Name.GetHashCode(); }
    }
}

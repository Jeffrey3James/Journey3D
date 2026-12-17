using System;

namespace GameModel
{
    /// <summary>
    /// Names a quest step (a leaf or a group in the quest tree). Declare each one once (static readonly, for Journey in
    /// JourneyToTheEndModel.Steps) and pass the value both to the quest definition and to everything that refers to the step
    /// (conversation conditions, interruptions, cutscene triggers), so a typo is a compile error instead of a step that never matches.
    ///
    /// The text inside is what a save stores for the step, so never change it once players have saves.
    /// There is deliberately no conversion from a plain string: use new QuestId("...") once, in the declaration.
    /// The Inspector still holds ids as text where the scene needs it; ContentValidator checks that text against the quest tree.
    /// </summary>
    public readonly struct QuestId : IEquatable<QuestId>
    {
        public readonly string Value;

        public QuestId(string value)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException("A quest step needs an id.", "value");
            Value = value;
        }

        public bool IsValid { get { return !string.IsNullOrEmpty(Value); } }

        public bool Equals(QuestId other) { return string.Equals(Value, other.Value); }

        public override bool Equals(object obj) { return obj is QuestId && Equals((QuestId)obj); }

        public override int GetHashCode() { return Value == null ? 0 : Value.GetHashCode(); }

        public override string ToString() { return Value ?? string.Empty; }

        public static bool operator ==(QuestId a, QuestId b) { return a.Equals(b); }

        public static bool operator !=(QuestId a, QuestId b) { return !a.Equals(b); }
    }
}

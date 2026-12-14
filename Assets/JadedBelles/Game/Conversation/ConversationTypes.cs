using System;

namespace Conversations
{
    /// <summary>
    /// Names a conversation. Declare each one once (static readonly) and pass the value around instead of
    /// retyping a string. The only place a raw string is still needed is the Inspector (TalkAuthoring.conversation);
    /// TalkAuthoring checks it against the registered conversations when the scene starts.
    /// </summary>
    public readonly struct ConversationId : IEquatable<ConversationId>
    {
        public readonly string Value;

        public ConversationId(string value)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException("A conversation needs an id.", "value");
            Value = value;
        }

        public bool IsValid { get { return !string.IsNullOrEmpty(Value); } }

        public bool Equals(ConversationId other) { return string.Equals(Value, other.Value); }

        public override bool Equals(object obj) { return obj is ConversationId && Equals((ConversationId)obj); }

        public override int GetHashCode() { return Value == null ? 0 : Value.GetHashCode(); }

        public override string ToString() { return Value ?? string.Empty; }

        public static bool operator ==(ConversationId a, ConversationId b) { return a.Equals(b); }

        public static bool operator !=(ConversationId a, ConversationId b) { return !a.Equals(b); }
    }

    /// <summary>
    /// Who is talking. Declare each speaker once (static readonly) and pass the value to every line, so a name can't
    /// drift between lines ("Stro" in Abraham's mouth) and the UI has one place to look up a portrait or color later.
    /// </summary>
    public sealed class Speaker
    {
        /// <summary>No name shown: scene-setting text.</summary>
        public static readonly Speaker Narrator = new Speaker();

        public readonly string Name;

        Speaker() { Name = string.Empty; }

        public Speaker(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("A speaker needs a name. Use Speaker.Narrator for no name.", "name");
            Name = name;
        }

        public override string ToString() { return Name; }
    }
}

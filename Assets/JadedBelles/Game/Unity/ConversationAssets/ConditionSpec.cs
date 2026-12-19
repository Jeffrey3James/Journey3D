using System;
using System.Collections.Generic;
using Conversations;
using GameModel;
using UnityEngine;

namespace GameUnity
{
    public enum ConditionKind { HasFlag, HasItem, QuestActive, QuestDone }

    public enum CombineMode { All, Any }

    /// <summary>One yes/no check, authored in the Inspector. Becomes a pure C# Condition in Build().</summary>
    [Serializable]
    public sealed class ConditionTerm
    {
        public ConditionKind kind;

        [Tooltip("Flag name, item id or quest step id, depending on Kind. Same text the code declares (e.g. \"abraham_thanked\").")]
        public string key;

        [Min(1)] public int amount = 1;   // HasItem only

        [Tooltip("Flip the answer: the term holds when the check is false.")]
        public bool negate;

        public Condition Build()
        {
            Condition c;
            switch (kind)
            {
                case ConditionKind.HasFlag: c = Condition.HasFlag(new Flag(key)); break;
                case ConditionKind.HasItem: c = Condition.HasItem(new Item(key), amount); break;
                case ConditionKind.QuestActive: c = Condition.QuestActive(key); break;
                case ConditionKind.QuestDone: c = Condition.QuestDone(key); break;
                default: throw new InvalidOperationException("Unknown condition kind " + kind + ".");
            }
            return negate ? c.Not() : c;
        }
    }

    /// <summary>
    /// A list of terms joined with All (and) or Any (or). An empty list means "no condition".
    /// Kept flat on purpose: Unity can't serialize a condition that contains conditions.
    /// </summary>
    [Serializable]
    public sealed class ConditionSpec
    {
        public CombineMode combine = CombineMode.All;
        public List<ConditionTerm> terms = new List<ConditionTerm>();

        public bool IsEmpty { get { return terms == null || terms.Count == 0; } }

        /// <summary>Null when the list is empty.</summary>
        public Condition Build()
        {
            if (IsEmpty) return null;
            var built = new Condition[terms.Count];
            for (int i = 0; i < built.Length; i++) built[i] = terms[i].Build();
            if (built.Length == 1) return built[0];
            return combine == CombineMode.All ? Condition.All(built) : Condition.Any(built);
        }
    }
}

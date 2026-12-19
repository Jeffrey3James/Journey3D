using System;
using Conversations;
using GameModel;
using UnityEngine;

namespace GameUnity
{
    public enum EffectKind { SetFlag, ClearFlag, Give, Take, CompleteQuest, RaiseEvent, PlayCutscene }

    /// <summary>One thing a conversation makes happen, authored in the Inspector. Becomes a pure C# Effect in Build().</summary>
    [Serializable]
    public sealed class EffectSpec
    {
        public EffectKind kind;

        [Tooltip("Flag name, item id, quest step id, event key or cutscene id, depending on Kind.")]
        public string key;

        [Tooltip("RaiseEvent only: the event type, e.g. Talk (see ConditionTypes).")]
        public string eventType = ConditionTypes.Talk;

        [Min(1)] public int amount = 1;   // Give, Take, RaiseEvent

        public Effect Build()
        {
            switch (kind)
            {
                case EffectKind.SetFlag: return Effect.SetFlag(new Flag(key));
                case EffectKind.ClearFlag: return Effect.ClearFlag(new Flag(key));
                case EffectKind.Give: return Effect.Give(new Item(key), amount);
                case EffectKind.Take: return Effect.Take(new Item(key), amount);
                case EffectKind.CompleteQuest: return Effect.CompleteQuest(key);
                case EffectKind.RaiseEvent: return Effect.Raise(eventType, key, amount);
                case EffectKind.PlayCutscene: return Effect.PlayCutscene(key);
                default: throw new InvalidOperationException("Unknown effect kind " + kind + ".");
            }
        }

        public static Effect[] BuildAll(System.Collections.Generic.List<EffectSpec> specs)
        {
            if (specs == null) return new Effect[0];
            var built = new Effect[specs.Count];
            for (int i = 0; i < built.Length; i++) built[i] = specs[i].Build();
            return built;
        }
    }
}

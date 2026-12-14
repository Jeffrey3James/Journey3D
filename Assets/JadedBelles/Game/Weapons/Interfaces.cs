using System.Collections.Generic;
using Game.Core;

namespace Game.Weapons
{
    /// <summary>Anything that swings a weapon (player, enemy, NPC). Implement on your character class.</summary>
    public interface IWielder : IStatProvider
    {
        int EntityId { get; }
        int Team { get; }
        int Level { get; }
        Vec2 Position { get; }
        Vec2 Facing { get; }
    }

    /// <summary>Anything a weapon can hit. If it also implements IStatProvider, Defense/Block apply.</summary>
    public interface IDamageable
    {
        int EntityId { get; }
        int Team { get; }
        Vec2 Position { get; }
        float Radius { get; }
        bool IsAlive { get; }
        void ApplyDamage(DamageResult result);
    }

    /// <summary>Host supplies this: return every IDamageable within the circle (physics query or spatial grid).</summary>
    public interface ITargetQuery
    {
        void QueryCircle(Vec2 center, float radius, List<IDamageable> results);
    }

    // ---- Optional capabilities (checked with "as", implement only what you need) ----
    public interface IKnockbackable { void ApplyKnockback(Vec2 impulse); }
    public interface IManaPool { bool TrySpendMana(float amount); }
    public interface IStatusReceiver { void ApplyStatus(int statusId, float duration, int sourceEntityId); }

    /// <summary>Bridge to the ability system: lets a weapon proc fire an ability by id.</summary>
    public interface IAbilityTrigger
    {
        void TriggerAbility(int abilityId, IWielder caster, IDamageable target);
    }
}

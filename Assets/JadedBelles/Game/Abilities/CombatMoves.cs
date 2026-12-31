using System;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>The host moves the caster; the ability system only says which way, how fast and how long.</summary>
    public interface ICasterMover { void Dash(Vec2 direction, float speed, float duration); }

    public sealed class DashEffect : IAbilityEffect
    {
        public readonly float Speed, Duration;
        public DashEffect(float speed, float duration) { Speed = speed; Duration = duration; }
        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Mover != null) ctx.Services.Mover.Dash(ctx.Aim, Speed, Duration);
        }
    }

    /// <summary>Heals the caster for a share of max health.</summary>
    public sealed class HealPercentEffect : IAbilityEffect
    {
        public readonly float Fraction;
        public HealPercentEffect(float fraction) { Fraction = fraction; }
        public void Apply(AbilityContext ctx)
        {
            var self = ctx.Caster as IHealthPool;
            if (self != null) self.Heal(self.MaxHealth * Fraction);
        }
    }

    /// <summary>Something holding a shield that can be shattered.</summary>
    public interface IGuarded { void BreakGuard(); }

    public sealed class BreakGuardEffect : IAbilityEffect
    {
        public void Apply(AbilityContext ctx)
        {
            foreach (var target in ctx.Targets)
                if (target is IGuarded) ((IGuarded)target).BreakGuard();
        }
    }

    /// <summary>With nothing to pull, the line catches the world and pulls you instead.</summary>
    public sealed class GrappleEffect : IAbilityEffect
    {
        public readonly float Speed, Duration;
        public GrappleEffect(float speed, float duration) { Speed = speed; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Targets.Count == 0) new DashEffect(Speed, Duration).Apply(ctx);
        }
    }

    /// <summary>Answering Block: a short window in which the next hit is stopped and part of it goes back.</summary>
    public sealed class PerfectGuard
    {
        public float ReturnFraction = 0.15f;
        private float _remaining;

        public bool Active { get { return _remaining > 0f; } }
        public void Arm(float window, float returnFraction = 0.15f) { _remaining = window; ReturnFraction = returnFraction; }
        public void Tick(float dt) { if (_remaining > 0f) _remaining -= dt; }

        /// <summary>True = the hit was blocked and must not be applied.</summary>
        public bool TryBlock(DamageResult hit)
        {
            if (!Active) return false;
            _remaining = 0f;   // one hit per block
            var attacker = hit.Attacker as IDamageable;
            if (attacker != null && attacker.IsAlive)
                attacker.ApplyDamage(new DamageResult { Target = attacker, Amount = hit.Amount * ReturnFraction, Type = hit.Type });
            return true;
        }
    }

    public sealed class GuardEffect : IAbilityEffect
    {
        public readonly float Window, Return;
        public GuardEffect(float window, float returnFraction = 0.15f) { Window = window; Return = returnFraction; }
        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Guard != null) ctx.Services.Guard.Arm(Window, Return);
        }
    }
}

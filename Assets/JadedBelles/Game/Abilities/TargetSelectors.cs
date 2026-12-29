using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    public enum TargetTeam { Enemies, Allies, Any }

    /// <summary>
    /// Decides who an ability hits. Subclass it for a new shape (a line, a ring, "the lowest-health ally"...).
    /// The caster is never picked by the area selectors; use SelfSelector for that.
    /// </summary>
    public abstract class TargetSelector
    {
        public TargetTeam Team = TargetTeam.Enemies;

        /// <summary>Skip targets the caster cannot see (a wall between). Needs AbilityServices.LineOfSight; without one it has no effect.</summary>
        public bool RequireLineOfSight;

        public abstract void Select(AbilityContext ctx, List<IDamageable> results);

        /// <summary>Asks the world for everyone near the caster, then keeps only the ones this selector accepts.</summary>
        protected void Gather(AbilityContext ctx, float reach, List<IDamageable> into)
        {
            into.Clear();
            reach *= ctx.RangeScale;
            var query = ctx.Services.Query;
            if (query == null) return;
            ctx.Scratch.Clear();
            query.QueryCircle(ctx.Caster.Position, reach + ctx.Services.QueryPadding, ctx.Scratch);
            for (int i = 0; i < ctx.Scratch.Count; i++)
                if (Accept(ctx, ctx.Scratch[i], reach)) into.Add(ctx.Scratch[i]);
            ctx.Scratch.Clear();
        }

        protected bool Accept(AbilityContext ctx, IDamageable t, float reach)
        {
            if (t == null || !t.IsAlive) return false;
            if (t.EntityId == ctx.Caster.EntityId) return false;

            bool sameTeam = t.Team == ctx.Caster.Team;
            if (Team == TargetTeam.Enemies && sameTeam) return false;
            if (Team == TargetTeam.Allies && !sameTeam) return false;

            // The edge of the target counts, so a big target whose centre is just out of reach is still hit.
            if (Vec2.Distance(ctx.Caster.Position, t.Position) - t.Radius > reach) return false;

            if (RequireLineOfSight && ctx.Services.LineOfSight != null
                && !ctx.Services.LineOfSight.HasLine(ctx.Caster.Position, t.Position)) return false;
            return true;
        }
    }

    /// <summary>The caster only. Targets stay empty when the caster is not an IDamageable (self effects still work: see InflictStatus.OnSelf).</summary>
    public sealed class SelfSelector : TargetSelector
    {
        public override void Select(AbilityContext ctx, List<IDamageable> results)
        {
            results.Clear();
            var self = ctx.Caster as IDamageable;
            if (self != null) results.Add(self);
        }
    }

    /// <summary>Everyone within Radius of the caster.</summary>
    public sealed class RadiusSelector : TargetSelector
    {
        public float Radius = 3f;
        public RadiusSelector() { }
        public RadiusSelector(float radius, TargetTeam team = TargetTeam.Enemies, bool lineOfSight = false)
        {
            Radius = radius; Team = team; RequireLineOfSight = lineOfSight;
        }
        public override void Select(AbilityContext ctx, List<IDamageable> results) { Gather(ctx, Radius, results); }
    }

    /// <summary>Everyone within Range in a wedge of ArcDegrees centred on the aim direction.</summary>
    public sealed class ConeSelector : TargetSelector
    {
        public float Range = 3f;
        public float ArcDegrees = 90f;
        /// <summary>0 = everyone in the wedge. Otherwise only the closest this many.</summary>
        public int MaxTargets;

        public override void Select(AbilityContext ctx, List<IDamageable> results)
        {
            Gather(ctx, Range, results);
            var aim = ctx.Aim.Normalized;
            if (aim.SqrLength < 0.0001f) return;
            float minDot = (float)Math.Cos(ArcDegrees * ctx.ArcScale * 0.5f * Math.PI / 180.0);
            for (int i = results.Count - 1; i >= 0; i--)
            {
                var to = (results[i].Position - ctx.Caster.Position).Normalized;
                if (to.SqrLength > 0.0001f && Vec2.Dot(aim, to) < minDot) results.RemoveAt(i);
            }
            if (MaxTargets <= 0 || results.Count <= MaxTargets) return;
            var from = ctx.Caster.Position;
            results.Sort((a, b) => Vec2.Distance(from, a.Position).CompareTo(Vec2.Distance(from, b.Position)));
            results.RemoveRange(MaxTargets, results.Count - MaxTargets);
        }
    }

    /// <summary>The single closest target within Range.</summary>
    public sealed class NearestSelector : TargetSelector
    {
        public float Range = 10f;

        public override void Select(AbilityContext ctx, List<IDamageable> results)
        {
            Gather(ctx, Range, results);
            if (results.Count <= 1) return;

            // Double Bind: a tether catches the next closest one too.
            int extra = ctx.Def != null && ctx.Def.Branch == Game.Progression.AuraBranch.Dawnbind && Team == TargetTeam.Enemies
                ? (int)ctx.Caster.GetStat(StatId.ExtraBind) : 0;
            if (extra > 0)
            {
                var from = ctx.Caster.Position;
                results.Sort((a, b) => Vec2.Distance(from, a.Position).CompareTo(Vec2.Distance(from, b.Position)));
                if (results.Count > 1 + extra) results.RemoveRange(1 + extra, results.Count - 1 - extra);
                return;
            }
            IDamageable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < results.Count; i++)
            {
                float d = Vec2.Distance(ctx.Caster.Position, results[i].Position);
                if (d < bestDist) { bestDist = d; best = results[i]; }
            }
            results.Clear();
            results.Add(best);
        }
    }
}

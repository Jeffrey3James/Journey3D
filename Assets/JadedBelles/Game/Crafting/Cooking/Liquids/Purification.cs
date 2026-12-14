using System;
using System.Collections.Generic;

namespace CraftingSystem.Cooking.Liquids
{
    /// <summary>Instant ways to clean water: a solution, magic, anything you add later.</summary>
    public interface IPurifier
    {
        WaterQuality Apply(WaterQuality current);
    }

    /// <summary>Raises quality by a number of tiers (default 1).</summary>
    public sealed class SolutionPurifier : IPurifier
    {
        readonly int _tiers;

        public SolutionPurifier(int tiers = 1)
        {
            _tiers = tiers < 1 ? 1 : tiers;
        }

        public WaterQuality Apply(WaterQuality current)
        {
            int next = Math.Min((int)WaterQuality.Clean, (int)current + _tiers);
            return (WaterQuality)next;
        }
    }

    /// <summary>Jumps straight to a target quality (default Clean). Never lowers quality.</summary>
    public sealed class MagicPurifier : IPurifier
    {
        readonly WaterQuality _target;

        public MagicPurifier(WaterQuality target = WaterQuality.Clean)
        {
            _target = target;
        }

        public WaterQuality Apply(WaterQuality current)
        {
            return current > _target ? current : _target;
        }
    }

    public struct BoilStep
    {
        public readonly float Seconds;           // elapsed heated time at which...
        public readonly WaterQuality Reaches;    // ...water reaches this quality

        public BoilStep(float seconds, WaterQuality reaches)
        {
            Seconds = seconds;
            Reaches = reaches;
        }
    }

    /// <summary>
    /// Boiling is data, not code: tune the timeline here. Times are measured from when the stove
    /// started heating the water. Quality only ever rises (max of current and scheduled).
    /// </summary>
    public sealed class BoilSchedule
    {
        readonly BoilStep[] _steps;

        public BoilSchedule(IEnumerable<BoilStep> steps)
        {
            _steps = new List<BoilStep>(steps).ToArray();
        }

        /// <summary>30s Dirty->SemiDirty, +15s SemiClean, +30s Clean.</summary>
        public static BoilSchedule Default
        {
            get
            {
                return new BoilSchedule(new[]
                {
                    new BoilStep(30f, WaterQuality.SemiDirty),
                    new BoilStep(45f, WaterQuality.SemiClean),
                    new BoilStep(75f, WaterQuality.Clean)
                });
            }
        }

        /// <summary>Best quality reached by this much heated time, or null if no step is reached yet.</summary>
        public WaterQuality? QualityAt(double elapsedSeconds)
        {
            WaterQuality? best = null;
            for (int i = 0; i < _steps.Length; i++)
            {
                if (elapsedSeconds < _steps[i].Seconds) continue;
                if (!best.HasValue || _steps[i].Reaches > best.Value) best = _steps[i].Reaches;
            }
            return best;
        }
    }
}

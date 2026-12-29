using System;
using System.Collections.Generic;

namespace Game.Vfx
{
    /// <summary>The flight pattern of each spell that shoots something. Pure: it only tells VfxBolts what to fly.</summary>
    public static class SpellShots
    {
        public static void Launch(VfxBolts bolts, string abilityId, VfxPoint hand, IList<VfxPoint> targets, float scale = 1f)
        {
            if (targets.Count == 0) return;
            string bolt = VfxIds.Bolt + "." + abilityId, strike = VfxIds.Strike + "." + abilityId;
            var near = new List<VfxPoint>(targets);
            near.Sort((a, b) => Distance(hand, a).CompareTo(Distance(hand, b)));

            switch (abilityId)
            {
                case "ability.piercing_bolt":
                    // One visible bolt to the farthest; each nearer one is struck as it passes.
                    for (int i = 0; i < near.Count; i++)
                        bolts.Fire(i == near.Count - 1 ? bolt : null, strike, hand, near[i]);
                    break;

                case "ability.bounce_shot":
                    var from = hand;
                    float delay = 0f;
                    for (int i = 0; i < near.Count; i++)
                    {
                        bolts.Fire(bolt, strike, from, near[i], delay);
                        delay += Distance(from, near[i]) / Math.Max(1f, bolts.Speed);
                        from = near[i];
                    }
                    break;

                case "ability.rapid_fire":
                    for (int i = 0; i < 5; i++) bolts.Fire(bolt, strike, hand, near[0], i * 0.08f);
                    break;

                case "ability.arc_shot":
                    for (int i = 0; i < near.Count; i++) bolts.Fire(bolt, strike, hand, near[i], 0f, 2.5f);
                    break;

                default:
                    for (int i = 0; i < near.Count; i++) bolts.Fire(bolt, strike, hand, near[i], 0f, 0f, scale);
                    break;
            }
        }

        static float Distance(VfxPoint a, VfxPoint b)
        {
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }
    }
}

namespace JadedBelles.AI
{
    /// <summary>
    /// Does not move. The default brain for anything you can interact with that stays put (a gate, a plant, a shopkeeper).
    /// The interaction itself is unaffected: it lives on the interactable, not the brain. Optionally turns to look at the
    /// target while it is close, which reads as "noticing you" without any walking.
    /// </summary>
    public sealed class StationaryBrain : AIBrain
    {
        public bool FaceTarget = false;     // off = never even rotates the object
        public float FaceRange = 4f;

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (!FaceTarget || !ctx.HasTarget || ctx.DistanceToTarget > FaceRange) return BrainCommand.None;
            return LookToward(ctx.ToTarget);
        }
    }
}

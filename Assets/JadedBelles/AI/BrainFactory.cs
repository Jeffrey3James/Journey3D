namespace JadedBelles.AI
{
    /// <summary>The single place that maps a BrainType to a brain with sensible defaults.</summary>
    public static class BrainFactory
    {
        public static AIBrain Create(BrainType type)
        {
            switch (type)
            {
                case BrainType.Follow: return new FollowBrain();
                case BrainType.Attack: return new AttackBrain();
                case BrainType.Wander: return new WanderBrain();
                case BrainType.Patrol: return new PatrolBrain();
                case BrainType.Flee: return new FleeBrain();
                case BrainType.Stationary: return new StationaryBrain();
                default: return new EnemyBrain();
            }
        }
    }
}

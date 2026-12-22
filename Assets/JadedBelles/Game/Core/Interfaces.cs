namespace Game.Core
{
    public interface IStatProvider
    {
        float GetStat(StatId stat);
    }

    public interface IHealable
    {
        void Heal(float amount);
    }

    /// <summary>Something healable that can also say how much health it has at full.</summary>
    public interface IHealthPool : IHealable
    {
        float MaxHealth { get; }
    }
}

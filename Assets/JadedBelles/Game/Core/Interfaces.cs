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
}

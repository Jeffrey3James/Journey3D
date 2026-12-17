namespace StroTheGoat.Senses
{
    /// <summary>The engine side of "is something in the way?" (a physics raycast in Unity). Shared by every sense that cares about walls.</summary>
    public interface ILineOfSight
    {
        bool IsBlocked(float fromX, float fromY, float fromZ, float toX, float toY, float toZ);
    }
}

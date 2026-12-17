using UnityEngine;

namespace StroTheGoat.Senses
{
    /// <summary>
    /// Whatever listens to the senses (BrainHost). Perceive is the one function every sense talks through;
    /// SenseTarget is who the senses should be watching (the player, usually).
    /// </summary>
    public interface IPerceiver
    {
        Transform SenseTarget { get; }
        void Perceive(Stimulus stimulus);
    }
}

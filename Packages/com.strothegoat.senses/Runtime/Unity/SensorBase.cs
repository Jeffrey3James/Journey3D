using UnityEngine;

namespace StroTheGoat.Senses
{
    /// <summary>
    /// Base class of every sense component. Put a sensor on the same object as an IPerceiver (BrainHost) and it reports through
    /// Emit. Polling senses (sight) override Sense, which runs once a frame; event senses (hearing) just call Emit when something happens.
    /// Give each subclass [DefaultExecutionOrder(-100)] so it reports before the brain thinks that frame.
    /// </summary>
    public abstract class SensorBase : MonoBehaviour
    {
        IPerceiver perceiver;

        /// <summary>The kind of stimulus this sensor produces.</summary>
        public abstract StimulusKind Kind { get; }

        /// <summary>Who to look for, from whatever is listening. Null when nobody is.</summary>
        protected Transform Target { get { return perceiver != null ? perceiver.SenseTarget : null; } }

        protected virtual void Awake() { perceiver = GetComponent<IPerceiver>(); }

        protected void Emit(Stimulus stimulus)
        {
            if (perceiver != null) perceiver.Perceive(stimulus);
        }

        protected virtual void Sense() { }

        void Update() { Sense(); }
    }
}

using System;
using System.Collections.Generic;

/// <summary>
/// A small state machine for driving animation (or anything else): states plus conditions that move between them.
/// Transitions are checked in the order they were added, the first one whose condition is true wins, and "any" transitions are
/// checked before the current state's own.
/// </summary>
public class StateMachine
{
    private StateNode current;
    // Keyed by the state OBJECT, not its class: two AnimState instances ("Attack1", "Attack2") are two different states.
    private readonly Dictionary<IState, StateNode> nodes = new();
    private readonly List<ITransition> anyTransitions = new();

    /// <summary>Raised after a change: (from, to). Handy for logging the current state while testing.</summary>
    public event Action<IState, IState> StateChanged;

    public IState CurrentState => current?.State;
    public string CurrentStateName => current?.State.StateName;

    public void Update()
    {
        if (current == null) return;   // SetState has not been called yet

        var transition = GetTransition();
        if (transition != null)
        {
            ChangeState(transition.To);
        }

        current.State.Update();
    }

    public void FixedUpdate()
    {
        current?.State.FixedUpdate();
    }

    /// <summary>Starts in a state (or jumps to one), leaving the previous state properly.</summary>
    public void SetState(IState state)
    {
        var previous = current?.State;
        previous?.OnExit();
        current = GetOrAddNode(state);
        current.State.OnEnter();
        StateChanged?.Invoke(previous, current.State);
    }

    private void ChangeState(IState state)
    {
        if (state == current.State) return;

        var previousState = current.State;
        var next = GetOrAddNode(state);

        previousState.OnExit();
        current = next;
        current.State.OnEnter();
        StateChanged?.Invoke(previousState, current.State);
    }

    private ITransition GetTransition()
    {
        foreach (var transition in anyTransitions)
        {
            // An any-transition into the state we are already in must not hide the current state's own exits.
            if (transition.To == current.State) continue;
            if (transition.Condition.Evaluate()) return transition;
        }

        foreach (var transition in current.Transitions)
            if (transition.Condition.Evaluate())
                return transition;

        return null;
    }

    public void AddTransition(IState from, IState to, IPredicate condition)
    {
        GetOrAddNode(from).AddTransition(GetOrAddNode(to).State, condition);
    }

    public void AddAnyTransition(IState to, IPredicate condition)
    {
        anyTransitions.Add(new Transition(GetOrAddNode(to).State, condition));
    }

    public IState GetState()
    {
        return current?.State;
    }

    private StateNode GetOrAddNode(IState state)
    {
        if (!nodes.TryGetValue(state, out var node))
        {
            node = new StateNode(state);
            nodes.Add(state, node);
        }

        return node;
    }

    private class StateNode
    {
        public IState State { get; }
        public List<ITransition> Transitions { get; }

        public StateNode(IState state)
        {
            State = state;
            Transitions = new List<ITransition>();
        }

        public void AddTransition(IState to, IPredicate condition)
        {
            Transitions.Add(new Transition(to, condition));
        }
    }
}

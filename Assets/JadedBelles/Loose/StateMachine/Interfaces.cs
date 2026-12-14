/// <summary>Something the state machine can be in.</summary>
public interface IState
{
    string StateName { get; }
    void OnEnter();
    void Update();
    void FixedUpdate();
    void OnExit();
}

/// <summary>A yes/no question a transition asks every frame.</summary>
public interface IPredicate
{
    bool Evaluate();
}

public interface ITransition
{
    IState To { get; }
    IPredicate Condition { get; }
}

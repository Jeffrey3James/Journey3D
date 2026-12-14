using System;

/// <summary>A predicate made from a lambda.</summary>
public class FuncPredicate : IPredicate
{
    private readonly Func<bool> func;

    public FuncPredicate(Func<bool> func) => this.func = func;

    public bool Evaluate() => func();
}

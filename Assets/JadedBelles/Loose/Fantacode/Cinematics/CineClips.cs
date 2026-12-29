using System;
using UnityEngine;

/// <summary>
/// Every clip the Simone cutscenes use, filled in by Tools > Journey To The End > Set Up Simone Cinematics.
/// Swap any of them in the Inspector when you have better animation (see the TODO list in ReadMe's).
/// </summary>
[Serializable]
public sealed class CineClips
{
    public AnimationClip idle;
    public AnimationClip walk;
    public AnimationClip walkFeminine;
    public AnimationClip stagger;
    public AnimationClip hardLanding;
    public AnimationClip nod;
    public AnimationClip headShake;
    public AnimationClip point;
    public AnimationClip armsFolded;
    public AnimationClip handsOnHips;
    public AnimationClip inspectHands;
    public AnimationClip wave;
    public AnimationClip reachStandIn;
}

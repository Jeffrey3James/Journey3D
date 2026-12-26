using System;
using UnityEngine;

namespace GameUnity
{
    /// <summary>How co-op asks who is in each seat without knowing about menus or the character catalog.</summary>
    public static class PartySeats
    {
        public static Func<int, bool> HasHero;                     // seat 1-3
        public static Func<int, Transform, Animator> BuildModel;   // seat 1-3, parent
        public static int Revision;                                // bump after changing the lineup
    }
}

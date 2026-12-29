using System;
using UnityEngine;

namespace GameUnity
{
    /// <summary>How co-op asks who is in each seat without knowing about menus or the character catalog.</summary>
    public static class PartySeats
    {
        public static Func<int, bool> HasHero;                     // seat 1-3
        public static Func<int, Transform, Animator> BuildModel;   // seat 1-3, parent
        public static Action<int, Action> ChooseHero;              // seat 1-3, called if the player backs out
        public static Action<int> ClearSeat;                       // seat 1-3
        public static int Revision;                                // bump to rebuild the guests
    }
}

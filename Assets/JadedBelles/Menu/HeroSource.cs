using System;
using System.Collections.Generic;
using CharacterCreation;

namespace GameMenus
{
    /// <summary>Where "Load a player" gets its list. Jadedbelles accounts will be a second one of these.</summary>
    public interface IHeroSource
    {
        void Load(Action<IReadOnlyList<Hero>> done, Action<string> failed);
    }

    /// <summary>The heroes saved on this machine.</summary>
    public sealed class LocalHeroSource : IHeroSource
    {
        public void Load(Action<IReadOnlyList<Hero>> done, Action<string> failed) { done(PartySession.Roster.heroes); }
    }
}

using System;
using System.Collections.Generic;

namespace CharacterCreation
{
    [Serializable]
    public sealed class Hero
    {
        public string id;
        public CharacterProfile profile;
    }

    /// <summary>Every hero saved on this machine. Shared by all save slots.</summary>
    [Serializable]
    public sealed class HeroRoster
    {
        public const int Max = 10;
        public List<Hero> heroes = new List<Hero>();

        public Hero Find(string id) { return heroes.Find(h => h.id == id); }
        public static bool IsStarter(string id) { return id != null && id.StartsWith("starter_"); }

        /// <summary>Saves a new hero. Null when the roster is full.</summary>
        public Hero Add(CharacterProfile profile, string id)
        {
            if (heroes.Count >= Max || Find(id) != null) return null;
            var hero = new Hero { id = id, profile = profile.Copy() };
            heroes.Add(hero);
            return hero;
        }

        /// <summary>The three starters cannot be removed.</summary>
        public bool Remove(string id) { return !IsStarter(id) && heroes.RemoveAll(h => h.id == id) > 0; }

        /// <summary>Adds any starter that is missing. Outfit, hair and voice ids come from CharacterCatalog.</summary>
        public void AddStarters()
        {
            Starter("starter_1", "Bram", Sex.Male, "m_hunter", "m_hair", "Male_2");
            Starter("starter_2", "Sigrid", Sex.Female, "f_witch", "f_witchhair", "Female_0");
            Starter("starter_3", "Odd", Sex.Male, "m_gravedigger", "m_hat", "Male_0");
        }

        void Starter(string id, string name, Sex sex, string outfit, string hair, string voice)
        {
            if (Find(id) != null) return;
            heroes.Add(new Hero { id = id, profile = new CharacterProfile { name = name, sex = sex, outfitId = outfit, hairId = hair, voiceId = voice } });
        }
    }
}

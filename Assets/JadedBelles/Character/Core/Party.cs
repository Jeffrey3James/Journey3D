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

    /// <summary>Who sits in seats 2-4 (index 0-2). Seat 1 is always the player's own character.</summary>
    public sealed class PartyLineup
    {
        public const int Seats = 3;
        readonly string[] ids = { "", "", "" };

        public string At(int seat) { return ids[seat]; }

        /// <summary>Seats a hero ("" empties the seat). A hero already seated elsewhere trades places.</summary>
        public void Assign(int seat, string id)
        {
            id = id ?? "";
            int other = id == "" ? -1 : Array.IndexOf(ids, id);
            if (other >= 0) ids[other] = ids[seat];
            ids[seat] = id;
        }

        /// <summary>The next choice for a seat: empty, then each saved hero.</summary>
        public void Cycle(int seat, HeroRoster roster)
        {
            var choices = new List<string> { "" };
            foreach (var h in roster.heroes) choices.Add(h.id);
            Assign(seat, choices[(choices.IndexOf(ids[seat]) + 1) % choices.Count]);
        }

        /// <summary>Empties seats whose hero no longer exists.</summary>
        public void Repair(HeroRoster roster)
        {
            for (int i = 0; i < Seats; i++)
                if (ids[i] != "" && roster.Find(ids[i]) == null) ids[i] = "";
        }

        public List<string> ToList() { return new List<string>(ids); }

        /// <summary>From a save. A save with no party gets the three starters.</summary>
        public static PartyLineup From(List<string> saved, HeroRoster roster)
        {
            var lineup = new PartyLineup();
            bool none = saved == null || saved.Count == 0;
            for (int i = 0; i < Seats; i++)
                lineup.Assign(i, none ? "starter_" + (i + 1) : i < saved.Count ? saved[i] : "");
            lineup.Repair(roster);
            return lineup;
        }
    }
}

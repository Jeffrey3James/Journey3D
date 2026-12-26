using System;
using System.Collections.Generic;
using System.IO;
using CharacterCreation;
using GameUnity;
using UnityEngine;

namespace GameMenus
{
    /// <summary>The roster file on this machine and the party of the current game.</summary>
    public static class PartySession
    {
        static HeroRoster roster;
        static PartyLineup lineup;

        // A subfolder, so the roster is never mistaken for a save slot.
        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "heroes", "roster.json"); } }

        public static HeroRoster Roster { get { return roster ?? (roster = Read()); } }
        public static PartyLineup Lineup { get { return lineup ?? (lineup = PartyLineup.From(null, Roster)); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            roster = null;
            lineup = null;
            PartySeats.HasHero = seat => Roster.Find(Lineup.At(seat - 1)) != null;
            PartySeats.BuildModel = Build;
        }

        public static void Load(List<string> saved)
        {
            lineup = PartyLineup.From(saved, Roster);
            PartySeats.Revision++;
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(Roster, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
            }
            catch (IOException ex) { Debug.LogException(ex); }
            catch (UnauthorizedAccessException ex) { Debug.LogException(ex); }
        }

        static HeroRoster Read()
        {
            HeroRoster found = null;
            try
            {
                if (File.Exists(FilePath)) found = JsonUtility.FromJson<HeroRoster>(File.ReadAllText(FilePath));
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                try { File.Copy(FilePath, FilePath + ".bad", true); }   // keep it before anything overwrites it
                catch (IOException copy) { Debug.LogException(copy); }
            }
            found = found ?? new HeroRoster();
            found.AddStarters();
            return found;
        }

        static Animator Build(int seat, Transform parent)
        {
            var hero = Roster.Find(Lineup.At(seat - 1));
            var catalog = CharacterCatalog.Load();
            if (hero == null || catalog == null) return null;
            var model = catalog.SpawnModel(hero.profile, parent);
            return model == null ? null : model.GetComponentInChildren<Animator>();
        }
    }
}

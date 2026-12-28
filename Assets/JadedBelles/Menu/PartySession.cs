using System;
using System.IO;
using CharacterCreation;
using GameUnity;
using UnityEngine;

namespace GameMenus
{
    /// <summary>The roster file on this machine and who each joined player is playing.</summary>
    public static class PartySession
    {
        static HeroRoster roster;
        static readonly Hero[] seated = new Hero[3];   // players 2-4

        // A subfolder, so the roster is never mistaken for a save slot.
        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "heroes", "roster.json"); } }

        public static HeroRoster Roster { get { return roster ?? (roster = Read()); } }
        /// <summary>Swap this for the Jadedbelles account source when it exists.</summary>
        public static IHeroSource Source = new LocalHeroSource();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            roster = null;
            Array.Clear(seated, 0, seated.Length);
            Source = new LocalHeroSource();
            PartySeats.HasHero = seat => seated[seat - 1] != null;
            PartySeats.BuildModel = Build;
            PartySeats.ChooseHero = JoinScreen.Open;
            PartySeats.ClearSeat = seat => seated[seat - 1] = null;
        }

        public static void Seat(int seat, Hero hero) { seated[seat - 1] = hero; }

        public static bool IsSeated(string id) { return Array.Exists(seated, h => h != null && h.id == id); }

        /// <summary>Takes a deleted hero out of play. That player is asked to choose again.</summary>
        public static void Unseat(string id)
        {
            for (int i = 0; i < seated.Length; i++)
                if (seated[i] != null && seated[i].id == id) seated[i] = null;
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
            var hero = seated[seat - 1];
            var catalog = CharacterCatalog.Load();
            if (hero == null || catalog == null) return null;
            var model = catalog.SpawnModel(hero.profile, parent);
            return model == null ? null : model.GetComponentInChildren<Animator>();
        }
    }
}

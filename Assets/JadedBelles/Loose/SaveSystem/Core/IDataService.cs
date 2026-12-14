using System.Collections.Generic;

namespace SaveSystem
{
    /// <summary>Where saves live. One save per player name.</summary>
    public interface IDataService
    {
        /// <summary>Writes the save under data.playerName. With overwrite false, throws if that save already exists.</summary>
        void Save(GameData data, bool overwrite = true);

        /// <summary>Reads the save with this name. Throws FileNotFoundException when there is none.</summary>
        GameData Load(string name);

        /// <summary>Removes the save with this name. Does nothing when there is none.</summary>
        void Delete(string name);

        /// <summary>Removes every save.</summary>
        void DeleteAll();

        /// <summary>The names of all saves, in alphabetical order. Pass any of them to Load or Delete.</summary>
        IEnumerable<string> ListSaves();
    }
}

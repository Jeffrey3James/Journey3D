using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SaveSystem
{
    /// <summary>
    /// Saves as one text file per player in a folder. Pure C# (System.IO only): the folder comes in as a plain string
    /// (Unity passes Application.persistentDataPath) and the format comes in as an ISerializer.
    /// </summary>
    public sealed class FileDataService : IDataService
    {
        const string Extension = "json";

        readonly string folder;
        readonly ISerializer serializer;

        public FileDataService(string folder, ISerializer serializer)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("A save folder is required.", "folder");
            if (serializer == null) throw new ArgumentNullException("serializer");
            this.folder = folder;
            this.serializer = serializer;
        }

        /// <summary>Where this save lives on disk. The name is cleaned so it can never point outside the save folder.</summary>
        public string PathFor(string name)
        {
            return Path.Combine(folder, CleanName(name) + "." + Extension);
        }

        public void Save(GameData data, bool overwrite = true)
        {
            if (data == null) throw new ArgumentNullException("data");
            string path = PathFor(data.playerName);

            if (!overwrite && File.Exists(path))
                throw new IOException("A save named '" + data.playerName + "' already exists.");

            Directory.CreateDirectory(folder);

            // Write to a temp file first and swap it in, so a crash mid-write cannot destroy the previous save.
            string temp = path + ".tmp";
            File.WriteAllText(temp, serializer.Serialize(data), Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        public GameData Load(string name)
        {
            string path = PathFor(name);
            if (!File.Exists(path)) throw new FileNotFoundException("No save named '" + name + "'.", path);
            return serializer.Deserialize<GameData>(File.ReadAllText(path, Encoding.UTF8));
        }

        public void Delete(string name)
        {
            string path = PathFor(name);
            if (File.Exists(path)) File.Delete(path);
        }

        public void DeleteAll()
        {
            if (!Directory.Exists(folder)) return;
            foreach (string path in Directory.GetFiles(folder, "*." + Extension)) File.Delete(path);
        }

        public IEnumerable<string> ListSaves()
        {
            var names = new List<string>();
            if (!Directory.Exists(folder)) return names;
            foreach (string path in Directory.GetFiles(folder, "*." + Extension))
                names.Add(Path.GetFileNameWithoutExtension(path));
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A save needs a name.", "name");
            var sb = new StringBuilder(name.Trim());
            foreach (char bad in Path.GetInvalidFileNameChars()) sb.Replace(bad, '_');
            sb.Replace('.', '_');   // no "..", and no extension tricks
            return sb.ToString();
        }
    }
}

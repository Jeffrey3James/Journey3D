using System;
using System.Collections.Generic;

namespace CharacterCreation
{
    public enum Sex { Male = 0, Female = 1 }

    /// <summary>What the player built. Plain data, saved inside the save slot.</summary>
    [Serializable]
    public sealed class CharacterProfile
    {
        public string name = "";
        public Sex sex = Sex.Male;
        public string outfitId = "";
        public int color;               // 0 = the outfit's own colours
        public string hairId = "";      // empty = none
        public string voiceId = "";
        public float height = 1f;

        public CharacterProfile Copy() { return (CharacterProfile)MemberwiseClone(); }
    }

    /// <summary>One thing that can be picked. Every option belongs to one sex, so clothes and voices follow that choice.</summary>
    public sealed class CharacterOption
    {
        public string Id, Label;
        public Sex Sex;
        public int Colors;              // alternate colour sets (outfits only)

        public CharacterOption(string id, string label, Sex sex, int colors = 0)
        {
            Id = id; Label = label; Sex = sex; Colors = colors;
        }
    }

    public sealed class CharacterOptions
    {
        public readonly List<CharacterOption> Outfits = new List<CharacterOption>();
        public readonly List<CharacterOption> Hairs = new List<CharacterOption>();
        public readonly List<CharacterOption> Voices = new List<CharacterOption>();
    }

    /// <summary>The character builder's rules. No engine types: the screen only calls these and draws Profile.</summary>
    public sealed class CharacterBuilder
    {
        public const int MaxName = 16;
        public const float MinHeight = 0.92f, MaxHeight = 1.08f;

        readonly CharacterOptions options;
        public CharacterProfile Profile { get; private set; }

        public CharacterBuilder(CharacterOptions options, CharacterProfile start = null)
        {
            if (options == null) throw new ArgumentNullException("options");
            this.options = options;
            Profile = start == null ? new CharacterProfile() : start.Copy();
            Repair();
        }

        public CharacterOption Outfit { get { return Find(options.Outfits, Profile.outfitId); } }
        public CharacterOption Hair { get { return Find(options.Hairs, Profile.hairId); } }
        public CharacterOption Voice { get { return Find(options.Voices, Profile.voiceId); } }

        public void SetSex(Sex sex)
        {
            if (Profile.sex == sex) return;
            Profile.sex = sex;
            Repair();
        }

        public void CycleOutfit(int step)
        {
            Profile.outfitId = Cycle(options.Outfits, Profile.outfitId, step, false);
            Profile.color = 0;
        }

        public void CycleHair(int step) { Profile.hairId = Cycle(options.Hairs, Profile.hairId, step, true); }
        public void CycleVoice(int step) { Profile.voiceId = Cycle(options.Voices, Profile.voiceId, step, false); }

        public void CycleColor(int step)
        {
            var outfit = Outfit;
            int count = 1 + (outfit == null ? 0 : outfit.Colors);
            Profile.color = ((Profile.color + step) % count + count) % count;
        }

        public void SetName(string name)
        {
            name = name ?? "";
            Profile.name = name.Length > MaxName ? name.Substring(0, MaxName) : name;
        }

        public void SetHeight(float height) { Profile.height = Math.Max(MinHeight, Math.Min(MaxHeight, height)); }

        /// <summary>The finished character. A blank name becomes "Stranger".</summary>
        public CharacterProfile Build()
        {
            var done = Profile.Copy();
            done.name = done.name.Trim().Length == 0 ? "Stranger" : done.name.Trim();
            return done;
        }

        /// <summary>Replaces anything that does not exist or belongs to the other sex.</summary>
        void Repair()
        {
            if (!Valid(options.Outfits, Profile.outfitId)) { Profile.outfitId = First(options.Outfits); Profile.color = 0; }
            if (Profile.hairId != "" && !Valid(options.Hairs, Profile.hairId)) Profile.hairId = First(options.Hairs);
            if (!Valid(options.Voices, Profile.voiceId)) Profile.voiceId = First(options.Voices);
            SetName(Profile.name);
            SetHeight(Profile.height <= 0f ? 1f : Profile.height);
            CycleColor(0);
        }

        static CharacterOption Find(List<CharacterOption> list, string id) { return list.Find(o => o.Id == id); }

        bool Valid(List<CharacterOption> list, string id)
        {
            var found = Find(list, id);
            return found != null && found.Sex == Profile.sex;
        }

        string First(List<CharacterOption> list)
        {
            var found = list.Find(o => o.Sex == Profile.sex);
            return found == null ? "" : found.Id;
        }

        string Cycle(List<CharacterOption> list, string current, int step, bool allowNone)
        {
            var ids = new List<string>();
            if (allowNone) ids.Add("");
            foreach (var o in list) if (o.Sex == Profile.sex) ids.Add(o.Id);
            if (ids.Count == 0) return "";
            int i = Math.Max(0, ids.IndexOf(current ?? ""));
            return ids[((i + step) % ids.Count + ids.Count) % ids.Count];
        }
    }
}

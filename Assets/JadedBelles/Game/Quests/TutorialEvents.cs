namespace Quests
{
    /// <summary>
    /// Extra event kinds the tutorial chores rely on. Your game raises these (Raise("Draw", "swipe")...).
    /// </summary>
    public static class TutorialEvents
    {
        public const string Herd = "Herd";     // an animal reached where it belongs; Key = animal id
        public const string Dodge = "Dodge";   // rolled through an incoming attack; Key = what attacked
        public const string Draw = "Draw";     // finished a pattern stroke; Key = swipe | v | l | z
        public const string Cast = "Cast";     // cast an ability; Key = ability id
        public const string Craft = "Craft";   // finished crafting; Key = recipe id
    }
}

namespace GameModel
{
    /// <summary>
    /// Atomic condition kinds. Defeat always means "defeat Count of Key". Add your own strings freely.
    /// Lives in GameModel (not Quests) so conversations can raise the same events without seeing the quest assembly.
    /// </summary>
    public static class ConditionTypes
    {
        public const string Defeat = "Defeat";
        public const string Collect = "Collect";
        public const string Talk = "Talk";
        public const string Reach = "Reach";
        public const string Use = "Use";
        public const string Accept = "Accept";       // a conversation starts a side quest (QuestManager.AddSideQuest)
        public const string Cutscene = "Cutscene";   // raised by the engine when a cutscene ends (watched or skipped)
    }
}

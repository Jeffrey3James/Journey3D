namespace GameModel
{
    /// <summary>
    /// The Den Below: the dungeon behind the sealed gate in DireWolfCave. It opens once Banyorp's fate is decided.
    /// Step ids are what saves store: never rename one.
    /// </summary>
    public static class DireWolfDenModel
    {
        // Declared in JourneyToTheEndModel.Steps (the engine self-test checks there); grouped here under short names.
        public static class Steps
        {
            public static readonly QuestId AfterBanyorp = JourneyToTheEndModel.Steps.AfterBanyorp;     // the side quest and Skojoldborg, side by side
            public static readonly QuestId Den = JourneyToTheEndModel.Steps.DireWolfCave;
            public static readonly QuestId BreakSeal = JourneyToTheEndModel.Steps.DenBreakSeal;
            public static readonly QuestId HowlBraziers = JourneyToTheEndModel.Steps.DenHowlBraziers;
            public static readonly QuestId Elites = JourneyToTheEndModel.Steps.DenElites;
            public static readonly QuestId BoneStones = JourneyToTheEndModel.Steps.DenBoneStones;
            public static readonly QuestId MiniBoss = JourneyToTheEndModel.Steps.DenMiniBoss;
            public static readonly QuestId Boss = JourneyToTheEndModel.Steps.DenBoss;
        }

        [InteractableIds]
        public static class Den
        {
            public static readonly InteractableId SealGate = new InteractableId("den_gate_seal");
            public static readonly InteractableId HowlGate = new InteractableId("den_gate_howl");
            public static readonly InteractableId EliteGate = new InteractableId("den_gate_elite");
            public static readonly InteractableId VaultGate = new InteractableId("den_gate_vault");
            public static readonly InteractableId ThroneGate = new InteractableId("den_gate_throne");
        }

        public const string PuzzleEvent = "Puzzle";
        public const int EliteCount = 2;
    }
}

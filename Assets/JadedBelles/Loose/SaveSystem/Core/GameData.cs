using System;
using System.Collections.Generic;

namespace SaveSystem
{
    /// <summary>
    /// What the engine does not hold: where the player stands and how strong they are.
    /// Everything else (items, gold, armor, quests, flags, doors, canisters, stash, weapons) is in GameData.engine.
    /// Spells and skills are not here: add them through SaveLoadSystem.CapturingPlayer / RestoringPlayer (store their ids in SpellIds).
    /// </summary>
    [Serializable] public class PlayerSave
    {
        public float PosX, PosY, PosZ, RotY;
        public int Level, Xp, SkillPoints, ParagonPoints;
        public float Health;
        public List<string> SpellIds = new List<string>();
    }

    /// <summary>The one save file. Plain data, no engine types, so it moves with the pure C# systems.</summary>
    [Serializable] public class GameData
    {
        public string playerName;
        public string CurrentLevelName;
        public bool hasSave;            // JsonUtility turns a null object into an empty one, so this says whether engine and player are real
        public PlayerSave player;
        public GameCore.EngineSave engine;
        public CharacterCreation.CharacterProfile character = new CharacterCreation.CharacterProfile();
        public int sceneId, spawnId;                              // where the player is (SceneSystem ids)
        public List<int> returnScenes = new List<int>(), returnSpawns = new List<int>();   // dungeon exits, bottom first
        public SceneSystem.SceneStateStore.Snapshot sceneState;
        public List<string> party = new List<string>();           // hero ids in seats 2-4
        public double playSeconds;
        public string savedAt;
        public Maps.ExplorationSnapshot mapFog = new Maps.ExplorationSnapshot();   // the map's fog of war (an empty one means nothing explored yet)
    }
}

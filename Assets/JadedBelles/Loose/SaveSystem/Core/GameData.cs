using System;
using System.Collections.Generic;

namespace SaveSystem
{
    /// <summary>
    /// What the engine does not hold: where the player stands and how strong they are.
    /// Everything else (items, gold, armor, quests, flags, doors, canisters, stash, weapons) is in GameData.engine.
    /// The skill tree and the ability hotbar are here as plain ids, so this stays free of the game assemblies.
    /// </summary>
    [Serializable] public class PlayerSave
    {
        public float PosX, PosY, PosZ, RotY;
        public int Level, Xp, SkillPoints, ParagonPoints;
        public float Health;
        public List<string> SpellIds = new List<string>();

        // Skill tree: SkillIds[i] is owned at SkillRanks[i]. Saves made before this simply have them empty.
        public List<string> SkillIds = new List<string>();
        public List<int> SkillRanks = new List<int>();
        // Ability hotbar ("" = empty slot) and abilities granted outside the tree.
        public List<string> HotbarSlots = new List<string>();
        public List<string> GrantedAbilities = new List<string>();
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
        public double playSeconds;
        public string savedAt;
        public Maps.ExplorationSnapshot mapFog = new Maps.ExplorationSnapshot();   // the map's fog of war (an empty one means nothing explored yet)
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using KBCore.Refs;
using Systems.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    /// <summary>The one save file.</summary>
    [Serializable] public class GameData
    {
        public string playerName;
        public string CurrentLevelName;
        public bool hasSave;            // JsonUtility turns a null object into an empty one, so this says whether engine and player are real
        public PlayerSave player;
        public GameCore.EngineSave engine;
        public Maps.ExplorationSnapshot mapFog = new Maps.ExplorationSnapshot();   // the map's fog of war (an empty one means nothing explored yet)
    }

    /// <summary>
    /// The only save system. It owns the file (FileDataService + JsonUtility) and the player's extras; the engine owns everything else.
    /// Saving: GameEngine.Save() + the player. Loading: it hands the engine's data to EngineBootstrap before the game scene starts,
    /// and EngineBootstrap loads it once the scene's content is registered (then calls back so the player can be restored).
    /// </summary>
    public class SaveLoadSystem : PersistentSingleton<SaveLoadSystem>
    {
        [SerializeField] public GameData gameData;
        [SerializeField, Anywhere] private SceneLoader sceneLoader;

        public List<string> saveFiles;
        IDataService dataService;
        [SerializeField] private StringEventChannel SaveChannel;
        bool loading;

        /// <summary>Add what the engine does not hold (spells, skills) to the player's save.</summary>
        public static event Action<PlayerSave> CapturingPlayer;
        /// <summary>Put it back after a load (the scene's player exists by now).</summary>
        public static event Action<PlayerSave> RestoringPlayer;

        protected override void Awake()
        {
            base.Awake();
            dataService = new FileDataService(new JsonSerializer());
            saveFiles = new List<string>(dataService.ListSaves());
        }

        private void Start()
        {
            GetSaveData();
        }

        void OnEnable() { GameUnity.EngineBootstrap.LoadApplied += OnEngineLoaded; }
        void OnDisable() { GameUnity.EngineBootstrap.LoadApplied -= OnEngineLoaded; }

        public void NewGame()
        {
            gameData = new GameData
            {
                playerName = PlayerMediator.instance.playerName,
                CurrentLevelName = "Demo"
            };
            loading = false;
            GameUnity.EngineBootstrap.PendingLoad = null;
            ApplyMapFog();                // a new game starts with the whole map unexplored
            dataService.Save(gameData);   // creates the file so it shows in the list; the real save is written in-game by SaveGame
        }

        public void SaveGame()
        {
            var engine = GameUnity.EngineBootstrap.Engine;
            if (engine == null) { Debug.LogWarning("[Save] There is no game running to save."); return; }
            if (gameData == null) gameData = new GameData { playerName = PlayerMediator.instance.playerName };

            gameData.engine = engine.Save();
            gameData.player = CapturePlayer();
            if (MapsUnity.MapHost.Instance != null) gameData.mapFog = MapsUnity.MapHost.Instance.SaveFog();
            gameData.CurrentLevelName = SceneManager.GetActiveScene().name;
            gameData.hasSave = true;
            dataService.Save(gameData);
            Debug.Log("Save path: " + Application.persistentDataPath);
        }

        public void GetSaveData()
        {
            foreach (string save in saveFiles)
            {
                SaveChannel.Invoke(save.ToString());
            }
        }

        public async Task LoadGameAsync(string playerName)
        {
            gameData = dataService.Load(playerName);

            if (String.IsNullOrWhiteSpace(gameData.CurrentLevelName))
            {
                gameData.CurrentLevelName = "Demo";
            }

            gameData.playerName = PlayerMediator.instance.playerName;
            if (gameData.mapFog == null) gameData.mapFog = new Maps.ExplorationSnapshot();
            ApplyMapFog();   // if the map is not running yet, OnEngineLoaded applies it again once the game scene is up

            // EngineBootstrap takes this when the game scene starts: no StartGame, then Load once the scene is registered.
            loading = gameData.hasSave && gameData.engine != null;
            GameUnity.EngineBootstrap.PendingLoad = loading ? gameData.engine : null;

            await sceneLoader.LoadSceneGroup(1);
        }

        public async void ReloadGame() => await LoadGameAsync(gameData.playerName);

        public void DeleteGame(string gameName) => dataService.Delete(gameName);

        // ------------------------------------------------------------------ the player (what the engine does not hold)

        /// <summary>The player that is in the scene now: the 3D one if it is active, otherwise the 2D one.</summary>
        static bool FindPlayer(out Transform t, out global::Game.Combat.CombatantBase combatant)
        {
            var p3 = FindFirstObjectByType<GameUnity.PlayerCombat3D>();
            if (p3 != null) { t = p3.transform; combatant = p3.Combatant; return true; }
            var p2 = FindFirstObjectByType<GameUnity.PlayerCombat>();
            if (p2 != null) { t = p2.transform; combatant = p2.Combatant; return true; }
            t = null; combatant = null;
            return false;
        }

        PlayerSave CapturePlayer()
        {
            var s = new PlayerSave();
            Transform t; global::Game.Combat.CombatantBase c;
            if (FindPlayer(out t, out c))
            {
                s.PosX = t.position.x; s.PosY = t.position.y; s.PosZ = t.position.z;
                s.RotY = t.eulerAngles.y;
                s.Level = c.Levels.Level; s.Xp = c.Levels.CurrentXp;
                s.SkillPoints = c.Levels.SkillPoints; s.ParagonPoints = c.Levels.ParagonPoints;
                s.Health = c.Health.Current;
            }
            if (CapturingPlayer != null) CapturingPlayer(s);
            return s;
        }

        /// <summary>Gives the map the fog this save was made with (areas pick it up as they load). Does nothing when there is no map.</summary>
        void ApplyMapFog()
        {
            var host = MapsUnity.MapHost.Instance;
            if (host != null && gameData != null) host.LoadFog(gameData.mapFog);
        }

        void OnEngineLoaded(GameCore.GameEngine engine)
        {
            ApplyMapFog();
            var s = gameData != null ? gameData.player : null;
            loading = false;
            if (s == null) return;

            Transform t; global::Game.Combat.CombatantBase c;
            if (FindPlayer(out t, out c))
            {
                c.Levels.Load(s.Level, s.Xp, s.SkillPoints, s.ParagonPoints);
                c.RefreshForLevel();            // stats and max health follow the level
                c.Health.SetCurrent(s.Health);

                // A CharacterController fights being moved by transform: switch it off for the jump.
                var cc = t.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                t.SetPositionAndRotation(new Vector3(s.PosX, s.PosY, s.PosZ), Quaternion.Euler(0f, s.RotY, 0f));
                if (cc != null) cc.enabled = true;
                var rb2 = t.GetComponent<Rigidbody2D>();
                if (rb2 != null) rb2.position = new Vector2(s.PosX, s.PosY);
            }
            if (RestoringPlayer != null) RestoringPlayer(s);
        }

        #region Compatibility (old callers keep compiling; delete them as you remove the callers)
        // The old save system had the game push each value into gameData as it changed. SaveGame now reads everything at once,
        // so these updates have nothing left to do.
        [Obsolete("SaveGame captures the player now; delete this call.")] public void UpdatePlayerLevel() { }
        [Obsolete("SaveGame captures the player now; delete this call.")] public void UpdatePlayerhealth() { }
        [Obsolete("SaveGame captures the player now; delete this call.")] public void UpdatePlayerSkillPoints() { }
        [Obsolete("Gold lives in the engine; SaveGame captures it. Delete this call.")] public void UpdatePlayerCoins() { }

        [Obsolete("Read it from the player or the engine instead.")] public int ExposePlayerLevel() { return gameData != null && gameData.player != null ? gameData.player.Level : 0; }
        [Obsolete("Read it from the player or the engine instead.")] public int ExposePlayerXP() { return gameData != null && gameData.player != null ? gameData.player.Xp : 0; }
        [Obsolete("Read it from the player or the engine instead.")] public int ExposePlayerHealth() { return gameData != null && gameData.player != null ? (int)gameData.player.Health : 0; }
        [Obsolete("Read it from the player or the engine instead.")] public int ExposePlayerSkillPoints() { return gameData != null && gameData.player != null ? gameData.player.SkillPoints : 0; }
        [Obsolete("Read it from engine.Inventory.Gold instead.")] public int ExposePlayerCoins() { var e = GameUnity.EngineBootstrap.Engine; return e != null ? e.Inventory.Gold : 0; }
        #endregion
    }

    // The old Bind system is gone: nothing finds scene objects and hands them data any more. These two interfaces stay only so classes
    // that still list them (Hero, Inventory, ...) keep compiling. Delete them, and the interfaces, once you have moved those classes over.
    public interface ISaveable
    {
        SerializableGuid Id { get; set; }
    }

    public interface IBind<TData> where TData : ISaveable
    {
        SerializableGuid Id { get; set; }
        void Bind(TData data);
    }
}

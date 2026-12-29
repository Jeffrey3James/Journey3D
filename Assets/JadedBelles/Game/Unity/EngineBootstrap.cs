using System;
using Characters;
using GameCore;
using GameModel;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Creates the pure C# GameEngine, starts it, and ticks it. Put one in your scene.
    /// To use your own quests, subclass this and override CreateEngine().
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class EngineBootstrap : MonoBehaviour
    {
        public static EngineBootstrap Instance { get; private set; }
        public static GameEngine Engine { get { return Instance != null ? Instance.engine : null; } }
      [SerializeField] private InteractionPromptView promptView;

        /// <summary>Reward hook for your stats/XP code: what was granted (Experience, Unlock, StoryChapter...) and how many. Item rewards are already in Facts.</summary>
        public static event Action<IReward, int> RewardReceived;

        /// <summary>
        /// Set by the save system before the game scene loads. While it is set, Awake skips StartGame and Start loads this
        /// instead, once the scene's content is registered and the player has handed over its weapon (engine.Gear.Player).
        /// It is cleared as soon as it has been loaded.
        /// </summary>
        public static EngineSave PendingLoad { get; set; }

        /// <summary>Raised right after PendingLoad was loaded, so whoever saves can restore what the engine does not hold (player position, level, health).</summary>
        public static event Action<GameEngine> LoadApplied;

        [Tooltip("The object interaction distance is measured from (your player).")]
        public Transform player;

        [Tooltip("Builds the disguised tutorial, 'A Normal Saturday'. Turn off and override CreateEngine for your own game.")]
        public bool useSaturdayTutorial = true;

        [Tooltip("Which pure C# controller engine the player uses. Change it at runtime with EngineBootstrap.Engine.ControllerMode.")]
        public ControllerMode controllerMode = ControllerMode.TopDown2D;

        [Tooltip("Conversations authored as ScriptableObjects. Registered after the engine is created; an asset with the same id as a code-built conversation replaces it.")]
        public ConversationLibraryAsset conversationAssets;

        GameEngine engine;

        protected virtual GameEngine CreateEngine()
        {
            if (useSaturdayTutorial) return SaturdayWorld.Create();
            else return JourneyToTheEnd.Create();
            return new GameEngine(new Quests.QuestNodeDef("root", "Game"));
        }

        void Awake()
        {
            // A zone loaded on top of Bootstrap must not replace the running engine (and the story with it).
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            engine = CreateEngine();
            if (conversationAssets != null)
            {
                var voices = new System.Collections.Generic.Dictionary<Conversations.Line, AudioClip>();
                conversationAssets.RegisterAll(engine, voices);
                gameObject.AddComponent<ConversationVoicePlayer>().Init(engine.Conversation, voices);   // before StartGame, so an opening line is heard
            }
            engine.ControllerMode = controllerMode;
            engine.RewardGranted += delegate (Quests.QuestNode node, Quests.Reward reward)
            {
                if (RewardReceived != null) RewardReceived(reward.Type, reward.Amount);
            };
            if (PendingLoad == null) engine.StartGame();   // a load replaces StartGame (see Start)
        }

    private void Start () {
      promptView.Init(engine);
      SceneInteractableBinder.RegisterAll(Engine);

      // Content typos that would otherwise fail silently (a conversation waiting on a quest step that doesn't exist).
      foreach(var problem in ContentValidator.Validate(Engine)) Debug.LogError("[Content] " + problem);

      if (PendingLoad != null)
      {
        var save = PendingLoad;
        PendingLoad = null;
        engine.Load(save);
        if (engine.SkippedOnLoad.Count > 0)
          Debug.LogWarning("[Save] " + engine.SkippedOnLoad.Count + " saved item(s) are not registered in this build and were left out.");
        if (LoadApplied != null) LoadApplied(engine);
      }
    }

    void Update()
        {
            if (engine != null && player != null)
                engine.Tick(Time.deltaTime, player.position.x, player.position.y, player.position.z);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}

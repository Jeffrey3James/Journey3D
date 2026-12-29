using System;
using CharacterCreation;
using GameUnity;
using GameUnity.Ui;
using SaveSystem;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameMenus
{
    /// <summary>What carries over between the menu scene and the game scene: the slot, the character, and the save being loaded.</summary>
    public static class GameSession
    {
        public const string MenuScene = "MainMenu", GameScene = "Bootstrap";

        static SaveSlots slots;
        public static SaveSlots Slots
        {
            get { return slots ?? (slots = new SaveSlots(new FileDataService(Application.persistentDataPath, new JsonUtilitySerializer()))); }
        }

        public static int Slot;                       // 0 = not chosen (the game scene was played directly)
        public static CharacterProfile Character;     // null = keep the scene's default look
        public static GameData Loading;               // the save to restore once the game is running
        public static double PlayedBefore;

        public static void NewGame(int slot, CharacterProfile character)
        {
            Slot = slot;
            Character = character;
            Loading = null;
            PlayedBefore = 0;
            EngineBootstrap.PendingLoad = null;
            SceneFlowHost.PendingBoot = null;
            SceneFlowHost.PendingState = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameScene);
        }

        public static void Load(int slot, GameData data)
        {
            Slot = slot;
            Character = data.character;
            Loading = data;
            PlayedBefore = data.playSeconds;
            EngineBootstrap.PendingLoad = data.engine;
            SceneFlowHost.PendingState = data.sceneState;
            SceneFlowHost.PendingBoot = null;
            if (data.sceneId != (int)SceneId.None)
            {
                var returns = new SceneLocation[Math.Min(data.returnScenes.Count, data.returnSpawns.Count)];
                for (int i = 0; i < returns.Length; i++)
                    returns[i] = new SceneLocation((SceneId)data.returnScenes[i], (SpawnId)data.returnSpawns[i]);
                SceneFlowHost.PendingBoot = new SceneFlowSnapshot(new SceneLocation((SceneId)data.sceneId, (SpawnId)data.spawnId), returns);
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameScene);
        }

        /// <summary>Back to the main menu. Everything that outlives a scene change is thrown away so the next game starts clean.</summary>
        public static void Home()
        {
            Time.timeScale = 1f;
            PlayerInputSource3D.MenuOpen = false;
            PlayerInputSource3D.ApplyCursor(false);
            EngineBootstrap.PendingLoad = null;
            Loading = null;
            if (UiBootstrap.Instance != null) UnityEngine.Object.Destroy(UiBootstrap.Instance.gameObject);
            if (MapsUnity.MapHost.Instance != null) UnityEngine.Object.Destroy(MapsUnity.MapHost.Instance.gameObject);
            SceneManager.LoadScene(MenuScene);
        }
    }
}

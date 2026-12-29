using SaveSystem;
using UnityEngine;

namespace GameMenus
{
    /// <summary>The whole main menu scene. Built by JadedBelles > Menu > Set Up Main Menu.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        public string gameTitle = "Journey 3D";
        [Tooltip("Where the character preview stands.")] public Transform previewStand;

        MenuUi ui;
        CharacterCatalog catalog;
        CreatorScreen creator;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            catalog = CharacterCatalog.Load();
            creator = gameObject.AddComponent<CreatorScreen>();
            ui = new MenuUi("MainMenuCanvas", 1000);
            if (catalog != null && catalog.menuMusic != null)
            {
                var music = gameObject.AddComponent<AudioSource>();
                music.clip = catalog.menuMusic;
                music.loop = true;
                Settings.AudioChannel.Tag(music, Settings.Channel.Music);
                music.Play();
            }
            Home();
        }

        void Home()
        {
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, gameTitle);
            int latest = Latest();
            ui.Button(p, "Continue", () => Load(latest), latest > 0);
            ui.Button(p, "New Game", () => SlotsScreen.Show(ui, SlotPurpose.New, (slot, old) => Create(slot), Home));
            ui.Button(p, "Load Game", () => SlotsScreen.Show(ui, SlotPurpose.Load, (slot, data) => GameSession.Load(slot, data), Home));
            ui.Button(p, "Settings", () => SettingsScreen.Show(ui, Home));
            ui.Button(p, "Quit", Quit);
            ui.FocusFirst();
        }

        void Create(int slot)
        {
            if (catalog == null)
            {
                Debug.LogError("[Menu] No CharacterCatalog. Run JadedBelles > Menu > Set Up Main Menu.", this);
                return;
            }
            // The slot is written as soon as the new game is ready (see GameMenu).
            creator.Show(ui, catalog, previewStand, character => GameSession.NewGame(slot, character), Home);
        }

        static int Latest()
        {
            int best = 0;
            string when = "";
            for (int i = 1; i <= SaveSlots.Count; i++)
            {
                GameData data;
                if (GameSession.Slots.Read(i, out data) != SlotState.Used) continue;
                if (best == 0 || string.CompareOrdinal(data.savedAt, when) > 0) { best = i; when = data.savedAt; }
            }
            return best;
        }

        static void Load(int slot)
        {
            GameData data;
            if (GameSession.Slots.Read(slot, out data) == SlotState.Used) GameSession.Load(slot, data);
        }

        static void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}

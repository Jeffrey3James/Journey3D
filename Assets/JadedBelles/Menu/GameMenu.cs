using System;
using System.Collections;
using Game.Abilities;
using Game.Progression;
using GameCore;
using GameUnity;
using GameUnity.Ui;
using SaveSystem;
using SceneSystem.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameMenus
{
    /// <summary>
    /// The in-game Home button and pause menu (resume, save, load, settings, home). It adds itself when the
    /// Bootstrap scene loads, dresses the player as the chosen character and restores a loaded save.
    /// Open it with the Home button, Esc, or by holding Start on a controller.
    /// </summary>
    public sealed class GameMenu : MonoBehaviour
    {
        MenuUi ui;
        bool open, ready, busyLastFrame, blockedEngine;
        float startedAt;
        const float HoldSeconds = 0.6f;
        float menuHeld;          // how long Start has been down
        string notice = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameSession.GameScene || mode != LoadSceneMode.Single) return;
            var go = new GameObject("GameMenu");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<GameMenu>();
        }

        IEnumerator Start()
        {
            ui = new MenuUi("GameMenuCanvas", 1000);
            ShowHomeButton();
            startedAt = Time.unscaledTime;
            while (SceneFlowHost.Instance == null || SceneFlowHost.Instance.Flow == null
                   || !SceneFlowHost.Instance.Flow.HasScene || SceneFlowHost.Instance.Flow.IsTransitioning
                   || EngineBootstrap.Engine == null)
                yield return null;
            bool newGame = GameSession.Loading == null && GameSession.Slot > 0;
            Dress();
            Restore();
            ready = true;

            if (!newGame) yield break;
            while (!CanSave) yield return null;   // after any opening conversation or cutscene
            Save(GameSession.Slot);               // so the new character shows in its slot
        }

        static PlayerController3D Player { get { return FindFirstObjectByType<PlayerController3D>(); } }

        void Dress()
        {
            var character = GameSession.Character;
            var catalog = CharacterCatalog.Load();
            var player = Player;
            if (character == null || catalog == null || player == null) return;

            var visuals = player.GetComponent<ArmorVisuals>();
            if (visuals == null) visuals = player.gameObject.AddComponent<ArmorVisuals>();
            var outfit = catalog.FindOutfit(character.outfitId);
            var hair = catalog.FindHair(character.hairId);
            visuals.SetLook(outfit == null ? null : outfit.prefab, CharacterCatalog.ColorFor(outfit, character.color),
                hair == null ? null : hair.prefab, hair == null ? Vector3.zero : hair.position, hair == null ? Vector3.zero : hair.rotation,
                character.height);

            var voice = catalog.FindVoice(character.voiceId);
            if (voice != null) player.gameObject.AddComponent<PlayerVoice>().Init(player, voice);
        }

        void Restore()
        {
            var data = GameSession.Loading;
            var map = MapsUnity.MapHost.Instance;
            if (map != null) map.LoadFog(data != null ? data.mapFog : new Maps.ExplorationSnapshot());
            if (data == null) return;
            GameSession.Loading = null;

            var player = Player;
            var s = data.player;
            if (player == null || s == null) return;
            var combat = player.GetComponent<PlayerCombat3D>();
            if (combat != null)
            {
                var c = combat.Combatant;
                c.Levels.Load(s.Level, s.Xp, s.SkillPoints, s.ParagonPoints);
                c.RefreshForLevel();
                c.Health.SetCurrent(s.Health);
            }
            RestoreSkills(s);
            player.Warp(new Vector3(s.PosX, s.PosY, s.PosZ));
            player.Core.FaceToward(Mathf.Sin(s.RotY * Mathf.Deg2Rad), Mathf.Cos(s.RotY * Mathf.Deg2Rad));
        }

        static void CaptureSkills(PlayerSave s)
        {
            var host = HemdawnSkillTreeHost.Instance;
            if (host == null) return;

            var tree = host.CaptureTree();
            if (tree != null)
                foreach (var r in tree.Ranks) { s.SkillIds.Add(r.Id); s.SkillRanks.Add(r.Rank); }

            var book = host.CaptureBook();
            if (book == null) return;
            s.HotbarSlots.AddRange(book.Slots);
            s.GrantedAbilities.AddRange(book.Granted);
        }

        static void RestoreSkills(PlayerSave s)
        {
            var host = HemdawnSkillTreeHost.Instance;
            if (host == null) return;

            var tree = new SkillTreeSave();
            if (s.SkillIds != null && s.SkillRanks != null)
                for (int i = 0; i < s.SkillIds.Count && i < s.SkillRanks.Count; i++)
                    tree.Ranks.Add(new SkillRankSave { Id = s.SkillIds[i], Rank = s.SkillRanks[i] });

            AbilityBookSave book = null;   // an older save has no hotbar: leave it alone
            if (s.HotbarSlots != null && s.HotbarSlots.Count > 0)
            {
                book = new AbilityBookSave();
                book.Slots.AddRange(s.HotbarSlots);
                if (s.GrantedAbilities != null) book.Granted.AddRange(s.GrantedAbilities);
            }
            host.Restore(tree, book);
        }

        bool CanSave
        {
            get
            {
                var e = EngineBootstrap.Engine;
                var host = SceneFlowHost.Instance;
                var player = Player;
                var combat = player == null ? null : player.GetComponent<PlayerCombat3D>();
                return ready && e != null && !e.Conversation.Active && !e.CutsceneActive && !e.InteractionBusy
                    && host != null && host.Flow != null && !host.Flow.IsTransitioning && (combat == null || !combat.IsDead);
            }
        }

        void Save(int slot)
        {
            try
            {
                var data = new GameData
                {
                    CurrentLevelName = SceneManager.GetActiveScene().name,
                    engine = EngineBootstrap.Engine.Save(),
                    player = new PlayerSave(),
                    character = GameSession.Character ?? new CharacterCreation.CharacterProfile(),
                    playSeconds = GameSession.PlayedBefore + (Time.unscaledTime - startedAt),
                    savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                };

                var player = Player;
                if (player != null)
                {
                    var t = player.transform.position;
                    data.player.PosX = t.x; data.player.PosY = t.y; data.player.PosZ = t.z;
                    data.player.RotY = player.Core.YawDegrees;
                    var combat = player.GetComponent<PlayerCombat3D>();
                    if (combat != null)
                    {
                        var c = combat.Combatant;
                        data.player.Level = c.Levels.Level; data.player.Xp = c.Levels.CurrentXp;
                        data.player.SkillPoints = c.Levels.SkillPoints; data.player.ParagonPoints = c.Levels.ParagonPoints;
                        data.player.Health = c.Health.Current;
                    }
                }

                CaptureSkills(data.player);

                var host = SceneFlowHost.Instance;
                var where = host.Flow.Snapshot();
                data.sceneId = (int)where.Current.Scene;
                data.spawnId = (int)where.Current.Spawn;
                foreach (var r in where.Returns) { data.returnScenes.Add((int)r.Scene); data.returnSpawns.Add((int)r.Spawn); }
                data.sceneState = host.State.Export();
                if (MapsUnity.MapHost.Instance != null) data.mapFog = MapsUnity.MapHost.Instance.SaveFog();

                GameSession.Slots.Write(slot, data);
                GameSession.Slot = slot;
                notice = "Saved to slot " + slot + ".";
            }
            catch (System.IO.IOException ex) { Failed(ex); }
            catch (UnauthorizedAccessException ex) { Failed(ex); }
        }

        void Failed(Exception ex)
        {
            Debug.LogException(ex, this);
            notice = "Save failed. See the console.";
        }

        void Update()
        {
            var e = EngineBootstrap.Engine;
            // Esc also closes the bag, the map and the skill tree, so only pause if none of them was open a frame ago.
            // A tap on Start opens the bag, so holding it is what reaches this menu. Once per hold.
            float before = menuHeld;
            menuHeld = GamepadInput.MenuHeld ? menuHeld + Time.unscaledDeltaTime : 0f;
            if (before < HoldSeconds && menuHeld >= HoldSeconds)
            {
                if (open) Resume();
                else if (ready && !SkillTreeMenu.IsOpen && !StatsMenu.IsOpen)
                {
                    if (UiBootstrap.Instance != null) UiBootstrap.Instance.CloseAll();   // the bag the press opened
                    MapsUnity.MinimapHud.CloseFullMap();
                    Pause();
                }
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (open) Resume();
                else if (!busyLastFrame && ready) Pause();
            }
            busyLastFrame = !open && (e != null && e.UiBlocking || SkillTreeMenu.IsOpen || StatsMenu.IsOpen || MapsUnity.MinimapHud.FullMapOpen);
        }

        void LateUpdate()
        {
            if (!open) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void ShowHomeButton()
        {
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.99f), 180, "");
            ui.Button(p, "Home (Esc)", Pause);
        }

        void Pause()
        {
            if (!open)
            {
                open = true;
                notice = "";
                Time.timeScale = 0f;
                PlayerInputSource3D.MenuOpen = true;
                var e = EngineBootstrap.Engine;
                // Only undo what this menu did: another panel may already be blocking input.
                blockedEngine = e != null && !e.UiBlocking;
                if (blockedEngine) e.UiBlocking = true;
            }
            Root();
        }

        void Resume()
        {
            GamepadInput.ClaimConfirm();   // the A that picked Resume must not also jump
            open = false;
            Time.timeScale = 1f;
            PlayerInputSource3D.MenuOpen = false;
            var e = EngineBootstrap.Engine;
            if (blockedEngine && e != null) e.UiBlocking = false;
            var input = FindFirstObjectByType<PlayerInputSource3D>();
            if (input != null && input.lockCursor) PlayerInputSource3D.ApplyCursor(true);
            ShowHomeButton();
        }

        void Root()
        {
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, "Paused");
            if (notice.Length > 0) ui.Label(p, notice, 24, TextAnchor.MiddleCenter);
            ui.Button(p, "Resume", Resume);
            ui.Button(p, CanSave ? "Save Game" : "Save Game (not during talk or cutscenes)",
                () => SlotsScreen.Show(ui, SlotPurpose.Save, (slot, old) => { Save(slot); Root(); }, Root), CanSave);
            ui.Button(p, "Load Game", () => SlotsScreen.Show(ui, SlotPurpose.Load,
                (slot, data) => ui.Confirm("Load slot " + slot + "? Unsaved progress is lost.", () => Leave(() => GameSession.Load(slot, data)), Root), Root));
            ui.Button(p, "Settings", () => SettingsScreen.Show(ui, Root));
            ui.Button(p, "Main Menu", () => ui.Confirm("Go to the main menu? Unsaved progress is lost.", () => Leave(GameSession.Home), Root));
            ui.FocusFirst();
        }

        /// <summary>Clears what outlives the scene, then goes. Loading uses it too, so nothing from this game leaks into the next.</summary>
        void Leave(Action then)
        {
            open = false;
            Time.timeScale = 1f;
            PlayerInputSource3D.MenuOpen = false;
            if (UiBootstrap.Instance != null) Destroy(UiBootstrap.Instance.gameObject);
            if (MapsUnity.MapHost.Instance != null) Destroy(MapsUnity.MapHost.Instance.gameObject);
            then();
        }

        void OnDestroy() { if (ui != null && ui.Root != null) Destroy(ui.Root.gameObject); }
    }
}

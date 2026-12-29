using System;
using System.Collections.Generic;
using CharacterCreation;
using GameUnity;
using UnityEngine;

namespace GameMenus
{
    /// <summary>Shown when a player joins: load a hero or make a new one. Time is paused while it is open.</summary>
    public sealed class JoinScreen : MonoBehaviour
    {
        static JoinScreen open;

        MenuUi ui;
        CreatorScreen creator;
        Transform stand;
        Action cancelled;
        int seat;
        bool atRoot, chosen, blockedEngine;

        public static void Open(int seat, Action cancelled)
        {
            if (open != null) return;   // the next player is asked after this one
            open = new GameObject("JoinScreen").AddComponent<JoinScreen>();
            open.seat = seat;
            open.cancelled = cancelled;
        }

        void Start()
        {
            ui = new MenuUi("JoinCanvas", 950);
            Time.timeScale = 0f;
            PlayerInputSource3D.MenuOpen = true;
            PlayerInputSource3D.ApplyCursor(false);
            var e = EngineBootstrap.Engine;
            blockedEngine = e != null && !e.UiBlocking;
            if (blockedEngine) e.UiBlocking = true;
            Root();
        }

        void Update()
        {
            if (atRoot && (Input.GetKeyDown(KeyCode.Escape) || AnyPadBack())) Cancel();
        }

        static bool AnyPadBack()
        {
#if ENABLE_INPUT_SYSTEM
            foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                if (pad.buttonEast.wasPressedThisFrame) return true;
#endif
            return false;
        }

        void Root()
        {
            atRoot = true;
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, "Player " + (seat + 1) + " joined");
            ui.Button(p, "Load a player", LoadList);
            bool room = PartySession.Roster.heroes.Count < HeroRoster.Max;
            ui.Button(p, room ? "Make a new one" : "Make a new one (roster full)", NewHero, room);
            ui.Button(p, "Cancel", Cancel);
            ui.FocusFirst();
        }

        void LoadList()
        {
            atRoot = false;
            Message("Loading...");
            PartySession.Source.Load(Show, error => { if (this != null) Message(error); });
        }

        void Show(IReadOnlyList<Hero> heroes)
        {
            if (this == null) return;   // closed while an online source was still loading
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, "Load a player");
            foreach (var hero in heroes)
            {
                if (PartySession.IsSeated(hero.id)) continue;
                var h = hero;
                ui.Button(p, h.profile.name, () => Pick(h));
            }
            ui.Button(p, "Back", Root);
            ui.FocusFirst();
        }

        void Message(string text)
        {
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, text);
            ui.Button(p, "Back", Root);
            ui.FocusFirst();
        }

        void NewHero()
        {
            var catalog = CharacterCatalog.Load();
            var cam = Camera.main;
            if (catalog == null || cam == null) return;
            atRoot = false;
            if (stand == null) stand = new GameObject("JoinStand").transform;
            stand.position = cam.transform.TransformPoint(new Vector3(0.9f, -1f, 3f));
            if (creator == null) creator = gameObject.AddComponent<CreatorScreen>();
            creator.Show(ui, catalog, stand, profile =>
            {
                var hero = PartySession.Roster.Add(profile, Guid.NewGuid().ToString("N"));
                PartySession.Save();
                Pick(hero);
            }, Root, "Join");
        }

        void Pick(Hero hero)
        {
            PartySession.Seat(seat, hero);
            chosen = true;
            Close();
        }

        void Cancel() { Close(); }

        void Close()
        {
            GamepadInput.ClaimConfirm();
            GamepadInput.ClaimBack();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            open = null;
            if (!chosen) cancelled?.Invoke();
            Time.timeScale = 1f;
            PlayerInputSource3D.MenuOpen = false;
            var e = EngineBootstrap.Engine;
            if (blockedEngine && e != null) e.UiBlocking = false;
            var input = FindFirstObjectByType<PlayerInputSource3D>();
            if (input != null && input.lockCursor) PlayerInputSource3D.ApplyCursor(true);
            if (stand != null) Destroy(stand.gameObject);
            if (ui != null && ui.Root != null) Destroy(ui.Root.gameObject);
        }
    }
}

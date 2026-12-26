using System;
using CharacterCreation;
using GameUnity;
using UnityEngine;
using UnityEngine.UI;

namespace GameMenus
{
    /// <summary>The camp menu: choose seats 2-4, make new heroes, remove old ones. Time is paused while it is open.</summary>
    public sealed class CampScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        MenuUi ui;
        CreatorScreen creator;
        Transform stand;
        bool atRoot, blockedEngine;

        public static void Open()
        {
            if (!IsOpen) new GameObject("CampScreen").AddComponent<CampScreen>();
        }

        void Start()
        {
            IsOpen = true;
            ui = new MenuUi("CampCanvas", 900);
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
            if (atRoot && (GamepadInput.Back || Input.GetKeyDown(KeyCode.Escape))) Close();
        }

        void Root()
        {
            atRoot = true;
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 720, "Camp");
            ui.Label(p, "Seat 1: your character", 24, TextAnchor.MiddleCenter);
            for (int i = 0; i < PartyLineup.Seats; i++) SeatButton(p, i);
            RefreshSeats(p);
            bool room = PartySession.Roster.heroes.Count < HeroRoster.Max;
            ui.Button(p, room ? "New hero" : "New hero (roster full)", NewHero, room);
            ui.Button(p, "Remove a hero", RemoveList);
            ui.Button(p, "Break camp", Close);
            ui.FocusFirst();
        }

        void SeatButton(Transform panel, int seat)
        {
            ui.Button(panel, "", () =>
            {
                PartySession.Lineup.Cycle(seat, PartySession.Roster);
                PartySeats.Revision++;
                RefreshSeats(panel);
            }).name = "Seat" + seat;
        }

        // Updated in place so a controller keeps its selection, and a swap shows on both seats.
        static void RefreshSeats(Transform panel)
        {
            for (int i = 0; i < PartyLineup.Seats; i++)
            {
                var button = panel.Find("Seat" + i);
                var hero = PartySession.Roster.Find(PartySession.Lineup.At(i));
                button.GetComponentInChildren<Text>().text = "Seat " + (i + 2) + ": " + (hero == null ? "empty" : hero.profile.name);
            }
        }

        void NewHero()
        {
            var catalog = CharacterCatalog.Load();
            var cam = Camera.main;
            if (catalog == null || cam == null) return;
            atRoot = false;
            if (stand == null) stand = new GameObject("CampStand").transform;
            stand.position = cam.transform.TransformPoint(new Vector3(0.9f, -1f, 3f));
            if (creator == null) creator = gameObject.AddComponent<CreatorScreen>();
            creator.Show(ui, catalog, stand, profile =>
            {
                PartySession.Roster.Add(profile, Guid.NewGuid().ToString("N"));
                PartySession.Save();
                Root();
            }, Root, "Save hero");
        }

        void RemoveList()
        {
            atRoot = false;
            ui.Clear();
            var p = ui.Panel(new Vector2(0.5f, 0.5f), 620, "Remove a hero");
            foreach (var hero in PartySession.Roster.heroes)
            {
                if (HeroRoster.IsStarter(hero.id)) continue;
                var h = hero;
                ui.Button(p, h.profile.name, () => ui.Confirm("Remove " + h.profile.name + "? This cannot be undone.", () =>
                {
                    PartySession.Roster.Remove(h.id);
                    PartySession.Lineup.Repair(PartySession.Roster);
                    PartySession.Save();
                    PartySeats.Revision++;
                    Root();
                }, Root));
            }
            ui.Button(p, "Back", Root);
            ui.FocusFirst();
        }

        void Close()
        {
            GamepadInput.ClaimConfirm();   // the press that closed the menu must not also jump or roll
            GamepadInput.ClaimBack();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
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

#if ENABLE_INPUT_SYSTEM
using JadedBelles.LocalPlayers;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Drop-in co-op for 3D scenes. Creates itself; no scene setup.
    /// Player one is the normal player. Each extra controller that presses Start picks or makes a hero,
    /// up to four players. Z/Select + Start leaves. There are no computer-played heroes.
    /// </summary>
    public sealed class LocalCoop : MonoBehaviour
    {
        const float ScreenRadius = 9f;      // how far a player can get from the middle of the players
        const float CatchUpDistance = 16f;  // a hero further than this from player one is moved back to them
        const float ZoomPerMeter = 0.7f;

        // See-through silhouette colours for players 2, 3 and 4 (player one is blue).
        static readonly Color[] GuestColors =
        {
            new Color(1f, 0.6f, 0.2f, 0.55f), new Color(0.4f, 1f, 0.4f, 0.55f), new Color(1f, 0.4f, 0.85f, 0.55f)
        };

        readonly GamepadJoiner joiner = new GamepadJoiner();
        readonly GuestPlayer3D[] guests = new GuestPlayer3D[PlayerRoster.MaxPlayers];
        PlayerController3D leader;
        Vector3 center;   // the middle of the human players
        int seen;         // PartySeats.Revision the guests were built from

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("LocalCoop");
            DontDestroyOnLoad(go);
            go.AddComponent<LocalCoop>();
        }

        // Once player one has a pad, menus and the hero read only that pad.
        void OnEnable()
        {
            GamepadInput.PrimaryPad = () => joiner.Roster.State(0) == SlotState.Empty
                ? UnityEngine.InputSystem.Gamepad.current : joiner.Pad(0);
        }

        void OnDisable() { GamepadInput.PrimaryPad = null; }

        void Update()
        {
            joiner.Tick();
            if (leader == null)
            {
                leader = FindAnyObjectByType<PlayerController3D>();
                if (leader == null) return;
                center = leader.transform.position;
                leader.limitMove = v => InFrame(leader.transform.position, v);
            }

            if (seen != PartySeats.Revision)   // a hero was removed: rebuild the guests
            {
                seen = PartySeats.Revision;
                for (int i = 1; i < PlayerRoster.MaxPlayers; i++) Remove(i);
            }

            Vector3 home = leader.transform.position, sum = home;
            // False while Bootstrap still has player one parked in the sky, during zone loads and mid-jump.
            bool onGround = leader.Core.Grounded;
            int humans = 1;

            for (int i = 1; i < PlayerRoster.MaxPlayers; i++)
            {
                var p = joiner.Pad(i);
                if (p != null && p.selectButton.isPressed && p.startButton.wasPressedThisFrame) joiner.Roster.Leave(i);

                if (joiner.Roster.State(i) == SlotState.Empty)
                {
                    Remove(i);
                    PartySeats.ClearSeat?.Invoke(i);
                    continue;
                }

                var guest = guests[i];
                if (guest == null)
                {
                    if (!onGround) continue;
                    if (PartySeats.HasHero != null && PartySeats.HasHero(i)) guests[i] = Spawn(i);
                    else if (joiner.Pad(i) != null && CanChoose())
                    {
                        int slot = i;
                        PartySeats.ChooseHero?.Invoke(slot, () => joiner.Roster.Leave(slot));
                    }
                    continue;
                }

                bool far = Vector3.Distance(guest.transform.position, home) > CatchUpDistance;
                if (far && onGround) { guest.Warp(Beside(i)); far = false; }
                guest.hold = far;   // don't fall forever while player one is somewhere not loaded yet
                if (far) continue;
                sum += guest.transform.position;
                humans++;
            }

            center = sum / humans;
            float spread = Vector3.Distance(home, center);
            for (int i = 1; i < PlayerRoster.MaxPlayers; i++)
                if (guests[i] != null && !guests[i].hold) spread = Mathf.Max(spread, Vector3.Distance(guests[i].transform.position, center));

            var rig = leader.cameraRig;
            if (rig != null)
            {
                rig.partyView = humans > 1;
                rig.groupOffset = center - home;
                rig.groupDistance = spread * ZoomPerMeter;
            }
        }

        static bool CanChoose()
        {
            var e = EngineBootstrap.Engine;
            return e != null && !PlayerInputSource3D.MenuOpen && !e.UiBlocking
                && !e.Conversation.Active && !e.CutsceneActive && !e.InteractionBusy;
        }

        // The seat's saved hero, animated by player one's controller.
        static void Dress(int slot, GuestPlayer3D guest, CharacterController from, Animator source)
        {
            var hero = PartySeats.BuildModel(slot, guest.transform);
            if (hero == null) return;
            hero.transform.localPosition = new Vector3(0f, from.center.y - from.height * 0.5f, 0f);
            foreach (var col in hero.GetComponentsInChildren<Collider>()) col.enabled = false;
            if (source != null)
            {
                hero.runtimeAnimatorController = source.runtimeAnimatorController;
                if (hero.avatar == null) hero.avatar = source.avatar;
            }
            hero.applyRootMotion = false;
            hero.fireEvents = false;
            guest.animator = hero;
        }

        void Remove(int slot)
        {
            if (guests[slot] == null) return;
            Destroy(guests[slot].gameObject);
            guests[slot] = null;
        }

        Vector3 InFrame(Vector3 position, Vector3 velocity)
        {
            PartyRules.KeepInFrame(position.x, position.z, center.x, center.z, ScreenRadius, ref velocity.x, ref velocity.z);
            return velocity;
        }

        // A spot on the ground next to player one. Falls back to player one's own spot near walls and ledges.
        Vector3 Beside(int slot)
        {
            Vector3 home = leader.transform.position;
            Vector3 spot = home + leader.modelRoot.right * (slot == 1 ? 1.5f : slot == 2 ? -1.5f : 3f);
            RaycastHit hit;
            if (!Physics.Linecast(home + Vector3.up, spot + Vector3.up, ~0, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(spot + Vector3.up, Vector3.down, out hit, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.05f;
            return home;
        }

        // A guest is a CharacterController plus the chosen hero's model.
        GuestPlayer3D Spawn(int slot)
        {
            var go = new GameObject("Player " + (slot + 1));
            go.transform.position = Beside(slot);
            go.layer = leader.gameObject.layer;

            var from = leader.GetComponent<CharacterController>();
            var cc = go.AddComponent<CharacterController>();
            cc.height = from.height;
            cc.radius = from.radius;
            cc.center = from.center;
            cc.slopeLimit = from.slopeLimit;
            cc.stepOffset = from.stepOffset;
            cc.skinWidth = from.skinWidth;   // the default is thicker and leaves a visible gap under the feet

            var guest = go.AddComponent<GuestPlayer3D>();
            guest.Setup(leader);
            go.AddComponent<SeeThroughWalls>().color = GuestColors[(slot - 1) % GuestColors.Length];
            guest.pad = () => joiner.Pad(slot);
            guest.limitMove = v => InFrame(go.transform.position, v);
            Dress(slot, guest, from, leader.animator);
            return guest;
        }
    }
}
#endif

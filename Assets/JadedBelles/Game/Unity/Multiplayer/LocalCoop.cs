#if ENABLE_INPUT_SYSTEM
using JadedBelles.LocalPlayers;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// X-Men Legends style party for 3D scenes. Creates itself; no scene setup.
    /// Four heroes, always. Player one is the normal player and owns menus and the camera.
    /// The computer plays the other three until someone presses Start to take one over.
    /// </summary>
    public sealed class LocalCoop : MonoBehaviour
    {
        const float ScreenRadius = 9f;      // how far a player can get from the middle of the players
        const float CatchUpDistance = 16f;  // a hero further than this from player one is moved back to them
        const float ZoomPerMeter = 0.7f;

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

            if (seen != PartySeats.Revision)   // the party changed at camp: rebuild the guests
            {
                seen = PartySeats.Revision;
                for (int i = 1; i < PlayerRoster.MaxPlayers; i++) Remove(i);
            }

            Vector3 home = leader.transform.position, sum = home;
            int humans = 1;

            for (int i = 1; i < PlayerRoster.MaxPlayers; i++)
            {
                var p = joiner.Pad(i);
                if (p != null && p.selectButton.isPressed && p.startButton.wasPressedThisFrame) joiner.Roster.Leave(i);

                // An empty seat has no hero, unless someone with a controller is sitting in it.
                if (joiner.Pad(i) == null && PartySeats.HasHero != null && !PartySeats.HasHero(i)) { Remove(i); continue; }
                if (guests[i] == null) guests[i] = Spawn(i);
                var guest = guests[i];
                guest.post = Beside(i);
                if (Vector3.Distance(guest.transform.position, home) > CatchUpDistance) guest.Warp(Beside(i));
                if (joiner.Pad(i) == null) continue;
                sum += guest.transform.position;
                humans++;
            }

            center = sum / humans;
            float spread = Vector3.Distance(home, center);
            for (int i = 1; i < PlayerRoster.MaxPlayers; i++)
                if (joiner.Pad(i) != null) spread = Mathf.Max(spread, Vector3.Distance(guests[i].transform.position, center));

            var rig = leader.cameraRig;
            if (rig != null)
            {
                rig.partyView = true;
                rig.groupOffset = center - home;
                rig.groupDistance = spread * ZoomPerMeter;
            }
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

        Vector3 Beside(int slot)
        {
            return leader.transform.position + leader.modelRoot.right * (slot == 2 ? -1.5f : 1.5f * (slot == 3 ? 2 : 1))
                   + Vector3.up * 0.5f;
        }

        // A guest is a CharacterController plus a stripped copy of player one's model.
        GuestPlayer3D Spawn(int slot)
        {
            var go = new GameObject("Player " + (slot + 1));
            go.SetActive(false);   // so the copied scripts never wake up
            go.transform.position = Beside(slot);
            go.layer = leader.gameObject.layer;

            var from = leader.GetComponent<CharacterController>();
            var cc = go.AddComponent<CharacterController>();
            cc.height = from.height;
            cc.radius = from.radius;
            cc.center = from.center;
            cc.slopeLimit = from.slopeLimit;
            cc.stepOffset = from.stepOffset;

            var guest = go.AddComponent<GuestPlayer3D>();
            var source = leader.animator;
            bool saved = PartySeats.HasHero != null && PartySeats.BuildModel != null && PartySeats.HasHero(slot);
            if (saved) { }   // built below, once the object is active
            else if (source != null && source.gameObject != leader.gameObject)
            {
                var model = Instantiate(source.gameObject, go.transform);
                model.transform.localPosition = leader.transform.InverseTransformPoint(source.transform.position);
                model.transform.localRotation = Quaternion.identity;
                foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(script);
                foreach (var col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                guest.animator = model.GetComponent<Animator>();
                guest.animator.applyRootMotion = false;
                guest.animator.fireEvents = false;
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = from.center;
            }

            guest.Setup(leader);
            guest.pad = () => joiner.Pad(slot);
            guest.limitMove = v => InFrame(go.transform.position, v);
            go.SetActive(true);
            if (saved) Dress(slot, guest, from, source);
            return guest;
        }
    }
}
#endif

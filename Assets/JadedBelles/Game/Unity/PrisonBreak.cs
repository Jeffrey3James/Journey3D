using System.Collections.Generic;
using Conversations;
using GameCore;
using GameModel;
using Quests;
using UnityEngine;
using B = GameModel.BouncingBobbiModel;

namespace GameUnity
{
    /// <summary>
    /// Runs Bouncing Bobbi's jail: arrests, the cell talk, the riot, the guards, body hiding, Joshua and the front door.
    /// It sits on the Prison_Wolfmoor prefab and finds its spots among the prefab's anchors. Each spot only works while its
    /// quest step is Active. The arrests and riot routes are stand-ins (hold still on the spot) until their minigames exist.
    /// </summary>
    public sealed class PrisonBreak : MonoBehaviour
    {
        public float guardHealth = 40f;
        public float joshuaHealth = 260f;

        sealed class Spot
        {
            public string step, hint;
            public Transform at;
            public float radius, hold, held;
            public System.Action<GameEngine> run;
            public System.Func<bool> wanted;   // null = whenever the step is Active
            public bool inside, done;
        }

        static readonly List<PrisonBreak> live = new List<PrisonBreak>();

        readonly List<Spot> spots = new List<Spot>();
        readonly List<EnemyController3D> guards = new List<EnemyController3D>();
        EnemyController3D joshua;
        GameObject bobbi, evidenceProp;
        bool haveEvidence;
        int blocksWon;

        /// <summary>For ObjectiveGuide: where to put the quest markers for a step the prison runs.</summary>
        public static void AddMarkers(string stepId, List<Transform> into)
        {
            foreach (var p in live)
            {
                foreach (var s in p.spots)
                    if (s.step == stepId && !s.done && (s.wanted == null || s.wanted())) into.Add(s.at);
                if (stepId == B.Steps.BeatGuards.Value)
                    foreach (var g in p.guards) if (g != null && !g.Dead) into.Add(g.transform);
                if (stepId == "bb_joshua" && p.joshua != null && !p.joshua.Dead) into.Add(p.joshua.transform);
            }
        }

        void OnEnable() { live.Add(this); }
        void OnDisable() { live.Remove(this); }

        void Start()
        {
            Arrest(B.Steps.ArrestTrespass, "Arrest_Trespass", "trespass", "Stay in the wolf pen until someone takes offence.");
            Arrest(B.Steps.ArrestPickpocket, "Arrest_Pickpocket", "pickpocket", "Stay close... and reach for that purse.");
            Arrest(B.Steps.ArrestOfficial, "Arrest_Official", "official", "Stand in the official's way and do not budge.");
            Add(B.Steps.ArrestTavern, Anchor("Arrest_Tavern"), 2f, 2f, "Make a scene at the Moor Inn.", e =>
            {
                e.PlayCutscene(B.CutsceneIds.TavernBrawl);
                ToCell(e);
            });

            Add(B.Steps.LocateBobbi, Anchor("Cell_Bobbi"), 2.2f, 0f, "",
                e => e.StartConversation(new ConversationId("bobbi_cell")));

            Add(B.Steps.RiotBribe, Anchor("Riot_Bribe"), 1.2f, 3f, "Slip the guard something to look away.",
                e => e.RaiseQuestEvent(B.StoryEvents.Riot, "bribe"));

            foreach (var cell in new[] { "Cell_Player", "Cell_Bobbi", "Riot_Frame" })
            {
                var spot = Add(B.Steps.RiotSelf, Anchor(cell), 1.5f, 2f, "Rally this cell block.", null);
                spot.run = e =>
                {
                    blocksWon++;
                    if (blocksWon >= 3) e.RaiseQuestEvent(B.StoryEvents.Riot, "self");
                    else e.ShowToast("Cell blocks with you: " + blocksWon + "/3");
                };
            }

            var evidence = new GameObject("Evidence").transform;
            evidence.SetParent(transform, false);
            evidence.localPosition = Anchor("Riot_Bribe").localPosition + new Vector3(14f, 0f, -2f);
            evidenceProp = Placeholder("Evidence prop", evidence, new Color(0.8f, 0.7f, 0.2f));
            evidenceProp.transform.localScale = Vector3.one * 0.3f;
            Add(B.Steps.RiotFrame, evidence, 1.2f, 1.5f, "Something here would look bad in the wrong pocket.", e =>
            {
                haveEvidence = true;
                e.ShowToast("Got it. Now plant it on someone.");
            }).wanted = () => !haveEvidence;
            Add(B.Steps.RiotFrame, Anchor("Riot_Frame"), 1.5f, 2f, "Plant it while he isn't looking.",
                e => e.RaiseQuestEvent(B.StoryEvents.Riot, "frame")).wanted = () => haveEvidence;

            Add(B.Steps.HideBody, Anchor("Hide_Body"), 1.5f, 2f, "Drag them behind the crates.",
                e => e.RaiseQuestEvent(B.StoryEvents.Hide, "body"));
            Add(B.Steps.WalkOut, Anchor("FrontDoor"), 2f, 0f, "",
                e => e.RaiseQuestEvent(ConditionTypes.Reach, B.Location.PrisonFrontDoor.Value));

            bobbi = Placeholder("Bobbi", Anchor("Cell_Bobbi"), new Color(0.25f, 0.55f, 0.5f));
        }

        void Update()
        {
            var e = EngineBootstrap.Engine;
            var player = PlayerCombat3D.Instance;
            if (e == null) return;

            bool here = Active(e, B.Steps.BouncingBobbi) && !Active(e, B.Steps.Escape);
            if (bobbi != null && bobbi.activeSelf != here) bobbi.SetActive(here);

            bool loose = !haveEvidence && Active(e, B.Steps.RiotFrame);
            if (evidenceProp != null && evidenceProp.activeSelf != loose) evidenceProp.SetActive(loose);

            if (guards.Count == 0 && Active(e, B.Steps.BeatGuards)) SpawnGuards();
            if (joshua == null && Active(e, "bb_joshua")) SpawnJoshua(e);

            if (player == null || e.UiBlocking || e.Conversation.Active) return;
            foreach (var s in spots)
            {
                if (s.done || !Active(e, s.step) || (s.wanted != null && !s.wanted())) { s.inside = false; s.held = 0f; continue; }
                var d = player.transform.position - s.at.position;
                if (d.x * d.x + d.z * d.z > s.radius * s.radius) { s.inside = false; s.held = 0f; continue; }

                bool entered = !s.inside;
                s.inside = true;
                if (entered && !string.IsNullOrEmpty(s.hint)) e.ShowToast(s.hint);
                if (s.hold <= 0f) { if (entered) s.run(e); }   // talks and doors: again only after stepping away
                else
                {
                    s.held += Time.deltaTime;
                    if (s.held >= s.hold) { s.done = true; s.run(e); }
                }
                break;   // one spot at a time
            }
        }

        static bool Active(GameEngine e, QuestId step) { return Active(e, step.Value); }
        static bool Active(GameEngine e, string step)
        {
            var node = e.Quests.Get(step);
            return node != null && node.State == NodeState.Active;
        }

        void Arrest(QuestId step, string anchor, string key, string hint)
        {
            Add(step, Anchor(anchor), 2f, 2f, hint, e =>
            {
                e.RaiseQuestEvent(B.StoryEvents.Arrest, key);
                ToCell(e);
            });
        }

        Spot Add(QuestId step, Transform at, float radius, float hold, string hint, System.Action<GameEngine> run)
        {
            var spot = new Spot { step = step.Value, at = at, radius = radius, hold = hold, hint = hint, run = run };
            spots.Add(spot);
            return spot;
        }

        void ToCell(GameEngine e)
        {
            var player = PlayerCombat3D.Instance;
            var body = player == null ? null : player.GetComponent<PlayerController3D>();
            if (body != null) body.Warp(Anchor("Cell_Player").position + Vector3.up * 0.1f);
            e.ShowToast("You wake up in a cell.");
        }

        void SpawnGuards()
        {
            for (int i = 1; i <= B.PrisonGuardCount; i++)
                guards.Add(SkojoldborgSpawn.Enemy(transform, B.EnemyKeys.PrisonGuard, Anchor("Guard_" + i).position,
                    guardHealth, new Color(0.45f, 0.3f, 0.2f), 25));
        }

        void SpawnJoshua(GameEngine e)
        {
            // In the corridor, between the player and the front door.
            var at = Vector3.Lerp(Anchor("Riot_Self").position, Anchor("FrontDoor").position, 0.5f);
            joshua = SkojoldborgSpawn.Enemy(transform, "joshua_jailer", at, joshuaHealth, new Color(0.3f, 0.1f, 0.1f), 200);
            joshua.transform.localScale = Vector3.one * 1.35f;
            e.ShowToast("Joshua, the Jailer: \"Nobody walks out of my jail.\"");
        }

        Transform Anchor(string id)
        {
            var found = transform.Find("Anchors/Anchor_" + id);
            if (found != null) return found;
            Debug.LogError("[Prison] Missing anchor " + id + ". Run Tools > Journey3D > Move Prison To Wolfmoor.", this);
            return transform;
        }

        static GameObject Placeholder(string name, Transform parent, Color color)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.name = name;
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            SkojoldborgSpawn.Paint(body.GetComponent<Renderer>(), color);
            return body;
        }
    }
}

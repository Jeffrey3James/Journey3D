using System.Text;
using Game.Abilities;
using Game.Combat;
using Game.Progression;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Loads the Hemdawn skill tree from hemdawn_skill_tree.json and gives the player a SkillTreeState on it, wired to PlayerAbilities
    /// so buying a node with an ability unlocks it. Put it on the same object as PlayerAbilities (or any scene object).
    ///
    /// The player is the anomaly (no primary affinity), so all five branches are open to them.
    /// The save system reads it with CaptureTree / CaptureBook and puts it back with Restore.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HemdawnSkillTreeHost : MonoBehaviour
    {
        [Tooltip("Drag hemdawn_skill_tree.json here (Game/Progression/SkillTree/Data).")]
        public TextAsset treeJson;

        [Header("Testing")]
        [Tooltip("Extra skill points handed out once, when the tree is built. 0 for normal play.")]
        public int bonusSkillPoints = 0;
        [Tooltip("Node ids to buy on start, in order (needs points and open gates). e.g. dawnbind_01")]
        public string[] investOnStart = new string[0];

        public static HemdawnSkillTreeHost Instance { get; private set; }
        public SkillTreeDef Tree { get; private set; }
        public SkillTreeState State { get; private set; }

        CombatantBase bound;
        SkillTreeSave pendingTree;   // a loaded save waiting for the tree to be built
        AbilityBookSave pendingBook;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var player = PlayerCombatLink.Combatant;
            if (player == null) return;   // the player is not in the scene yet
            if (State == null) Build(player);
            else if (player != bound) Rebind(player);
        }

        /// <summary>The bought nodes, for the save file. Null when there is nothing to report yet.</summary>
        public SkillTreeSave CaptureTree() { return pendingTree ?? (State != null ? State.ToSave() : null); }

        /// <summary>The hotbar and granted abilities, for the save file. Null when there are no abilities yet.</summary>
        public AbilityBookSave CaptureBook()
        {
            if (pendingBook != null) return pendingBook;
            var abilities = Abilities;
            return abilities != null ? abilities.Book.ToSave() : null;
        }

        /// <summary>Puts a loaded save back. Safe to call before the tree exists. Skill points are restored with the level, not here.</summary>
        public void Restore(SkillTreeSave tree, AbilityBookSave book)
        {
            pendingTree = tree;
            pendingBook = book;
            if (State != null) ApplyPending();
        }

        PlayerAbilities Abilities
        {
            get
            {
                var own = GetComponent<PlayerAbilities>();
                return own != null ? own : PlayerAbilities.Instance;
            }
        }

        // The tree goes first, so the hotbar can find the abilities it gives.
        void ApplyPending()
        {
            if (pendingTree != null)
            {
                int dropped = State.Load(pendingTree);
                if (dropped > 0) Debug.LogWarning(dropped + " saved skills are no longer in the tree.", this);
                pendingTree = null;
            }
            var abilities = Abilities;
            if (pendingBook != null && abilities != null)
            {
                abilities.Book.Load(pendingBook);
                pendingBook = null;
            }
        }

        // A new gameplay scene brings a new player object: move the bought skills over so their stat bonuses follow.
        void Rebind(CombatantBase player)
        {
            var ranks = State.ToSave();
            bound = player;
            State = new SkillTreeState(Tree, player.Levels, player.Stats);
            State.Load(ranks);   // does not touch skill points
            WatchResonances(player);

            var abilities = GetComponent<PlayerAbilities>() ?? PlayerAbilities.Instance;
            if (abilities != null) abilities.Bind(State);
        }

        void WatchResonances(CombatantBase player)
        {
            var state = State;
            state.Changed += () => Resonances.Apply(state, Tree, player.Stats);
            Resonances.Apply(state, Tree, player.Stats);
        }

        void Build(CombatantBase player)
        {
            if (treeJson == null) { Debug.LogError("HemdawnSkillTreeHost: assign hemdawn_skill_tree.json.", this); enabled = false; return; }

            var data = JsonUtility.FromJson<HemdawnTreeData>(treeJson.text);
            var result = HemdawnTreeImporter.Import(data, AbilityTreeLinks.CreateDefault());
            if (!result.Ok)
            {
                var sb = new StringBuilder("The skill tree data has problems:");
                for (int i = 0; i < result.Errors.Count && i < 10; i++) sb.Append("\n  ").Append(result.Errors[i]);
                Debug.LogError(sb.ToString(), this);
                enabled = false;
                return;
            }

            Tree = result.Tree;
            TierOneBuffs.AddTo(Tree);

            TierTwoBuffs.AddTo(Tree);
            TierThreeBuffs.AddTo(Tree);
            TierFourFiveBuffs.AddTo(Tree);

            // Anything with no ability and no stat effect is locked, so a point is never spent on nothing.
            var unbuilt = new System.Collections.Generic.HashSet<string>();
            foreach (var node in Tree.Nodes)
                if (node.Effects.Count == 0) unbuilt.Add(node.Id.Value);
            int lockedCount = ComingSoonLock.Apply(Tree, unbuilt);
            bound = player;

            if (bonusSkillPoints > 0)
            {
                var lv = player.Levels;
                lv.Load(lv.Level, lv.CurrentXp, lv.SkillPoints + bonusSkillPoints, lv.ParagonPoints);
            }

            State = new SkillTreeState(Tree, player.Levels, player.Stats);   // Primary null = the anomaly, all five branches
            WatchResonances(player);

            var abilities = GetComponent<PlayerAbilities>() ?? PlayerAbilities.Instance;
            if (abilities != null) abilities.Bind(State);
            else Debug.LogWarning("HemdawnSkillTreeHost: no PlayerAbilities in the scene, so nodes will not unlock abilities.", this);

            for (int i = 0; i < investOnStart.Length; i++)
            {
                if (string.IsNullOrEmpty(investOnStart[i])) continue;
                if (!State.Invest(new SkillId(investOnStart[i].Trim())))
                    Debug.LogWarning("Could not buy '" + investOnStart[i] + "': " + State.CanInvest(new SkillId(investOnStart[i].Trim())), this);
            }

            ApplyPending();

            Debug.Log("Hemdawn tree loaded: " + Tree.Nodes.Count + " nodes, " + result.AbilitiesLinked + " linked to abilities, " + lockedCount + " locked as coming soon.");
        }
    }
}

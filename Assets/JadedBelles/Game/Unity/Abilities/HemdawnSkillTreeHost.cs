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
    /// Saving the tree is not wired here yet: State.ToSave() / State.Load(save) are ready when the save system wants them.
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

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var player = PlayerCombatLink.Combatant;
            if (player == null) return;   // the player is not in the scene yet
            if (State == null) Build(player);
            else if (player != bound) Rebind(player);
        }

        // A new gameplay scene brings a new player object: move the bought skills over so their stat bonuses follow.
        void Rebind(CombatantBase player)
        {
            var ranks = State.ToSave();
            bound = player;
            State = new SkillTreeState(Tree, player.Levels, player.Stats);
            State.Load(ranks);   // does not touch skill points

            var abilities = GetComponent<PlayerAbilities>() ?? PlayerAbilities.Instance;
            if (abilities != null) abilities.Bind(State);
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

            var actives = new System.Collections.Generic.HashSet<string>();
            foreach (var branch in data.branches)
                foreach (var node in branch.nodes)
                    if (!string.Equals(node.type, "Buff", System.StringComparison.OrdinalIgnoreCase)) actives.Add(node.id);
            int lockedCount = ComingSoonLock.Apply(Tree, actives);
            bound = player;

            if (bonusSkillPoints > 0)
            {
                var lv = player.Levels;
                lv.Load(lv.Level, lv.CurrentXp, lv.SkillPoints + bonusSkillPoints, lv.ParagonPoints);
            }

            State = new SkillTreeState(Tree, player.Levels, player.Stats);   // Primary null = the anomaly, all five branches

            var abilities = GetComponent<PlayerAbilities>() ?? PlayerAbilities.Instance;
            if (abilities != null) abilities.Bind(State);
            else Debug.LogWarning("HemdawnSkillTreeHost: no PlayerAbilities in the scene, so nodes will not unlock abilities.", this);

            for (int i = 0; i < investOnStart.Length; i++)
            {
                if (string.IsNullOrEmpty(investOnStart[i])) continue;
                if (!State.Invest(new SkillId(investOnStart[i].Trim())))
                    Debug.LogWarning("Could not buy '" + investOnStart[i] + "': " + State.CanInvest(new SkillId(investOnStart[i].Trim())), this);
            }

            Debug.Log("Hemdawn tree loaded: " + Tree.Nodes.Count + " nodes, " + result.AbilitiesLinked + " linked to abilities, " + lockedCount + " locked as coming soon.");
        }
    }
}

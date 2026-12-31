using System.Collections;
using System.Collections.Generic;
using Game.Abilities;
using GameModel;
using Quests;
using UnityEngine;
using S = GameModel.SkojoldborgModel;

namespace GameUnity
{
    /// <summary>
    /// The fight in a tower: Cyprysis, Plavetus and Mes, with spells by how many towers are already cleared, so the
    /// first three can be done in any order. In the Weather tower (index 3) Captain Thornyell consumes them first.
    /// Put it under the tower's elites gate.
    /// </summary>
    public sealed class TowerSquadFight : MonoBehaviour
    {
        public int tower;
        public float engageRadius = 9f;

        static readonly string[] Keys = { S.EnemyKeys.Cyprysis, S.EnemyKeys.Plavetus, S.EnemyKeys.Mes };
        static readonly string[] Names = { "Cyprysis", "Plavetus", "Mes" };
        static readonly string[] Attacks = { AbilityIds.HammerStrike, AbilityIds.AuraBlade, AbilityIds.SpikeWall };

        readonly List<EnemyController3D> squad = new List<EnemyController3D>();
        bool started;

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            var player = PlayerCombat3D.Instance;
            if (engine == null || player == null) return;

            if (player.IsDead)
            {
                // Back to the checkpoint: whoever is still standing is fresh again.
                foreach (var e in squad)
                    if (e != null && e.gameObject.activeSelf && !e.Dead && !e.Combatant.Health.Invulnerable) e.Combatant.Health.SetFull();
                return;
            }
            if (started || (player.transform.position - transform.position).sqrMagnitude > engageRadius * engageRadius) return;
            started = true;
            if (tower == 3) StartCoroutine(Consume());
            else SpawnOfficers(engine);
        }

        int Cleared(GameCore.GameEngine engine)
        {
            int n = 0;
            for (int i = 0; i < 3; i++)
            {
                var step = engine.Quests.Get(S.Steps.TowerElites[i]);
                if (i != tower && step != null && step.State == NodeState.Completed) n++;
            }
            return n;
        }

        void SpawnOfficers(GameCore.GameEngine engine)
        {
            int cleared = Cleared(engine);
            var step = engine.Quests.Get(S.Steps.TowerElites[tower]);
            for (int i = 0; i < 3; i++)
            {
                var officer = SkojoldborgSpawn.Enemy(transform, Keys[i], transform.position + new Vector3((i - 1) * 3f, 0f, 0f), 25f, new Color(0.7f, 0.3f, 0.25f), 40);
                officer.name = Names[i];
                var retreat = officer.gameObject.AddComponent<Retreater>();
                retreat.questKey = S.EnemyKeys.Squad(tower);
                retreat.line = Names[i] + " retreats!";
                if (cleared >= 1)
                {
                    var spells = officer.gameObject.AddComponent<EnemySpells>();
                    if (cleared >= 2) spells.Give(Attacks[i], AbilityIds.AuraShield);
                    else spells.Give(Attacks[i]);
                }
                squad.Add(officer);
            }
        }

        IEnumerator Consume()
        {
            var engine = EngineBootstrap.Engine;
            var officers = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var o = SkojoldborgSpawn.Enemy(transform, Keys[i], transform.position + new Vector3((i - 1) * 3f, 0f, -1f), 25f, new Color(0.7f, 0.3f, 0.25f));
                o.Combatant.Health.Invulnerable = true;
                o.brain.enabled = false;
                officers.Add(o.transform);
            }
            var thornyell = SkojoldborgSpawn.Enemy(transform, S.EnemyKeys.ThornyellEmpowered, transform.position + Vector3.forward * 3f, 90f, new Color(0.45f, 0.15f, 0.5f), 200);
            thornyell.name = "Captain Thornyell";
            thornyell.Combatant.Health.Invulnerable = true;
            thornyell.brain.enabled = false;
            engine.ShowToast("Captain Thornyell turns on his own officers!");

            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                foreach (var o in officers) o.position = Vector3.MoveTowards(o.position, thornyell.transform.position, 2.5f * Time.deltaTime);
                yield return null;
            }
            foreach (var o in officers) Destroy(o.gameObject);

            thornyell.transform.localScale *= 1.3f;
            thornyell.Combatant.Health.Invulnerable = false;
            thornyell.brain.enabled = true;
            thornyell.gameObject.AddComponent<EnemySpells>().Give(AbilityIds.ChainWhip, AbilityIds.SpearWall, AbilityIds.ArmorPlate);
            var retreat = thornyell.gameObject.AddComponent<Retreater>();
            retreat.questKey = S.EnemyKeys.Squad(3);
            retreat.line = "Thornyell escapes into the fog to find Mary.";
            squad.Add(thornyell);
        }
    }
}

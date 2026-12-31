using System.Collections;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// An enemy that can't be killed: at its last point of health it gives XP, raises a Defeat quest event and gets away.
    /// </summary>
    [RequireComponent(typeof(EnemyController3D))]
    public sealed class Retreater : MonoBehaviour
    {
        [Tooltip("The Defeat key to raise. Empty = the enemy's own key.")]
        public string questKey = "";
        public string line = "";

        public bool Gone { get; private set; }
        EnemyController3D enemy;

        void Start()
        {
            enemy = GetComponent<EnemyController3D>();
            enemy.Combatant.Health.Floor = 1f;
        }

        void Update()
        {
            if (Gone || enemy == null || enemy.Combatant.Health.Current > 1.001f) return;
            Gone = true;
            enemy.Combatant.Health.Invulnerable = true;
            enemy.Weapon.CancelAttack();
            if (enemy.brain != null) enemy.brain.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                if (line.Length > 0) engine.ShowToast(line);
                engine.RaiseQuestEvent(GameModel.ConditionTypes.Defeat, questKey.Length > 0 ? questKey : enemy.key);
            }
            enemy.AwardXp();
            StartCoroutine(Fade());
        }

        IEnumerator Fade()
        {
            var from = transform.localScale;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(from, from * 0.05f, t / 1.2f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}

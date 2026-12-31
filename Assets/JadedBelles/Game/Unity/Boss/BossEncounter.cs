using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameUnity
{
    /// <summary>
    /// A boss fight: phases, health locked at each section until the phase change plays, legendary actions, and the
    /// pantry outside the room. EnemyController3D adds it to any boss (see BossBook). Add it by hand to tune the numbers.
    /// Legendary actions are written for Banyorp; other bosses get the bar, the phases and the pantry.
    /// </summary>
    public sealed partial class BossEncounter : MonoBehaviour
    {
        /// <summary>The fight in progress, for the health bar. Null when there is none.</summary>
        public static BossEncounter Current { get; private set; }

        [Header("Room (measured from where the boss stands)")]
        public float engageRadius = 12f;
        public float leaveRadius = 24f;
        public float maxWallDistance = 14f;
        public float fallbackHalfWidth = 9f;
        public Vector3 pantryOffset = new Vector3(0f, 0f, -15f);

        [Header("Banyorp's legendary actions")]
        public float firstActionDelay = 4f;
        public float phaseOneEvery = 8f;
        public float phaseTwoEvery = 6.5f;
        public float warnSeconds = 1.3f;
        public float wallDamage = 14f;
        public float brandDamage = 12f;
        public float eruptionDamage = 16f;
        public float ringDamage = 15f;

        public BossDef Def { get; private set; }
        public int Phase { get; private set; }
        public float Fraction { get { return enemy.Combatant.Health.Fraction; } }

        /// <summary>TODO cutscenes: the full intro and transformation cutscenes hook in here.</summary>
        public event System.Action Engaged, Transforming;

        EnemyController3D enemy;
        Vector3 home, homeScale;
        Transform arena;
        bool engaged, transforming;
        float nextAction;
        int actions;

        public void Init(EnemyController3D owner, BossDef def)
        {
            enemy = owner; Def = def;
            home = transform.position;
            homeScale = transform.localScale;

            if (def.Health > 0f) enemy.Combatant.Health.BaseMax = def.Health;
            enemy.Combatant.Health.SetFull();

            arena = new GameObject(def.Key + "_arena").transform;
            SceneManager.MoveGameObjectToScene(arena.gameObject, gameObject.scene);
            if (def.Key == "banyorp") BuildBanyorpRoom();
            BuildPantry();
            ResetFight();
        }

        void Update()
        {
            if (enemy == null) return;
            TickPantry();
            TickAura();

            if (enemy.Dead) { if (engaged) Disengage(); return; }

            float nearest = NearestPlayer();
            if (!engaged)
            {
                if (nearest <= engageRadius)
                {
                    engaged = true;
                    Current = this;
                    nextAction = firstActionDelay;
                    if (Engaged != null) Engaged();
                }
                return;
            }
            if (nearest > leaveRadius) { Disengage(); ResetFight(); return; }   // everyone left or fell

            if (Frozen || transforming) return;

            var health = enemy.Combatant.Health;
            if (Phase < Def.Sections - 1 && health.Fraction <= Def.FloorOf(Phase) + 0.001f)
            {
                StartCoroutine(Transformation());
                return;
            }

            if (Def.Key == "mary_the_fogger") { TickMary(); return; }
            if (Def.Key != "banyorp" || enemy.Combatant.IsStilled) return;
            nextAction -= Time.deltaTime;
            if (nextAction > 0f) return;
            nextAction = Phase == 0 ? phaseOneEvery : phaseTwoEvery;
            LegendaryAction(actions++);
        }

        static bool Frozen
        {
            get
            {
                var e = EngineBootstrap.Engine;
                return e != null && (e.UiBlocking || e.Conversation.Active);
            }
        }

        IEnumerator Transformation()
        {
            transforming = true;
            var health = enemy.Combatant.Health;
            health.Invulnerable = true;
            ClearHazards();
            enemy.Weapon.CancelAttack();
            if (enemy.brain != null) enemy.brain.enabled = false;
            if (Transforming != null) Transforming();
            Toast(Def.Name + (Def.Key == "mary_the_fogger" ? " changes her attack!" : " transforms!"));

            var target = homeScale * (Def.Key == "mary_the_fogger" ? 1f : 1f + 0.3f * (Phase + 1));
            var from = transform.localScale;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(from, target, t / 2.5f);
                Tint(Color.Lerp(Color.white, new Color(1f, 0.35f, 0.1f), t / 2.5f));
                yield return null;
            }

            Phase++;
            health.Floor = health.Max * Def.FloorOf(Phase);
            health.Invulnerable = false;
            if (Def.Key == "banyorp") { enemy.EquipWeapon(EnemyWeapons.TitanFury); ShowPhaseTwoRoom(); }
            if (enemy.brain != null) { enemy.brain.enabled = true; enemy.brain.Provoke(); }
            nextAction = 2.5f;
            actions = 0;
            transforming = false;
            if (Def.Key == "mary_the_fogger") EnterMaryPhase();
        }

        void ResetFight()
        {
            StopAllCoroutines();
            ClearHazards();
            transforming = false;
            Phase = 0;
            actions = 0;
            transform.localScale = homeScale;
            Tint(null);

            var health = enemy.Combatant.Health;
            health.Invulnerable = false;
            health.SetFull();
            health.Floor = health.Max * Def.FloorOf(0);
            if (Def.Key == "banyorp") { enemy.EquipWeapon(EnemyWeapons.TitanCleave); ShowPhaseOneRoom(); }
            if (enemy.brain != null) enemy.brain.enabled = true;

            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = home;
            if (cc != null) cc.enabled = true;
            if (Def.Key == "mary_the_fogger") ResetMary();
        }

        void Disengage()
        {
            engaged = false;
            StopAllCoroutines();
            ClearHazards();
            if (Current == this) Current = null;
            if (Def.Key == "mary_the_fogger") ClearMary();
        }

        // Switched off mid-fight (a step ended, the zone is unloading): drop the bar and the fire.
        void OnDisable()
        {
            if (Def != null && Def.Key == "mary_the_fogger") ClearMary();
            engaged = transforming = false;
            if (Current == this) Current = null;
            if (hazards != null) Destroy(hazards.gameObject);
            hazards = null;
            if (aura != null) aura.gameObject.SetActive(false);
        }

        void OnEnable() { if (arena != null && hazards == null) hazards = Group("Hazards"); }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (arena != null) Destroy(arena.gameObject);
        }

        float NearestPlayer()
        {
            float best = float.MaxValue;
            foreach (var p in Players())
            {
                if (p.IsDead) continue;
                var d = p.transform.position - home;
                d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
            }
            return best;
        }

        static PlayerCombat3D[] Players() { return FindObjectsByType<PlayerCombat3D>(FindObjectsSortMode.None); }

        void Tint(Color? color)
        {
            MaterialPropertyBlock block = null;
            if (color.HasValue)
            {
                block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color.Value);
                block.SetColor("_Color", color.Value);
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
        }

        static void Toast(string message)
        {
            var e = EngineBootstrap.Engine;
            if (e != null) e.ShowToast(message);
        }
    }
}

using System.Collections.Generic;
using Game.Abilities;
using Game.Core;
using UnityEngine;

namespace GameUnity
{
    /// <summary>Lets an enemy cast the same AbilityDef spells the player uses. Added from code.</summary>
    public sealed class EnemySpells : MonoBehaviour
    {
        public float every = 4f;

        readonly List<string> spells = new List<string>();
        readonly Dictionary<AbilityZone, GameObject> zones = new Dictionary<AbilityZone, GameObject>();
        EnemyController3D enemy;
        AbilityCaster caster;
        AuraField field;
        float next = 2f;
        int turn;

        public void Give(params string[] ids)
        {
            if (caster == null) Build();
            foreach (var id in ids) { caster.Book.Grant(id); spells.Add(id); }
        }

        void Build()
        {
            enemy = GetComponent<EnemyController3D>();
            var world = CombatWorld.Services;
            var services = new AbilityServices { Query = world != null ? world.Query : null };
            if (world != null) { services.Rng = world.Rng; services.Projectiles = world.Projectiles; }
            field = new AuraField(services);
            services.Field = field;
            field.Added += Show;
            field.Removed += Hide;
            caster = new AbilityCaster(enemy.Combatant, AbilityLibrary.Shared, services,
                new ManaPool(enemy.Combatant, 500f) { RegenPerSecond = 20f }, new AbilityBook(8));
            enemy.Combatant.Guard = hit => field.TryAbsorb(hit);
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (caster == null || enemy.Dead || (engine != null && (engine.UiBlocking || engine.Conversation.Active))) return;
            caster.Tick(Time.deltaTime);
            field.Tick(Time.deltaTime);

            var player = PlayerCombatLink.Combatant;
            next -= Time.deltaTime;
            if (next > 0f || player == null || !player.IsAlive || spells.Count == 0 || enemy.Combatant.IsStilled) return;
            var to = player.Position - enemy.Combatant.Position;
            if (to.Length > 8f) return;

            string id = spells[turn++ % spells.Count];
            next = every;
            if (caster.TryCast(id, to.Normalized) == CastFail.None && engine != null)
            {
                AbilityDef def;
                if (AbilityLibrary.Shared.TryGet(id, out def)) engine.ShowToast(name + " casts " + def.Name + "!");
            }
        }

        void Show(AbilityZone zone)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c);
            go.transform.position = new Vector3(zone.Center.X, transform.position.y + 0.1f, zone.Center.Y);
            go.transform.localScale = new Vector3(zone.Radius * 2f, 0.05f, zone.Radius * 2f);
            SkojoldborgSpawn.Paint(go.GetComponent<Renderer>(), new Color(0.6f, 0.5f, 0.9f));
            zones[zone] = go;
        }

        void Hide(AbilityZone zone)
        {
            GameObject go;
            if (zones.TryGetValue(zone, out go)) { Destroy(go); zones.Remove(zone); }
        }

        void OnDisable()
        {
            foreach (var go in zones.Values) if (go != null) Destroy(go);
            zones.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Abilities;
using Game.Combat;
using Game.Core;
using Game.Vfx;
using Game.Weapons;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Plays the combat effects by listening, so no combat code calls VFX: hits, heals, deaths, statuses, level ups,
    /// ability casts and projectiles. Sits next to the VfxDirector.
    /// </summary>
    public sealed class VfxCombatHooks : MonoBehaviour
    {
        /// <summary>Heals smaller than this show nothing, so regeneration does not sparkle every few frames.</summary>
        public float smallestHeal = 3f;

        sealed class Watched
        {
            public CombatantBase Body;
            public Transform Where;
            public int Anchor;
            public Action<float> Damaged, Healed;
            public Action Died;
            public Action<int, int> Levelled;
            public readonly Dictionary<int, VfxHandle> Statuses = new Dictionary<int, VfxHandle>();
            public bool Seen;
        }

        readonly Dictionary<CombatantBase, Watched> watched = new Dictionary<CombatantBase, Watched>();
        readonly List<CombatantBase> gone = new List<CombatantBase>();
        readonly List<int> ended = new List<int>();

        ProjectileManager projectiles;
        readonly Dictionary<int, VfxHandle> shots = new Dictionary<int, VfxHandle>();

        AbilityCaster caster;
        Transform casterBody;
        VfxHandle charging;
        VfxBolts bolts;
        AuraField field;
        readonly Dictionary<AbilityZone, VfxHandle> zones = new Dictionary<AbilityZone, VfxHandle>();
        string shieldAbility, shownShield;
        VfxHandle shield;
        VfxHandle holding;
        string holdingId;
        float heldCharge;
        VfxHandle imbue;
        string imbueId;
        Transform imbueOn;

        VfxSystem Effects { get { return VfxDirector.Instance.Effects; } }

        void Update()
        {
            if (VfxDirector.Instance == null) return;
            FindCombatants();
            TrackStatuses();
            HookProjectiles();
            HookCaster();
            TrackImbue();
            HookField();
            TrackHold();
            TrackShield();
            if (bolts != null) bolts.Tick(Time.deltaTime);
        }

        void OnDestroy()
        {
            foreach (var w in watched.Values) Unhook(w);
            watched.Clear();
            SetProjectiles(null);
            SetCaster(null, null);
            SetField(null);
        }

        // ------------------------------------------------------------------ characters

        // Polled: the players replace DamageableBehaviour's OnEnable, so they never show up in its Live list.
        void FindCombatants()
        {
            foreach (var w in watched.Values) w.Seen = false;

            var live = DamageableBehaviour.Live;
            for (int i = 0; i < live.Count; i++)
                if (live[i] != null) Watch(live[i].Damageable as CombatantBase, live[i].transform);

            var p3 = PlayerCombat3D.Instance;
            if (p3 != null && p3.isActiveAndEnabled) Watch(p3.Combatant, p3.transform);
            var p2 = PlayerCombat.Instance;
            if (p2 != null && p2.isActiveAndEnabled) Watch(p2.Combatant, p2.transform);

            foreach (var pair in watched) if (!pair.Value.Seen) gone.Add(pair.Key);
            for (int i = 0; i < gone.Count; i++)
            {
                var w = watched[gone[i]];
                Unhook(w);
                Effects.StopAnchor(w.Anchor, true);
                watched.Remove(gone[i]);
            }
            gone.Clear();
        }

        void Watch(CombatantBase body, Transform where)
        {
            if (body == null) return;
            Watched w;
            if (watched.TryGetValue(body, out w)) { w.Seen = true; return; }

            w = new Watched { Body = body, Where = where, Anchor = VfxDirector.Instance.Track(where), Seen = true };
            var it = w;
            w.Damaged = amount => Burst(VfxIds.Hit, it);
            w.Healed = amount => { if (amount >= smallestHeal) Burst(VfxIds.Heal, it); };
            w.Died = () => { Effects.StopAnchor(it.Anchor, true); Burst(VfxIds.Death, it); };
            body.Health.Damaged += w.Damaged;
            body.Health.Healed += w.Healed;
            body.Health.Died += w.Died;
            w.Levelled = (from, to) => Burst(VfxIds.LevelUp, it);
            body.Levels.LevelUp += w.Levelled;
            watched.Add(body, w);
        }

        void Unhook(Watched w)
        {
            w.Body.Health.Damaged -= w.Damaged;
            w.Body.Health.Healed -= w.Healed;
            w.Body.Health.Died -= w.Died;
            w.Body.Levels.LevelUp -= w.Levelled;
        }

        // Anchored, so it follows and the spam guard counts per character.
        void Burst(string id, Watched w)
        {
            if (w.Where == null) return;
            Effects.Play(new VfxRequest(id, Vfx.ToPoint(w.Where.position), w.Anchor));
        }

        // Checked, not listened to: StatusHost.Clear() (death, respawn) raises no Expired.
        void TrackStatuses()
        {
            foreach (var w in watched.Values)
            {
                ended.Clear();
                foreach (var pair in w.Statuses) if (!w.Body.Status.Has(pair.Key)) ended.Add(pair.Key);
                for (int i = 0; i < ended.Count; i++)
                {
                    Effects.Stop(w.Statuses[ended[i]]);
                    w.Statuses.Remove(ended[i]);
                }

                if (!w.Body.IsAlive || w.Where == null) continue;
                var names = w.Body.Status.Snapshot();
                for (int i = 0; i < names.Count; i++)
                {
                    int id;
                    if (!StatusIdByName.TryGetValue(names[i].Key, out id) || w.Statuses.ContainsKey(id)) continue;
                    w.Statuses[id] = Vfx.Attach(VfxIds.Status + "." + names[i].Key.ToLowerInvariant().Replace(' ', '_'), w.Where);
                }
            }
        }

        static Dictionary<string, int> statusIds;
        static Dictionary<string, int> StatusIdByName
        {
            get
            {
                if (statusIds != null) return statusIds;
                statusIds = new Dictionary<string, int>();
                for (int id = 1; id < 64; id++)
                {
                    StatusDef def;
                    if (StatusRegistry.Default.TryGet(id, out def)) statusIds[def.Name] = id;
                }
                return statusIds;
            }
        }

        // ------------------------------------------------------------------ projectiles

        void HookProjectiles()
        {
            var services = CombatWorld.Services;
            SetProjectiles(services != null ? services.Projectiles : null);
            if (projectiles == null) return;

            var active = projectiles.Active;
            for (int i = 0; i < active.Count; i++)
            {
                VfxHandle h;
                if (shots.TryGetValue(active[i].Id, out h)) Effects.Move(h, ShotPoint(active[i]), ShotDirection(active[i]));
            }
        }

        void SetProjectiles(ProjectileManager next)
        {
            if (next == projectiles) return;
            if (projectiles != null)
            {
                projectiles.Spawned -= OnShot;
                projectiles.Removed -= OnShotGone;
            }
            if (VfxDirector.Instance != null)
                foreach (var h in shots.Values) Effects.Stop(h, true);
            shots.Clear();
            projectiles = next;
            if (projectiles != null)
            {
                projectiles.Spawned += OnShot;
                projectiles.Removed += OnShotGone;
            }
        }

        static VfxPoint ShotPoint(Projectile p)
        {
            return CombatWorld.Is3D ? new VfxPoint(p.Position.X, ShotHeight(), p.Position.Y) : new VfxPoint(p.Position.X, p.Position.Y, 0f);
        }

        // Chest height over the player's ground, so shots still show on hills.
        static float ShotHeight()
        {
            var p = PlayerCombat3D.Instance;
            return p != null ? p.transform.position.y + 1f : 1f;
        }

        static VfxPoint ShotDirection(Projectile p)
        {
            return CombatWorld.Is3D ? new VfxPoint(p.Direction.X, 0f, p.Direction.Y) : new VfxPoint(p.Direction.X, p.Direction.Y, 0f);
        }

        void OnShot(Projectile p)
        {
            shots[p.Id] = Effects.Play(new VfxRequest { Id = VfxIds.Projectile, Position = ShotPoint(p), Direction = ShotDirection(p) });
        }

        void OnShotGone(Projectile p)
        {
            VfxHandle h;
            if (shots.TryGetValue(p.Id, out h)) { Effects.Stop(h); shots.Remove(p.Id); }
            Effects.Play(new VfxRequest(VfxIds.Impact, ShotPoint(p)));
        }

        // ------------------------------------------------------------------ abilities

        void HookCaster()
        {
            var p = PlayerAbilities.Instance;
            SetCaster(p != null ? p.Caster : null, p != null ? p.transform : null);
        }

        void SetCaster(AbilityCaster next, Transform body)
        {
            casterBody = body;
            if (next == caster) return;
            if (caster != null)
            {
                caster.CastStarted -= OnCastStarted;
                caster.Cast -= OnCast;
                caster.Targeted -= OnTargeted;
                caster.CastCancelled -= OnCastCancelled;
            }
            caster = next;
            if (caster != null)
            {
                caster.CastStarted += OnCastStarted;
                caster.Cast += OnCast;
                caster.Targeted += OnTargeted;
                caster.CastCancelled += OnCastCancelled;
            }
        }

        void OnCastStarted(AbilityDef def) { charging = Vfx.Attach(VfxIds.Charge + "." + def.Id, casterBody); }

        void OnCast(AbilityDef def) { Vfx.Stop(charging); }

        void OnTargeted(AbilityDef def, Vec2 aim, IList<Vec2> targets)
        {
            if (casterBody == null) return;
            var from = casterBody.position;
            bool is3D = CombatWorld.Is3D;
            Effects.Play(new VfxRequest
            {
                Id = VfxIds.Cast + "." + def.Id,
                Position = Vfx.ToPoint(from),
                Direction = is3D ? new VfxPoint(aim.X, 0f, aim.Y) : new VfxPoint(aim.X, aim.Y, 0f),
                Anchor = VfxDirector.Instance.Track(casterBody)
            });

            if (SpellVfx.Shields(def.Id))
            {
                shieldAbility = def.Id;
                shownShield = null;   // cast again: start the look over
            }
            if (!SpellVfx.MarksTargets(def.Id)) return;
            if (SpellVfx.Chains(def.Id)) Chain(def.Id, from, targets);
            if (bolts == null) bolts = new VfxBolts(Effects);
            var hand = is3D ? new VfxPoint(from.x, from.y + 1f, from.z) : Vfx.ToPoint(from);
            var points = new List<VfxPoint>(targets.Count);
            for (int i = 0; i < targets.Count; i++)
                points.Add(is3D ? new VfxPoint(targets[i].X, from.y + 1f, targets[i].Y) : new VfxPoint(targets[i].X, targets[i].Y, from.z));

            if (SpellVfx.Tethers(def.Id))
                for (int i = 0; i < points.Count; i++)
                    Effects.Play(new VfxRequest { Id = VfxIds.Link + "." + def.Id, Position = hand,
                        Direction = new VfxPoint(points[i].X - hand.X, points[i].Y - hand.Y, points[i].Z - hand.Z) });

            if (SpellVfx.Travels(def.Id))
            {
                // A charged shot is up to twice the size, by how long it was held.
                float scale = def.MaxChargeTime > 0f ? 1f + heldCharge : 1f;
                heldCharge = 0f;
                SpellShots.Launch(bolts, def.Id, hand, points, scale);
            }
            else
                for (int i = 0; i < points.Count; i++) Effects.Play(new VfxRequest(VfxIds.Strike + "." + def.Id, points[i]));
        }

        // Lightning jumps from the caster to the closest target, then on to the next closest from there.
        void Chain(string abilityId, Vector3 from, IList<Vec2> targets)
        {
            bool is3D = CombatWorld.Is3D;
            var at = is3D ? new Vector3(from.x, from.y + 1f, from.z) : from;
            var left = new List<Vec2>(targets);
            while (left.Count > 0)
            {
                int best = 0;
                float bestDistance = float.MaxValue;
                Vector3 next = at;
                for (int i = 0; i < left.Count; i++)
                {
                    var p = is3D ? new Vector3(left[i].X, from.y + 1f, left[i].Y) : new Vector3(left[i].X, left[i].Y, from.z);
                    float d = (p - at).sqrMagnitude;
                    if (d < bestDistance) { best = i; bestDistance = d; next = p; }
                }
                left.RemoveAt(best);
                Effects.Play(new VfxRequest { Id = VfxIds.Link + "." + abilityId, Position = Vfx.ToPoint(at), Direction = Vfx.ToPoint(next - at) });
                at = next;
            }
        }

        // Gathering energy while a charged spell's button is held.
        void TrackHold()
        {
            var abilities = PlayerAbilities.Instance;
            var def = abilities != null ? abilities.Holding : null;
            if (def != null) heldCharge = Mathf.Clamp01(abilities.HeldSeconds / def.MaxChargeTime);
            string id = def != null ? def.Id : null;
            if (id == holdingId) return;
            Vfx.Stop(holding);
            holdingId = id;
            holding = id != null ? Vfx.Attach(VfxIds.Charge + "." + id, casterBody) : default(VfxHandle);
        }

        // ------------------------------------------------------------------ ground zones

        void HookField()
        {
            var p = PlayerAbilities.Instance;
            SetField(p != null ? p.Field : null);
        }

        void SetField(AuraField next)
        {
            if (next == field) return;
            if (field != null)
            {
                field.Added -= OnZoneAdded;
                field.Removed -= OnZoneRemoved;
                field.Shot -= OnTurretShot;
            }
            foreach (var h in zones.Values) Vfx.Stop(h, true);
            zones.Clear();
            field = next;
            if (field != null)
            {
                field.Added += OnZoneAdded;
                field.Shot += OnTurretShot;
                field.Removed += OnZoneRemoved;
            }
        }

        void OnZoneAdded(AbilityZone zone)
        {
            var at = CombatWorld.Is3D
                ? new Vector3(zone.Center.X, casterBody != null ? casterBody.position.y : 0f, zone.Center.Y)
                : new Vector3(zone.Center.X, zone.Center.Y, 0f);
            // A turret's radius is its firing range, not its size.
            float scale = zone.Kind == ZoneKind.Turret ? 1f : zone.Radius;
            zones[zone] = Vfx.Play(VfxIds.Zone + "." + zone.Kind.ToString().ToLowerInvariant(), at, Vector3.zero, scale);
        }

        void OnTurretShot(AbilityZone zone, Vec2 target)
        {
            if (bolts == null) bolts = new VfxBolts(Effects);
            float ground = casterBody != null ? casterBody.position.y : 0f;
            bool is3D = CombatWorld.Is3D;
            var from = is3D ? new VfxPoint(zone.Center.X, ground + 1.2f, zone.Center.Y) : new VfxPoint(zone.Center.X, zone.Center.Y, 0f);
            var to = is3D ? new VfxPoint(target.X, ground + 1f, target.Y) : new VfxPoint(target.X, target.Y, 0f);
            bolts.Fire(VfxIds.Bolt + ".zone.turret", VfxIds.Strike + ".zone.turret", from, to);
        }

        // ------------------------------------------------------------------ shields

        void TrackShield()
        {
            bool up = shieldAbility != null && field != null && field.Shield > 0f && casterBody != null;
            string id = up ? VfxIds.Shield + "." + shieldAbility : null;
            if (id == shownShield) return;
            Vfx.Stop(shield);
            shownShield = id;
            shield = id != null ? Vfx.Attach(id, casterBody) : default(VfxHandle);
        }

        void OnZoneRemoved(AbilityZone zone)
        {
            VfxHandle h;
            if (!zones.TryGetValue(zone, out h)) return;
            Vfx.Stop(h);
            zones.Remove(zone);
        }

        // The element on the weapon: follows the held weapon, or the player when none is shown.
        void TrackImbue()
        {
            var abilities = PlayerAbilities.Instance;
            var state = abilities != null ? abilities.Imbue : null;
            string id = null;
            Transform on = null;
            if (state != null && state.Active)
            {
                id = VfxIds.Imbue + "." + state.Element.ToString().ToLowerInvariant();
                var combat = PlayerCombat3D.Instance;
                var held = combat != null && combat.Socket != null ? combat.Socket.Held : null;
                on = held != null ? held : abilities.transform;
            }
            if (id == imbueId && on == imbueOn) return;
            Vfx.Stop(imbue);
            imbueId = id;
            imbueOn = on;
            imbue = id != null ? Vfx.Attach(id, on) : default(VfxHandle);
        }

        void OnCastCancelled(AbilityDef def) { Vfx.Stop(charging); }
    }
}

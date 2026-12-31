using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// Ids for the abilities in AbilityLibrary. A skill node unlocks one by setting SkillNodeDef.AbilityId to the same text.
    /// The text is what saves store, so never change it once players have saves.
    /// </summary>
    public static class AbilityIds
    {
        public const string Stilldawn = "ability.stilldawn";   // Dawnbind pinnacle: time stop
        public const string Thread = "ability.thread";         // Dawnbind tier I
        public const string IronStance = "ability.iron_stance"; // Dawnward tier I
        public const string GuardBreak = "ability.guard_break";
        public const string StickyPalm = "ability.sticky_palm";
        public const string AuraShot = "ability.aura_shot";
        public const string TwinShot = "ability.twin_shot";
        public const string SnapFire = "ability.snap_fire";
        public const string AuraBlade = "ability.aura_blade";
        public const string HammerStrike = "ability.hammer_strike";
        public const string Pull = "ability.pull";
        public const string Tangle = "ability.tangle";
        public const string SparkTouch = "ability.spark_touch";
        public const string EmberEdge = "ability.ember_edge";
        public const string ChillTouch = "ability.chill_touch";
        public const string ShoulderCharge = "ability.shoulder_charge";
        public const string AnsweringBlock = "ability.answering_block";
        public const string ChargedShot = "ability.charged_shot";
        public const string SlickPatch = "ability.slick_patch";
        public const string DullTheEdge = "ability.dull_the_edge";
        public const string AuraShield = "ability.aura_shield";
        public const string SpikeWall = "ability.spike_wall";
        public const string AuraRope = "ability.aura_rope";
        public const string SteppingStone = "ability.stepping_stone";
        public const string Snare = "ability.snare";
        public const string Stoneskin = "ability.stoneskin";
        public const string GroundSlam = "ability.ground_slam";
        public const string RallyingShout = "ability.rallying_shout";
        public const string CounterStance = "ability.counter_stance";
        public const string FlameWave = "ability.flame_wave";
        public const string ShockChain = "ability.shock_chain";
        public const string BrittleFrost = "ability.brittle_frost";
        public const string CorrosionTouch = "ability.corrosion_touch";
        public const string MudStep = "ability.mud_step";
        public const string PiercingBolt = "ability.piercing_bolt";
        public const string ArcShot = "ability.arc_shot";
        public const string BounceShot = "ability.bounce_shot";
        public const string RapidFire = "ability.rapid_fire";
        public const string ScatterBurst = "ability.scatter_burst";
        public const string ArmorPlate = "ability.armor_plate";
        public const string SpearWall = "ability.spear_wall";
        public const string ChainWhip = "ability.chain_whip";
        public const string RootingCord = "ability.rooting_cord";
        public const string Web = "ability.web";
        public const string ManySkins = "ability.many_skins";
        public const string BoneMend = "ability.bone_mend";
        public const string WardensMantle = "ability.wardens_mantle";
        public const string MeteorFist = "ability.meteor_fist";
        public const string SteamBurst = "ability.steam_burst";
        public const string Rust = "ability.rust";
        public const string Quicksand = "ability.quicksand";
        public const string HomingShot = "ability.homing_shot";
        public const string ExplosiveRound = "ability.explosive_round";
        public const string Overcharge = "ability.overcharge";
        public const string ChainVolley = "ability.chain_volley";
        public const string Suppression = "ability.suppression";
        public const string Turret = "ability.turret";
        public const string Greatsword = "ability.greatsword";
        public const string SiegeCannon = "ability.siege_cannon";
        public const string ChainPull = "ability.chain_pull";
        public const string HeavyChains = "ability.heavy_chains";
        public const string GravityKnot = "ability.gravity_knot";
        public const string AnchorSelf = "ability.anchor_self"; // Dawnbind tier I
        public const string Taunt = "ability.taunt";
        public const string SecondWind = "ability.second_wind";
        public const string Lighten = "ability.lighten";
        public const string AuraBeam = "ability.aura_beam";
        public const string Barricade = "ability.barricade";
        public const string Staircase = "ability.staircase";
        public const string PuppetHand = "ability.puppet_hand";
        public const string LinkDamage = "ability.link_damage";
        public const string RopeSwing = "ability.rope_swing";
        public const string DisarmThread = "ability.disarm_thread";
        public const string SappingCord = "ability.sapping_cord";
        public const string Immovable = "ability.immovable";
        public const string DualImbue = "ability.dual_imbue";
        public const string MirrorSurface = "ability.mirror_surface";
        public const string Glassing = "ability.glassing";
        public const string GolemShell = "ability.golem_shell";
        public const string AuraBridge = "ability.aura_bridge";
        public const string MirrorShield = "ability.mirror_shield";
        public const string PillarCage = "ability.pillar_cage";
        public const string Puppetmaster = "ability.puppetmaster";
        public const string HoldFast = "ability.hold_fast";
        public const string FearThread = "ability.fear_thread";
        public const string MountainPosture = "ability.mountain_posture";
        public const string Rebound = "ability.rebound";
        public const string Fortress = "ability.fortress";
        public const string Colossus = "ability.colossus";
        public const string StandingDead = "ability.standing_dead";
        public const string FlashFreeze = "ability.flash_freeze";
        public const string LivingLightning = "ability.living_lightning";
        public const string MakeWeightless = "ability.make_weightless";
        public const string Overweight = "ability.overweight";
        public const string UnmakeArmor = "ability.unmake_armor";
        public const string Soften = "ability.soften";
        public const string Skyfall = "ability.skyfall";
        public const string SeekerSwarm = "ability.seeker_swarm";
        public const string SnipersHour = "ability.snipers_hour";
        public const string Overwatch = "ability.overwatch";
        public const string DawnLance = "ability.dawn_lance";
        public const string PhantomVolley = "ability.phantom_volley";
        public const string CrossTheHorizon = "ability.cross_the_horizon";
        public const string FortressWall = "ability.fortress_wall";
        public const string TitanGolem = "ability.titan_golem";
        public const string Dome = "ability.dome";
        public const string TrapField = "ability.trap_field";
        public const string Foundry = "ability.foundry";
        public const string BoundaryLine = "ability.boundary_line";
        public const string SealedRoom = "ability.sealed_room";
        public const string DraggingSeconds = "ability.dragging_seconds";
        public const string Delay = "ability.delay";
        public const string StasisThread = "ability.stasis_thread";
        public const string HeldBreath = "ability.held_breath";
        public const string BindingField = "ability.binding_field";
        public const string FrozenInstant = "ability.frozen_instant";
        public const string Pause = "ability.pause";
        public const string UnmovingRoom = "ability.unmoving_room";
        public const string QuietWorld = "ability.quiet_world";
        public const string OneHeldBreath = "ability.one_held_breath";
        public const string Horizonfall = "ability.horizonfall";
        public const string DaybreakDomain = "ability.daybreak_domain";
        public const string CinderPalm = "ability.cinder_palm";
        public const string Sunfall = "ability.sunfall";
        public const string FireNova = "ability.fire_nova";
        public const string Fireball = "ability.fireball";
        public const string AuraCleaver = "ability.aura_cleaver";
        public const string BindingLash = "ability.binding_lash";
        public const string AuraPulse = "ability.aura_pulse";   // Dawnreach tier I
    }

    /// <summary>Why a cast did not happen. None means it did (or can).</summary>
    public enum CastFail
    {
        None,
        UnknownAbility,   // no such ability in the registry
        NotUnlocked,      // the character has not earned it
        Dead,
        Stilled,          // a stilled caster cannot cast
        Busy,             // already in the middle of a cast
        OnCooldown,
        NotEnoughMana,
        NoTargets         // the ability needs someone to hit and nobody is in reach
    }

    /// <summary>The world services an ability needs. The host (Unity layer) fills these in once.</summary>
    public sealed class AbilityServices
    {
        /// <summary>"Who is inside this circle?" Same interface weapons use, so the same physics query serves both.</summary>
        public ITargetQuery Query;

        /// <summary>Optional. Null = nothing blocks sight.</summary>
        public ILineOfSight LineOfSight;

        public Random Rng = new Random();

        /// <summary>Optional. Where imbue abilities put their element; null = imbues do nothing.</summary>
        public WeaponImbue Imbue;

        /// <summary>Optional. Dashes and blocks need these from the host.</summary>
        public ICasterMover Mover;
        public PerfectGuard Guard;
        public AuraField Field;
        public ICasterBody Body;
        public ProjectileManager Projectiles;   // needed to stop or return shots

        /// <summary>Damage from abilities goes through the same Attack / Crit / Defense / Block rules as weapon hits.</summary>
        public DamagePipeline Damage = DamagePipeline.CreateDefault();

        /// <summary>How far past a selector's reach to ask the query, so big targets whose centre is just outside are still found.</summary>
        public float QueryPadding = 1f;
    }

    public interface ILineOfSight
    {
        bool HasLine(Vec2 from, Vec2 to);
    }

    /// <summary>Everything one cast carries. Effects read it; they never keep it (it is reused).</summary>
    public sealed class AbilityContext
    {
        public AbilityDef Def;
        public IWielder Caster;
        public AbilityServices Services;
        public Vec2 Aim;
        public float Charge;   // 0 = tapped, 1 = fully charged
        public float RangeScale = 1f;
        public float ArcScale = 1f;   // widens aimed shots
        public float ManaFraction;    // before this cast was paid for
        public readonly List<IDamageable> Targets = new List<IDamageable>();
        internal readonly List<IDamageable> Scratch = new List<IDamageable>();
    }

    /// <summary>One thing an ability does. Each implementation does exactly one thing; an ability stacks several.</summary>
    public interface IAbilityEffect
    {
        void Apply(AbilityContext ctx);
    }

    /// <summary>
    /// One ability, as plain data: who it hits (Selector) and what happens to them (Effects).
    /// Build it in code (see AbilityLibrary) or from a ScriptableObject in the Unity layer; nothing else needs to change.
    /// </summary>
    public sealed class AbilityDef
    {
        public readonly string Id;
        public string Name;
        public string Description;

        /// <summary>Set from the tree link; branch buffs (discounts, longer binds) read it. Null = no branch.</summary>
        public Game.Progression.AuraBranch? Branch;

        /// <summary>Optional number so a weapon on-hit proc (AbilityProcEffect, which speaks ints) can fire this ability. 0 = none.</summary>
        public int ProcId;

        public float ManaCost;
        public float Cooldown;

        /// <summary>Seconds between pressing the button and the effects landing. The cast can be interrupted in this time.</summary>
        public float CastTime;

        /// <summary>Above 0: hold the button to charge, up to this many seconds; release to cast.</summary>
        public float MaxChargeTime;

        /// <summary>true = the ability that ends a branch. The UI gives it a special slot or colour.</summary>
        public bool Pinnacle;

        /// <summary>true = refuse the cast (nothing spent) when the selector finds nobody. false = it fires anyway (self buffs).</summary>
        public bool RequireTargets;

        public TargetSelector Selector = new SelfSelector();
        public readonly List<IAbilityEffect> Effects = new List<IAbilityEffect>();

        public AbilityDef(string id, string name)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("An ability needs an id.", "id");
            Id = id;
            Name = name;
        }

        public AbilityDef Add(IAbilityEffect effect)
        {
            if (effect == null) throw new ArgumentNullException("effect");
            Effects.Add(effect);
            return this;
        }
    }

    public sealed class AbilityRegistry
    {
        private readonly Dictionary<string, AbilityDef> _byId = new Dictionary<string, AbilityDef>();
        private readonly Dictionary<int, AbilityDef> _byProc = new Dictionary<int, AbilityDef>();
        private readonly List<AbilityDef> _all = new List<AbilityDef>();

        public IList<AbilityDef> All { get { return _all; } }

        public AbilityRegistry Register(AbilityDef def)
        {
            if (def == null) throw new ArgumentNullException("def");
            if (_byId.ContainsKey(def.Id)) throw new ArgumentException("Duplicate ability id: " + def.Id);
            if (def.ProcId != 0 && _byProc.ContainsKey(def.ProcId)) throw new ArgumentException("Duplicate proc id: " + def.ProcId);
            _byId.Add(def.Id, def);
            if (def.ProcId != 0) _byProc.Add(def.ProcId, def);
            _all.Add(def);
            return this;
        }

        public bool TryGet(string id, out AbilityDef def)
        {
            if (id == null) { def = null; return false; }
            return _byId.TryGetValue(id, out def);
        }

        public bool TryGetByProc(int procId, out AbilityDef def) { return _byProc.TryGetValue(procId, out def); }

        /// <summary>One line per problem; empty means the content is sound. Run it at startup / in a content validator.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            for (int i = 0; i < _all.Count; i++)
            {
                var d = _all[i];
                if (string.IsNullOrEmpty(d.Name)) errors.Add(d.Id + ": has no name.");
                if (d.ManaCost < 0f || d.Cooldown < 0f || d.CastTime < 0f) errors.Add(d.Id + ": mana cost, cooldown and cast time cannot be negative.");
                if (d.Selector == null) errors.Add(d.Id + ": has no target selector.");
                if (d.Effects.Count == 0) errors.Add(d.Id + ": has no effects, so casting it does nothing.");
                for (int e = 0; e < d.Effects.Count; e++)
                    if (d.Effects[e] == null) errors.Add(d.Id + ": effect " + e + " is null.");
            }
            return errors;
        }
    }
}

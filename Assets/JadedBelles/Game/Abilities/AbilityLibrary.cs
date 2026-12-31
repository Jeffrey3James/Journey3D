using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// The abilities that exist so far. Every number here is a placeholder to tune (like the rest of the Hemdawn tree).
    /// Adding one = a new AbilityDef below, its id in AbilityIds, and the same id on the skill node that unlocks it.
    /// </summary>
    public static class AbilityLibrary
    {
        private static AbilityRegistry _shared;

        /// <summary>One shared registry for the whole game. Content is read-only after this is built.</summary>
        public static AbilityRegistry Shared { get { return _shared ?? (_shared = CreateDefault()); } }

        public static AbilityRegistry CreateDefault()
        {
            var r = new AbilityRegistry();

            // ---- Dawnbind pinnacle: STILLDAWN (time stop) ---------------------------------------------------------
            // "Tether every target in sight to a single moment: they freeze while you move freely."
            // Everything the caster can see within 18 units is Stilled for 6s. Frozen enemies do nothing; the damage they
            // take meanwhile is banked and lands in one lump when time resumes (see StatusDef.BanksDamage for the other option).
            r.Register(new AbilityDef(AbilityIds.Stilldawn, "Stilldawn")
            {
                Description = "Tether everything in sight to a single moment. They freeze; you do not.",
                Pinnacle = true,
                ManaCost = 80f,
                Cooldown = 90f,
                CastTime = 0.8f,
                RequireTargets = true,
                Selector = new RadiusSelector(18f, TargetTeam.Enemies, true)
            }.Add(new InflictStatus(StatusIds.Stilled, 6f)));

            // ---- Dawnbind tier I: Thread ----------------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.Thread, "Thread")
            {
                Description = "Tether the nearest enemy. It moves 15% slower for a few seconds.",
                ManaCost = 8f,
                Cooldown = 6f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = new NearestSelector { Range = 10f, RequireLineOfSight = true }
            }.Add(new InflictStatus(StatusIds.Slowed, 4f)));

            // ---- Dawnward tier I: Iron Stance -----------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.IronStance, "Iron Stance")
            {
                Description = "Brace for 3 seconds: your Defense rises sharply.",
                ManaCost = 10f,
                Cooldown = 12f
            }.Add(new InflictStatus(StatusIds.Braced, 3f, true)));

            // ---- Dawnbind tier I: Anchor Self, Taunt --------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.AnchorSelf, "Anchor Self")
            {
                Description = "Tether yourself to the ground: nothing can knock you back for 5 seconds.",
                ManaCost = 8f,
                Cooldown = 14f
            }.Add(new InflictStatus(StatusIds.Anchored, 5f, true)));

            r.Register(new AbilityDef(AbilityIds.Taunt, "Taunt")
            {
                Description = "Bind an enemy's attention: it comes for you.",
                ManaCost = 6f,
                Cooldown = 8f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = new NearestSelector { Range = 14f, RequireLineOfSight = true }
            }.Add(new InflictStatus(StatusIds.Taunted, 6f)));

            // ---- Tier II -------------------------------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.SecondWind, "Second Wind")
            { Description = "Recover 25% stamina.", ManaCost = 8f, Cooldown = 20f }.Add(new StaminaEffect(0.25f)));

            r.Register(new AbilityDef(AbilityIds.Lighten, "Lighten")
            { Description = "Weightless for 6 seconds.", ManaCost = 14f, Cooldown = 18f }.Add(new LightenEffect(6f)));

            r.Register(new AbilityDef(AbilityIds.AuraBeam, "Aura Beam")
            { Description = "A sustained beam where you face.", ManaCost = 22f, Cooldown = 12f, CastTime = 0.3f }.Add(new BeamEffect(5f, 2f)));

            r.Register(new AbilityDef(AbilityIds.Barricade, "Barricade")
            { Description = "A large wall for cover.", ManaCost = 18f, Cooldown = 14f, CastTime = 0.3f }.Add(new WallEffect(2.5f, 2f, 8f)));

            r.Register(new AbilityDef(AbilityIds.Staircase, "Staircase")
            { Description = "Forge three steps upward.", ManaCost = 16f, Cooldown = 14f, CastTime = 0.2f }.Add(new StairsEffect(8f)));

            r.Register(new AbilityDef(AbilityIds.PuppetHand, "Puppet Hand")
            {
                Description = "Walk a weak enemy where you face for 4 seconds.", ManaCost = 20f, Cooldown = 20f, CastTime = 0.3f,
                RequireTargets = true, Selector = new NearestWeakSelector { RequireLineOfSight = true }
            }.Add(new InflictStatus(StatusIds.Puppeted, 4f)));

            r.Register(new AbilityDef(AbilityIds.LinkDamage, "Link Damage")
            {
                Description = "Tethered enemies share half of the damage they take.", ManaCost = 18f, Cooldown = 18f,
                RequireTargets = true, Selector = new TetheredSelector { RequireLineOfSight = true }
            }.Add(new LinkEffect(6f)));

            r.Register(new AbilityDef(AbilityIds.RopeSwing, "Rope Swing")
            { Description = "Haul yourself forward on a tether.", ManaCost = 10f, Cooldown = 6f }.Add(new DashEffect(18f, 0.45f)));

            r.Register(new AbilityDef(AbilityIds.DisarmThread, "Disarm Thread")
            {
                Description = "Snag an enemy's weapon: it cannot attack for 4 seconds.", ManaCost = 16f, Cooldown = 16f, CastTime = 0.15f,
                RequireTargets = true, Selector = Near(8f)
            }.Add(new InflictStatus(StatusIds.Disarmed, 4f)));

            r.Register(new AbilityDef(AbilityIds.SappingCord, "Sapping Cord")
            {
                Description = "Halve an enemy's speed and recover 30% stamina.", ManaCost = 12f, Cooldown = 14f, CastTime = 0.1f,
                RequireTargets = true, Selector = Near(9f)
            }.Add(new InflictStatus(StatusIds.Shackled, 4f)).Add(new StaminaEffect(0.3f)));

            // ---- Tier III ------------------------------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.Immovable, "Immovable")
            { Description = "Nothing can knock you back for 5 seconds.", ManaCost = 10f, Cooldown = 18f }.Add(new InflictStatus(StatusIds.Anchored, 5f, true)));

            r.Register(new AbilityDef(AbilityIds.DualImbue, "Dual Imbue")
            { Description = "For 12 seconds a second element joins the first instead of replacing it.", ManaCost = 14f, Cooldown = 20f }.Add(new DualImbueEffect(12f)));

            r.Register(new AbilityDef(AbilityIds.MirrorSurface, "Mirror Surface")
            { Description = "Return projectiles for 4 seconds.", ManaCost = 18f, Cooldown = 16f }.Add(new WardEffect(2f, 4f, true)));

            r.Register(new AbilityDef(AbilityIds.Glassing, "Glassing")
            { Description = "Shatter your shield or walls into shards.", ManaCost = 12f, Cooldown = 10f }.Add(new GlassingEffect(30f, 4f)));

            r.Register(new AbilityDef(AbilityIds.GolemShell, "Golem Shell")
            { Description = "Forge a golem that fights for 20 seconds.", ManaCost = 30f, Cooldown = 40f, CastTime = 0.6f }.Add(new GolemEffect(20f)));

            r.Register(new AbilityDef(AbilityIds.AuraBridge, "Aura Bridge")
            { Description = "Forge a long bridge ahead.", ManaCost = 18f, Cooldown = 14f, CastTime = 0.3f }.Add(new BridgeEffect(10f)));

            r.Register(new AbilityDef(AbilityIds.MirrorShield, "Mirror Shield")
            { Description = "A shield that also returns projectiles.", ManaCost = 24f, Cooldown = 24f, CastTime = 0.2f }.Add(new ShieldEffect(30f, 6f)).Add(new WardEffect(2f, 6f, true)));

            r.Register(new AbilityDef(AbilityIds.PillarCage, "Pillar Cage")
            { Description = "Wall in the nearest enemy.", ManaCost = 22f, Cooldown = 20f, CastTime = 0.3f, RequireTargets = true, Selector = Near(10f) }.Add(new CageEffect(5f)));

            r.Register(new AbilityDef(AbilityIds.Puppetmaster, "Puppetmaster")
            { Description = "A normal enemy attacks its allies for 6 seconds.", ManaCost = 28f, Cooldown = 30f, CastTime = 0.4f, RequireTargets = true, Selector = new NearestWeakSelector { RequireLineOfSight = true } }.Add(new InflictStatus(StatusIds.Turned, 6f)).Add(new TurnEffect(6f)));

            r.Register(new AbilityDef(AbilityIds.HoldFast, "Hold Fast")
            { Description = "Stop projectiles in midair around you.", ManaCost = 18f, Cooldown = 16f }.Add(new WardEffect(4f, 5f, false)));

            r.Register(new AbilityDef(AbilityIds.FearThread, "Fear Thread")
            { Description = "Send an enemy fleeing for 4 seconds.", ManaCost = 18f, Cooldown = 16f, CastTime = 0.15f, RequireTargets = true, Selector = Near(9f) }.Add(new InflictStatus(StatusIds.Feared, 4f)));

            // ---- Added after playtesting --------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.CinderPalm, "Cinder Palm")
            { Description = "A burst of fire from your hand.", ManaCost = 8f, Cooldown = 3f, CastTime = 0.1f, RequireTargets = true, Selector = Cone(5f, 60f) }.Add(new DamageEffect(18f, DamageType.Fire)));

            r.Register(new AbilityDef(AbilityIds.Sunfall, "Sunfall")
            { Description = "Bring both fists down: damage and briefly pin everything around you.", ManaCost = 18f, Cooldown = 10f, CastTime = 0.3f, RequireTargets = true, Selector = Cone(5f, 360f) }.Add(new DamageEffect(22f, DamageType.Physical)).Add(new InflictStatus(StatusIds.Rooted, 1f)));

            r.Register(new AbilityDef(AbilityIds.FireNova, "Fire Nova")
            { Description = "A ring of fire around you.", ManaCost = 22f, Cooldown = 12f, CastTime = 0.25f, RequireTargets = true, Selector = Cone(6f, 360f) }.Add(new DamageEffect(28f, DamageType.Fire)));

            r.Register(new AbilityDef(AbilityIds.Fireball, "Fireball")
            { Description = "A heavy shot of fire.", ManaCost = 16f, Cooldown = 6f, CastTime = 0.4f, RequireTargets = true, Selector = Cone(14f, 30f, 1) }.Add(new DamageEffect(32f, DamageType.Fire)));

            r.Register(new AbilityDef(AbilityIds.AuraCleaver, "Aura Cleaver")
            { Description = "A wide swing with a great blade of aura.", ManaCost = 14f, Cooldown = 5f, CastTime = 0.25f, RequireTargets = true, Selector = Cone(4.5f, 150f) }.Add(new DamageEffect(34f)));

            r.Register(new AbilityDef(AbilityIds.BindingLash, "Binding Lash")
            { Description = "Lash up to three enemies and hold them.", ManaCost = 18f, Cooldown = 10f, CastTime = 0.2f, RequireTargets = true, Selector = Cone(10f, 90f, 3) }.Add(new DamageEffect(14f)).Add(new InflictStatus(StatusIds.Rooted, 2f)));

            // ---- Tiers IV and V ---------------------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.MountainPosture, "Mountain Posture")
            { Description = "Nearby enemies come for you and you take 40% less damage for 10 seconds.", ManaCost = 24f, Cooldown = 35f, CastTime = 0.2f, Selector = new RadiusSelector(10f, TargetTeam.Enemies, false) }.Add(new InflictStatus(StatusIds.Posture, 10f, true)).Add(new InflictStatus(StatusIds.Taunted, 10f)));

            r.Register(new AbilityDef(AbilityIds.Rebound, "Rebound")
            { Description = "Release half the damage taken in the last 6 seconds.", ManaCost = 18f, Cooldown = 14f }.Add(new ReboundEffect(5f)));

            r.Register(new AbilityDef(AbilityIds.Fortress, "Fortress")
            { Description = "12 seconds: immobile, 70% less damage, everything nearby comes for you.", ManaCost = 35f, Cooldown = 60f, CastTime = 0.3f, Selector = new RadiusSelector(12f, TargetTeam.Enemies, false) }.Add(new InflictStatus(StatusIds.Fortress, 12f, true)).Add(new InflictStatus(StatusIds.Taunted, 12f)));

            r.Register(new AbilityDef(AbilityIds.Colossus, "Colossus")
            { Description = "+40% health and damage for 15 seconds.", ManaCost = 40f, Cooldown = 60f, CastTime = 0.4f }.Add(new InflictStatus(StatusIds.Colossus, 15f, true)));

            r.Register(new AbilityDef(AbilityIds.StandingDead, "Standing Dead")
            { Description = "For 5 seconds your health cannot drop below 1.", ManaCost = 35f, Cooldown = 60f }.Add(new InflictStatus(StatusIds.Undying, 5f, true)));

            r.Register(new AbilityDef(AbilityIds.FlashFreeze, "Flash Freeze")
            { Description = "Freeze enemies around you.", ManaCost = 24f, Cooldown = 18f, CastTime = 0.2f, Selector = new RadiusSelector(6f, TargetTeam.Enemies, true) }.Add(new InflictStatus(StatusIds.Rooted, 3f)).Add(new InflictStatus(StatusIds.Chilled, 5f)));

            r.Register(new AbilityDef(AbilityIds.LivingLightning, "Living Lightning")
            { Description = "Dash through enemies as lightning.", ManaCost = 22f, Cooldown = 10f, Selector = new ConeSelector { Range = 8f, ArcDegrees = 30f } }.Add(new DashEffect(24f, 0.3f)).Add(new DamageEffect(30f, DamageType.Lightning)));

            r.Register(new AbilityDef(AbilityIds.MakeWeightless, "Make Weightless")
            { Description = "An enemy floats helpless for 3 seconds.", ManaCost = 20f, Cooldown = 16f, CastTime = 0.2f, Selector = Near(10f) }.Add(new InflictStatus(StatusIds.Rooted, 3f)).Add(new InflictStatus(StatusIds.Disarmed, 3f)));

            r.Register(new AbilityDef(AbilityIds.Overweight, "Overweight")
            { Description = "Crush a target: damaged and slowed.", ManaCost = 22f, Cooldown = 14f, CastTime = 0.25f, Selector = Near(10f) }.Add(new DamageEffect(30f)).Add(new InflictStatus(StatusIds.Shackled, 4f)));

            r.Register(new AbilityDef(AbilityIds.UnmakeArmor, "Unmake Armor")
            { Description = "An enemy takes 25% more damage for 8 seconds.", ManaCost = 18f, Cooldown = 18f, CastTime = 0.2f, Selector = Near(10f) }.Add(new InflictStatus(StatusIds.Unmade, 8f)));

            r.Register(new AbilityDef(AbilityIds.Soften, "Soften")
            { Description = "An enemy takes 40% more damage for 8 seconds.", ManaCost = 28f, Cooldown = 24f, CastTime = 0.3f, Selector = Near(10f) }.Add(new InflictStatus(StatusIds.Softened, 8f)));

            r.Register(new AbilityDef(AbilityIds.Skyfall, "Skyfall")
            { Description = "Rain bolts on the ground ahead.", ManaCost = 35f, Cooldown = 22f, CastTime = 0.6f }.Add(new PlaceEffect(ZoneKind.Rain, 8f, 4f, 3f)));

            r.Register(new AbilityDef(AbilityIds.SeekerSwarm, "Seeker Swarm")
            { Description = "Small shots seek every enemy in range.", ManaCost = 28f, Cooldown = 16f, CastTime = 0.3f, Selector = new RadiusSelector(12f, TargetTeam.Enemies, true) }.Add(new DamageEffect(14f)));

            r.Register(new AbilityDef(AbilityIds.SnipersHour, "Sniper's Hour")
            { Description = "One huge shot after an 8 second charge.", ManaCost = 45f, Cooldown = 30f, CastTime = 8f, Selector = Near(40f) }.Add(new DamageEffect(200f)));

            r.Register(new AbilityDef(AbilityIds.Overwatch, "Overwatch")
            { Description = "Fire on enemies near a point for 10 seconds.", ManaCost = 30f, Cooldown = 30f, CastTime = 0.3f }.Add(new PlaceEffect(ZoneKind.Turret, 3f, 9f, 10f)));

            r.Register(new AbilityDef(AbilityIds.DawnLance, "Dawn Lance")
            { Description = "A piercing lance across the battlefield.", ManaCost = 40f, Cooldown = 25f, CastTime = 0.8f, Selector = new ConeSelector { Range = 40f, ArcDegrees = 6f } }.Add(new DamageEffect(60f)));

            r.Register(new AbilityDef(AbilityIds.PhantomVolley, "Phantom Volley")
            { Description = "Shots arrive from every direction.", ManaCost = 45f, Cooldown = 30f, CastTime = 0.5f, Selector = new RadiusSelector(14f, TargetTeam.Enemies, false) }.Add(new DamageEffect(40f)));

            r.Register(new AbilityDef(AbilityIds.CrossTheHorizon, "Cross the Horizon")
            { Description = "A shot to a distant target.", ManaCost = 40f, Cooldown = 28f, CastTime = 1.5f, Selector = Near(80f) }.Add(new DamageEffect(90f)));

            r.Register(new AbilityDef(AbilityIds.FortressWall, "Fortress Wall")
            { Description = "Raise a huge wall.", ManaCost = 30f, Cooldown = 30f, CastTime = 0.5f }.Add(new WallEffect(3f, 6f, 12f)));

            r.Register(new AbilityDef(AbilityIds.TitanGolem, "Titan Golem")
            { Description = "Forge a large golem for 30 seconds.", ManaCost = 50f, Cooldown = 60f, CastTime = 1f }.Add(new GolemEffect(30f, 1.4f, 2.5f)));

            r.Register(new AbilityDef(AbilityIds.Dome, "Dome")
            { Description = "A shield that also stops projectiles around you.", ManaCost = 35f, Cooldown = 35f, CastTime = 0.4f }.Add(new ShieldEffect(80f, 10f)).Add(new WardEffect(4f, 10f, false)));

            r.Register(new AbilityDef(AbilityIds.TrapField, "Trap Field")
            { Description = "Set a ring of hidden snares.", ManaCost = 28f, Cooldown = 24f, CastTime = 0.4f }.Add(new RingEffect(ZoneKind.Snare, 3f, 6, 1f, 20f, false)));

            r.Register(new AbilityDef(AbilityIds.Foundry, "Foundry")
            { Description = "A structure that produces turrets.", ManaCost = 45f, Cooldown = 60f, CastTime = 0.8f }.Add(new PlaceEffect(ZoneKind.Foundry, 2f, 1f, 20f)));

            r.Register(new AbilityDef(AbilityIds.BoundaryLine, "Boundary Line")
            { Description = "A circle of walls around you for 5 seconds.", ManaCost = 30f, Cooldown = 30f, CastTime = 0.3f }.Add(new RingEffect(ZoneKind.Wall, 4f, 12, 1.1f, 5f, false)));

            r.Register(new AbilityDef(AbilityIds.SealedRoom, "Sealed Room")
            { Description = "Wall an enemy into a small arena.", ManaCost = 35f, Cooldown = 35f, CastTime = 0.5f, RequireTargets = true, Selector = Near(12f) }.Add(new RingEffect(ZoneKind.Wall, 4f, 12, 1.1f, 8f, true)));

            r.Register(new AbilityDef(AbilityIds.DraggingSeconds, "Dragging Seconds")
            { Description = "A target moves in slow motion for 5 seconds.", ManaCost = 18f, Cooldown = 14f, CastTime = 0.2f, Selector = Near(12f) }.Add(new InflictStatus(StatusIds.Shackled, 5f)));

            r.Register(new AbilityDef(AbilityIds.Delay, "Delay")
            { Description = "For 8 seconds, hits on you land 3 seconds late.", ManaCost = 20f, Cooldown = 25f }.Add(new InflictStatus(StatusIds.Delayed, 8f, true)));

            r.Register(new AbilityDef(AbilityIds.StasisThread, "Stasis Thread")
            { Description = "Freeze one target for 3 seconds.", ManaCost = 24f, Cooldown = 20f, CastTime = 0.2f, Selector = Near(12f) }.Add(new InflictStatus(StatusIds.Stilled, 3f)));

            r.Register(new AbilityDef(AbilityIds.HeldBreath, "Held Breath")
            { Description = "Stop an enemy's action mid-motion.", ManaCost = 12f, Cooldown = 8f, Selector = Near(12f) }.Add(new InflictStatus(StatusIds.Disarmed, 1.5f)));

            r.Register(new AbilityDef(AbilityIds.BindingField, "Binding Field")
            { Description = "Enemies in an area move 40% slower.", ManaCost = 28f, Cooldown = 24f, CastTime = 0.3f }.Add(new PlaceEffect(ZoneKind.Binding, 5f, 5f, 8f)));

            r.Register(new AbilityDef(AbilityIds.FrozenInstant, "Frozen Instant")
            { Description = "Stop all projectiles around you for 4 seconds.", ManaCost = 24f, Cooldown = 24f }.Add(new WardEffect(8f, 4f, false)));

            r.Register(new AbilityDef(AbilityIds.Pause, "Pause")
            { Description = "Stop one target for 5 seconds.", ManaCost = 35f, Cooldown = 30f, CastTime = 0.3f, Selector = Near(12f) }.Add(new InflictStatus(StatusIds.Stilled, 5f)));

            r.Register(new AbilityDef(AbilityIds.UnmovingRoom, "Unmoving Room")
            { Description = "Freeze everything close to you.", ManaCost = 45f, Cooldown = 45f, CastTime = 0.5f, Selector = new RadiusSelector(5f, TargetTeam.Enemies, true) }.Add(new InflictStatus(StatusIds.Stilled, 4f)));

            r.Register(new AbilityDef(AbilityIds.QuietWorld, "Quiet World")
            { Description = "Slow every enemy in sight to a crawl.", ManaCost = 50f, Cooldown = 60f, CastTime = 0.6f, Selector = new RadiusSelector(18f, TargetTeam.Enemies, true) }.Add(new InflictStatus(StatusIds.Hushed, 6f)));

            r.Register(new AbilityDef(AbilityIds.OneHeldBreath, "One Held Breath")
            { Description = "Full time stop on one target for 8 seconds.", ManaCost = 50f, Cooldown = 60f, CastTime = 0.6f, Selector = Near(14f) }.Add(new InflictStatus(StatusIds.Stilled, 8f)));

            r.Register(new AbilityDef(AbilityIds.Horizonfall, "Horizonfall")
            { Description = "One emission that nothing can block.", ManaCost = 80f, Cooldown = 90f, Pinnacle = true, CastTime = 1.2f, Selector = Near(200f) }.Add(new HorizonfallEffect(300f)));

            r.Register(new AbilityDef(AbilityIds.DaybreakDomain, "Daybreak Domain")
            { Description = "Forge a sealed arena with golem and turrets on your side.", ManaCost = 80f, Cooldown = 90f, Pinnacle = true, CastTime = 1f }.Add(new RingEffect(ZoneKind.Wall, 8f, 24, 1.1f, 15f, false)).Add(new PlaceEffect(ZoneKind.Binding, 0f, 8f, 15f)).Add(new PlaceEffect(ZoneKind.Turret, 5f, 9f, 15f)).Add(new GolemEffect(15f, 1f, 2f)));

            // ---- Dawnreach tier I: Aura Pulse -----------------------------------------------------------------------
            r.Register(new AbilityDef(AbilityIds.AuraPulse, "Aura Pulse")
            {
                Description = "A short burst around you that hurts and pushes enemies back.",
                ManaCost = 10f,
                Cooldown = 4f,
                CastTime = 0.15f,
                Selector = new RadiusSelector(3f)
            }.Add(new DamageEffect(6f, DamageType.Magic)).Add(new PushEffect(5f)));

            // dawnward_07
            r.Register(new AbilityDef(AbilityIds.GuardBreak, "Guard Break")
            {
                Description = "A heavy strike in front of you.",
                ManaCost = 15f,
                Cooldown = 8f,
                CastTime = 0.3f,
                RequireTargets = true,
                Selector = Cone(2.5f, 70f)
            }.Add(new BreakGuardEffect()).Add(new DamageEffect(18f, DamageType.Physical)));

            // dawnshift_06
            r.Register(new AbilityDef(AbilityIds.StickyPalm, "Sticky Palm")
            {
                Description = "Grab the closest enemy and hold it in place.",
                ManaCost = 12f,
                Cooldown = 10f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = Near(2f)
            }.Add(new InflictStatus(StatusIds.Rooted, 2f)));

            // dawnreach_01
            r.Register(new AbilityDef(AbilityIds.AuraShot, "Aura Shot")
            {
                Description = "A bolt of aura at the enemy you face.",
                ManaCost = 6f,
                Cooldown = 1.5f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = Cone(10f, 30f, 1)
            }.Add(new DamageEffect(8f)));

            // dawnreach_07
            r.Register(new AbilityDef(AbilityIds.TwinShot, "Twin Shot")
            {
                Description = "Two bolts in a spread.",
                ManaCost = 12f,
                Cooldown = 4f,
                CastTime = 0.15f,
                RequireTargets = true,
                Selector = Cone(9f, 60f, 2)
            }.Add(new DamageEffect(7f)));

            // dawnreach_09
            r.Register(new AbilityDef(AbilityIds.SnapFire, "Snap Fire")
            {
                Description = "A weak instant shot.",
                ManaCost = 3f,
                Cooldown = 0.6f,
                CastTime = 0f,
                RequireTargets = true,
                Selector = Cone(7f, 40f, 1)
            }.Add(new DamageEffect(3f)));

            // dawnforge_01
            r.Register(new AbilityDef(AbilityIds.AuraBlade, "Aura Blade")
            {
                Description = "Slash with a dagger of aura.",
                ManaCost = 6f,
                Cooldown = 1.5f,
                CastTime = 0.05f,
                RequireTargets = true,
                Selector = Cone(3f, 120f)
            }.Add(new DamageEffect(24f)));

            // dawnforge_07
            r.Register(new AbilityDef(AbilityIds.HammerStrike, "Hammer Strike")
            {
                Description = "One heavy hammer blow that knocks back.",
                ManaCost = 20f,
                Cooldown = 10f,
                CastTime = 0.6f,
                RequireTargets = true,
                Selector = Cone(2.8f, 100f)
            }.Add(new DamageEffect(24f, DamageType.Physical)).Add(new PushEffect(6f)));

            // dawnbind_03
            r.Register(new AbilityDef(AbilityIds.Pull, "Pull")
            {
                Description = "Yank the nearest enemy toward you.",
                ManaCost = 10f,
                Cooldown = 8f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = Near(8f)
            }.Add(new PushEffect(-6f)));

            // dawnbind_06
            r.Register(new AbilityDef(AbilityIds.Tangle, "Tangle")
            {
                Description = "Bind the legs of the nearest enemy.",
                ManaCost = 12f,
                Cooldown = 10f,
                CastTime = 0.2f,
                RequireTargets = true,
                Selector = Near(8f)
            }.Add(new InflictStatus(StatusIds.Rooted, 2.5f)));

            // dawnshift_01
            r.Register(new AbilityDef(AbilityIds.SparkTouch, "Spark Touch")
            {
                Description = "Shock on your weapon; hits chain to a nearby enemy.",
                ManaCost = 12f,
                Cooldown = 12f
            }.Add(new ImbueEffect(DamageType.Lightning, 8f)));

            // dawnshift_02
            r.Register(new AbilityDef(AbilityIds.EmberEdge, "Ember Edge")
            {
                Description = "Fire on your weapon; hits burn for 3 seconds.",
                ManaCost = 12f,
                Cooldown = 12f
            }.Add(new ImbueEffect(DamageType.Fire, 8f)));

            // dawnshift_03
            r.Register(new AbilityDef(AbilityIds.ChillTouch, "Chill Touch")
            {
                Description = "Cold on your weapon; hits slow by 20%.",
                ManaCost = 12f,
                Cooldown = 12f
            }.Add(new ImbueEffect(DamageType.Ice, 8f)));

            // dawnward_04
            r.Register(new AbilityDef(AbilityIds.ShoulderCharge, "Shoulder Charge")
            {
                Description = "Rush forward and knock one enemy back.",
                ManaCost = 12f,
                Cooldown = 8f,
                Selector = Cone(3f, 50f, 1)
            }.Add(new DashEffect(14f, 0.2f)).Add(new DamageEffect(6f, DamageType.Physical)).Add(new PushEffect(7f)));

            // dawnward_09
            r.Register(new AbilityDef(AbilityIds.AnsweringBlock, "Answering Block")
            {
                Description = "Block the next hit in a short window and return part of it.",
                ManaCost = 8f,
                Cooldown = 4f
            }.Add(new GuardEffect(0.6f)));

            // dawnreach_03
            r.Register(new AbilityDef(AbilityIds.ChargedShot, "Charged Shot")
            {
                Description = "Hold to charge, release to fire.",
                ManaCost = 14f,
                Cooldown = 3f,
                MaxChargeTime = 1.5f,
                RequireTargets = true,
                Selector = Cone(12f, 24f, 1)
            }.Add(new DamageEffect(10f) { ChargeBonus = 2f }));

            // dawnshift_05
            r.Register(new AbilityDef(AbilityIds.SlickPatch, "Slick Patch")
            {
                Description = "Turn the ground slick; enemies slip.",
                ManaCost = 12f,
                Cooldown = 10f,
                CastTime = 0.2f
            }.Add(new ZoneEffect(ZoneKind.Slick, 3f, 2f, 6f)));

            // dawnshift_09
            r.Register(new AbilityDef(AbilityIds.DullTheEdge, "Dull the Edge")
            {
                Description = "The nearest enemy hits 20% weaker.",
                ManaCost = 10f,
                Cooldown = 9f,
                CastTime = 0.1f,
                RequireTargets = true,
                Selector = Near(8f)
            }.Add(new InflictStatus(StatusIds.Dulled, 5f)));

            // dawnforge_02
            r.Register(new AbilityDef(AbilityIds.AuraShield, "Aura Shield")
            {
                Description = "A small shield that soaks damage.",
                ManaCost = 15f,
                Cooldown = 12f,
                CastTime = 0.2f
            }.Add(new ShieldEffect(20f, 8f)));

            // dawnforge_04
            r.Register(new AbilityDef(AbilityIds.SpikeWall, "Spike Wall")
            {
                Description = "A brief patch of spikes.",
                ManaCost = 16f,
                Cooldown = 12f,
                CastTime = 0.4f
            }.Add(new ZoneEffect(ZoneKind.Spikes, 2.5f, 1.5f, 5f)));

            // dawnforge_06
            r.Register(new AbilityDef(AbilityIds.AuraRope, "Aura Rope")
            {
                Description = "Pull an enemy to you. With nothing to catch, haul yourself forward.",
                ManaCost = 12f,
                Cooldown = 9f,
                CastTime = 0.2f,
                Selector = Cone(14f, 30f, 1)
            }.Add(new PushEffect(-9f)).Add(new GrappleEffect(18f, 0.35f)));

            // dawnforge_09
            r.Register(new AbilityDef(AbilityIds.SteppingStone, "Stepping Stone")
            {
                Description = "A platform in midair.",
                ManaCost = 10f,
                Cooldown = 8f,
                CastTime = 0.1f
            }.Add(new ZoneEffect(ZoneKind.Platform, 2f, 1f, 6f)));

            // dawnbind_05
            r.Register(new AbilityDef(AbilityIds.Snare, "Snare")
            {
                Description = "Plant a trap that roots.",
                ManaCost = 12f,
                Cooldown = 10f,
                CastTime = 0.3f
            }.Add(new ZoneEffect(ZoneKind.Snare, 2f, 1f, 20f)));

            // dawnward_11
            r.Register(new AbilityDef(AbilityIds.Stoneskin, "Stoneskin")
            {
                Description = "Harden your skin; slower, much tougher.",
                ManaCost = 15f,
                Cooldown = 16f
            }.Add(new InflictStatus(StatusIds.Stoneskin, 6f, true)));

            // dawnward_14
            r.Register(new AbilityDef(AbilityIds.GroundSlam, "Ground Slam")
            {
                Description = "Slam the earth and stagger nearby enemies.",
                ManaCost = 20f,
                Cooldown = 10f,
                RequireTargets = true,
                Selector = Cone(4f, 360f)
            }.Add(new DamageEffect(12f, DamageType.Physical)).Add(new InflictStatus(StatusIds.Rooted, 0.8f)));

            // dawnward_17
            r.Register(new AbilityDef(AbilityIds.RallyingShout, "Rallying Shout")
            {
                Description = "Recover 10% health and brace.",
                ManaCost = 20f,
                Cooldown = 20f
            }.Add(new HealPercentEffect(0.1f)).Add(new InflictStatus(StatusIds.Braced, 5f, true)));

            // dawnward_19
            r.Register(new AbilityDef(AbilityIds.CounterStance, "Counter Stance")
            {
                Description = "Take a hit in the stance to counter for 150%.",
                ManaCost = 14f,
                Cooldown = 9f
            }.Add(new GuardEffect(1f, 1.5f)));

            // dawnshift_11
            r.Register(new AbilityDef(AbilityIds.FlameWave, "Flame Wave")
            {
                Description = "A cone of fire.",
                ManaCost = 18f,
                Cooldown = 8f,
                RequireTargets = true,
                Selector = Cone(5f, 70f)
            }.Add(new DamageEffect(16f, DamageType.Fire)));

            // dawnshift_12
            r.Register(new AbilityDef(AbilityIds.ShockChain, "Shock Chain")
            {
                Description = "Lightning across 3 targets.",
                ManaCost = 18f,
                Cooldown = 8f,
                RequireTargets = true,
                Selector = Cone(7f, 360f, 3)
            }.Add(new DamageEffect(12f, DamageType.Lightning)));

            // dawnshift_13
            r.Register(new AbilityDef(AbilityIds.BrittleFrost, "Brittle Frost")
            {
                Description = "Freeze an enemy in place.",
                ManaCost = 16f,
                Cooldown = 12f,
                RequireTargets = true,
                Selector = Near(6f)
            }.Add(new InflictStatus(StatusIds.Rooted, 3f)).Add(new InflictStatus(StatusIds.Brittle, 3f)));

            // dawnshift_14
            r.Register(new AbilityDef(AbilityIds.CorrosionTouch, "Corrosion Touch")
            {
                Description = "Eat armor: the enemy takes 10% more.",
                ManaCost = 10f,
                Cooldown = 8f,
                RequireTargets = true,
                Selector = Near(2.5f)
            }.Add(new InflictStatus(StatusIds.Sundered, 8f)));

            // dawnshift_17
            r.Register(new AbilityDef(AbilityIds.MudStep, "Mud Step")
            {
                Description = "Turn the ground to mud.",
                ManaCost = 14f,
                Cooldown = 12f
            }.Add(new ZoneEffect(ZoneKind.Mud, 3f, 3f, 7f)));

            // dawnreach_11
            r.Register(new AbilityDef(AbilityIds.PiercingBolt, "Piercing Bolt")
            {
                Description = "Passes through up to 3 enemies.",
                ManaCost = 14f,
                Cooldown = 5f,
                RequireTargets = true,
                Selector = Cone(12f, 12f, 3)
            }.Add(new DamageEffect(13f, DamageType.Magic)));

            // dawnreach_12
            r.Register(new AbilityDef(AbilityIds.ArcShot, "Arc Shot")
            {
                Description = "Lob a shot over cover.",
                ManaCost = 12f,
                Cooldown = 4f,
                RequireTargets = true,
                Selector = new ConeSelector { Range = 11f, ArcDegrees = 30f, MaxTargets = 1 }
            }.Add(new DamageEffect(11f, DamageType.Magic)));

            // dawnreach_13
            r.Register(new AbilityDef(AbilityIds.BounceShot, "Bounce Shot")
            {
                Description = "Ricochets between targets.",
                ManaCost = 16f,
                Cooldown = 6f,
                RequireTargets = true,
                Selector = Cone(10f, 90f, 3)
            }.Add(new DamageEffect(10f, DamageType.Magic)));

            // dawnreach_14
            r.Register(new AbilityDef(AbilityIds.RapidFire, "Rapid Fire")
            {
                Description = "Five quick shots at one enemy.",
                ManaCost = 20f,
                Cooldown = 8f,
                RequireTargets = true,
                Selector = Cone(9f, 30f, 1)
            }.Add(new DamageEffect(4f, DamageType.Magic)).Add(new DamageEffect(4f, DamageType.Magic)).Add(new DamageEffect(4f, DamageType.Magic)).Add(new DamageEffect(4f, DamageType.Magic)).Add(new DamageEffect(4f, DamageType.Magic)));

            // dawnreach_19
            r.Register(new AbilityDef(AbilityIds.ScatterBurst, "Scatter Burst")
            {
                Description = "Wide spread, strong up close.",
                ManaCost = 18f,
                Cooldown = 7f,
                RequireTargets = true,
                Selector = Cone(4f, 100f)
            }.Add(new DamageEffect(18f, DamageType.Magic)));

            // dawnforge_11
            r.Register(new AbilityDef(AbilityIds.ArmorPlate, "Armor Plate")
            {
                Description = "Forge armor that soaks heavy damage.",
                ManaCost = 25f,
                Cooldown = 20f
            }.Add(new ShieldEffect(45f, 12f)));

            // dawnforge_16
            r.Register(new AbilityDef(AbilityIds.SpearWall, "Spear Wall")
            {
                Description = "A rank of spears in front of you.",
                ManaCost = 18f,
                Cooldown = 9f,
                RequireTargets = true,
                Selector = Cone(4f, 60f)
            }.Add(new DamageEffect(18f, DamageType.Physical)));

            // dawnforge_18
            r.Register(new AbilityDef(AbilityIds.ChainWhip, "Chain Whip")
            {
                Description = "Lash at range with forged chain.",
                ManaCost = 14f,
                Cooldown = 6f,
                RequireTargets = true,
                Selector = Cone(6f, 50f)
            }.Add(new DamageEffect(12f, DamageType.Physical)).Add(new PushEffect(3f)));

            // dawnbind_11
            r.Register(new AbilityDef(AbilityIds.RootingCord, "Rooting Cord")
            {
                Description = "Root an enemy fully.",
                ManaCost = 14f,
                Cooldown = 12f,
                RequireTargets = true,
                Selector = Near(9f)
            }.Add(new InflictStatus(StatusIds.Rooted, 3f)));

            // dawnbind_13
            r.Register(new AbilityDef(AbilityIds.Web, "Web")
            {
                Description = "Strands that slow everyone in them.",
                ManaCost = 18f,
                Cooldown = 14f
            }.Add(new ZoneEffect(ZoneKind.Web, 4f, 3f, 8f)));

            // dawnshift_50
            r.Register(new AbilityDef(AbilityIds.ManySkins, "Many Skins")
            {
                Description = "Take the werewolf form for 20 seconds.",
                ManaCost = 40f,
                Cooldown = 60f,
                Pinnacle = true
            }.Add(new InflictStatus(StatusIds.Beast, 20f, true)));

            // dawnward_24
            r.Register(new AbilityDef(AbilityIds.BoneMend, "Bone Mend")
            {
                Description = "Heal 20% over 8 seconds.",
                ManaCost = 22f,
                Cooldown = 25f
            }.Add(new MendEffect(0.2f, 8f)));

            // dawnward_25
            r.Register(new AbilityDef(AbilityIds.WardensMantle, "Warden's Mantle")
            {
                Description = "A great shield for 8 seconds.",
                ManaCost = 30f,
                Cooldown = 28f
            }.Add(new ShieldEffect(30f, 8f)));

            // dawnward_28
            r.Register(new AbilityDef(AbilityIds.MeteorFist, "Meteor Fist")
            {
                Description = "Hold to charge; a heavy punch and shockwave.",
                ManaCost = 30f,
                Cooldown = 18f,
                MaxChargeTime = 1.5f,
                RequireTargets = true,
                Selector = Cone(3.5f, 360f)
            }.Add(new DamageEffect(18f, DamageType.Physical) { ChargeBonus = 1.5f }).Add(new PushEffect(8f)));

            // dawnshift_22
            r.Register(new AbilityDef(AbilityIds.SteamBurst, "Steam Burst")
            {
                Description = "A blinding cloud; enemies hit weaker.",
                ManaCost = 20f,
                Cooldown = 14f,
                RequireTargets = true,
                Selector = Cone(5f, 360f)
            }.Add(new DamageEffect(6f, DamageType.Fire)).Add(new InflictStatus(StatusIds.Dulled, 5f)));

            // dawnshift_23
            r.Register(new AbilityDef(AbilityIds.Rust, "Rust")
            {
                Description = "Corrode armor and weapon.",
                ManaCost = 24f,
                Cooldown = 18f,
                RequireTargets = true,
                Selector = Near(6f)
            }.Add(new InflictStatus(StatusIds.Sundered, 8f)).Add(new InflictStatus(StatusIds.Dulled, 8f)));

            // dawnshift_25
            r.Register(new AbilityDef(AbilityIds.Quicksand, "Quicksand")
            {
                Description = "Sand that drags at everyone in it.",
                ManaCost = 26f,
                Cooldown = 20f
            }.Add(new ZoneEffect(ZoneKind.Web, 4f, 3.5f, 8f)));

            // dawnreach_21
            r.Register(new AbilityDef(AbilityIds.HomingShot, "Homing Shot")
            {
                Description = "Finds the nearest enemy.",
                ManaCost = 14f,
                Cooldown = 5f,
                RequireTargets = true,
                Selector = new NearestSelector { Range = 13f }
            }.Add(new DamageEffect(14f, DamageType.Magic)));

            // dawnreach_22
            r.Register(new AbilityDef(AbilityIds.ExplosiveRound, "Explosive Round")
            {
                Description = "Bursts on impact.",
                ManaCost = 24f,
                Cooldown = 9f,
                RequireTargets = true,
                Selector = Cone(11f, 30f, 1)
            }.Add(new SplashEffect(18f, 3f)));

            // dawnreach_24
            r.Register(new AbilityDef(AbilityIds.Overcharge, "Overcharge")
            {
                Description = "Hold to charge a huge piercing shot.",
                ManaCost = 45f,
                Cooldown = 15f,
                MaxChargeTime = 2f,
                RequireTargets = true,
                Selector = Cone(14f, 14f)
            }.Add(new DamageEffect(20f) { ChargeBonus = 2f }));

            // dawnreach_25
            r.Register(new AbilityDef(AbilityIds.ChainVolley, "Chain Volley")
            {
                Description = "Hit up to 5 enemies.",
                ManaCost = 28f,
                Cooldown = 12f,
                RequireTargets = true,
                Selector = Cone(10f, 360f, 5)
            }.Add(new DamageEffect(13f, DamageType.Magic)));

            // dawnreach_29
            r.Register(new AbilityDef(AbilityIds.Suppression, "Suppression")
            {
                Description = "Pin a group under fire.",
                ManaCost = 26f,
                Cooldown = 14f,
                RequireTargets = true,
                Selector = Cone(9f, 60f)
            }.Add(new DamageEffect(9f, DamageType.Magic)).Add(new InflictStatus(StatusIds.Mired, 4f)));

            // dawnforge_14
            r.Register(new AbilityDef(AbilityIds.Turret, "Turret")
            {
                Description = "Forge a small auto-firing turret.",
                ManaCost = 30f,
                Cooldown = 25f
            }.Add(new ZoneEffect(ZoneKind.Turret, 2f, 9f, 12f)));

            // dawnforge_21
            r.Register(new AbilityDef(AbilityIds.Greatsword, "Greatsword")
            {
                Description = "A sweeping strike.",
                ManaCost = 24f,
                Cooldown = 10f,
                RequireTargets = true,
                Selector = Cone(3.5f, 180f)
            }.Add(new DamageEffect(28f, DamageType.Physical)).Add(new PushEffect(4f)));

            // dawnforge_29
            r.Register(new AbilityDef(AbilityIds.SiegeCannon, "Siege Cannon")
            {
                Description = "One enormous blast.",
                ManaCost = 45f,
                Cooldown = 45f,
                RequireTargets = true,
                Selector = Cone(16f, 20f, 1)
            }.Add(new SplashEffect(50f, 4f)));

            // dawnbind_21
            r.Register(new AbilityDef(AbilityIds.ChainPull, "Chain Pull")
            {
                Description = "Drag a group toward you.",
                ManaCost = 24f,
                Cooldown = 15f,
                RequireTargets = true,
                Selector = Cone(10f, 90f)
            }.Add(new PushEffect(-8f)));

            // dawnbind_23
            r.Register(new AbilityDef(AbilityIds.HeavyChains, "Heavy Chains")
            {
                Description = "Halve a target's speed.",
                ManaCost = 16f,
                Cooldown = 12f,
                RequireTargets = true,
                Selector = Near(9f)
            }.Add(new InflictStatus(StatusIds.Shackled, 6f)));

            // dawnbind_25
            r.Register(new AbilityDef(AbilityIds.GravityKnot, "Gravity Knot")
            {
                Description = "Pin a target to the ground.",
                ManaCost = 22f,
                Cooldown = 18f,
                RequireTargets = true,
                Selector = Near(9f)
            }.Add(new InflictStatus(StatusIds.Rooted, 5f)));

            // Each ability takes the branch of the node that unlocks it ("dawnbind_01" -> Dawnbind).
            foreach (var link in AbilityTreeLinks.CreateDefault())
            {
                AbilityDef def;
                if (r.TryGet(link.Value, out def))
                    def.Branch = (Game.Progression.AuraBranch)System.Enum.Parse(typeof(Game.Progression.AuraBranch), link.Key.Split('_')[0], true);
            }

            return r;
        }

        private static TargetSelector Cone(float range, float arc, int maxTargets = 0)
        {
            return new ConeSelector { Range = range, ArcDegrees = arc, MaxTargets = maxTargets, RequireLineOfSight = true };
        }

        private static TargetSelector Near(float range)
        {
            return new NearestSelector { Range = range, RequireLineOfSight = true };
        }
    }
}

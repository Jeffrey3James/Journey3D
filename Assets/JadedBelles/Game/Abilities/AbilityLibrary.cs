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
            }.Add(new DamageEffect(18f, DamageType.Physical)));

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
                ManaCost = 7f,
                Cooldown = 2f,
                CastTime = 0.05f,
                RequireTargets = true,
                Selector = Cone(2f, 90f)
            }.Add(new DamageEffect(9f)));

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

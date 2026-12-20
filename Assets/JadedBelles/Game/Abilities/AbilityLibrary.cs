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

            return r;
        }
    }
}

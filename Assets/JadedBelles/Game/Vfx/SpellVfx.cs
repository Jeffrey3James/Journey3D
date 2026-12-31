namespace Game.Vfx
{
    /// <summary>
    /// How each spell's effects travel. The ids are built from the ability id:
    ///   charge.ID   on the caster during the wind-up          cast.ID    on the caster as it lands, facing the aim
    ///   bolt.ID     flies from the caster to each target      strike.ID  on each target (when the bolt arrives, if it has one)
    ///   link.ID     a line jumping caster to target to target   zone.KIND  on the ground for as long as the zone lasts
    ///   shield.ID   around the caster for as long as that shield holds
    /// </summary>
    public static class SpellVfx
    {
        public static bool Travels(string abilityId)
        {
            switch (abilityId)
            {
                case "ability.aura_shot":
                case "ability.fireball":
                case "ability.thread":
                case "ability.twin_shot":
                case "ability.snap_fire":
                case "ability.charged_shot":
                case "ability.piercing_bolt":
                case "ability.arc_shot":
                case "ability.bounce_shot":
                case "ability.rapid_fire":
                case "ability.siege_cannon":
                    return true;
                default:
                    return false;
            }
        }

        public static bool Chains(string abilityId) { return abilityId == "ability.shock_chain"; }

        /// <summary>A straight line from the caster to each target (rope, chain).</summary>
        public static bool Tethers(string abilityId) { return abilityId == "ability.aura_rope" || abilityId == "ability.chain_whip"; }

        public static bool Shields(string abilityId) { return abilityId == "ability.aura_shield" || abilityId == "ability.armor_plate"; }

        public static bool MarksTargets(string abilityId)
        {
            switch (abilityId)
            {
                case "ability.aura_pulse":
                case "ability.aura_blade":
                case "ability.ground_slam":
                case "ability.sunfall":
                case "ability.fire_nova":
                case "ability.fireball":
                case "ability.aura_cleaver":
                case "ability.rooting_cord":
                case "ability.link_damage":
                case "ability.binding_lash":
                case "ability.disarm_thread":
                case "ability.sapping_cord":
                case "ability.shoulder_charge":
                case "ability.guard_break":
                case "ability.pull":
                case "ability.tangle":
                case "ability.taunt":
                case "ability.cinder_palm":
                case "ability.sticky_palm":
                case "ability.dull_the_edge":
                case "ability.flame_wave":
                case "ability.shock_chain":
                case "ability.brittle_frost":
                case "ability.corrosion_touch":
                case "ability.scatter_burst":
                case "ability.hammer_strike":
                case "ability.aura_rope":
                case "ability.chain_whip":
                case "ability.spear_wall":
                case "ability.greatsword":
                    return true;
                default:
                    return Travels(abilityId);
            }
        }
    }
}

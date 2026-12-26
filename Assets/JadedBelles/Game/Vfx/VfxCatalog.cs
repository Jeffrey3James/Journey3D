namespace Game.Vfx
{
    /// <summary>The ids the game plays. Plain strings: add your own anywhere, then Register a def for it (or lean on the fallback).</summary>
    public static class VfxIds
    {
        // Combat (played automatically)
        public const string Hit = "hit";
        public const string Heal = "heal";
        public const string Death = "death";
        public const string LevelUp = "levelup";
        public const string Status = "status";          // "status.stilled", "status.chilled"... loops while the status is on
        public const string Charge = "charge";          // loops during an ability wind-up
        public const string Cast = "cast";              // "cast.ability.ground_slam" falls back to "cast"
        public const string Projectile = "projectile";  // loops on a shot
        public const string Impact = "impact";          // where a shot ends
        public const string Bolt = "bolt";              // a spell in flight (see SpellVfx)
        public const string Strike = "strike";          // a spell on its target
        public const string Imbue = "imbue";            // "imbue.fire"... loops on the weapon
        public const string Link = "link";              // a line between two points (lightning)
        public const string Zone = "zone";              // "zone.mud"... loops while the ground zone lasts; scale = radius
        public const string Shield = "shield";          // loops while a shield spell holds

        // World (play these from a VfxEmitter or from code)
        public const string Fire = "fire";
        public const string Smoke = "smoke";
        public const string Spark = "spark";
        public const string Dust = "dust";
        public const string Explosion = "explosion";
        public const string Pickup = "pickup";
        public const string Magic = "magic";
    }

    public static class VfxCatalog
    {
        public static void RegisterDefaults(VfxSystem vfx)
        {
            Add(vfx, VfxIds.Hit, 0.5f, 16, 0.08f, 1);
            Add(vfx, VfxIds.Heal, 0.9f, 8, 0.75f, 1);
            Add(vfx, VfxIds.Death, 1.2f, 8, 0f, 3);
            Add(vfx, VfxIds.LevelUp, 1.6f, 1, 0f, 5);
            Add(vfx, VfxIds.Status, 0f, 24, 0f, 2);
            Add(vfx, VfxIds.Charge, 0f, 4, 0f, 4);
            Add(vfx, VfxIds.Cast, 0.8f, 8, 0f, 4);
            Add(vfx, VfxIds.Projectile, 0f, 24, 0f, 3);
            Add(vfx, VfxIds.Impact, 0.5f, 16, 0f, 1);
            Add(vfx, VfxIds.Bolt, 0f, 16, 0f, 4);
            Add(vfx, VfxIds.Strike, 0.6f, 16, 0f, 3);
            Add(vfx, VfxIds.Imbue, 0f, 2, 0f, 4);
            Add(vfx, VfxIds.Link, 0.25f, 8, 0f, 4);
            Add(vfx, VfxIds.Zone, 0f, 8, 0f, 4);
            Add(vfx, VfxIds.Shield, 0f, 2, 0f, 5);
            Add(vfx, VfxIds.Link + ".ability.aura_rope", 0.45f, 2, 0f, 4);
            Add(vfx, VfxIds.Strike + ".ability.brittle_frost", 3f, 4, 0f, 3);   // the ice lasts as long as the hold

            Add(vfx, VfxIds.Fire, 0f, 24, 0f, 2);
            Add(vfx, VfxIds.Smoke, 0f, 16, 0f, 0);
            Add(vfx, VfxIds.Spark, 0.4f, 16, 0.05f, 0);
            Add(vfx, VfxIds.Dust, 0.6f, 12, 0.1f, 0);
            Add(vfx, VfxIds.Explosion, 1.2f, 6, 0f, 4);
            Add(vfx, VfxIds.Pickup, 0.6f, 8, 0f, 1);
            Add(vfx, VfxIds.Magic, 1f, 12, 0f, 2);
        }

        static void Add(VfxSystem vfx, string id, float duration, int maxLive, float minInterval, int priority)
        {
            vfx.Register(new VfxDef(id) { Duration = duration, MaxLive = maxLive, MinInterval = minInterval, Priority = priority });
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Weapons;

namespace Game.Combat
{
    /// <summary>
    /// No test framework needed: call EnemyTierSelfTest.Run() (Tools > Engine > Run self-tests does) and read the report.
    /// Ends with "ALL PASSED" when everything held.
    /// </summary>
    public static class EnemyTierSelfTest
    {
        const float Dt = 0.05f;
        static int failures;
        static StringBuilder log;

        static void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        static bool Near(float a, float b) { return Math.Abs(a - b) < 0.01f; }

        public static string Run()
        {
            failures = 0;
            log = new StringBuilder();

            ProfileTest();
            WeaponTest();
            FightTest();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        // ---- a minimal world: combatants stand where we put them, and the weapon's query finds anyone in range

        sealed class Dummy : CombatantBase
        {
            public Vec2 Pos;
            public Dummy(int id, int team, float x) : base(id, team) { Pos = new Vec2(x, 0f); }
            public override Vec2 Position { get { return Pos; } }
            public override Vec2 Facing { get { return new Vec2(1f, 0f); } }
        }

        sealed class AllQuery : ITargetQuery
        {
            public readonly List<IDamageable> All = new List<IDamageable>();
            public void QueryCircle(Vec2 center, float radius, List<IDamageable> results)
            {
                for (int i = 0; i < All.Count; i++)
                    if (Vec2.Distance(All[i].Position, center) <= radius + All[i].Radius) results.Add(All[i]);
            }
        }

        // Starts a swing and runs the clock until the first hit has landed. Returns the damage the victim took.
        static float OneHit(WeaponDatabase db, int weaponId, Dummy attacker, Dummy victim)
        {
            var query = new AllQuery();
            query.All.Add(victim);
            var wc = new WeaponController(attacker, new WeaponServices { Query = query });
            wc.Equip(db.Create(weaponId));

            float before = victim.Health.Current;
            wc.TryAttack(new Vec2(1f, 0f));
            for (int i = 0; i < 200 && victim.Health.Current >= before; i++) wc.Tick(Dt);
            return before - victim.Health.Current;
        }

        static void ProfileTest()
        {
            log.AppendLine("tier profiles");
            var n = EnemyTiers.Normal;
            Check(n.HealthMultiplier == 1f && n.XpMultiplier == 1f && n.AttackBonus == 0f && n.DefenseBonus == 0f
                  && n.SpeedMultiplier == 1f && n.KnockbackMultiplier == 1f && n.Flinches, "Normal changes nothing");

            var e = EnemyTiers.Elite; var m = EnemyTiers.MiniBoss; var b = EnemyTiers.Boss;
            Check(n.HealthMultiplier < e.HealthMultiplier && e.HealthMultiplier < m.HealthMultiplier && m.HealthMultiplier < b.HealthMultiplier,
                  "health climbs with every tier");
            Check(n.XpMultiplier < e.XpMultiplier && e.XpMultiplier < m.XpMultiplier && m.XpMultiplier < b.XpMultiplier,
                  "XP climbs with every tier");
            Check(e.DefenseBonus < m.DefenseBonus && m.DefenseBonus < b.DefenseBonus, "defence climbs with every tier");
            Check(e.KnockbackMultiplier < n.KnockbackMultiplier && b.KnockbackMultiplier < e.KnockbackMultiplier, "bigger tiers are harder to push");
            Check(b.KnockbackMultiplier > 0f, "even a Boss can be nudged a little (0 would freeze it in place)");
            Check(!n.IsBossLike && !e.IsBossLike && m.IsBossLike && b.IsBossLike, "only MiniBoss and Boss are boss-like");
            Check(!m.Flinches && !b.Flinches && n.Flinches && e.Flinches, "MiniBoss and Boss do not flinch");

            Check(ReferenceEquals(EnemyTiers.Get(EnemyTier.Elite), e) && ReferenceEquals(EnemyTiers.Get(EnemyTier.Boss), b), "Get returns the table entry");
            Check(ReferenceEquals(EnemyTiers.Get((EnemyTier)99), n), "an unknown tier number falls back to Normal");
        }

        static void WeaponTest()
        {
            log.AppendLine("tier weapons");
            var db = new WeaponDatabase();
            EnemyWeapons.RegisterTiered(db);
            EnemyWeapons.RegisterTiered(db);   // would throw "Duplicate weapon id" if it were not safe to repeat
            Check(true, "registering twice is safe");

            int[] ids = { EnemyWeapons.EliteRend, EnemyWeapons.BruteSlam, EnemyWeapons.TitanCleave, EnemyWeapons.TitanFury };
            bool all = true, timings = true;
            for (int i = 0; i < ids.Length; i++)
            {
                WeaponData d;
                if (!db.TryGet(ids[i], out d) || d.Combo.Count == 0) { all = false; continue; }
                for (int s = 0; s < d.Combo.Count; s++)
                    if (d.Combo[s].WindUp < 0.25f || d.Combo[s].Recovery <= 0f) timings = false;
            }
            Check(all, "all four are registered with a combo");
            Check(timings, "every step keeps a wind-up of at least a quarter second, so it can be dodged");

            WeaponData claw, rend, slam, cleave, fury;
            db.TryGet(EnemyWeapons.EliteRend, out rend);
            db.TryGet(EnemyWeapons.BruteSlam, out slam);
            db.TryGet(EnemyWeapons.TitanCleave, out cleave);
            db.TryGet(EnemyWeapons.TitanFury, out fury);
            Check(rend.BaseDamage < slam.BaseDamage && slam.BaseDamage < cleave.BaseDamage && cleave.BaseDamage < fury.BaseDamage,
                  "weapon damage climbs from Elite to the enraged Boss");
            Check(fury.AttackSpeed > cleave.AttackSpeed, "the enraged weapon swings faster");
            Check(EnemyTiers.Normal.DefaultWeaponId == EnemyWeapons.BeastClaw && EnemyTiers.Elite.DefaultWeaponId == EnemyWeapons.EliteRend
                  && EnemyTiers.MiniBoss.DefaultWeaponId == EnemyWeapons.BruteSlam && EnemyTiers.Boss.DefaultWeaponId == EnemyWeapons.TitanCleave,
                  "each tier has its own default weapon");
            Check(!db.TryGet(EnemyWeapons.BeastClaw, out claw), "Beast Claw is left to CombatWorld to register");
        }

        static void FightTest()
        {
            log.AppendLine("a boss fight, end to end");
            var db = new WeaponDatabase();
            EnemyWeapons.RegisterTiered(db);

            // Titan Cleave step 1: 12 base damage x 1.0, plus the boss's +8 Attack, against a victim with no Defense.
            var boss = new Dummy(2000, 1, 0f);
            boss.Stats.SetBase(StatId.Attack, EnemyTiers.Boss.AttackBonus);
            var plain = new Dummy(1, 0, 1f);
            float dealt = OneHit(db, EnemyWeapons.TitanCleave, boss, plain);
            Check(Near(dealt, 20f), "a Boss cleave deals 12 + 8 = 20 (got " + dealt + ")");

            // The same cleave with no tier bonus hits for less.
            var raw = new Dummy(2001, 1, 0f);
            float rawDealt = OneHit(db, EnemyWeapons.TitanCleave, raw, new Dummy(1, 0, 1f));
            Check(Near(rawDealt, 12f) && rawDealt < dealt, "without the tier's Attack bonus it deals only 12 (got " + rawDealt + ")");

            // Defense: a Boss victim (Defense 30) takes 100 / 130 of what an undefended one takes.
            var elite = new Dummy(2002, 1, 0f);
            var soft = new Dummy(3, 0, 1f);
            var hard = new Dummy(4, 0, 1f);
            hard.Stats.SetBase(StatId.Defense, EnemyTiers.Boss.DefenseBonus);
            float softHit = OneHit(db, EnemyWeapons.EliteRend, elite, soft);
            float hardHit = OneHit(db, EnemyWeapons.EliteRend, elite, hard);
            Check(Near(hardHit, softHit * 100f / 130f), "Boss defence cuts a hit to 100/130 (" + hardHit + " vs " + softHit + ")");

            // Health: the Boss multiplier is applied through BaseMax.
            var hp = new Dummy(5, 1, 0f);
            hp.Health.BaseMax = 20f * EnemyTiers.Boss.HealthMultiplier;
            hp.Health.SetFull();
            Check(Near(hp.Health.Max, 300f) && Near(hp.Health.Current, 300f), "20 health x 15 = 300 for a Boss");

            // Out of reach: the swing finds nobody.
            var far = new Dummy(6, 0, 10f);
            Check(Near(OneHit(db, EnemyWeapons.TitanCleave, boss, far), 0f), "a victim far outside the reach is never hit");
        }
    }
}

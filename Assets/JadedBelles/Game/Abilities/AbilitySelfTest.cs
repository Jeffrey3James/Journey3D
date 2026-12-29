using System;
using System.Collections.Generic;
using System.Text;

using Game.Core;
using Game.Progression;
using Game.Vitals;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// No test framework needed: call AbilitySelfTest.Run() from a console app or the Unity menu item and read the report.
    /// Ends with "ALL PASSED" when everything held.
    /// </summary>
    public static class AbilitySelfTest
    {
        private static int _failures;
        private static StringBuilder _log;

        private static void Check(bool ok, string what)
        {
            if (!ok) _failures++;
            _log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }

        // ---- a minimal unit: everything an ability can touch, nothing else ----

        private sealed class Unit : IWielder, IDamageable, IStatusReceiver, IStatusReadout, IKnockbackable
        {
            private static int _next = 1;
            public readonly StatSheet Stats = new StatSheet();
            public readonly Health Hp = new Health();
            public readonly StatusHost Status;
            public Vec2 Pos;
            public Vec2 Face = new Vec2(1, 0);
            public int TeamId;
            public float Rad = 0.5f;
            public Vec2 LastPush;
            public int Hits;

            public Unit(int team, float x, float y)
            {
                TeamId = team; Pos = new Vec2(x, y); EntityId = _next++;
                Hp.BaseMax = 100f; Hp.SetFull();
                Status = new StatusHost(StatusRegistry.Default, Stats);
                Status.DamageReleased += amount => Hp.Damage(amount);
            }

            public int EntityId { get; private set; }
            public int Team { get { return TeamId; } }
            public int Level { get { return 1; } }
            public Vec2 Position { get { return Pos; } }
            public Vec2 Facing { get { return Face; } }
            public float Radius { get { return Rad; } }
            public bool IsAlive { get { return Hp.IsAlive; } }
            public float GetStat(StatId s) { return Stats.GetStat(s); }

            public void ApplyDamage(DamageResult r)
            {
                Hits++;
                if (Status.TryBankDamage(r.Amount)) return;
                Hp.Damage(r.Amount);
            }

            public void ApplyStatus(int id, float duration, int source) { Status.ApplyStatus(id, duration, source); }
            public bool IsStilled { get { return Status.IsStilled; } }
            public float MoveScale { get { return Status.MoveScale; } }
            public void ApplyKnockback(Vec2 impulse) { if (!IsStilled) LastPush = impulse; }
        }

        private sealed class World : ITargetQuery
        {
            public readonly List<Unit> Units = new List<Unit>();
            public void QueryCircle(Vec2 c, float r, List<IDamageable> results)
            {
                for (int i = 0; i < Units.Count; i++)
                    if (Vec2.Distance(Units[i].Pos, c) <= r + Units[i].Rad) results.Add(Units[i]);
            }
        }

        // A wall at x = 10 between y = -5 and y = 5.
        private sealed class WallAtX10 : ILineOfSight
        {
            public bool HasLine(Vec2 from, Vec2 to)
            {
                if ((from.X < 10f) == (to.X < 10f)) return true;
                float t = (10f - from.X) / (to.X - from.X);
                float y = from.Y + (to.Y - from.Y) * t;
                return Math.Abs(y) > 5f;
            }
        }

        private static AbilityServices Services(World w, bool wall)
        {
            var s = new AbilityServices { Query = w, Rng = new Random(1) };
            if (wall) s.LineOfSight = new WallAtX10();
            return s;
        }

        // Caster with every default ability unlocked.
        private static AbilityCaster Caster(Unit u, World w, bool wall = false, bool unlockAll = true)
        {
            var c = new AbilityCaster(u, AbilityLibrary.Shared, Services(w, wall), new ManaPool(u, 100f));
            if (unlockAll) foreach (var d in AbilityLibrary.Shared.All) c.Book.Grant(d.Id);
            return c;
        }

        public static string Run()
        {
            _failures = 0;
            _log = new StringBuilder();

            RegistryTest();
            SelectorTest();
            EffectTest();
            StatusTest();
            CasterTest();
            StilldawnTest();
            BookAndTreeTest();
            TierOneWaveTest();
            TierThreeWaveTest();
            ProcAndManaTest();
            HemdawnTreeTest();

            _log.AppendLine(_failures == 0 ? "ALL PASSED" : _failures + " FAILED");
            return _log.ToString();
        }

        private static void RegistryTest()
        {
            var errors = AbilityLibrary.CreateDefault().Validate();
            Check(errors.Count == 0, "the shipped abilities validate" + (errors.Count > 0 ? ": " + errors[0] : ""));

            var r = new AbilityRegistry();
            r.Register(new AbilityDef("a", "A") { ProcId = 7 }.Add(new DamageEffect()));
            bool dupId = false, dupProc = false;
            try { r.Register(new AbilityDef("a", "A2")); } catch (ArgumentException) { dupId = true; }
            try { r.Register(new AbilityDef("b", "B") { ProcId = 7 }); } catch (ArgumentException) { dupProc = true; }
            Check(dupId && dupProc, "duplicate ability ids and proc ids are rejected");

            var bad = new AbilityRegistry();
            bad.Register(new AbilityDef("x", "X") { ManaCost = -1f });
            Check(bad.Validate().Count >= 2, "validate flags a negative cost and a missing effect");

            Check(AbilityLibrary.Shared.TryGet(AbilityIds.Stilldawn, out var s) && s.Pinnacle, "STILLDAWN is registered as a pinnacle");
        }

        private static void SelectorTest()
        {
            var w = new World();
            var me = new Unit(0, 0, 0); me.Face = new Vec2(1, 0);
            var foeNear = new Unit(1, 2, 0);
            var foeFar = new Unit(1, 8, 0);
            var foeBehind = new Unit(1, -2, 0);
            var friend = new Unit(0, 1, 1);
            var dead = new Unit(1, 1, 0); dead.Hp.Kill();
            w.Units.AddRange(new[] { me, foeNear, foeFar, foeBehind, friend, dead });

            var ctx = new AbilityContext { Caster = me, Services = Services(w, false), Aim = new Vec2(1, 0) };
            var hits = new List<IDamageable>();

            new RadiusSelector(5f).Select(ctx, hits);
            Check(hits.Contains(foeNear) && hits.Contains(foeBehind) && hits.Count == 2, "radius: enemies in range only (not the caster, allies, the dead or the far one)");

            hits.Clear(); new RadiusSelector(5f, TargetTeam.Allies).Select(ctx, hits);
            Check(hits.Count == 1 && hits[0] == friend, "radius: ally team picks allies, not the caster");

            hits.Clear(); new RadiusSelector(20f, TargetTeam.Any).Select(ctx, hits);
            Check(hits.Count == 4, "radius: any team = everyone alive except the caster");

            hits.Clear(); new ConeSelector { Range = 5f, ArcDegrees = 90f }.Select(ctx, hits);
            Check(hits.Count == 1 && hits[0] == foeNear, "cone: only enemies in front");

            hits.Clear(); new NearestSelector { Range = 10f }.Select(ctx, hits);
            Check(hits.Count == 1 && hits[0] == foeNear, "nearest: the closest enemy");

            var behindWall = new Unit(1, 14, 0);
            w.Units.Add(behindWall);
            var wallCtx = new AbilityContext { Caster = me, Services = Services(w, true), Aim = new Vec2(1, 0) };
            hits.Clear(); new RadiusSelector(20f, TargetTeam.Enemies, true).Select(wallCtx, hits);
            Check(!hits.Contains(behindWall) && hits.Contains(foeFar), "line of sight: a wall hides what is behind it");
            hits.Clear(); new RadiusSelector(20f, TargetTeam.Enemies, false).Select(wallCtx, hits);
            Check(hits.Contains(behindWall), "line of sight off: the wall is ignored");
        }

        private static void EffectTest()
        {
            var w = new World();
            var me = new Unit(0, 0, 0);
            var foe = new Unit(1, 1, 0);
            w.Units.AddRange(new[] { me, foe });

            var weak = new Unit(1, 1, 1); weak.Stats.SetBase(StatId.Defense, 0f);
            var tough = new Unit(1, -1, 0); tough.Stats.SetBase(StatId.Defense, 4f);
            w.Units.AddRange(new[] { weak, tough });

            var caster = Caster(me, w);
            caster.Tick(0f);
            var fail = caster.TryCast(AbilityIds.AuraPulse, new Vec2(1, 0));
            caster.Tick(0.2f);   // 0.15s cast time
            Check(fail == CastFail.None, "aura pulse starts");
            Check(weak.Hp.Current < 100f, "damage lands on an enemy in the radius");
            Check(tough.Hp.Current > weak.Hp.Current, "damage goes through the pipeline: Defense reduces it");
            Check(foe.LastPush.X > 0f, "push shoves away from the caster");
            Check(tough.LastPush.X < 0f, "push direction follows the target's side");
        }

        private static void StatusTest()
        {
            var u = new Unit(1, 0, 0);
            u.ApplyStatus(StatusIds.Slowed, 2f, 0);
            Check(Near(u.MoveScale, 0.85f), "slowed: movement scale 0.85");
            u.Status.Tick(1f);
            Check(u.Status.Has(StatusIds.Slowed), "still slowed halfway through");
            u.Status.Tick(1.5f);
            Check(!u.Status.Has(StatusIds.Slowed) && Near(u.MoveScale, 1f), "slowed expires and scale returns to 1");

            u.ApplyStatus(StatusIds.Braced, 3f, 0);
            Check(Near(u.GetStat(StatId.Defense), 30f), "braced: +30 Defense while active");
            u.Status.Tick(3.1f);
            Check(Near(u.GetStat(StatId.Defense), 0f), "braced: the Defense modifier is removed on expiry");

            u.ApplyStatus(StatusIds.Slowed, 5f, 0);
            u.ApplyStatus(StatusIds.Slowed, 2f, 0);
            Check(Near(u.Status.RemainingOf(StatusIds.Slowed), 5f), "refreshing with a shorter duration keeps the longer one");
            u.Status.Clear();

            u.Status.SetResistance(StatusIds.Stilled, 0.5f);
            u.ApplyStatus(StatusIds.Stilled, 6f, 0);
            Check(Near(u.Status.RemainingOf(StatusIds.Stilled), 3f), "50% resistance halves the stasis");
            u.Status.Clear();

            u.Status.SetResistance(StatusIds.Stilled, 1f);
            u.ApplyStatus(StatusIds.Stilled, 6f, 0);
            Check(!u.IsStilled, "full resistance = immune to time stop");
            u.ApplyStatus(9999, 3f, 0);
            Check(true, "an unregistered status id is ignored without throwing");
        }

        private static void CasterTest()
        {
            var w = new World();
            var me = new Unit(0, 0, 0);
            var foe = new Unit(1, 3, 0);
            w.Units.AddRange(new[] { me, foe });
            var c = Caster(me, w);
            var aim = new Vec2(1, 0);

            var locked = Caster(me, w, false, false);
            Check(locked.TryCast(AbilityIds.Thread, aim) == CastFail.NotUnlocked, "a locked ability cannot be cast");
            Check(c.TryCast("ability.nope", aim) == CastFail.UnknownAbility, "an unknown id fails cleanly");

            Check(c.CanCast(AbilityIds.IronStance, aim) == CastFail.None, "can-cast is a pure check");
            float manaBefore = c.Mana.Current;
            c.CanCast(AbilityIds.IronStance, aim);
            Check(Near(c.Mana.Current, manaBefore), "can-cast spends nothing");

            Check(c.TryCast(AbilityIds.IronStance, aim) == CastFail.None, "iron stance casts");
            Check(Near(c.Mana.Current, manaBefore - 10f), "mana is spent at cast");
            Check(me.Status.Has(StatusIds.Braced), "iron stance braces the caster");
            Check(c.TryCast(AbilityIds.IronStance, aim) == CastFail.OnCooldown, "cooldown blocks a second cast");
            c.Tick(12.1f);
            Check(c.TryCast(AbilityIds.IronStance, aim) == CastFail.None, "castable again after the cooldown");

            var poor = new AbilityCaster(me, AbilityLibrary.Shared, Services(w, false), new ManaPool(me, 5f));
            poor.Book.Grant(AbilityIds.Thread);
            Check(poor.TryCast(AbilityIds.Thread, aim) == CastFail.NotEnoughMana, "not enough mana fails");

            // cast time + interrupt
            var c2 = Caster(me, w);
            int started = 0, cancelled = 0, cast = 0;
            c2.CastStarted += d => started++; c2.CastCancelled += d => cancelled++; c2.Cast += d => cast++;
            Check(c2.TryCast(AbilityIds.Thread, aim) == CastFail.None && c2.IsCasting && started == 1, "a wind-up cast starts and is busy");
            Check(c2.TryCast(AbilityIds.AuraPulse, aim) == CastFail.Busy, "busy casting blocks another cast");
            float spent = c2.Mana.Current;
            c2.Tick(0.05f);
            me.Status.ApplyStatus(StatusIds.Stilled, 1f, 99);
            c2.Tick(0.01f);
            Check(!c2.IsCasting && cancelled == 1, "being stilled interrupts the cast");
            Check(Near(c2.Mana.Current, 100f - 0f) || c2.Mana.Current > spent, "an interrupted cast gives the mana back");
            Check(c2.CanCast(AbilityIds.Thread, aim) == CastFail.Stilled, "a stilled caster cannot cast");
            me.Status.Clear();

            Check(c2.TryCast(AbilityIds.Thread, aim) == CastFail.None, "castable again once free (the interrupted cast was refunded)");
            c2.Tick(0.2f);
            Check(cast == 1 && foe.Status.Has(StatusIds.Slowed), "thread lands after its cast time and slows the target");

            // no targets
            var lonely = new World(); var solo = new Unit(0, 0, 0); lonely.Units.Add(solo);
            var c3 = Caster(solo, lonely);
            Check(c3.TryCast(AbilityIds.Thread, aim) == CastFail.NoTargets, "an ability that needs targets refuses to fire at nothing");
            Check(Near(c3.Mana.Current, 100f), "...and costs nothing");

            // the target leaves while the cast winds up: refund
            var w4 = new World(); var m4 = new Unit(0, 0, 0); var t4 = new Unit(1, 3, 0); w4.Units.AddRange(new[] { m4, t4 });
            var c4 = Caster(m4, w4);
            c4.TryCast(AbilityIds.Thread, aim);
            t4.Pos = new Vec2(50, 0);
            CastFail seen = CastFail.None; c4.CastFailed += (id, f) => seen = f;
            c4.Tick(0.2f);
            Check(seen == CastFail.NoTargets && Near(c4.Mana.Current, 100f) && Near(c4.CooldownRemaining(AbilityIds.Thread), 0f), "target gone mid-cast: nothing happens and it is refunded");

            // dead caster
            m4.Hp.Kill();
            Check(c4.CanCast(AbilityIds.IronStance, aim) == CastFail.Dead, "the dead cast nothing");
        }

        private static void StilldawnTest()
        {
            var w = new World();
            var me = new Unit(0, 0, 0);
            var a = new Unit(1, 4, 0);
            var b = new Unit(1, 0, 6);
            var farAway = new Unit(1, 0, 40);          // out of range
            var hidden = new Unit(1, 14, 0);           // behind the wall (x = 10)
            var boss = new Unit(1, -5, 0);
            boss.Status.SetResistance(StatusIds.Stilled, 1f);
            var friend = new Unit(0, 2, 2);
            w.Units.AddRange(new[] { me, a, b, farAway, hidden, boss, friend });

            var c = Caster(me, w, true);
            var aim = new Vec2(1, 0);
            Check(c.TryCast(AbilityIds.Stilldawn, aim) == CastFail.None, "STILLDAWN starts");
            Check(Near(c.Mana.Current, 20f), "it costs 80 mana");
            Check(!a.IsStilled, "nothing is stopped during the wind-up");
            c.Tick(0.9f);

            Check(a.IsStilled && b.IsStilled, "everything in sight freezes");
            Check(!farAway.IsStilled, "out of range: unaffected");
            Check(!hidden.IsStilled, "behind a wall: unaffected (needs line of sight)");
            Check(!boss.IsStilled, "a boss with stillResistance 1 shrugs it off");
            Check(!friend.IsStilled && !me.IsStilled, "allies and the caster keep moving");
            Check(Near(a.MoveScale, 0f), "a stilled target moves at scale 0");

            a.ApplyKnockback(new Vec2(9, 9));
            Check(a.LastPush.SqrLength < 0.001f, "knockback does nothing to a frozen target");

            // damage taken is banked, then lands as one lump
            for (int i = 0; i < 3; i++) a.ApplyDamage(new DamageResult { Amount = 10f, Target = a });
            Check(Near(a.Hp.Current, 100f) && Near(a.Status.BankedDamage, 30f), "damage during stasis is banked, not applied");

            c.Tick(0.5f); a.Status.Tick(0.5f);
            Check(a.IsStilled, "still frozen mid-way");
            a.Status.Tick(6f);
            Check(!a.IsStilled && Near(a.Hp.Current, 70f), "when time resumes the banked 30 lands at once");

            Check(c.TryCast(AbilityIds.Stilldawn, aim) == CastFail.OnCooldown, "STILLDAWN has a long cooldown");
            Check(c.CooldownRemaining(AbilityIds.Stilldawn) > 80f, "...about 90s");

            // dying while frozen releases nothing onto a corpse
            var v = new Unit(1, 0, 0);
            v.ApplyStatus(StatusIds.Stilled, 5f, 0);
            v.ApplyDamage(new DamageResult { Amount = 20f, Target = v });
            v.Hp.Kill(); v.Status.Clear();
            Check(Near(v.Status.BankedDamage, 0f), "clearing the status (on death) discards the bank");
        }

        private static AbilityBook TreeBook(out SkillTreeState state, out SkillNodeDef node)
        {
            var tree = new SkillTreeDef();
            node = new SkillNodeDef
            {
                Id = new SkillId("dawnbind_01"), Branch = AuraBranch.Dawnbind, Name = "Thread",
                MaxRank = 1, AbilityId = AbilityIds.Thread
            };
            var pinnacle = new SkillNodeDef
            {
                Id = new SkillId("dawnbind_50"), Branch = AuraBranch.Dawnbind, Name = "STILLDAWN",
                MaxRank = 1, AbilityId = AbilityIds.Stilldawn
            };
            tree.Add(node).Add(pinnacle);
            var lv = new LevelSystem(); lv.Load(20, 0, 10, 0);
            state = new SkillTreeState(tree, lv);   // no primary: the anomaly
            var book = new AbilityBook();
            book.BindSkillTree(state);
            return book;
        }

        private static void BookAndTreeTest()
        {
            SkillTreeState state; SkillNodeDef node;
            var book = TreeBook(out state, out node);
            Check(!book.Has(AbilityIds.Thread), "nothing unlocked on an empty tree");

            state.Invest(node.Id);
            Check(book.Has(AbilityIds.Thread), "buying the node unlocks its ability");
            Check(book.SlotAt(0) == AbilityIds.Thread, "a new ability takes the first empty hotbar slot");

            state.Invest(new SkillId("dawnbind_50"));
            Check(book.Has(AbilityIds.Stilldawn) && book.SlotAt(1) == AbilityIds.Stilldawn, "the pinnacle node unlocks STILLDAWN into slot 2");

            Check(book.Assign(3, AbilityIds.Thread) && book.SlotAt(3) == AbilityIds.Thread && book.SlotAt(0) == null, "assign moves an ability (never duplicates it)");
            Check(book.Assign(1, AbilityIds.Thread) && book.SlotAt(1) == AbilityIds.Thread && book.SlotAt(3) == AbilityIds.Stilldawn, "assigning onto a used slot swaps");
            Check(!book.Assign(0, AbilityIds.IronStance), "cannot slot an ability that is not unlocked");

            var save = book.ToSave();

            state.Refund(node.Id);
            Check(!book.Has(AbilityIds.Thread) && book.SlotAt(1) == null, "refunding the node locks the ability and empties its slot");

            book.Grant(AbilityIds.IronStance);
            Check(book.Has(AbilityIds.IronStance), "grants work without the tree");

            // save/load: tree rebuilt first, then the book
            SkillTreeState state2; SkillNodeDef node2;
            var book2 = TreeBook(out state2, out node2);
            state2.Invest(node2.Id); state2.Invest(new SkillId("dawnbind_50"));
            book2.Load(save);
            Check(book2.SlotAt(1) == AbilityIds.Thread && book2.SlotAt(3) == AbilityIds.Stilldawn, "the hotbar layout round-trips");

            book2.Grant(AbilityIds.AuraPulse);
            var s2 = book2.ToSave();
            var book3 = new AbilityBook(); book3.Load(s2);
            Check(book3.Has(AbilityIds.AuraPulse) && !book3.Has(AbilityIds.Thread), "grants persist; tree abilities come from the tree save");
        }

        // Import the (hand-built copy of the) real tree, buy a path to the pinnacle, and check STILLDAWN arrives on the hotbar.
        private static void HemdawnTreeTest()
        {
            var r = HemdawnTreeImporter.Import(HemdawnTreeSelfTest.SyntheticData(), AbilityTreeLinks.CreateDefault());
            Check(r.Ok && r.AbilitiesLinked == 123, "the tree imports with the default ability links");
            if (!r.Ok) return;

            var lv = new LevelSystem(); lv.Load(50, 0, 100, 0);
            var state = new SkillTreeState(r.Tree, lv);
            var book = new AbilityBook();
            book.BindSkillTree(state);

            bool all = true;
            for (int i = 1; i <= 8; i++) all &= state.Invest(new SkillId(HemdawnTreeSelfTest.NodeId(AuraBranch.Dawnbind, i)));
            Check(book.Has(AbilityIds.Thread), "Thread unlocks from dawnbind_01");
            Check(!book.Has(AbilityIds.Stilldawn), "STILLDAWN is still locked early on");

            // Fill tiers I-IV (1-40), then 8 of tier V (41-48), then the pinnacle.
            for (int i = 9; i <= 48; i++) all &= state.Invest(new SkillId(HemdawnTreeSelfTest.NodeId(AuraBranch.Dawnbind, i)));
            Check(all, "the whole path up to 8 of tier V can be bought in order");
            Check(!book.Has(AbilityIds.Stilldawn), "...and STILLDAWN is still locked until the pinnacle itself");
            Check(state.Invest(new SkillId("dawnbind_50")), "the pinnacle node can be bought");
            Check(book.Has(AbilityIds.Stilldawn), "buying the pinnacle unlocks STILLDAWN");
            Check(book.Unlocked.Count == 29 && book.SlotAt(0) == AbilityIds.Thread, "a full hotbar keeps the first unlocks");

            var pair = System.Array.Find(Resonances.All, p => p.Stat == StatId.ResBorrowedHurt);
            var grim = new GrimoireModel(state, r.Tree, book);
            grim.Move(-1, -1);
            Check(grim.Row == 4 && grim.Col == 9, "the grimoire cursor wraps");
            grim.TurnTo(4);   // Dawnbind, where the path was bought
            grim.Select(0, 0);
            Check(grim.Mark(grim.Selected) == GrimoireMark.Inscribed, "bought pages read as inscribed");
            int first = 0;
            while (string.IsNullOrEmpty(grim.Selected.AbilityId) && first < 9) grim.Select(0, ++first);
            grim.Confirm();
            Check(grim.Preparing, "confirming an owned spell asks for a slot");
            string spell = grim.Selected.AbilityId;
            grim.Prepare(2);
            Check(!grim.Preparing && book.SlotAt(2) == spell, "a direction puts the spell in that slot");
            Check(!grim.Back(), "back with nothing open closes the book");

            Check(!Resonances.IsActive(state, r.Tree, pair), "one branch alone gives no Resonance");
            for (int i = 1; i <= 26; i++) state.Invest(new SkillId(HemdawnTreeSelfTest.NodeId(AuraBranch.Dawnward, i)));
            Check(Resonances.IsActive(state, r.Tree, pair), "six Tier III nodes in both branches turns it on");
        }

        private sealed class Counter : IAbilityTrigger { public int Calls; public void TriggerAbility(int id, IWielder c, IDamageable t) { Calls++; } }

        private static void TierOneWaveTest()
        {
            var reg = AbilityLibrary.CreateDefault();
            AbilityDef anchor, taunt;
            Check(reg.TryGet(AbilityIds.AnchorSelf, out anchor) && reg.TryGet(AbilityIds.Taunt, out taunt), "Anchor Self and Taunt are registered");
            var links = AbilityTreeLinks.CreateDefault();
            Check(links["dawnbind_07"] == AbilityIds.AnchorSelf && links["dawnbind_09"] == AbilityIds.Taunt, "their nodes unlock them");
            var buffs = TierOneBuffs.CreateDefault();
            foreach (var id in new[] { "dawnward_03", "dawnward_05", "dawnward_10", "dawnshift_07", "dawnreach_02", "dawnbind_10" })
                Check(buffs.ContainsKey(id), id + " has a stat effect");
        }

        private static void TierThreeWaveTest()
        {
            var field = new AuraField(new AbilityServices());
            field.RaiseShield(10f, 5f, 0f, true);
            var hit = new DamageResult { Amount = 50f };
            Check(field.TryAbsorb(hit) && field.Shield == 10f, "a layered shield takes one hit whole");

            var imbue = new WeaponImbue(new AbilityServices());
            imbue.AllowDual(10f);
            imbue.Arm(DamageType.Fire, 5f);
            imbue.Arm(DamageType.Ice, 5f);
            Check(imbue.Element == DamageType.Ice && imbue.Second == DamageType.Fire, "Dual Imbue keeps both elements");
        }

        private static void ProcAndManaTest()
        {
            var reg = new AbilityRegistry();
            reg.Register(new AbilityDef("ability.proc_slow", "Proc slow") { ProcId = 42 }.Add(new InflictStatus(StatusIds.Slowed, 2f)));
            var w = new World();
            var me = new Unit(0, 0, 0); var foe = new Unit(1, 1, 0);
            w.Units.AddRange(new[] { me, foe });
            var c = new AbilityCaster(me, reg, Services(w, false));

            c.TriggerAbility(42, me, foe);
            Check(foe.Status.Has(StatusIds.Slowed), "a weapon proc fires an ability on the thing it hit, for free");
            c.TriggerAbility(999, me, foe);
            Check(true, "an unknown proc id is ignored");
            Check(Near(c.Mana.Current, 100f), "procs cost no mana");

            var pool = new ManaPool(me, 50f) { RegenPerSecond = 5f };
            Check(Near(pool.Max, 50f) && Near(pool.Current, 50f), "pool starts full");
            pool.TrySpendMana(30f);
            pool.Tick(2f);
            Check(Near(pool.Current, 30f), "regen: 20 + 5/s * 2s");
            Check(!pool.TrySpendMana(31f) && Near(pool.Current, 30f), "an unaffordable spend changes nothing");

            me.Stats.AddModifier("tree", StatId.Mana, 25f);
            Check(Near(pool.Max, 75f), "the Mana stat raises the pool's capacity");
            me.Stats.RemoveModifiers("tree");
            pool.Refill();
            Check(Near(pool.Current, 50f), "refill goes to the current max");
        }
    }
}

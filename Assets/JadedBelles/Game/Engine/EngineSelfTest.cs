using CraftingSystem;
using Characters;
using Conversations;
using Gestures;
using GameModel;
using Interactions;
using Quests;
using System.Collections.Generic;
using System.Text;
using GW = global::Game.Weapons;
using GB = global::Game.WeaponBridge;
using CraftingSystem.Cooking.Kitchen;
using CraftingSystem.Cooking.Liquids;
using StepIds = global::GameModel.JourneyToTheEndModel.Steps;
using FlagIds = global::GameModel.JourneyToTheEndModel.Flags;
using EnemyIds = global::GameModel.JourneyToTheEndModel.EnemyKeys;
using ConvoIds = global::Conversations.JourneyToTheEndConversations.Convos;

namespace GameCore
{
    /// <summary>
    /// No test framework needed: call EngineSelfTest.Run() from a console app or a Unity menu item and read the report.
    /// Ends with "ALL PASSED" when everything held.
    /// </summary>
    public static class EngineSelfTest
    {
        static int failures;
        static StringBuilder log;

        static void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        public static string Run()
        {
            failures = 0;
            log = new StringBuilder();

            PlayerTests();
            Controller3DTests();
            ConversationAndInteraction();
            ConversationGraphTest();
            ConversationForksTest();
            QuestIdTest();
            InteractionActionTest();
            GestureTest();
            CraftingTest();
            SaveTest();
            RewardTest();
            OpeningUnlockRewardTest();
            InterruptTest();
            FaceTowardTest();
            InteractableKindTest();
            InventoryBridgeTest();
            WeaponLinkTest();
            EquipBeforeSwingTest();
            GoldAndArmorSaveTest();
            ArmorDeclarationTest();
            ArmorStatTest();
            EquipmentSlotsTest();
            ArmorDamageTest();
            GuidTest();
            GuidSaveTest();
            SaveShapeTest();
            CanisterTest();
            CraftTableTest();
            ArmorTableTest();
            ActiveCanisterTest();
            LiquidReservoirTest();
            ShopTest();
            CutsceneHookTest();
            InteractableLifetimeTest();
            InteractionPresentationTest();
            OpeningTest();
            FlagRewardAndIdTest();
            ContentValidationTest();
            Chapter2Test();
            Chapter3Test();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        static void PlayerTests()
        {
            log.AppendLine("player core");
            var p = new PlayerCore();
            p.Update(0.016f, new PlayerInput { MoveX = 1f, MoveY = 1f });
            Check(p.State == PlayerState.Move, "input starts movement");
            Check(p.VelocityY > 0f && p.VelocityY < p.VelocityX, "vertical movement is squashed by the camera tilt");

            p.Update(0.016f, new PlayerInput { Roll = true, MoveX = 1f });
            Check(p.State == PlayerState.Roll && p.Invulnerable, "roll starts with dodge frames");
            Check(!p.TryHit(), "a hit during the roll misses");
            for (int i = 0; i < 30; i++) p.Update(0.016f, new PlayerInput());
            Check(p.State == PlayerState.Idle && !p.Invulnerable, "roll ends");
            Check(p.TryHit() && p.State == PlayerState.Hurt, "a hit outside the roll lands");

            var a = new PlayerCore();
            int started = 0, hits = 0;
            a.AttackStarted += (x, y) => started++;
            a.AttackHit += () => hits++;
            a.Update(0.016f, new PlayerInput { Attack = true });
            for (int i = 0; i < 20; i++) a.Update(0.016f, new PlayerInput());
            Check(started == 1 && hits == 1, "one swing: one start, one hit moment");

            var l = new PlayerCore();
            l.Locked = true;
            l.Update(0.016f, new PlayerInput { MoveX = 1f });
            Check(l.VelocityX == 0f && l.State == PlayerState.Idle, "a locked player (dialogue) does not move");
        }

        static void Controller3DTests()
        {
            log.AppendLine("player core 3D + controller toggle");

            var e = SaturdayWorld.Create();
            Check(e.CreatePlayerCore() is PlayerCore, "default mode builds the 2D core");
            int changes = 0;
            ControllerMode seen = ControllerMode.TopDown2D;
            e.ControllerModeChanged += delegate (ControllerMode m) { changes++; seen = m; };
            e.ControllerMode = ControllerMode.ThirdPerson3D;
            e.ControllerMode = ControllerMode.ThirdPerson3D;
            Check(e.CreatePlayerCore() is PlayerCore3D && seen == ControllerMode.ThirdPerson3D && changes == 1, "the toggle switches the core and fires once");

            e.StartGame();
            var dad = e.Interactions.Get("dad");
            e.Tick(0f, dad.X, 999f, dad.Y);                // 3D mode: the ground plane is x/z, so height (y) is ignored
            Check(e.Interactions.Target == dad, "3D mode: interactions use the x/z ground plane");
            e.ControllerMode = ControllerMode.TopDown2D;
            e.Tick(0f, dad.X, 999f, dad.Y);                // 2D mode: y is on the ground plane, so 999 is far away
            Check(e.Interactions.Target != dad, "2D mode: the same position is out of range");
            e.ControllerMode = ControllerMode.ThirdPerson3D;

            var f = new PlayerCore3D { Grounded = true };
            f.Update(0.016f, new PlayerInput { MoveY = 1f });
            Check(f.State == PlayerState.Move && f.VelocityZ > 0f && System.Math.Abs(f.VelocityX) < 0.001f, "forward input moves along +Z with the camera at yaw 0");

            var c = new PlayerCore3D { Grounded = true };
            c.Update(0.016f, new PlayerInput { MoveY = 1f, CameraYaw = 90f });
            Check(c.VelocityX > 0f && System.Math.Abs(c.VelocityZ) < 0.001f, "camera turned 90 degrees: forward is now +X");

            var t = new PlayerCore3D { Grounded = true };
            t.Update(0.016f, new PlayerInput { MoveX = 1f });
            Check(t.YawDegrees > 0f && t.YawDegrees < 90f, "the model turns toward the move direction over time");
            for (int i = 0; i < 30; i++) t.Update(0.016f, new PlayerInput { MoveX = 1f });
            Check(System.Math.Abs(t.YawDegrees - 90f) < 0.01f, "and arrives exactly");

            var s = new PlayerCore3D { Grounded = true };
            for (int i = 0; i < 40; i++) s.Update(0.016f, new PlayerInput { MoveY = 1f, Sprint = true });
            Check(s.IsSprinting && s.HorizontalSpeed > s.MoveSpeed + 0.5f, "sprint is faster than walking");

            // Jump arc against a fake floor at y = 0.
            var j = new PlayerCore3D { Grounded = true };
            bool landed = false; float impact = 0f;
            j.Landed += delegate (float v) { landed = true; impact = v; };
            j.Update(0.016f, new PlayerInput());
            float y = 0f, peak = 0f;
            j.Update(0.016f, new PlayerInput { Jump = true, JumpHeld = true });
            y += j.VelocityY * 0.016f;
            Check(j.VelocityY > 0f && j.State == PlayerState.Airborne, "jump leaves the ground");
            for (int i = 0; i < 120; i++)
            {
                j.Grounded = y <= 0.0001f;
                j.Update(0.016f, new PlayerInput { JumpHeld = true });
                y += j.VelocityY * 0.016f;
                if (y < 0f) y = 0f;
                if (y > peak) peak = y;
            }
            Check(peak > 1.1f && peak < 1.4f, "a held jump rises to about JumpHeight");
            Check(landed && impact > 5f && j.State == PlayerState.Idle, "landing fires Landed with the impact speed and returns to Idle");

            var h = new PlayerCore3D { Grounded = true };
            h.Update(0.016f, new PlayerInput());
            h.Update(0.016f, new PlayerInput { Jump = true, JumpHeld = true });
            float cutY = h.VelocityY * 0.016f, cutPeak = 0f;
            for (int i = 0; i < 120; i++)
            {
                h.Grounded = cutY <= 0.0001f;
                h.Update(0.016f, new PlayerInput());
                cutY += h.VelocityY * 0.016f;
                if (cutY < 0f) cutY = 0f;
                if (cutY > cutPeak) cutPeak = cutY;
            }
            Check(cutPeak < peak * 0.7f, "letting go of jump early gives a shorter hop");

            var k = new PlayerCore3D { Grounded = true };
            k.Update(0.016f, new PlayerInput());
            k.Grounded = false;
            k.Update(0.016f, new PlayerInput());
            k.Update(0.016f, new PlayerInput { Jump = true, JumpHeld = true });
            Check(k.VelocityY > 0f, "coyote time: a jump just after leaving a ledge still works");

            var a = new PlayerCore3D { Grounded = false };
            a.Update(0.016f, new PlayerInput { Roll = true, MoveY = 1f });
            Check(a.State == PlayerState.Airborne, "no rolling in mid-air");

            var r = new PlayerCore3D { Grounded = true };
            r.Update(0.016f, new PlayerInput { Roll = true, MoveX = 1f });
            Check(r.State == PlayerState.Roll && r.Invulnerable && r.VelocityX > 0f, "roll starts with dodge frames");
            Check(!r.TryHit(), "a hit during the roll misses");

            var l = new PlayerCore3D { Grounded = false, Locked = true };
            l.Update(0.1f, new PlayerInput { MoveY = 1f });
            Check(l.VelocityY < 0f && l.VelocityZ == 0f && l.State == PlayerState.Airborne, "a locked player in the air still falls but does not move");
        }

        static void ConversationAndInteraction()
        {
            log.AppendLine("conversation + interaction (Saturday)");
            var e = SaturdayWorld.Create();
            string firstToast = null;
            e.Toast += delegate (string m) { if (firstToast == null) firstToast = m; };
            int rejected = 0;
            e.Interactions.Rejected += delegate (Interactions.Interactable it) { rejected++; };
            e.StartGame();
            Check(firstToast != null && firstToast.StartsWith("Dad"), "the first step greets you with a toast");

            var dad = e.Interactions.Get("dad");
            e.Tick(0f, dad.X, dad.Y);
            Check(e.Interactions.Target == dad, "walking up to Dad targets him");
            Check(e.Interact() && e.Conversation.Active, "interact starts the conversation");
            Check(e.Conversation.Current.Text.StartsWith("Morning"), "the branch picked the cattle lines");
            e.Interact();
            Check(e.Conversation.Active, "interact advances to the second line");
            e.Interact();
            Check(!e.Conversation.Active, "the conversation ends");
            Check(e.Quests.Get("cattle_gate").State == NodeState.Active, "ending it raised Talk and advanced the quest");

            var basin = e.Interactions.Get("wash_basin");
            e.Tick(0f, basin.X, basin.Y);
            Check(e.Interactions.Target == basin, "the basin is targeted");
            e.Interact();
            Check(rejected == 1 && !basin.Used, "too early: the press is rejected and nothing is spent");

            var gate = e.Interactions.Get("pasture_gate");
            e.Tick(0f, gate.X, gate.Y);
            e.Interact();

            Check(gate.Used, "gate is used");
            Check(e.Quests.Get("cattle_herd").State == NodeState.Active, "cattle_herd is active");
      /*Check(gate.Used && e.Quests.Get("cattle_herd").State == NodeState.Active, "the gate opens when its step is active");*/
            e.Tick(0f, gate.Kind.GetX(), gate.Kind.GetY());
            Check(e.Interactions.Target != gate, "a used one-shot interactable stops being targeted");

            e.StartConversation(SaturdayConvos.Dad);
            Check(e.Conversation.Current.Text.StartsWith("Go on"), "with no talk step active, Dad falls back to his idle line");
        }

        static bool Throws(System.Action action)
        {
            try { action(); }
            catch (System.Exception) { return true; }
            return false;
        }

        static void ConversationGraphTest()
        {
            log.AppendLine("conversation graph (typed nodes, flags, items)");
            var e = new GameEngine(TutorialQuests.ANormalSaturday());

            var heard = new Flag("heard_story");
            var done = new Flag("talk_finished");
            var coin = new Item("coin", "Coin");
            var who = new Speaker("Tester");

            var ending = Line.Of(who, "Bye.");

            var tale = Line.Of(who, "Once upon a time.");
            tale.Say(who, "The end.");

            var menu = Line.Of(who, "Well?")
                .Option("Tell me a story", tale, Effect.SetFlag(heard))
                .Option("Pay me", ending, Effect.Give(coin, 2))
                .OptionIf(Condition.HasItem(coin), "Keep the change", ending);

            var seen = Line.Of(who, "Back again?");

            var start = new Branch()
                .If(Condition.HasFlag(heard), seen)
                .Else(menu);

            var id = new ConversationId("graph_test");
            var def = new ConversationDef(id, start).Then(Effect.SetFlag(done));
            e.Register(def);

            Check(e.StartConversation(id) && e.Conversation.Current.Text == "Well?", "the branch's Else routes to the menu");
            Check(e.Conversation.VisibleChoices.Count == 2, "an option needing a coin is hidden while you have none");

            e.Conversation.Choose(1);
            Check(e.Facts.Count(coin) == 2, "an option's Give effect hands over the item");
            Check(e.Conversation.Current.Text == "Bye.", "the option led to its line");
            e.Conversation.Advance();
            Check(!e.Conversation.Active && e.Facts.HasFlag(done), "the conversation ended and its Then effect ran");

            e.StartConversation(id);
            Check(e.Conversation.VisibleChoices.Count == 3, "holding a coin reveals the hidden option");
            e.Conversation.Choose(0);
            Check(e.Facts.HasFlag(heard), "an option's SetFlag effect set the flag");
            e.Conversation.Advance();
            Check(e.Conversation.Current.Text == "The end.", "Say chained the second line after the first");
            e.Conversation.Advance();
            Check(!e.Conversation.Active, "a line with nothing after it ends the conversation");

            e.StartConversation(id);
            Check(e.Conversation.Current.Text == "Back again?", "with the flag set the branch's If case wins");
            e.Conversation.Advance();

            Check(!e.StartConversation(new ConversationId("nope")), "starting an unregistered id fails instead of crashing");
            Check(e.HasConversation(id) && !e.HasConversation(new ConversationId("nope")), "HasConversation tells registered from unknown");

            // Mistakes should fail loudly, at build time.
            var a = Line.Of(who, "a");
            a.Say(who, "b");
            var lone = new Branch().Else(ending);
            Check(Throws(() => new Speaker("")), "a speaker needs a name");
            Check(Throws(() => Line.Of(who, "")), "a line needs text");
            Check(Throws(() => Line.Of(null, "hi")), "a line needs a speaker");
            Check(Throws(() => new ConversationId("")), "a conversation needs an id");
            Check(Throws(() => a.GoTo(tale)), "a line can only continue to one place");
            Check(Throws(() => menu.GoTo(tale)), "a line with options can't also continue on its own");
            Check(Throws(() => lone.If(Condition.HasFlag(heard), tale)), "If after Else is rejected");
            Check(Throws(() => lone.Else(tale)), "a second Else is rejected");
            Check(Throws(() => new ConversationDef(new ConversationId("empty"), new Branch())), "a branch with no cases is rejected");
            Check(Throws(() => e.Register(def)), "registering the same id twice is rejected");
            Check(Throws(() => Effect.SetFlag(null)), "an effect needs its flag");
            Check(Throws(() => Condition.QuestActive("")), "a quest condition needs a node id");
        }

        static void ConversationForksTest()
        {
            log.AppendLine("conversation forks (& | !, conditional lines, trace, diagram)");
            var e = new GameEngine(TutorialQuests.ANormalSaturday());
            var who = new Speaker("Tester");
            var a = new Flag("fork_a");
            var b = new Flag("fork_b");
            var c = new Flag("fork_c");

            // Plays a conversation through (none of these have options) and returns every line shown, joined with |.
            System.Func<ConversationId, string> play = id =>
            {
                if (!e.StartConversation(id)) return "(did not start)";
                var shown = new List<string>();
                while (e.Conversation.Active)
                {
                    shown.Add(e.Conversation.Current.Text);
                    e.Conversation.Advance();
                }
                return string.Join("|", shown.ToArray());
            };

            // & | ! and the All / Any factories.
            var pick = new Branch()
                .If(Condition.HasFlag(a) & Condition.HasFlag(b), Line.Of(who, "both"))
                .If(Condition.HasFlag(a) | Condition.HasFlag(b), Line.Of(who, "one"))
                .Else(Line.Of(who, "none"));
            var pickId = new ConversationId("fork_pick");
            e.Register(new ConversationDef(pickId, pick));
            Check(play(pickId) == "none", "with neither flag, & and | both fail and Else wins");
            e.Facts.SetFlag(a);
            Check(play(pickId) == "one", "one flag satisfies |, not &");
            e.Facts.SetFlag(b);
            Check(play(pickId) == "both", "both flags satisfy &");

            var notA = new Branch()
                .If(!Condition.HasFlag(a) & Condition.HasFlag(b), Line.Of(who, "b only"))
                .If(Condition.All(Condition.HasFlag(a), Condition.HasFlag(b), Condition.HasFlag(c)), Line.Of(who, "all three"))
                .Else(Line.Of(who, "other"));
            var notAId = new ConversationId("fork_not_a");
            e.Register(new ConversationDef(notAId, notA));
            Check(play(notAId) == "other", "! flips a condition and All needs every part (a and b set, c not)");
            e.Facts.SetFlag(c);
            Check(play(notAId) == "all three", "a three-part All holds when all three do");
            e.Facts.ClearFlag(a);
            Check(play(notAId) == "b only", "!a & b holds once a is cleared");
            e.Facts.ClearFlag(b);
            e.Facts.ClearFlag(c);

            // A conditional line is skipped and the story rejoins by itself.
            var greet = Line.Of(who, "Hello.");
            greet.SayIf(Condition.HasFlag(a), who, "You have A.").Say(who, "Bye.");
            var rejoinId = new ConversationId("fork_rejoin");
            e.Register(new ConversationDef(rejoinId, greet));
            Check(play(rejoinId) == "Hello.|Bye.", "a SayIf line is skipped when its condition fails, and the next line follows");
            e.Facts.SetFlag(a);
            Check(play(rejoinId) == "Hello.|You have A.|Bye.", "and shown, in place, when it holds");
            e.Facts.ClearFlag(a);

            // Conditions can guard the first line, and the last one.
            var first = Line.Of(who, "Only with A").OnlyIf(Condition.HasFlag(a));
            first.GoTo(Line.Of(who, "Always"));
            var firstId = new ConversationId("fork_first");
            e.Register(new ConversationDef(firstId, first));
            Check(play(firstId) == "Always", "a skipped first line starts the conversation at the next one");
            e.Facts.SetFlag(a);
            Check(play(firstId) == "Only with A|Always", "and is shown when it holds");
            e.Facts.ClearFlag(a);

            var tail = Line.Of(who, "Hello.");
            tail.SayIf(Condition.HasFlag(a), who, "Extra.");
            var tailId = new ConversationId("fork_tail");
            e.Register(new ConversationDef(tailId, tail));
            Check(play(tailId) == "Hello.", "a skipped last line simply ends the conversation");

            // Trace says why.
            var trace = new List<string>();
            System.Action<string> sink = trace.Add;
            e.Conversation.Trace += sink;
            play(pickId);
            play(rejoinId);
            e.Conversation.Trace -= sink;
            var traceText = string.Join("\n", trace.ToArray());
            Check(traceText.Contains("branch: else -> line \"none\""), "the trace names the Branch case that won");
            Check(traceText.Contains("skipped line \"You have A.\": not (flag fork_a)"), "the trace names the line that was skipped and why");

            // Describe is what the trace and diagram print.
            Check((Condition.HasFlag(a) & !Condition.QuestActive("q")).Describe() == "flag fork_a and not quest 'q' active", "Describe reads like a sentence");
            Check(((Condition.HasFlag(a) | Condition.HasFlag(b)) & Condition.HasFlag(c)).Describe() == "(flag fork_a or flag fork_b) and flag fork_c", "Describe brackets nested conditions");

            // Mistakes fail when the content is built.
            var guarded = Line.Of(who, "g");
            guarded.OnlyIf(Condition.HasFlag(a));
            Check(Throws(() => guarded.OnlyIf(Condition.HasFlag(b))), "a line takes one condition; combine them with & or |");
            Check(Throws(() => guarded.OnlyIf(null)), "a null condition is rejected");
            Check(Throws(() => Condition.All(Condition.HasFlag(a))), "All needs at least two conditions");
            Check(Throws(() => { var bad = Condition.HasFlag(a) & (Condition)null; }), "a null part is rejected");
            var menu = Line.Of(who, "menu").OnlyIf(Condition.HasFlag(a)).Option("ok", null);
            Check(Throws(() => new ConversationDef(new ConversationId("fork_menu"), menu)), "a line can't have both a condition and options");

            var spin = new Branch();
            spin.Else(spin);
            Check(Throws(() => new ConversationDef(new ConversationId("fork_spin"), spin)), "a Branch that only leads back to itself is rejected");
            var skipLoop = Line.Of(who, "s").OnlyIf(Condition.HasFlag(a));
            skipLoop.GoTo(skipLoop);
            Check(Throws(() => new ConversationDef(new ConversationId("fork_skip"), skipLoop)), "a conditional line that only leads back to itself is rejected");
            var again = Line.Of(who, "Again?");
            again.GoTo(again);
            Check(!Throws(() => new ConversationDef(new ConversationId("fork_again"), again)), "looping back to a line that is shown is still fine");

            // The validator looks inside conditions, compound ones and line guards included.
            var ve = new GameEngine(Q.Group("root", "Root").Add(Q.Manual("real", "Real step")));
            var guardedLine = Line.Of(who, "x");
            guardedLine.SayIf(Condition.QuestActive("real") & Condition.QuestDone("nope"), who, "y");
            ve.Register(new ConversationDef(new ConversationId("fork_typo_guard"), guardedLine));
            ve.Register(new ConversationDef(new ConversationId("fork_typo_branch"),
                new Branch().If(Condition.HasFlag(a) | !Condition.QuestActive("also_nope"), Line.Of(who, "z")).Else(Line.Of(who, "w"))));
            var problems = ContentValidator.Validate(ve);
            foreach (var problem in problems) log.AppendLine("  " + problem);
            Check(problems.Count == 2, "a mistyped quest step is found inside a line guard and inside | and ! (the real step passes)");

            // The diagram.
            var q = Line.Of(who, "Say \"hi\"");
            q.SayIf(Condition.HasFlag(a), who, "Extra.").Say(who, "Done.");
            var diagram = new ConversationDef(new ConversationId("fork_diagram"),
                new Branch().If(Condition.HasFlag(b), q)).ToMermaid();
            Check(diagram.StartsWith("flowchart TD"), "ToMermaid starts a flowchart");
            Check(diagram.Contains("flag fork_b") && diagram.Contains("nothing matched"), "it labels Branch cases, and the case where nothing matches");
            Check(diagram.Contains("[if flag fork_a] Tester: Extra.") && diagram.Contains("skipped"), "it marks conditional lines and their skip path");
            Check(diagram.Contains("Say 'hi'") && !diagram.Contains("Say \"hi\""), "quotes in dialogue can't break the diagram");
        }

        static void QuestIdTest()
        {
            log.AppendLine("typed quest ids (conversations, triggers, validator, Journey content)");
            var intro = new QuestId("qi_intro");
            var gate = new QuestId("qi_gate");
            var ghost = new QuestId("qi_ghost");
            var who = new Speaker("Tester");

            // Conditions and effects by QuestId, next to the & operator from the conversation forks.
            var e = new GameEngine(Q.Group("qi_root", "Root").Sequential().Add(Q.Manual(intro, "Intro"), Q.Manual(gate, "Gate")));
            var routing = new Branch()
                .If(Condition.QuestActive(intro), Line.Of(who, "intro"))
                .If(Condition.QuestDone(intro) & Condition.QuestActive(gate), Line.Of(who, "gate"))
                .Else(Line.Of(who, "idle"));
            var talkId = new ConversationId("qi_talk");
            e.Register(new ConversationDef(talkId, routing).Then(Effect.CompleteQuest(intro)));
            e.StartGame();

            System.Func<string> play = () =>
            {
                e.StartConversation(talkId);
                var text = e.Conversation.Current.Text;
                while (e.Conversation.Active) e.Conversation.Advance();
                return text;
            };
            Check(play() == "intro", "QuestActive(QuestId) picks the line while the step is Active");
            Check(e.Quests.Get(intro).State == NodeState.Completed && e.Quests.Get(gate).State == NodeState.Active, "CompleteQuest(QuestId) completes it when the talk ends");
            Check(play() == "gate", "QuestDone(QuestId) & QuestActive(QuestId) now picks the next line");
            e.Quests.Complete(gate);
            Check(play() == "idle", "and Else once both steps are done");

            // Triggers by QuestId.
            var e2 = new GameEngine(Q.Group("qi_root2", "Root").Sequential().Add(Q.Manual(intro, "Intro")));
            var tipId = new ConversationId("qi_tip");
            e2.Register(new ConversationDef(tipId, Line.Of(who, "Psst.")));
            e2.InterruptWhen(intro, NodeState.Completed, tipId);
            e2.StartGame();
            e2.Quests.Complete(intro);
            e2.Tick(0.016f, 0f, 0f);
            Check(e2.Conversation.Active && e2.Conversation.Current.Text == "Psst.", "InterruptWhen(QuestId) interrupts when the step reaches that state");

            var e3 = new GameEngine(Q.Group("qi_root3", "Root").Sequential().Add(Q.Manual(intro, "Intro")));
            string playing = null;
            e3.CutsceneRequested += id => playing = id;
            e3.PlayCutsceneWhen(intro, NodeState.Completed, "qi_cut");
            e3.StartGame();
            e3.Quests.Complete(intro);
            e3.Tick(0.016f, 0f, 0f);
            Check(playing == "qi_cut", "PlayCutsceneWhen(QuestId) plays the cutscene when the step reaches that state");

            Check(Throws(() => Condition.QuestActive(default(QuestId))) && Throws(() => Condition.QuestDone(default(QuestId)))
                  && Throws(() => Effect.CompleteQuest(default(QuestId))), "an empty QuestId is rejected by conditions and effects");
            Check(Throws(() => e2.InterruptWhen(default(QuestId), NodeState.Completed, tipId))
                  && Throws(() => e3.PlayCutsceneWhen(default(QuestId), NodeState.Completed, "qi_cut")), "and by the triggers");

            // The validator reads a QuestId like any other id.
            var ve = new GameEngine(Q.Group("qi_root4", "Root").Add(Q.Manual(intro, "Intro")));
            ve.Register(new ConversationDef(new ConversationId("qi_typo"),
                new Branch().If(Condition.QuestActive(intro), Line.Of(who, "x")).If(Condition.QuestActive(ghost), Line.Of(who, "y")).Else(Line.Of(who, "z"))));
            var problems = ContentValidator.Validate(ve);
            foreach (var problem in problems) log.AppendLine("  " + problem);
            Check(problems.Count == 1, "a QuestId naming a step the tree doesn't have is reported; the real one passes");

            // Journey's declared step ids.
            var declared = new Dictionary<string, string>();   // id text -> declaring field
            bool unique = true;
            foreach (var f in typeof(JourneyToTheEndModel.Steps).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var id = (QuestId)f.GetValue(null);
                if (!id.IsValid || declared.ContainsKey(id.Value)) { unique = false; log.AppendLine("  empty or repeated step id: " + f.Name); }
                else declared[id.Value] = f.Name;
            }
            Check(unique && declared.Count > 0, "every Journey step id is declared once, with its own text");

            var j = JourneyToTheEnd.Create();
            var undeclared = new List<string>();
            var walk = new Stack<QuestNode>();
            walk.Push(j.Quests.Root);
            while (walk.Count > 0)
            {
                var node = walk.Pop();
                if (!declared.ContainsKey(node.Id)) undeclared.Add(node.Id);
                for (int i = 0; i < node.Children.Count; i++) walk.Push(node.Children[i]);
            }
            foreach (var id in undeclared) log.AppendLine("  not declared in JourneyToTheEndModel.Steps: " + id);
            Check(undeclared.Count == 0, "every step in the live Journey quest tree has a declared id (a new step needs one in Steps)");

            // Saves store these texts, so a rename here would orphan progress.
            // This is the list to extend when a step ships; removing or renaming an entry is what the check exists to catch.
            string[] saved = {
                "journey-to-the-capital",
                // chapter 1
                "chapter-1", "talk_abraham", "Collect Items", "get_map",
                "get_list", "Get Dad's Old Sword", "get_starter_sword", "defeat_dire_wolves",
                "make_rations", "talk_abraham_rations", "gather_food", "get_water", "get_potato",
                "get_rabbit_meat", "make_stew", "talk_abraham_ready",
                // chapter 2
                "chapter-2", "travel_to_capital", "bandit_ambush", "simone_wake",
                "prove_yourself", "spar_loss", "kids_beat_you", "try_the_orbs",
                "touch_orb_dawnward", "touch_orb_dawnshift", "touch_orb_dawnreach", "touch_orb_dawnforge",
                "touch_orb_dawnbind", "orb_reveal", "beat_kids", "beat_carter",
                "beat_carson", "talk_simone_hideout",
                // chapter 3
                "chapter-3", "travel_to_castle", "castle_part_1", "defeat_elites",
                "castle_part_2", "reach_penelope_chapel", "defeat_penelope",
                "castle_finale", "reach_banyorp_throne", "defeat_banyorp", "banyorp_fate", "take_the_money",
                "seek_the_truth" };
            bool allThere = true;
            foreach (var id in saved)
                if (!declared.ContainsKey(id) || j.Quests.Get(id) == null) { allThere = false; log.AppendLine("  missing: " + id); }
            Check(allThere, "the Journey step ids that saves know are still declared and still in the quest tree");

            // Declared but not in the tree is allowed (it just carries no progress); say so, so a leftover is not a surprise.
            foreach (var kv in declared)
                if (j.Quests.Get(kv.Key) == null) log.AppendLine("  note: '" + kv.Key + "' (" + kv.Value + ") is declared but is not in the quest tree");
        }

        static void InteractionActionTest()
        {
            log.AppendLine("interaction actions (typed payloads)");
            var e = SaturdayWorld.Create();
            e.StartGame();

            // Pick carries a real Item: standing on a plant and pressing the button fills the bag.
            var herb = e.Interactions.Get("herb_0");
            e.Tick(0f, herb.X, herb.Y);
            int before = e.Facts.Count(new Item("herb"));
            e.Interact();
            Check(e.Facts.Count(new Item("herb")) == before + 1, "Pick puts its item in the bag");

            // Open carries a UiPanel: the stove asks for the Craft menu (it used to pass "stove" while the HUD waited for "craft").
            UiPanel? opened = null;
            e.UiRequested += delegate (UiPanel panel) { opened = panel; };
            var stove = e.Interactions.Get("stove");
            e.Tick(0f, stove.X, stove.Y);
            e.Interact();
            Check(opened == UiPanel.Craft, "the stove opens the Craft panel");

            // Talk to a conversation nobody registered: the press is not swallowed silently.
            string toast = null;
            e.Toast += delegate (string m) { toast = m; };
            var ghost = new Interactable("ghost") { Action = InteractionAction.Talk(new ConversationId("nobody_home")) };
            ghost.SetPosition(500f, 500f);
            e.Interactions.Register(ghost);
            e.Tick(0f, 500f, 500f);
            e.Interact();
            Check(toast != null && toast.StartsWith("[No conversation"), "Talk with an unregistered conversation says so");
            Check(!e.Conversation.Active, "and starts nothing");

            // Custom runs your code.
            bool ran = false;
            var custom = new Interactable("custom") { Action = InteractionAction.Custom(delegate (Interactable it) { ran = true; }) };
            custom.SetPosition(900f, 900f);
            e.Interactions.Register(custom);
            e.Tick(0f, 900f, 900f);
            e.Interact();
            Check(ran, "Custom runs its callback");

            // An interactable with no action is simply inert.
            var inert = new Interactable("inert");
            inert.SetPosition(-900f, -900f);
            e.Interactions.Register(inert);
            e.Tick(0f, -900f, -900f);
            Check(e.Interact(), "an interactable with no action still takes the press");

            // Incomplete actions fail when they are built.
            Check(Throws(() => InteractionAction.Talk(default(ConversationId))), "Talk needs a conversation id");
            Check(Throws(() => InteractionAction.Pick(null)), "Pick needs an item");
            Check(Throws(() => InteractionAction.Use("")), "Use rejects an empty key (Use() defaults to the id)");
            Check(Throws(() => InteractionAction.Pursue("")), "Pursue needs a quest node id");
            Check(Throws(() => InteractionAction.Custom(null)), "Custom needs a callback");
        }

        static void GestureTest()
        {
            log.AppendLine("gestures");
            var e = SaturdayWorld.Create();
            e.StartGame();
            int slot = -1;
            e.SlotGestured += delegate (int s) { slot = s; };

            var swipe = new List<GPoint>();
            for (int i = 0; i <= 20; i++) swipe.Add(new GPoint(i * 5f, (i % 2) * 2f));
            e.SubmitStroke(swipe);
            Check(slot == 0, "a drawn swipe fires slot 0 when no chore claims it");
        }

        static void CraftingTest()
        {
            log.AppendLine("crafting");
            var quest = Q.Group("root", "Root").Add(Q.Leaf("brew", "Brew tea", TutorialEvents.Craft, "tea"));
            var g = new GameEngine(quest);
            
            Item leaf = new Item("leaf", "leaf");
            
            g.Recipes.Add(new Recipe("tea", "Tea", "brew").Need(leaf, 2));
            g.StartGame();

            g.Facts.Give(leaf, 1);
            Check(!g.CanCraft("tea"), "missing ingredients: cannot craft");
            g.Facts.Give(leaf, 1);
            Check(g.Craft("tea"), "with ingredients it crafts");
            Check(g.Facts.Count(leaf) == 0, "ingredients are consumed");
            Check(g.Quests.Get("brew").State == NodeState.Completed, "crafting advances the quest");

            // Outputs: a recipe that Gives puts the result in the bag.
            Item plank = new Item("plank", "plank"), log2 = new Item("log", "log");
            g.Recipes.Add(new Recipe("planks", "Planks").Need(log2, 1).Give(plank, 4).At("workbench"));
            g.Facts.Give(log2, 1);
            Check(g.Craft("planks"), "a recipe with no quest node crafts");
            Check(g.Facts.Count(plank) == 4 && g.Facts.Count(log2) == 0, "crafting hands over the result and takes the ingredients");
            Check(g.Recipes.Get("planks").Station == "workbench", "a recipe remembers its station");

            Check(g.Recipes.ForStation("workbench").Count >= 1 && g.Recipes.ForStation("forge").Contains(g.Recipes.Get("tea")) &&
                  !g.Recipes.ForStation("forge").Contains(g.Recipes.Get("planks")), "a station sees its own recipes and the unassigned ones");

            // Cooking is a kind of crafting: a CookedRecipe sits in the same book, and the pot only cooks those.
            var book = g.Recipes;
            var stewRecipe = new CookedRecipe("stew", 
              "Stew",
                5f,
                5f,
                new QualityTable<int>(1, 2, 3, 4))
                .Need("meat", 1)
                .NeedLiquid(Liquid.Water, 1);   // a cooked recipe says which liquid it wants; the stove only cooks a match
            book.Add(stewRecipe);
            Check(book.Get("stew") is CraftingSystem.Cooking.Kitchen.CookedRecipe, "the book holds cooked recipes next to plain ones");
            Check(book.Get("stew").Needs.Count == 1 && book.Get("stew").NeedIds["meat"] == 1, "a cooked recipe's ingredients are ordinary Needs");

            var stove = new CraftingSystem.Cooking.Kitchen.Stove(book, CraftingSystem.Cooking.Liquids.BoilSchedule.Default);
            var can = new CraftingSystem.Cooking.Liquids.Canister();
            can.TryFill(Liquid.Water, CraftingSystem.Cooking.Liquids.WaterQuality.Clean, 2);
            stove.PourFrom(can);
            Check(stove.TryAddIngredient("log") == CraftingSystem.Cooking.Kitchen.AddResult.NotAllowed, "the stove ignores plain recipes (log is not a stew ingredient)");
            Check(stove.TryAddIngredient("meat") == CraftingSystem.Cooking.Kitchen.AddResult.Added, "the stove accepts a cooked recipe's ingredient");
            Check(stove.Phase == CraftingSystem.Cooking.Kitchen.StovePhase.Cooking, "a complete cooked recipe starts cooking");
        }

        static void InteractableKindTest()
        {
            log.AppendLine("interactable kinds");
            var e = SaturdayWorld.Create();
            Check(e.Interactions.Get("dad").Kind is Npc, "dad is an Npc");
            Check(e.Interactions.Get("herb_0").Kind is Plant, "herbs are Plants");
            Check(new Npc(0, 0).Equals(new Npc(0,0)) && !new Npc(0,0).Equals(new Gate(0,0)), "kinds are equal by type");
            Check(e.Interactions.Get("stove").Kind.GetId() == "stove", "GetId keeps the old string for view code");
        }

        static void RewardTest()
        {
            log.AppendLine("quest rewards");
            var gem = new Item("gem", "Gem");
            var quest = Q.Group("root", "Root").Sequential().Add(
                Q.Manual("find_gem", "Find a gem").Grants(gem, 2).Grants(Experience.XP, 10));
            var g = new GameEngine(quest);
            var seen = new List<string>();
            g.RewardGranted += (node, r) => seen.Add(r.Type.GetId() + "x" + r.Amount);
            g.StartGame();

            Check(new Item("gem", "A different display name").Equals(gem), "items with the same id are the same item");
            Check(!new Item("gem").Equals(new Unlock("gem")), "same id but a different kind is NOT the same reward");

            g.Quests.Complete("find_gem");
            Check(g.Facts.Count(new Item("gem")) == 2, "an Item reward lands in the bag");
            Check(seen.Count == 2 && seen[0] == "gemx2" && seen[1] == "XPx10", "every reward reaches RewardGranted, in order");
        }

        // ---------------------------------------------------------------- quest -> engine.UnlockOpening

        static void OpeningUnlockRewardTest()
        {
            log.AppendLine("a quest step unlocks a door through the engine");

            // The quest names the opening; the engine makes the UnlockOpening call when the step completes.
            System.Func<QuestNodeDef> gateQuest = delegate
            {
                return Q.Group("root", "Root").Sequential().Add(
                    Q.Manual("find_key", "Find the key").UnlocksOpening("way"),
                    Q.Leaf("through", "Go through", ConditionTypes.Use, "way"));
            };
            var gate = new Opening().StartsLocked();
            var e = new GameEngine(gateQuest());
            e.AddInteractable(new Interactable("way") { Kind = new Gate(0, 0), Action = InteractionAction.Operate(gate) });
            var seen = new List<string>();
            e.RewardGranted += (node, r) => seen.Add(r.Type.GetId());
            e.StartGame();
            e.Tick(0.016f, 0f, 0f);
            e.Interact();
            Check(gate.IsLocked && !gate.IsOpen, "before the step, the gate is locked");
            e.Quests.Complete("find_key");
            Check(!gate.IsLocked && !gate.IsOpen, "completing the step unlocks the gate without opening it");
            Check(seen.Count == 1 && seen[0] == "unlock_opening:way", "the reward still reaches RewardGranted for your UI");
            e.Interact();
            Check(gate.IsOpen && e.Quests.Get("through").State == NodeState.Completed, "the player can now open it, and the next step completes");

            // Declared ids work too, and equal ids are the same reward.
            Check(new OpeningUnlock(JourneyToTheEndModel.Openings.PropertyGate).Equals(new OpeningUnlock(new InteractableId("property_gate"))), "an unlock is identified by its opening's id");
            bool threw = false;
            try { new OpeningUnlock(default(InteractableId)); } catch (System.ArgumentException) { threw = true; }
            Check(threw, "an unlock with no id is refused when the quest is written, not at runtime");

            // The quest finishes before the gate's scene has ever loaded: the unlock is remembered for when it does.
            var early = new GameEngine(gateQuest());
            early.StartGame();
            early.Quests.Complete("find_key");
            var lateGate = new Opening().StartsLocked();
            early.AddInteractable(new Interactable("way") { Action = InteractionAction.Operate(lateGate) });
            Check(!lateGate.IsLocked && !lateGate.IsOpen, "a gate whose scene loads later still arrives unlocked");

            // ... and that survives a save.
            var save = early.Save();
            var reloaded = new GameEngine(gateQuest());
            reloaded.Load(save);
            var reloadedGate = new Opening().StartsLocked();
            reloaded.AddInteractable(new Interactable("way") { Action = InteractionAction.Operate(reloadedGate) });
            Check(!reloadedGate.IsLocked, "and the unlock is still there after loading a save");
        }

        // ---------------------------------------------------------------- forced conversations

        static GameEngine InterruptEngine(float dadX, out List<string> log2)
        {
            var events = new List<string>();
            var e = new GameEngine(Q.Group("root", "Root").Sequential().Add(
                Q.Manual("sword", "Pick up the sword"),
                Q.Talk("show_dad", "Show Dad the sword", "dad")));
            var dad = new Speaker("Dad");
            var tip = Line.Of(dad, "That's my old blade.");
            tip.Say(dad, "Go on, take a swing.");
            e.Register(new ConversationDef(new ConversationId("sword_tip"), tip).Then(Effect.Raise(ConditionTypes.Talk, "dad")));
            var dadAt = new Interactable("dad");
            dadAt.SetPosition(dadX, 0f);
            e.AddInteractable(dadAt);
            e.InterruptStarted += r => events.Add("start:" + r.Conversation);
            e.InterruptEnded += r => events.Add("end:" + r.Conversation);
            e.StartGame();
            e.Tick(0.016f, 0f, 0f);
            log2 = events;
            return e;
        }

        static void InterruptTest()
        {
            log.AppendLine("forced conversation (interruption)");
            var tipId = new ConversationId("sword_tip");
            var dadId = new InteractableId("dad");
            List<string> events;
            float fx, fy;

            // The sword moment: a quest step completing freezes the player at once, then Dad talks.
            var e = InterruptEngine(3f, out events);
            e.InterruptWhen("sword", NodeState.Completed, tipId, dadId);
            e.Quests.Complete("sword");
            Check(e.UiBlocking && e.InterruptPending && !e.Conversation.Active, "the moment the sword is picked up, input is frozen");
            e.Tick(0.016f, 0f, 0f);
            Check(e.Conversation.Active && e.Interrupting && e.Conversation.Current.Text == "That's my old blade.", "next tick the dialogue opens by itself");
            Check(!e.UiBlocking, "while the dialogue is up the button advances it (the controller is held by Conversation.Active)");
            Check(events.Count == 1 && events[0] == "start:sword_tip", "the view layer is told it started");
            Check(e.Quests.Get("show_dad").State == NodeState.Active, "'Show Dad' is waiting while he talks");

            Check(e.CurrentInterrupt.FacesSpeaker && e.TryGetInterruptFacing(out fx, out fy) && fx > 0.99f && System.Math.Abs(fy) < 0.01f, "Dad is close, so the player turns toward him");
            e.Tick(0.016f, 1f, 2f);
            Check(e.TryGetInterruptFacing(out fx, out fy) && System.Math.Abs(fx - 2f) < 0.01f && System.Math.Abs(fy + 2f) < 0.01f, "and keeps looking at him as the positions change");

            e.Interact();
            Check(e.Conversation.Active && e.Conversation.Current.Text == "Go on, take a swing.", "the button moves through the lines");
            e.Interact();
            Check(!e.Conversation.Active && !e.Interrupting && events.Count == 2 && events[1] == "end:sword_tip", "when it ends the player is free and the view layer is told");
            Check(!e.TryGetInterruptFacing(out fx, out fy), "and nothing turns the player any more");
            Check(e.Quests.Get("show_dad").State == NodeState.Completed, "the 'Show Dad the sword' step finished by itself, no walking back");

            // Once means once: the engine remembers it played (in the save), and a remembered one never fires again.
            const string seenFlag = "interrupt:sword:Completed:sword_tip";
            Check(e.Save().Flags.Contains(seenFlag), "the save remembers that it already played");
            var again = InterruptEngine(3f, out events);
            again.InterruptWhen("sword", NodeState.Completed, tipId, dadId);
            again.Facts.SetFlag(seenFlag);
            again.Quests.Complete("sword");
            again.Tick(0.016f, 0f, 0f);
            Check(!again.Conversation.Active && !again.InterruptPending && !again.UiBlocking, "a once-only interruption that already played does not play again");

            // Far away it is a voice (headset, loudspeaker): the player is stopped but keeps their heading.
            var far = InterruptEngine(50f, out events);
            far.Interrupt(tipId, dadId);
            far.Tick(0.016f, 0f, 0f);
            Check(far.Conversation.Active && !far.CurrentInterrupt.FacesSpeaker && !far.TryGetInterruptFacing(out fx, out fy), "a speaker far away talks without the player turning");

            // The other two settings, and no speaker at all.
            var always = InterruptEngine(50f, out events);
            always.Interrupt(tipId, dadId, InterruptFacing.Always);
            always.Tick(0.016f, 0f, 0f);
            Check(always.TryGetInterruptFacing(out fx, out fy) && fx > 0.99f, "Always turns toward the speaker even from far away");
            var never = InterruptEngine(3f, out events);
            never.Interrupt(tipId, dadId, InterruptFacing.Never);
            never.Tick(0.016f, 0f, 0f);
            Check(never.Conversation.Active && !never.TryGetInterruptFacing(out fx, out fy), "Never keeps the player's heading even next to the speaker");
            var voice = InterruptEngine(3f, out events);
            voice.Interrupt(tipId);
            voice.Tick(0.016f, 0f, 0f);
            Check(voice.Conversation.Active && !voice.CurrentInterrupt.FacesSpeaker && !voice.TryGetInterruptFacing(out fx, out fy), "with no speaker it is just a voice");

            // It never talks over anything else.
            var busy = InterruptEngine(3f, out events);
            var other = Line.Of(new Speaker("Cow"), "Moo.");
            busy.Register(new ConversationDef(new ConversationId("moo"), other));
            busy.StartConversation(new ConversationId("moo"));
            busy.Interrupt(tipId, dadId);
            busy.Tick(0.016f, 0f, 0f);
            Check(busy.Conversation.Current.Text == "Moo." && !busy.UiBlocking, "it waits behind a conversation already open, which can still be finished with the button");
            busy.Interact();
            busy.Tick(0.016f, 0f, 0f);
            Check(busy.Conversation.Active && busy.Conversation.Current.Text == "That's my old blade.", "and starts as soon as that one ends");

            var cut = InterruptEngine(3f, out events);
            string playing = null;
            cut.CutsceneRequested += id => playing = id;
            cut.PlayCutscene("intro");
            cut.Interrupt(tipId, dadId);
            cut.Tick(0.016f, 0f, 0f);
            Check(playing == "intro" && !cut.Conversation.Active && cut.UiBlocking, "it waits for a cutscene");
            cut.CutsceneFinished("intro", false);
            cut.Tick(0.016f, 0f, 0f);
            Check(cut.Conversation.Active, "and plays right after it");

            var menu = InterruptEngine(3f, out events);
            menu.UiBlocking = true;   // a shop or crafting menu is open
            menu.Interrupt(tipId, dadId);
            menu.Tick(0.016f, 0f, 0f);
            Check(!menu.Conversation.Active, "it waits while a menu is open");
            menu.UiBlocking = false;
            menu.Tick(0.016f, 0f, 0f);
            Check(menu.Conversation.Active, "and opens when the menu closes");

            // A typo must not freeze the player forever.
            var typo = InterruptEngine(3f, out events);
            string toast = null;
            typo.Toast += s => toast = s;
            typo.Interrupt(new ConversationId("no_such_talk"), dadId);
            Check(typo.UiBlocking, "frozen while it is queued");
            typo.Tick(0.016f, 0f, 0f);
            Check(!typo.UiBlocking && !typo.Conversation.Active && toast != null && toast.Contains("no_such_talk"), "an unknown conversation id is dropped with a message, and the player is free");

            // The real Journey content: chapter 1 opens on Dad's talk, and picking up his axe makes him stop you.
            var j = JourneyToTheEnd.Create();
            var abraham = new Interactable("abraham");
            abraham.SetPosition(2f, 0f);
            j.AddInteractable(abraham);
            j.StartGame();
            j.Tick(0.016f, 0f, 0f);
            Check(StateOf(j, StepIds.TalkAbraham) == NodeState.Active, "chapter 1 opens on 'Talk To Dad'");

            j.StartConversation(JourneyToTheEndConversations.Convos.Abraham);   // the first real talk with Dad
            while (j.Conversation.Active) j.Interact();
            Check(j.Quests.Get("talk_abraham").State == NodeState.Completed, "the first talk completes 'Talk To Dad'");
            Check(j.Quests.Get("get_starter_sword").State == NodeState.Active && !j.Interrupting, "after it, the axe is out there to be found");

            j.GiveLoot(JourneyToTheEndModel.OneTimeItems.worldMap, 1);
            j.GiveLoot(JourneyToTheEndModel.OneTimeItems.dadsList, 1);
            j.GiveLoot(JourneyToTheEndModel.OneTimeItems.starterAxe, 1);
            Check(j.UiBlocking, "picking up Dad's axe freezes the player");
            Check(j.Facts.HasFlag("sword_collected"), "and it sets the flag that wakes the wolves in the cavern");
            j.Tick(0.016f, 0f, 0f);
            Check(j.Conversation.Active && j.Conversation.Current.Speaker.Name == "Abraham" && j.CurrentInterrupt.FacesSpeaker, "Dad starts talking and the player turns to him");
            j.Interact();
            j.Interact();
            Check(!j.Conversation.Active && !j.Interrupting && !j.UiBlocking, "when he is done the player is free");
            Check(j.Quests.Get("defeat_dire_wolves").State == NodeState.Active && j.Quests.Get("talk_abraham_rations").State == NodeState.Locked,
                "after the axe the wolves must be fought, and the rations talk waits until they are dead");

            for (int i = 0; i < 8; i++) j.RaiseQuestEvent(ConditionTypes.Defeat, "dire_wolf");
            Check(j.Quests.Get("defeat_dire_wolves").State == NodeState.Completed && j.Quests.Get("talk_abraham_rations").State == NodeState.Active,
                "killing the wolves sends the player home to the rations talk");

            j.StartConversation(JourneyToTheEndConversations.Convos.Abraham);
            Check(j.Conversation.Current.Text.Contains("rations"), "talking to Dad now gives the rations talk");
            while (j.Conversation.Active) j.Interact();
            Check(j.Quests.Get("talk_abraham_rations").State == NodeState.Completed && j.Quests.Get("get_potato").State == NodeState.Active,
                "and finishing it opens the potato and rabbit meat steps");

            j.GiveLoot(JourneyToTheEndModel.Items.potato, 3);
            j.GiveLoot(JourneyToTheEndModel.Items.rabbitMeat, 1);
            j.RaiseQuestEvent("Liquid", "water");
            Check(j.Quests.Get("get_water").State == NodeState.Completed, "drawing water finishes its own step");
            Check(j.Quests.Get("make_stew").State == NodeState.Active, "with both gathered, the stew is next");
            j.RaiseQuestEvent("Craft", "rabbit_stew");
            Check(j.Quests.Get("talk_abraham_ready").State == NodeState.Active, "the stew made, Dad is the next step");

            j.StartConversation(JourneyToTheEndConversations.Convos.Abraham);
            Check(j.Conversation.Current.Text.EndsWith("you ready?"), "Dad asks if he is ready");
            while (j.Conversation.Active) j.Interact();
            Check(j.Quests.Get("chapter-1").State == NodeState.Completed && j.Quests.Get("travel_to_capital").State == NodeState.Active,
                "and that ends chapter 1: the road to chapter 2 opens");

            // Content mistakes are reported before play.
            var broken = new GameEngine(Q.Group("root", "Root").Add(Q.Manual("real", "Real").UnlocksOpening("ghost_gate")));
            broken.InterruptWhen("nope", NodeState.Completed, new ConversationId("missing_convo"), new InteractableId("ghost_npc"));
            Check(ContentValidator.Validate(broken).Count == 4, "a missing step, conversation, speaker and opening id are each reported");
            var fine = new GameEngine(Q.Group("root", "Root").Add(Q.Manual("real", "Real").UnlocksOpening(JourneyToTheEndModel.Openings.PropertyGate)));
            Check(ContentValidator.Validate(fine).Count == 0, "a declared opening id passes");
        }

        static void FaceTowardTest()
        {
            log.AppendLine("turning the player toward a speaker");

            // 2D: snaps, and works while the player is locked out of input.
            var p = new PlayerCore();
            p.Locked = true;
            p.FaceToward(0f, 5f);
            p.Update(0.016f, new PlayerInput { MoveX = 1f });
            Check(System.Math.Abs(p.FacingX) < 0.01f && System.Math.Abs(p.FacingY - 1f) < 0.01f && p.VelocityX == 0f, "2D: locked, it turns to face the direction and does not move");
            p.FaceToward(0f, 0f);
            Check(System.Math.Abs(p.FacingY - 1f) < 0.01f, "a zero direction is ignored");

            // 3D: turns smoothly while locked (+Z to +X is 90 degrees), and the order is forgotten once the player is free.
            var q = new PlayerCore3D();
            q.Grounded = true;
            q.Locked = true;
            q.FaceToward(1f, 0f);
            for (int i = 0; i < 40; i++) q.Update(0.016f, new PlayerInput());
            Check(System.Math.Abs(q.YawDegrees - 90f) < 0.5f && q.FacingX > 0.99f, "3D: locked, it turns toward the speaker");
            q.Locked = false;
            q.Update(0.016f, new PlayerInput());
            q.FaceToward(0f, -1f);   // an order given while free is not obeyed on its own...
            q.Update(0.016f, new PlayerInput());
            Check(System.Math.Abs(q.YawDegrees - 90f) < 0.5f, "3D: free to move again, it stays as it was");
        }

        static void InventoryBridgeTest()
        {
            log.AppendLine("quest items <-> inventory bag");
            var g = new GameEngine(new QuestNodeDef("root", "Game"));

            g.Facts.Give(new Item("herb"), 3);
            Check(g.Inventory.Bag.CountOf("herb") == 3, "a quest Item lands in the real inventory bag");
            Check(g.Facts.Count(new Item("herb", "any name")) == 3, "Facts reads the same bag back by id");
            Check(g.ItemDb.Contains("herb") && g.ItemDb.Get("herb").Category == InventorySystem.ItemCategory.Material, "known quest items have a real definition");

            g.Facts.Give(new Item("mystery_orb"), 1);
            Check(g.Inventory.Bag.CountOf("mystery_orb") == 1 && g.ItemDb.Contains("mystery_orb"), "an unknown item id is auto-defined instead of lost");

            string seen = null;
            g.Facts.ItemChanged += (item, n) => seen = item.Id + "=" + n;
            g.Inventory.Bag.Add("herb", 2);
            Check(seen == "herb=5", "bag changes made outside Facts (shops, equipping) still raise ItemChanged");

            Check(g.Facts.Take(new Item("herb"), 5) && g.Facts.Count(new Item("herb")) == 0, "Take removes from the bag");

            // Bag full: pickups are refused, rewards are held until there is room.
            var sword = new Item("old_sword", "Old Sword");
            var small = new GameEngine(Q.Group("root", "Root").Sequential().Add(
                Q.Manual("get", "Get").Grants(new Item("wooden_sword", "Wooden Sword"), 1)), 1);
            int overflowed = 0;
            small.ItemOverflow += (item, n) => overflowed += n;
            small.StartGame();

            Check(small.GiveLoot(sword, 1) == 0, "a pickup that fits returns 0 left over");
            Check(small.GiveLoot(new Item("wooden_sword"), 1) == 1 && overflowed == 1, "a pickup into a full bag is refused and reported");

            overflowed = 0;
            small.Quests.Complete("get");
            Check(small.Facts.Count(new Item("wooden_sword")) == 0 && small.Facts.HasPending && overflowed == 1, "a quest reward that does not fit is held, not lost");

            small.Facts.Take(sword, 1);
            small.Tick(0.016f, 0f, 0f);
            Check(small.Facts.Count(new Item("wooden_sword")) == 1 && !small.Facts.HasPending, "held rewards arrive once the bag has room");
        }

        /// <summary>The smallest possible wielder, just enough to build a WeaponController.</summary>
        sealed class TestWielder : GW.IWielder
        {
            public int Level { get; set; }
            public TestWielder() { Level = 1; }
            public int EntityId { get { return 1; } }
            public int Team { get { return 0; } }
            public global::Game.Core.Vec2 Position { get { return global::Game.Core.Vec2.Zero; } }
            public global::Game.Core.Vec2 Facing { get { return new global::Game.Core.Vec2(1f, 0f); } }
            public float GetStat(global::Game.Core.StatId stat) { return 0f; }
        }

        static void WeaponLinkTest()
        {
            log.AppendLine("weapons <-> inventory");
            var g = new GameEngine(new QuestNodeDef("root", "Game"));
            g.StartGame();
            var hero = new TestWielder();
            var c = new GW.WeaponController(hero, new GW.WeaponServices());
            g.Gear.Player = c;
            var swordItem = new Item("old_sword");

            g.Facts.Give(swordItem, 1);
            var inBag = g.Gear.InBag("old_sword");
            Check(inBag.Count == 1 && inBag[0].Data.Id == GW.ExampleWeapons.RustySword, "a quest-granted weapon item becomes a real WeaponInstance");

            var epic = g.Gear.Give(GW.ExampleWeapons.RustySword, 5, GW.WeaponRarity.Epic);
            Check(epic != null && g.Facts.Count(swordItem) == 2, "a rolled weapon takes a normal bag slot");

            Check(g.Gear.EquipFromBag(c, epic) == GB.WeaponEquipResult.Success && c.Weapon == epic, "equipping hands the exact instance to the controller");
            Check(g.Facts.Count(swordItem) == 1 && !g.Gear.InBag("old_sword").Contains(epic), "an equipped weapon leaves the bag");

            var rare = g.Gear.Give(GW.ExampleWeapons.RustySword, 3, GW.WeaponRarity.Rare);
            g.Facts.Take(swordItem, 1);   // a sale or a spend removes the LEAST valuable copy
            var left = g.Gear.InBag("old_sword");
            Check(left.Count == 1 && left[0] == rare, "removing a copy from the bag keeps the best-rolled one");

            Check(g.Gear.EquipFromBag(c, rare) == GB.WeaponEquipResult.Success && c.Weapon == rare, "swapping equips the new weapon");
            Check(g.Gear.InBag("old_sword").Contains(epic) && g.Facts.Count(swordItem) == 1, "the weapon that was held goes back into the bag");

            hero.Level = 0;
            Check(g.Gear.EquipFromBag(c, epic) == GB.WeaponEquipResult.LevelTooLow && c.Weapon == rare, "the level requirement is enforced");
            hero.Level = 1;

            // save / load keeps rarity, level, instance ids and what is equipped
            var save = g.Save();
            var g2 = new GameEngine(new QuestNodeDef("root", "Game"));
            var c2 = new GW.WeaponController(new TestWielder(), new GW.WeaponServices());
            g2.Gear.Player = c2;
            g2.Load(save);
            Check(c2.Weapon != null && c2.Weapon.Rarity == GW.WeaponRarity.Rare && c2.Weapon.Level == 3 && c2.Weapon.InstanceId == rare.InstanceId, "the equipped weapon is restored exactly");
            var back = g2.Gear.InBag("old_sword");
            Check(back.Count == 1 && back[0].Rarity == GW.WeaponRarity.Epic && back[0].Level == 5, "bag weapons keep their level and rarity");

            // unequipping needs a free slot
            var small = new GameEngine(new QuestNodeDef("root", "Game"), 1);
            var c3 = new GW.WeaponController(new TestWielder(), new GW.WeaponServices());
            var w = small.Gear.Give(GW.ExampleWeapons.RustySword);
            small.Gear.EquipFromBag(c3, w);
            small.Facts.Give(new Item("jar"), 1);
            Check(small.Gear.UnequipToBag(c3) == GB.WeaponEquipResult.BagFull && c3.Weapon == w, "unequipping into a full bag is refused");
            small.Facts.Take(new Item("jar"), 1);
            Check(small.Gear.UnequipToBag(c3) == GB.WeaponEquipResult.Success && c3.Weapon == null && small.Facts.Count(swordItem) == 1, "unequipping puts it back in the bag");
        }

        static void InteractableLifetimeTest()
        {
            log.AppendLine("interactables that come and go with scenes");
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            var gate = new Interactable("gate") { Action = InteractionAction.Use(), Once = true };
            e.AddInteractable(gate);
            e.Tick(0.016f, 0f, 0f);
            Check(e.Interact() && gate.Used, "a one-shot interactable is used up");

            Check(e.RemoveInteractable("gate") && e.Interactions.Get("gate") == null, "removing it takes it out of the world");
            var again = e.AddInteractable(new Interactable("gate") { Action = InteractionAction.Use(), Once = true });
            Check(again.Used, "when its scene comes back, a used one-shot is still used");

            var fresh = new Interactable("lever") { Action = InteractionAction.Use(), Once = true };
            e.AddInteractable(fresh);
            e.RemoveInteractable("lever");
            Check(!e.AddInteractable(new Interactable("lever") { Action = InteractionAction.Use(), Once = true }).Used, "an unused one-shot is not marked used");
            Check(!e.RemoveInteractable("nothing_here"), "removing an unknown id is harmless");

            e.RemoveInteractable("gate");                       // the gate's scene is away when the game is saved
            var save = e.Save();
            Check(save.UsedInteractables.Contains("gate"), "a used one-shot is saved even while its scene is not loaded");
            var loaded = new GameEngine(new QuestNodeDef("root", "Game"));
            loaded.Load(save);
            Check(loaded.AddInteractable(new Interactable("gate") { Action = InteractionAction.Use(), Once = true }).Used, "after loading, the scene that arrives later still sees it as used");
        }

        static void InteractionPresentationTest()
        {
            log.AppendLine("interactions acted out before they happen");
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            int ran = 0, asked = 0;
            var lever = e.AddInteractable(new Interactable("lever") { Action = InteractionAction.Custom(delegate { ran++; }), Once = true });
            e.InteractionPresenter = delegate { asked++; return true; };
            e.Tick(0.016f, 0f, 0f);

            e.Interact();
            Check(asked == 1 && ran == 0 && e.InteractionBusy && !lever.Used, "a presenter holds the action back");
            Check(e.Interact() && asked == 1, "a second press is ignored while busy");
            e.CancelInteraction();
            Check(ran == 0 && !e.InteractionBusy && !lever.Used, "interrupted before contact: nothing happens");

            e.Interact();
            e.InteractionContact();
            e.InteractionContact();
            Check(ran == 1 && lever.Used && e.InteractionBusy, "contact runs the action once");
            e.CancelInteraction();
            Check(ran == 1 && lever.Used, "interrupted after contact: it stays done");

            var bell = e.AddInteractable(new Interactable("bell") { Action = InteractionAction.Custom(delegate { ran++; }), Once = true });
            e.Tick(0.016f, 0f, 0f);
            e.Interact();
            e.InteractionFinished();
            Check(ran == 2 && bell.Used && !e.InteractionBusy, "finishing without a contact still runs the action");

            var shut = new Opening().StartsLocked();
            e.AddInteractable(new Interactable("chest") { Action = InteractionAction.Operate(shut) });
            e.Tick(0.016f, 0f, 0f);
            int before = asked;
            e.Interact();
            Check(asked == before && !e.InteractionBusy, "a locked one is refused at once, not acted out");

            e.RemoveInteractable("chest");
            var rope = e.AddInteractable(new Interactable("rope") { Action = InteractionAction.Custom(delegate { ran++; }), Once = true });
            e.InteractionPresenter = delegate { return false; };
            e.Tick(0.016f, 0f, 0f);
            e.Interact();
            Check(ran == 3 && rope.Used && !e.InteractionBusy, "a presenter that passes lets it run at once");
        }

        static GameEngine OpeningEngine(Opening opening, Interactable it, out string[] lastToast)
        {
            var toast = new string[1];
            var e = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Leaf("through", "Go through", ConditionTypes.Use, "way")));
            e.Toast += delegate (string s) { toast[0] = s; };
            e.AddInteractable(it);
            e.StartGame();
            e.Tick(0.016f, 0f, 0f);
            lastToast = toast;
            return e;
        }

        static void OpeningTest()
        {
            log.AppendLine("doors, gates and windows share one set of rules");
            string[] toast;
            var barnKey = new Item("barn_key", "Barn Key");

            // The same rules for every kind: only the kind differs.
            InteractableBase[] kinds = { new Door(0, 0), new Gate(0, 0), new Window(0, 0) };
            bool allOpen = true, allOpening = true;
            for (int i = 0; i < kinds.Length; i++)
            {
                var o = new Opening();
                var it = new Interactable("way") { Kind = kinds[i], Action = InteractionAction.Operate(o) };
                var e = OpeningEngine(o, it, out toast);
                allOpening &= it.Kind is OpeningKind;
                allOpen &= e.Interact() && o.IsOpen;
            }
            Check(allOpening, "Door, Gate and Window are all openings");
            Check(allOpen, "a door, a gate and a window all open the same way");

            // Opening a plain one raises the quest event Use with the interactable's id.
            var plain = new Opening();
            var e1 = OpeningEngine(plain, new Interactable("way") { Action = InteractionAction.Operate(plain) }, out toast);
            e1.Interact();
            Check(e1.Quests.Get("through").State == NodeState.Completed, "opening it raises the quest event Use with its id");

            // Pressing it again once it is open does nothing new.
            e1.Interact();
            Check(plain.IsOpen && toast[0] == "It's already open.", "an open one says so");
            Check(plain.Close() && !plain.IsOpen && plain.TryOpen(false) == OpenResult.Opened, "an open one can be closed and opened again");

            // Locked with nothing to unlock it: a quest or your code has to.
            var sealedOne = new Opening().StartsLocked();
            var e2 = OpeningEngine(sealedOne, new Interactable("way") { Action = InteractionAction.Operate(sealedOne), Once = true }, out toast);
            e2.Interact();
            Check(!sealedOne.IsOpen && sealedOne.IsLocked && toast[0] == "It's locked.", "a locked one stays shut");
            Check(!e2.Interactions.Get("way").Used, "a failed try does not use up a one-shot");
            Check(e2.UnlockOpening("way") && !sealedOne.IsLocked && !sealedOne.IsOpen, "unlocking releases the lock without opening it");
            e2.Interact();
            Check(sealedOne.IsOpen && e2.Interactions.Get("way").Used, "once unlocked it opens, and a one-shot is used up then");
            Check(!e2.UnlockOpening("nothing_here"), "unlocking an unknown id is harmless");

            // Needs a key.
            var needsKey = new Opening().RequiresKey(barnKey, consume: true);
            var e3 = OpeningEngine(needsKey, new Interactable("way") { Action = InteractionAction.Operate(needsKey) }, out toast);
            Check(needsKey.IsLocked, "needing a key means it starts locked");
            e3.Interact();
            Check(!needsKey.IsOpen && toast[0] == "It's locked. You need the Barn Key.", "without the key it stays locked and says what is needed");
            e3.Facts.Give(barnKey, 1);
            e3.Interact();
            Check(needsKey.IsOpen && !needsKey.IsLocked, "with the key it unlocks and opens");
            Check(e3.Facts.Count(barnKey) == 0, "a consumed key is used up");
            needsKey.Close();
            Check(needsKey.TryOpen(false) == OpenResult.Opened, "once unlocked, closing it does not lock it again");
            Check(needsKey.Close() && needsKey.Lock() && needsKey.IsLocked, "Lock() locks it again");

            // A key that is kept stays in the bag.
            var keepKey = new Opening().RequiresKey(barnKey);
            var e4 = OpeningEngine(keepKey, new Interactable("way") { Action = InteractionAction.Operate(keepKey) }, out toast);
            e4.Facts.Give(barnKey, 1);
            e4.Interact();
            Check(keepKey.IsOpen && e4.Facts.Count(barnKey) == 1, "a key that is not consumed stays in the bag");

            // Needs a passcode.
            var coded = new Opening().RequiresPasscode("4821");
            var e5 = OpeningEngine(coded, new Interactable("way") { Action = InteractionAction.Operate(coded), Once = true }, out toast);
            Interactable asked = null;
            e5.PasscodeRequested += delegate (Interactable x) { asked = x; };
            e5.Interact();
            Check(asked != null && asked.Id == "way" && !coded.IsOpen, "a coded one asks for the code instead of opening");
            Check(!e5.Interactions.Get("way").Used, "asking for a code does not use up a one-shot");
            Check(!e5.SubmitPasscode("way", "0000") && toast[0] == "That's not the code.", "a wrong code is refused");
            Check(e5.SubmitPasscode("way", " 4821 ") && coded.IsOpen, "the right code opens it");
            Check(e5.Interactions.Get("way").Used && e5.Quests.Get("through").State == NodeState.Completed, "opening with a code uses up a one-shot and raises the quest event");
            Check(!e5.SubmitPasscode("nothing_here", "4821"), "a code for an unknown id is refused");

            // Key AND code: the key is checked first, and the code is only asked for once the key is there.
            var both = new Opening().RequiresKey(barnKey).RequiresPasscode("7");
            var e6 = OpeningEngine(both, new Interactable("way") { Action = InteractionAction.Operate(both) }, out toast);
            int asks = 0;
            e6.PasscodeRequested += delegate { asks++; };
            e6.Interact();
            Check(asks == 0 && both.IsLocked, "with a key and a code, no code is asked for until the player has the key");
            e6.Facts.Give(barnKey, 1);
            e6.Interact();
            Check(asks == 1 && !both.IsOpen, "with the key, it asks for the code");
            Check(e6.SubmitPasscode("way", "7") && both.IsOpen, "key and code together open it");

            // Open / unlocked state survives its scene going away, and a save.
            var persist = new Opening().RequiresPasscode("1");
            var e7 = OpeningEngine(persist, new Interactable("way") { Action = InteractionAction.Operate(persist) }, out toast);
            e7.SubmitPasscode("way", "1");
            e7.RemoveInteractable("way");
            var back = new Opening().RequiresPasscode("1");
            e7.AddInteractable(new Interactable("way") { Action = InteractionAction.Operate(back) });
            Check(back.IsOpen && !back.IsLocked, "when its scene comes back, an opened one is still open");

            var sealed2 = new Opening().StartsLocked();
            var e8 = OpeningEngine(sealed2, new Interactable("way") { Action = InteractionAction.Operate(sealed2) }, out toast);
            e8.RemoveInteractable("way");                      // its scene is away ...
            Check(e8.UnlockOpening("way"), "a quest can unlock it while its scene is away");
            var save = e8.Save();
            var loaded = new GameEngine(new QuestNodeDef("root", "Game"));
            loaded.Load(save);
            var again = new Opening().StartsLocked();
            loaded.AddInteractable(new Interactable("way") { Action = InteractionAction.Operate(again) });
            Check(!again.IsLocked && !again.IsOpen, "an unlock is saved, and the scene that arrives later sees it");

            var live = new Opening().StartsOpen();
            var e9 = OpeningEngine(live, new Interactable("way") { Action = InteractionAction.Operate(live) }, out toast);
            var loaded2 = new GameEngine(new QuestNodeDef("root", "Game"));
            loaded2.Load(e9.Save());
            var reopened = new Opening();
            loaded2.AddInteractable(new Interactable("way") { Action = InteractionAction.Operate(reopened) });
            Check(reopened.IsOpen, "an open one is saved while its scene is loaded");

            bool refused = false;
            try { new Opening().RequiresPasscode(""); } catch (System.ArgumentException) { refused = true; }
            Check(refused, "an empty passcode is refused");
        }

        static void FlagRewardAndIdTest()
        {
            log.AppendLine("flag rewards and interactable ids");
            var on = new Flag("door_open");
            var off = new Flag("alarm");
            var quest = Q.Group("root", "Root").Sequential().Add(
               Q.Manual("open", "Open the door").Sets(on),
               Q.Manual("quiet", "Quiet the alarm").Clears(off));
            var e = new GameEngine(quest);
            e.Facts.SetFlag(off);
            e.StartGame();
            Check(!e.Facts.HasFlag(on), "a Sets(flag) flag is off until its step completes");
            e.Quests.Complete("open");
            Check(e.Facts.HasFlag(on), "Sets(flag) turns the flag on when the step completes");
            e.Quests.Complete("quiet");
            Check(!e.Facts.HasFlag(off), "Clears(flag) turns it off");
            Check(Throws(() => new FlagReward(null)), "a flag reward needs its flag");

            var abraham = new InteractableId("abraham");
            var talk = Q.Talk("t", "Talk", abraham.ToString());
            Check(talk.Condition.Type == ConditionTypes.Talk && talk.Condition.Key == "abraham", "Q.Talk accepts an InteractableId");
            var raise = Effect.Raise(ConditionTypes.Talk, abraham) as RaiseEffect;
            Check(raise != null && raise.Key == "abraham", "Effect.Raise accepts an InteractableId");
            Check(Throws(() => new InteractableId("")), "an interactable id cannot be empty");
            Check(e.Interactions.Register(new Interactable("abraham")) != null && e.Interactions.Get(abraham) != null, "interactables can be looked up by InteractableId");
            Check(InteractableIds.IsDeclared("abraham") && !InteractableIds.IsDeclared("nobody_declared_this"), "ids declared in an [InteractableIds] class are found");
        }

        static NodeState StateOf(GameEngine e, QuestId id) { return e.Quests.Get(id).State; }

        static void Chapter2Test()
        {
            log.AppendLine("journey chapter 2 (ambush, Simone, the Aura, the orbs, the twins)");
            var e = new GameEngine(Q.Group("ch2_root", "Root").Sequential().Add(JourneyToTheEndQuest.Chapter2()));
            JourneyToTheEnd.AddContent(e);
            e.PlayerLevels.SkillPointsLocked = true;   // as JourneyToTheEnd.Create does
            string playing = null;
            e.CutsceneRequested += id => playing = id;
            e.StartGame();

            Check(StateOf(e, StepIds.TravelToCapital) == NodeState.Active, "chapter 2 opens on the road");
            e.RaiseQuestEvent(ConditionTypes.Reach, JourneyToTheEndModel.Location.BanditPass.Value);
            e.Tick(0.016f, 0f, 0f);
            Check(playing == JourneyToTheEndModel.CutsceneIds.BanditAmbush, "reaching the pass plays the ambush cutscene");
            e.CutsceneFinished(JourneyToTheEndModel.CutsceneIds.BanditAmbush, false);
            Check(e.Facts.HasFlag(JourneyToTheEndModel.Flags.AmbushSurvived) && StateOf(e, StepIds.SimoneWake) == NodeState.Active,
                  "the ambush ends and the wake-up step is next");

            // The wake-up cutscene is started by the scene bridge after the scene loads, not by the quest.
            playing = null;
            e.Tick(0.016f, 0f, 0f);
            Check(playing == null, "the engine does not play 'simone_wake' by itself");
            e.PlayCutscene(JourneyToTheEndModel.CutsceneIds.SimoneWake);
            e.Tick(0.016f, 0f, 0f);   // a requested cutscene starts on the next tick; CutsceneFinished ignores one that has not started
            Check(playing == JourneyToTheEndModel.CutsceneIds.SimoneWake, "once the scene bridge asks, 'simone_wake' plays");
            e.CutsceneFinished(JourneyToTheEndModel.CutsceneIds.SimoneWake, false);
            Check(StateOf(e, StepIds.SparLoss) == NodeState.Active, "after waking, the first fight is on");

            playing = null;
            e.RaiseQuestEvent(JourneyToTheEndModel.StoryEvents.Spar, JourneyToTheEndModel.StoryEvents.SparLost);
            e.Tick(0.016f, 0f, 0f);
            Check(playing == JourneyToTheEndModel.CutsceneIds.KidsBeatYou, "losing the fight plays 'kids_beat_you'");
            e.CutsceneFinished(JourneyToTheEndModel.CutsceneIds.KidsBeatYou, false);
            Check(StateOf(e, StepIds.TryTheOrbs) == NodeState.Active, "then the five orbs behind the house");
            Check(!e.Facts.HasFlag(FlagIds.SkillTreeUnlocked) && !e.Facts.HasFlag(FlagIds.HudMana), "no skill tree or mana bar before the orbs");
            e.PlayerLevels.AddXp(e.PlayerLevels.XpToNext);
            Check(e.PlayerLevels.Level == 2 && e.PlayerLevels.SkillPoints == 0, "a level before the unlock gives no skill point");

            // Touch four orbs: the reveal waits for the fifth.
            ConversationId[] orbs = { ConvoIds.OrbDawnward, ConvoIds.OrbDawnshift, ConvoIds.OrbDawnreach, ConvoIds.OrbDawnforge, ConvoIds.OrbDawnbind };
            for (int i = 0; i < 4; i++)
            {
                e.StartConversation(orbs[i]);
                while (e.Conversation.Active) e.Conversation.Advance();
            }
            playing = null;
            e.Tick(0.016f, 0f, 0f);
            Check(StateOf(e, StepIds.TryTheOrbs) == NodeState.Active && playing == null, "four orbs are not enough");

            e.StartConversation(orbs[4]);
            while (e.Conversation.Active) e.Conversation.Advance();
            e.Tick(0.016f, 0f, 0f);
            Check(playing == JourneyToTheEndModel.CutsceneIds.OrbReveal, "the fifth orb plays the orb cutscene");
            Check(!e.Facts.HasFlag(FlagIds.SkillTreeUnlocked), "the skill tree opens when the cutscene ends, not before");
            e.CutsceneFinished(JourneyToTheEndModel.CutsceneIds.OrbReveal, false);
            Check(e.Facts.HasFlag(FlagIds.DawnbreakRevealed) && e.Facts.HasFlag(FlagIds.SkillTreeUnlocked) && e.Facts.HasFlag(FlagIds.HudMana),
                  "it reveals Dawnbreak and opens the skill tree and the mana bar");
            Check(e.PlayerLevels.SkillPoints == 2, "the skill tree opens with 2 points");
            e.PlayerLevels.AddXp(e.PlayerLevels.XpToNext);
            Check(e.PlayerLevels.SkillPoints == 3, "each level after that is 1 more point");
            e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.Carter);
            Check(StateOf(e, StepIds.BeatKids) == NodeState.Active, "Carter down, Carson still standing");
            e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.Carson);
            Check(StateOf(e, StepIds.TalkSimoneHideout) == NodeState.Active, "both twins down: back to Simone");

            Check(!e.Facts.HasFlag(FlagIds.HideoutKnown), "no map marker yet");
            e.StartConversation(JourneyToTheEndConversations.Convos.Simone);
            while (e.Conversation.Active) e.Conversation.Advance();
            Check(e.Facts.HasFlag(FlagIds.HideoutKnown) && StateOf(e, StepIds.TalkSimoneHideout) == NodeState.Completed,
                  "Simone gives up the hideout, which completes chapter 2");
            Check(StateOf(e, StepIds.Chapter2) == NodeState.Completed, "chapter 2 is done");
        }

        static void Chapter3Test()
        {
            log.AppendLine("journey chapter 3 (the castle, Penelope, Banyorp, the choice)");
            var e = new GameEngine(Q.Group("ch3_root", "Root").Sequential().Add(JourneyToTheEndQuest.Chapter3()));
            JourneyToTheEnd.AddContent(e);
            e.StartGame();

            e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.BanyorpElite);
            Check(StateOf(e, StepIds.TravelToCastle) == NodeState.Active && StateOf(e, StepIds.DefeatElites) != NodeState.Active, "enemies in the castle do nothing until the player has arrived");
            e.RaiseQuestEvent(ConditionTypes.Reach, JourneyToTheEndModel.Location.BanyorpCastle.Value);
            Check(StateOf(e, StepIds.DefeatElites) == NodeState.Active, "arriving starts the fight");

            for (int i = 0; i < 3; i++) e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.BanyorpElite);
            e.Tick(0.016f, 0f, 0f);
            Check(e.Facts.HasFlag("castle_gate_open") && !e.Conversation.Active, "the elites down, the yard gate opens and the dungeon is next");
            e.RaiseQuestEvent(ConditionTypes.Reach, JourneyToTheEndModel.Location.PenelopeChapel.Value);
            e.Tick(0.016f, 0f, 0f);
            Check(StateOf(e, StepIds.DefeatPenelope) == NodeState.Active, "reaching the chapel starts Penelope");
            Check(e.Conversation.Active && e.Conversation.Current.Speaker.Name == "Penelope", "Penelope speaks as her fight begins");
            while (e.Conversation.Active) e.Conversation.Advance();

            e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.Penelope);
            e.RaiseQuestEvent(ConditionTypes.Reach, JourneyToTheEndModel.Location.BanyorpThrone.Value);
            e.Tick(0.016f, 0f, 0f);
            Check(StateOf(e, StepIds.DefeatBanyorp) == NodeState.Active && e.Conversation.Active && e.Conversation.Current.Speaker.Name == "Banyorp", "then Banyorp speaks and the boss fight begins");
            while (e.Conversation.Active) e.Conversation.Advance();

            e.RaiseQuestEvent(ConditionTypes.Defeat, EnemyIds.Banyorp);
            e.Tick(0.016f, 0f, 0f);
            Check(StateOf(e, StepIds.BanyorpFate) == NodeState.Active && e.Conversation.Active && e.Conversation.VisibleChoices.Count == 2, "Banyorp falls and the player is offered the two ways out");

            e.Conversation.Choose(1);
            Check(StateOf(e, StepIds.SeekTheTruth) == NodeState.Completed && e.Facts.HasFlag(FlagIds.SeekingTruth) && !e.Facts.HasFlag(FlagIds.TookTheMoney), "choosing to find out why sets only that ending");
            Check(StateOf(e, StepIds.TakeTheMoney) != NodeState.Active && StateOf(e, StepIds.Chapter3) == NodeState.Completed, "the other way out is locked and chapter 3 is done");
        }

        static void ContentValidationTest()
        {
            log.AppendLine("content validation");
            var saturday = ContentValidator.Validate(SaturdayWorld.Create());
            foreach (var problem in saturday) log.AppendLine("  " + problem);
            Check(saturday.Count == 0, "the Saturday tutorial's content only names quest steps that exist");

            var journey = ContentValidator.Validate(JourneyToTheEnd.Create());
            foreach (var problem in journey) log.AppendLine("  " + problem);
            Check(journey.Count == 0, "the Journey content only names quest steps that exist");

            // The validator itself: typos in a branch, a recipe and an interactable are all found.
            var e = new GameEngine(Q.Group("root", "Root").Add(Q.Manual("real", "Real step")));
            var line = Line.Of(new Speaker("Tester"), "Hello.");
            e.Register(new ConversationDef(new ConversationId("typo"), new Branch().If(Condition.QuestDone("rael"), line).Else(line)));
            e.Recipes.Add(new Recipe("soup", "Soup", "no_such_step"));
            e.Interactions.Register(new Interactable("door") { RequiresActive = "also_missing" });
            Check(ContentValidator.Validate(e).Count == 3, "a mistyped quest step in a conversation, a recipe and an interactable is each reported");
        }

        static void CutsceneHookTest()
        {
            log.AppendLine("cutscene hook");
            System.Func<QuestNodeDef> watchQuest = delegate
            {
                return Q.Group("root", "Root").Sequential().Add(Q.Cutscene("watch", "Watch the intro", "intro"));
            };

            // No view layer listening (tests, console): the cutscene counts as skipped, so a quest waiting on it never hangs.
            var headless = new GameEngine(watchQuest());
            headless.StartGame();
            headless.PlayCutscene("intro");
            Check(headless.UiBlocking, "input is blocked from the moment a cutscene is queued");
            headless.Tick(0.016f, 0f, 0f);
            Check(headless.Quests.Get("watch").State == NodeState.Completed && headless.HasSeenCutscene("intro") && !headless.UiBlocking,
                "with nothing to show it on, a cutscene finishes at once and the player is free again");

            // With a view layer: request -> playing (input blocked) -> finished (quest event, flag, control back).
            var e = new GameEngine(watchQuest());
            string requested = null;
            bool? skipped = null;
            e.CutsceneRequested += delegate (string id) { requested = id; };
            e.CutsceneEnded += delegate (string id, bool wasSkipped) { skipped = wasSkipped; };
            e.StartGame();
            e.PlayCutscene("intro");
            e.Tick(0.016f, 0f, 0f);
            Check(requested == "intro" && e.CutsceneActive && e.UiBlocking, "the view layer is asked to play it and input stays blocked");
            Check(e.Quests.Get("watch").State == NodeState.Active, "the quest step waits while the cutscene is on screen");
            e.CutsceneFinished("wrong_id", false);
            Check(e.CutsceneActive, "finishing a different cutscene changes nothing");
            e.CutsceneFinished("intro", false);
            Check(!e.CutsceneActive && !e.UiBlocking && skipped == false && e.HasSeenCutscene("intro"), "when it ends, control returns and it is marked seen");
            Check(e.Quests.Get("watch").State == NodeState.Completed, "a Q.Cutscene step completes when its cutscene ends");

            // An interactable plays one; two requests play one after the other.
            var door = new GameEngine(new QuestNodeDef("root", "Game"));
            var played = new List<string>();
            door.CutsceneRequested += delegate (string id) { played.Add(id); };
            door.Interactions.Register(new Interactable("note") { Action = InteractionAction.Cutscene("first") });
            door.Tick(0.016f, 0f, 0f);
            door.Interact();
            door.PlayCutscene("second");
            door.Tick(0.016f, 0f, 0f);
            Check(played.Count == 1 && played[0] == "first", "an interactable plays its cutscene");
            door.CutsceneFinished("first", false);
            door.Tick(0.016f, 0f, 0f);
            Check(played.Count == 2 && played[1] == "second", "queued cutscenes play in order");
            door.CutsceneFinished("second", true);
            Check(!door.CutsceneBusy, "nothing is left over after the last one");

            // A conversation can start one; it waits for the dialogue to end first.
            var talk = new GameEngine(new QuestNodeDef("root", "Game"));
            string talkRequested = null;
            talk.CutsceneRequested += delegate (string id) { talkRequested = id; };
            var line = Conversations.Line.Of(new Conversations.Speaker("Dad"), "Watch this.").Enter(Effect.PlayCutscene("intro"));
            talk.Register(new ConversationDef(new ConversationId("dad_cutscene"), line));
            talk.StartConversation(new ConversationId("dad_cutscene"));
            talk.Tick(0.016f, 0f, 0f);
            Check(talkRequested == null, "a cutscene waits for the conversation to end");
            talk.Conversation.Advance();
            talk.Tick(0.016f, 0f, 0f);
            Check(talkRequested == "intro", "then it plays");

            // A quest state can start one, once.
            var story = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("a", "A"), Q.Manual("b", "B")));
            var storyPlayed = new List<string>();
            story.CutsceneRequested += delegate (string id) { storyPlayed.Add(id); };
            story.PlayCutsceneWhen("b", NodeState.Active, "turning_point");
            story.StartGame();
            story.Quests.Complete("a");
            story.Tick(0.016f, 0f, 0f);
            Check(storyPlayed.Count == 1 && storyPlayed[0] == "turning_point", "a quest step becoming Active can start a cutscene");
            story.CutsceneFinished("turning_point", false);
            var again = story.Save();
            var reload = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("a", "A"), Q.Manual("b", "B")));
            var reloadPlayed = new List<string>();
            reload.CutsceneRequested += delegate (string id) { reloadPlayed.Add(id); };
            reload.PlayCutsceneWhen("b", NodeState.Active, "turning_point");
            reload.Load(again);
            reload.Tick(0.016f, 0f, 0f);
            Check(reloadPlayed.Count == 0 && reload.HasSeenCutscene("turning_point"), "loading a save does not replay a cutscene that was already seen");
        }

        static void ShopTest()
        {
            log.AppendLine("shop");
            var e = new GameEngine(new QuestNodeDef("root", "Game"), 30, 300);
            var smith = new Interactable("smith") { Action = InteractionAction.Open(UiPanel.Shop, "blacksmith") };
            e.Interactions.Register(smith);

            UiPanel? opened = null;
            e.UiRequested += delegate (UiPanel panel) { opened = panel; };
            e.Tick(0.016f, 0f, 0f);
            e.Interact();
            Check(opened == UiPanel.Shop && e.ActiveShop != null && e.ActiveShop.Name == "Blacksmith", "using a Shop interactable opens that shop");

            Check(e.Buy("iron_helm") == InventorySystem.TradeResult.Success && e.Inventory.Gold == 204 && e.Inventory.Bag.CountOf("iron_helm") == 1, "buying costs gold (120% of value) and fills the bag");
            Check(e.Buy("old_sword") == InventorySystem.TradeResult.Success && e.Gear.InBag("old_sword").Count == 1, "a bought weapon becomes a real WeaponInstance");

            e.Facts.Give(new Item("herb"), 3);
            int before = e.Inventory.Gold;
            Check(e.Sell("herb", 3) == InventorySystem.TradeResult.Success && e.Inventory.Gold == before + 6 && e.Facts.Count(new Item("herb")) == 0, "selling pays 40% of value and empties the bag slots");
            Check(e.Sell("iron_helm", 5) == InventorySystem.TradeResult.NotEnoughItems, "you cannot sell what you do not have");

            e.CloseShop();
            Check(e.ActiveShop == null && e.Buy("iron_helm") != InventorySystem.TradeResult.Success, "nothing can be bought once the shop is closed");

            var poor = new GameEngine(new QuestNodeDef("root", "Game"), 30, 5);
            poor.Interactions.Register(new Interactable("smith") { Action = InteractionAction.Open(UiPanel.Shop, "blacksmith") });
            poor.Tick(0.016f, 0f, 0f);
            poor.Interact();
            Check(poor.Buy("iron_helm") == InventorySystem.TradeResult.NotEnoughGold && poor.Inventory.Gold == 5, "not enough gold: nothing is taken");

            var tiny = new GameEngine(new QuestNodeDef("root", "Game"), 1, 1000);
            tiny.Interactions.Register(new Interactable("smith") { Action = InteractionAction.Open(UiPanel.Shop, "blacksmith") });
            tiny.Tick(0.016f, 0f, 0f);
            tiny.Interact();
            tiny.Facts.Give(new Item("jar"), 1);
            Check(tiny.Buy("iron_helm") == InventorySystem.TradeResult.BagFull && tiny.Inventory.Gold == 1000, "full bag: nothing is taken");

            var lost = new GameEngine(new QuestNodeDef("root", "Game"));
            lost.Interactions.Register(new Interactable("smith") { Action = InteractionAction.Open(UiPanel.Shop, "nowhere") });
            lost.Tick(0.016f, 0f, 0f);
            lost.Interact();
            Check(lost.ActiveShop == null, "an unknown shop id does not open anything");

            var pay = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("pay", "Pay").Grants(Gold.Coins, 25)));
            pay.StartGame();
            pay.Quests.Complete("pay");
            Check(pay.Inventory.Gold == 25, "a Gold quest reward lands in the player's gold");
        }

        static void EquipBeforeSwingTest()
        {
            log.AppendLine("equip a weapon before you can swing");

            // 2D and 3D cores: with attacking switched off there is no swing, and one hint per press.
            var p = new PlayerCore { CanAttack = false };
            int swings2 = 0, hints2 = 0;
            p.AttackStarted += delegate { swings2++; };
            p.AttackBlocked += delegate { hints2++; };
            p.Update(0.016f, new PlayerInput { Attack = true });
            Check(swings2 == 0 && p.State != PlayerState.Attack && hints2 == 1, "2D: nothing wielded means no swing, and a hint");
            p.Update(0.016f, new PlayerInput { Attack = true });
            Check(hints2 == 1, "2D: holding attack does not repeat the hint");
            p.Update(0.016f, new PlayerInput());
            p.Update(0.016f, new PlayerInput { Attack = true });
            Check(hints2 == 2 && swings2 == 0, "2D: a new press hints again");
            p.CanAttack = true;
            p.Update(0.016f, new PlayerInput());
            p.Update(0.016f, new PlayerInput { Attack = true });
            Check(swings2 == 1 && p.State == PlayerState.Attack, "2D: once a weapon is wielded the swing starts");

            var q = new PlayerCore3D { CanAttack = false, Grounded = true };
            int swings3 = 0, hints3 = 0;
            q.AttackStarted += delegate { swings3++; };
            q.AttackBlocked += delegate { hints3++; };
            q.Update(0.016f, new PlayerInput { Attack = true });
            Check(swings3 == 0 && q.State != PlayerState.Attack && hints3 == 1, "3D: nothing wielded means no swing, and a hint");
            q.Update(0.016f, new PlayerInput { Attack = true });
            Check(hints3 == 1, "3D: holding attack does not repeat the hint");
            q.CanAttack = true;
            q.Update(0.016f, new PlayerInput());
            q.Update(0.016f, new PlayerInput { Attack = true });
            Check(swings3 == 1 && q.State == PlayerState.Attack, "3D: once a weapon is wielded the swing starts");

            // The bag screen: equip into the main hand, see it worn, take it off.
            var sword = new Item("old_sword");
            var g = new GameEngine(new QuestNodeDef("root", "Game"));
            g.StartGame();
            var c = new GW.WeaponController(new TestWielder(), new GW.WeaponServices());
            int changed = 0;
            c.WeaponChanged += delegate { changed++; };
            g.Gear.Player = c;
            g.Facts.Give(sword, 1);
            var screen = new GameCore.Ui.InventoryScreenModel(g, false);

            GameCore.Ui.ItemRow row = null;
            foreach (var r in screen.Bag()) if (r.Id == "old_sword") row = r;
            Check(row != null && row.IsWeapon, "a weapon in the bag is offered for equipping");
            screen.EquipWeapon(row.Index);
            Check(c.Weapon != null && changed == 1, "equipping puts the weapon in the controller");
            Check(g.Inventory.Equipment.MainHand == "old_sword" && g.Facts.Count(sword) == 0, "the main-hand slot shows it and the bag lost it");
            GameCore.Ui.ItemRow worn = null;
            foreach (var r in screen.Worn()) if (r.IsWeapon) worn = r;
            Check(worn != null && worn.Id == "old_sword" && worn.ArmorSlot == InventorySystem.ArmorSlot.MainHand && !worn.IsArmor, "the worn list shows the weapon in the main hand");

            var saved = g.Save();
            var h = new GameEngine(new QuestNodeDef("root", "Game"));
            var c2 = new GW.WeaponController(new TestWielder(), new GW.WeaponServices());
            int changed2 = 0;
            c2.WeaponChanged += delegate { changed2++; };
            h.Gear.Player = c2;
            h.Load(saved);
            Check(c2.Weapon != null && changed2 > 0 && h.Inventory.Equipment.MainHand == "old_sword", "a loaded game holds the weapon again, and tells the controller");
            Check(h.Facts.Count(sword) == 0, "loading does not duplicate the held weapon in the bag");

            screen.TakeOff(InventorySystem.ArmorSlot.MainHand);
            Check(c.Weapon == null && g.Inventory.Equipment.MainHand == null && g.Facts.Count(sword) == 1 && changed == 2, "taking it off empties the hand and returns it to the bag");

            // No controller to equip into (nothing wired up): refused, nothing lost.
            var bare = new GameEngine(new QuestNodeDef("root", "Game"));
            bare.StartGame();
            bare.Facts.Give(sword, 1);
            var bareScreen = new GameCore.Ui.InventoryScreenModel(bare, false);
            int slot = -1;
            foreach (var r in bareScreen.Bag()) if (r.Id == "old_sword") slot = r.Index;
            bareScreen.EquipWeapon(slot);
            Check(bareScreen.Message == "Can't equip that." && bare.Facts.Count(sword) == 1, "with no weapon controller the equip is refused and the weapon stays in the bag");
        }

        static void GoldAndArmorSaveTest()
        {
            log.AppendLine("gold and armor save");
            var helm = InventorySystem.ItemDefinition.Armor("iron_helm", "Iron Helm", InventorySystem.ArmorSlot.Head);

            var a = new GameEngine(new QuestNodeDef("root", "Game"));
            a.ItemDb.Register(helm);
            a.StartGame();
            a.Inventory.AddGold(120);
            a.Inventory.Bag.Add("iron_helm", 1);
            Check(a.Inventory.EquipFromBag(0) == InventorySystem.EquipResult.Success, "armor equips from the bag");
            var save = a.Save();

            var b = new GameEngine(new QuestNodeDef("root", "Game"));
            b.ItemDb.Register(helm);
            b.Inventory.AddGold(5);   // loading replaces what was there, it does not add to it
            b.Load(save);
            Check(b.Inventory.Gold == 120, "gold restores");
            Check(b.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Head) == "iron_helm", "worn armor restores");
            Check(b.Inventory.Bag.CountOf("iron_helm") == 0, "worn armor is not duplicated into the bag");

            var c = new GameEngine(new QuestNodeDef("root", "Game"));
            c.ItemDb.Register(helm);
            c.Inventory.Bag.Add("iron_helm", 1);
            c.Inventory.EquipFromBag(0);
            c.Load(new EngineSave { Quests = save.Quests });
            Check(c.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Head) == null && c.Inventory.Gold == 0, "loading clears armor and gold that the save does not have");
        }


        // ------------------------------------------------------------------ armor declared like any other item

        static void ArmorDeclarationTest()
        {
            log.AppendLine("armor declared like any other item");
            var chest = new Item("t_chest", "Test Chestplate").Wears(ArmorPiece.Chest).Bonus("Def", 5).Worth(120);
            var def = GameItems.DefinitionFor(chest);
            Check(def.Category == InventorySystem.ItemCategory.Armor && def.ArmorSlot == InventorySystem.ArmorSlot.Chest
                  && def.MaxStack == 1 && def.BaseValue == 120 && def.StatBonuses["Def"] == 5f,
                "an Item that Wears a piece becomes armor with its slot, value and bonuses");

            bool allMap = true;
            foreach (ArmorPiece p in System.Enum.GetValues(typeof(ArmorPiece)))
                if (p != ArmorPiece.None && GameItems.SlotFor(p) == InventorySystem.ArmorSlot.None) allMap = false;
            Check(allMap, "every ArmorPiece maps to a worn slot (add the case in GameItems.SlotFor when you add a piece)");

            bool threw = false;
            try { GameItems.DefinitionFor(new Item("t_bad").As(ItemKind.Armor)); } catch (System.InvalidOperationException) { threw = true; }
            Check(threw, "ItemKind.Armor without .Wears(...) is reported with a clear message");

            threw = false;
            try { new Item("t_bad2").Wears(ArmorPiece.None); } catch (System.ArgumentException) { threw = true; }
            Check(threw, "Wears(None) is refused");

            // Through the engine: a quest reward of armor registers itself and can be worn.
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            e.StartGame();
            Check(e.Facts.Give(chest, 1) == 0 && e.Inventory.Bag.CountOf("t_chest") == 1, "armor given as a reward lands in the bag");
            Check(e.Inventory.EquipFromBag(0) == InventorySystem.EquipResult.Success && e.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Chest) == "t_chest",
                "and can be worn in its slot");
        }

        static void ArmorStatTest()
        {
            log.AppendLine("armor feeds the stat sheet");
            var helm = new Item("t_helm", "T Helm").Wears(ArmorPiece.Head).Bonus("Def", 3);
            var boots = new Item("t_boots", "T Boots").Wears(ArmorPiece.Feet).Bonus("Def", 2);
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            e.ItemDb.Register(GameItems.DefinitionFor(helm));
            e.ItemDb.Register(GameItems.DefinitionFor(boots));
            e.StartGame();
            var D = global::Game.Core.StatId.Defense;

            e.Inventory.Bag.Add("t_helm", 1);
            e.Inventory.EquipFromBag(0);
            var sheet = new global::Game.Core.StatSheet();
            float before = sheet.GetStat(D);
            var link = new GB.ArmorStatLink(e.Inventory.Equipment, e.ItemDb, sheet);
            Check(sheet.GetStat(D) == before + 3f, "a link made after armor was worn catches up with it");

            e.Inventory.Bag.Add("t_boots", 1);
            int bootsSlot = -1;
            for (int i = 0; i < e.Inventory.Bag.Capacity; i++) if (e.Inventory.Bag[i].ItemId == "t_boots") bootsSlot = i;
            e.Inventory.EquipFromBag(bootsSlot);
            Check(sheet.GetStat(D) == before + 5f, "putting on more armor adds its bonus");

            string removed;
            e.Inventory.Equipment.Unequip(InventorySystem.ArmorSlot.Head, out removed);
            Check(sheet.GetStat(D) == before + 2f, "taking armor off takes its bonus away");

            link.Dispose();
            Check(sheet.GetStat(D) == before, "disposing the link removes everything it added");
            e.Inventory.Bag.Add("t_helm", 1);
            for (int i = 0; i < e.Inventory.Bag.Capacity; i++) if (e.Inventory.Bag[i].ItemId == "t_helm") { e.Inventory.EquipFromBag(i); break; }
            Check(sheet.GetStat(D) == before, "and a disposed link no longer listens");
        }

        static void EquipmentSlotsTest()
        {
            log.AppendLine("rings, necklace and off hand");
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            e.StartGame();
            var inv = e.Inventory;
            var worn = inv.Equipment;
            var copper = new Item("t_copper", "Copper").Wears(ArmorPiece.Ring).Bonus("Atk", 1);
            var iron = new Item("t_iron", "Iron").Wears(ArmorPiece.Ring).Bonus("Def", 1);
            var gold = new Item("t_gold", "Gold Ring").Wears(ArmorPiece.Ring);
            var amulet = new Item("t_amulet", "Amulet").Wears(ArmorPiece.Necklace).Bonus("Def", 2);
            var shield = new Item("t_shield", "Shield").Wears(ArmorPiece.OffHand).Bonus("Def", 3);
            foreach (var item in new[] { copper, iron, gold, amulet, shield }) e.Facts.Give(item, 1);

            System.Func<string, int> at = id =>
            {
                for (int i = 0; i < inv.Bag.Capacity; i++) if (inv.Bag[i].ItemId == id && !inv.Bag[i].IsEmpty) return i;
                return -1;
            };
            foreach (var id in new[] { "t_copper", "t_iron", "t_amulet", "t_shield" }) inv.EquipFromBag(at(id));
            Check(worn.Get(InventorySystem.ArmorSlot.Ring) == "t_copper" && worn.Get(InventorySystem.ArmorSlot.Ring2) == "t_iron",
                "the second ring goes on the second finger");
            Check(worn.Get(InventorySystem.ArmorSlot.Necklace) == "t_amulet" && worn.Get(InventorySystem.ArmorSlot.OffHand) == "t_shield",
                "necklace and off hand are worn");
            Check(inv.EquipFromBag(at("t_gold")) == InventorySystem.EquipResult.Success && worn.Get(InventorySystem.ArmorSlot.Ring) == "t_gold"
                  && inv.Bag.CountOf("t_copper") == 1, "a third ring swaps with the first");

            var screen = new GameCore.Ui.InventoryScreenModel(e, false);
            Check(screen.Doll().Count == InventorySystem.Equipment.Slots.Length, "the equipment screen lists every slot, empty ones too");
            Check(screen.WornTotals() == "Def +6", "worn bonuses are added up");

            var save = e.Save();
            var b = new GameEngine(new QuestNodeDef("root", "Game"));
            foreach (var item in new[] { copper, iron, gold, amulet, shield }) b.ItemDb.Register(GameItems.DefinitionFor(item));
            b.Load(save);
            Check(b.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Ring) == "t_gold" && b.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Ring2) == "t_iron"
                  && b.Inventory.Equipment.Get(InventorySystem.ArmorSlot.OffHand) == "t_shield", "the new slots survive a save and load");

            screen.TakeOff(InventorySystem.ArmorSlot.Ring2);
            Check(worn.Get(InventorySystem.ArmorSlot.Ring2) == null && inv.Bag.CountOf("t_iron") == 1, "a ring comes off into the bag");
        }

        /// <summary>Something that can be hit and has stats, like the player's combatant (CombatantBase is both: IWielder extends IStatProvider).</summary>
        sealed class TestTarget : GW.IDamageable, global::Game.Core.IStatProvider
        {
            public readonly global::Game.Core.StatSheet Stats = new global::Game.Core.StatSheet();
            public int EntityId { get { return 1; } }
            public int Team { get { return 0; } }
            public global::Game.Core.Vec2 Position { get { return default(global::Game.Core.Vec2); } }
            public float Radius { get { return 0.5f; } }
            public bool IsAlive { get { return true; } }
            public void ApplyDamage(GW.DamageResult result) { }
            public float GetStat(global::Game.Core.StatId stat) { return Stats.GetStat(stat); }
        }

        static float HitFor(TestTarget target)
        {
            var ctx = new GW.DamageContext
            {
                AttackerStats = new global::Game.Core.StatSheet(),
                Target = target,
                Rng = new System.Random(1),
                BaseDamage = 100f
            };
            return GW.DamagePipeline.CreateDefault().Calculate(ctx).Amount;
        }

        static void ArmorDamageTest()
        {
            log.AppendLine("armor lowers the damage taken");
            var helm = new Item("t_helm2", "T Helm").Wears(ArmorPiece.Head).Bonus("Def", 30);
            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            e.ItemDb.Register(GameItems.DefinitionFor(helm));
            e.StartGame();

            var target = new TestTarget();
            float bare = HitFor(target);
            var link = new GB.ArmorStatLink(e.Inventory.Equipment, e.ItemDb, target.Stats);
            e.Inventory.Bag.Add("t_helm2", 1);
            e.Inventory.EquipFromBag(0);
            float armored = HitFor(target);
            float def = target.GetStat(global::Game.Core.StatId.Defense);
            Check(armored < bare, "the same hit does less damage once armor is worn");
            Check(System.Math.Abs(armored - 100f * 100f / (100f + def)) < 0.01f, "by the DefenseModifier's formula (100 / (100 + Defense))");
            link.Dispose();
            Check(System.Math.Abs(HitFor(target) - bare) < 0.001f, "and takes it back when the link is gone");
        }

        // ------------------------------------------------------------------ guids

        static void GuidTest()
        {
            log.AppendLine("guid ids");
            var a = SerializableGuid.FromName("Item", "herb");
            Check(a == SerializableGuid.FromName("Item", "herb") && !a.IsEmpty, "the same name always gives the same guid");
            Check(a != SerializableGuid.FromName("Item", "flour"), "different names differ");
            Check(a != SerializableGuid.FromName("Liquid", "herb"), "the same name of a different kind differs");
            Check(SerializableGuid.Empty.IsEmpty && default(SerializableGuid) == SerializableGuid.Empty, "Empty is the default value");
            Check(SerializableGuid.FromHexString(a.ToHexString()) == a && SerializableGuid.FromHexString("not hex") == SerializableGuid.Empty, "hex text round-trips and garbage gives Empty");
            var sys = System.Guid.NewGuid();
            Check(new SerializableGuid(sys).ToGuid() == sys && SerializableGuid.NewGuid() != SerializableGuid.NewGuid(), "System.Guid converts both ways and NewGuid is new each time");
            var table = new Dictionary<SerializableGuid, int>();
            table[a] = 4;
            Check(table[SerializableGuid.FromName("Item", "herb")] == 4, "usable as a dictionary key");

            Check(new Item("herb").Uid == new Item("herb", "A different display name").Uid && new Item("herb").Uid == InventorySystem.ItemDefinition.UidFor("herb"),
                "an Item, its definition and any copy of it share one Uid");

            var e = new GameEngine(new QuestNodeDef("root", "Game"));
            var seen = new HashSet<SerializableGuid>();
            bool unique = true, nonEmpty = true;
            foreach (var d in e.ItemDb.All) { if (d.Uid.IsEmpty) nonEmpty = false; if (!seen.Add(d.Uid)) unique = false; }
            Check(nonEmpty && unique && seen.Count > 0, "every registered item has its own non-empty guid");

            string id; InventorySystem.ItemDefinition found;
            var herb = InventorySystem.ItemDefinition.UidFor("herb");
            Check(e.ItemDb.TryGetId(herb, out id) && id == "herb" && e.ItemDb.TryGet(herb, out found) && found.Id == "herb", "the item database finds an item by guid");
            Check(!e.ItemDb.TryGetId(SerializableGuid.FromName("Item", "no_such_item"), out id) && !e.ItemDb.Contains(SerializableGuid.Empty), "and says no for a guid it has never seen");
        }

        static void GuidSaveTest()
        {
            log.AppendLine("saves store guids");
            var water = Liquid.Water;
            var clean = CraftingSystem.Cooking.Liquids.WaterQuality.Clean;
            var chest = new Item("t_chest2", "T Chest").Wears(ArmorPiece.Chest).Bonus("Def", 4);

            System.Func<GameEngine> make = () =>
            {
                var g = new GameEngine(new QuestNodeDef("root", "Game"));
                g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_one", "Jar One"));
                g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_two", "Jar Two"));
                g.ItemDb.Register(GameItems.DefinitionFor(chest));
                return g;
            };

            var a = make();
            a.StartGame();
            a.Inventory.Bag.Add("t_chest2", 1);
            a.Inventory.EquipFromBag(0);                       // worn armor
            a.Inventory.Bag.Add("herb", 7);                    // bag
            a.Facts.HoldForLater(new Item("herb"), 3);         // waiting for room
            a.Inventory.Canisters.Unlock(0);
            a.Inventory.Stash.Add("jar_one", 1); a.Inventory.Stash.Add("jar_two", 1);
            a.Inventory.StashAccess = true;
            a.Inventory.EquipCanisterFromStash(0, 0);          // jar_one carried, jar_two stays in the stash
            a.Inventory.StashAccess = false;
            a.CanisterContents.For("jar_one").Restore(water, clean, 2);
            var save = a.Save();

            Check(save.ItemIds.Contains(InventorySystem.ItemDefinition.UidFor("herb")) && save.WornItems.Contains(InventorySystem.ItemDefinition.UidFor("t_chest2")),
                "the save holds guids for bag items and worn armor");

            var b = make();
            b.Load(save);
            Check(b.Inventory.Bag.CountOf("herb") == 7, "bag items restore");
            Check(b.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Chest) == "t_chest2", "worn armor restores");
            int pending = 0;
            foreach (var kv in b.Facts.Pending) if (kv.Key.Id == "herb") pending += kv.Value;
            Check(pending == 3, "items waiting for room restore");
            Check(b.Inventory.Canisters.Get(0) == "jar_one", "the carried canister restores");
            Check(b.CanisterContents.For("jar_one").Units == 2 && b.CanisterContents.For("jar_one").Liquid.Equals(water), "and what it holds");
            bool jarInStash = false;
            for (int i = 0; i < b.Inventory.Stash.Capacity; i++) if (b.Inventory.Stash[i].ItemId == "jar_two") jarInStash = true;
            Check(jarInStash, "stash contents restore");
            Check(b.SkippedOnLoad.Count == 0, "nothing was skipped when every item is registered");

            // A build that no longer has some items: they are skipped and reported, and the rest still loads.
            var c = new GameEngine(new QuestNodeDef("root", "Game"));
            c.Load(save);
            Check(c.Inventory.Bag.CountOf("herb") == 7 && c.Inventory.Equipment.Get(InventorySystem.ArmorSlot.Chest) == null,
                "an item that is not registered is left out, the rest comes back");
            Check(c.SkippedOnLoad.Contains(InventorySystem.ItemDefinition.UidFor("t_chest2")), "and it is listed in SkippedOnLoad so it is not lost silently");
        }

        /// <summary>JsonUtility writes public fields of [Serializable] classes (and numbers, strings, enums, lists). Anything else vanishes or comes back empty.</summary>
        static string ShapeProblem(System.Type t, HashSet<System.Type> seen, string path)
        {
            if (t.IsPrimitive || t == typeof(string) || t.IsEnum || t == typeof(SerializableGuid)) return null;
            if (t.IsArray) return ShapeProblem(t.GetElementType(), seen, path + "[]");
            if (t.IsGenericType)
            {
                if (t.GetGenericTypeDefinition() == typeof(List<>)) return ShapeProblem(t.GetGenericArguments()[0], seen, path + "[]");
                return path + " is " + t.Name + ", which JsonUtility cannot store (use parallel Lists)";
            }
            if (!t.IsSerializable) return path + " is " + t.Name + ", which JsonUtility cannot store (mark it [Serializable] or save an id instead)";
            if (!seen.Add(t)) return null;
            foreach (var f in t.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                var p = ShapeProblem(f.FieldType, seen, path + "." + f.Name);
                if (p != null) return p;
            }
            return null;
        }

        static void SaveShapeTest()
        {
            log.AppendLine("the save can be written by JsonUtility");
            string problem = ShapeProblem(typeof(EngineSave), new HashSet<System.Type>(), "EngineSave");
            if (problem != null) log.AppendLine("  " + problem);
            Check(problem == null, "every field of EngineSave is something JsonUtility can store (no dictionaries, no objects without [Serializable])");
        }

        static void LiquidReservoirTest()
        {
            log.AppendLine("liquid reservoirs (well, cow)");
            var water = Liquid.Water;
            var milk = Liquid.Milk;

            // The supply on its own.
            var well = new CraftingSystem.Cooking.Liquids.LiquidSupply(water);
            CraftingSystem.Cooking.Liquids.LiquidDraw d;
            Check(well.IsUnlimited && well.TryDraw(out d) && d.Units == 1 && d.Liquid == water, "an unlimited supply hands over its liquid");
            for (int i = 0; i < 50; i++) well.TryDraw(out d);
            Check(!well.IsEmpty && well.TryDraw(out d), "a well never runs dry");

            var cow = new CraftingSystem.Cooking.Liquids.LiquidSupply(milk, CraftingSystem.Cooking.Liquids.WaterQuality.Clean, 1, 2, 10f);
            Check(cow.Units == 2, "a finite supply starts full");
            Check(cow.TryDraw(out d) && cow.TryDraw(out d), "it gives what it has");
            Check(cow.IsEmpty && !cow.TryDraw(out d), "then it is empty and refuses");
            cow.Tick(9f);
            Check(cow.IsEmpty, "not refilled before the time is up");
            cow.Tick(1f);
            Check(cow.Units == 1, "one unit comes back every RefillSeconds");
            cow.Tick(1000f);
            Check(cow.Units == 2, "it never refills past capacity");
            cow.TryDraw(out d);
            cow.Return(5);
            Check(cow.Units == 2, "returned units never go past capacity");

            var big = new CraftingSystem.Cooking.Liquids.LiquidSupply(milk, CraftingSystem.Cooking.Liquids.WaterQuality.Clean, 3, 4);
            big.TryDraw(out d);
            Check(d.Units == 3 && big.TryDraw(out d) && d.Units == 1, "the last draw gives only what is left");

            Check(Throws(() => new CraftingSystem.Cooking.Liquids.LiquidSupply(null)), "a supply needs its liquid");
            Check(Throws(() => new CraftingSystem.Cooking.Liquids.LiquidSupply(water, CraftingSystem.Cooking.Liquids.WaterQuality.Clean, 0)), "a draw has to give at least one unit");
            Check(Throws(() => InteractionAction.Draw("")), "an empty supply id is rejected");

            LiquidCarryTest();
        }

        /// <summary>reservoir -> selected canister -> stove, the whole path through the engine.</summary>
        static void LiquidCarryTest()
        {
            log.AppendLine("reservoir -> canister -> stove");
            var water = Liquid.Water;
            var milk = Liquid.Milk;
            var clean = CraftingSystem.Cooking.Liquids.WaterQuality.Clean;

            System.Func<GameEngine> make = () =>
            {
                var g = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("only", "Only")));
                g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_one", "Jar One"));
                g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_two", "Jar Two"));
                return g;
            };
            var e = make();
            e.StartGame();

            var spring = new Interactable("spring") { Kind = new LiquidReservoir(0, 0), Action = InteractionAction.Draw() };
            spring.SetPosition(0f, 0f);
            e.Interactions.Register(spring);
            e.RegisterSupply("spring", new CraftingSystem.Cooking.Liquids.LiquidSupply(water, clean, 1, 4));
            var udder = new Interactable("udder") { Kind = new LiquidReservoir(300, 0), Action = InteractionAction.Draw() };
            udder.SetPosition(300f, 0f);
            e.Interactions.Register(udder);
            e.RegisterSupply("udder", new CraftingSystem.Cooking.Liquids.LiquidSupply(milk, clean, 1, 2));

            Liquid drawn = null; int drawnUnits = 0;
            e.LiquidDrawn += delegate (Interactable it, CraftingSystem.Cooking.Liquids.LiquidDraw dr) { drawn = dr.Liquid; drawnUnits = dr.Units; };
            string toast = null;
            e.Toast += delegate (string m) { toast = m; };

            // nothing carried yet
            e.Tick(0f, 0f, 0f);
            e.Interact();
            Check(toast == "You have no canister selected." && drawn == null && e.Supplies["spring"].Units == 4, "no canister: the press is refused and the reservoir is not spent");

            // two canisters, slots 0 and 1
            var inv = e.Inventory;
            inv.Canisters.Unlock(0); inv.Canisters.Unlock(1);
            inv.Stash.Add("jar_one", 1); inv.Stash.Add("jar_two", 1);
            inv.StashAccess = true;
            inv.EquipCanisterFromStash(0, 0);
            inv.EquipCanisterFromStash(1, 1);
            inv.StashAccess = false;
            Check(inv.Canisters.ActiveSlot == 0 && inv.Canisters.ActiveItemId == "jar_one", "slot 0 starts selected");

            e.Interact();
            Check(drawn != null && drawn.Equals(water) && drawnUnits == 1 && e.ActiveCanister.Units == 1 && e.Supplies["spring"].Units == 3, "a press fills the selected canister");

            // the milk will not go into a canister that holds water
            e.Tick(0f, 300f, 0f);
            drawn = null;
            e.Interact();
            Check(drawn == null && toast == "It won't mix with what is in your canister." && e.Supplies["udder"].Units == 2, "a canister holding something else refuses, and nothing is spent");

            // the player selects the other canister
            Check(inv.Canisters.SelectSlot(1) && inv.Canisters.ActiveItemId == "jar_two", "the player can select another unlocked slot");
            Check(!inv.Canisters.SelectSlot(2), "a locked slot can't be selected");
            e.Interact();
            Check(drawn != null && drawn.Equals(milk) && e.ActiveCanister.Liquid.Equals(milk), "the milk goes into the selected canister");
            Check(e.CanisterContents.For("jar_one").Liquid.Equals(water), "the other canister keeps its water");

            // a full canister refuses
            inv.Canisters.SelectSlot(0);
            e.Tick(0f, 0f, 0f);
            e.Interact();
            Check(e.ActiveCanister.IsFull && e.Supplies["spring"].Units == 2, "a second press fills it up");
            toast = null;
            e.Interact();
            Check(toast == "Your canister is full." && e.Supplies["spring"].Units == 2, "a full canister refuses, and nothing is spent");

            // contents follow the canister through the stash
            inv.StashAccess = true;
            inv.UnequipCanisterToStash(0);
            Check(e.ActiveCanister == null, "an empty slot means no active canister");
            int back = -1;
            for (int i = 0; i < inv.Stash.Capacity; i++) if (inv.Stash[i].ItemId == "jar_one") back = i;
            inv.EquipCanisterFromStash(back, 0);
            inv.StashAccess = false;
            Check(e.ActiveCanister.IsFull && e.ActiveCanister.Liquid.Equals(water), "a canister keeps its contents through the stash");

            // pour into a stove
            var result = e.PourIntoStove("stove");
            Check(result == CraftingSystem.Cooking.Kitchen.PourResult.Poured && e.ActiveCanister.Units == 1 && e.GetStove("stove").LiquidUnits == 1, "pouring moves one unit from the selected canister into the stove");
            Check(e.GetStove("stove") == e.GetStove("stove") && e.Stoves.ContainsKey("stove"), "each stove id keeps its own state");
            inv.Canisters.SelectSlot(1);
            toast = null;
            result = e.PourIntoStove("stove");
            Check(result == CraftingSystem.Cooking.Kitchen.PourResult.Mismatch && toast != null && e.ActiveCanister.Units == 1, "milk won't pour into a pot of water, and the canister keeps it");
            Check(e.PourIntoStove("other_stove") == CraftingSystem.Cooking.Kitchen.PourResult.Poured && e.GetStove("other_stove").Liquid.Equals(milk), "a different stove takes the milk");

            // The stove took jar_two's only unit of milk, so the jar is empty now. An empty canister saves nothing and loads empty.
            Check(e.CanisterContents.For("jar_two").Units == 0, "the milk left the jar when it was poured");

            // Fill it again at the udder so the save has something in every canister.
            e.Tick(0f, 300f, 0f);
            inv.Canisters.SelectSlot(1);
            e.Interact();
            Check(e.CanisterContents.For("jar_two").Units == 1 && milk.Equals(e.CanisterContents.For("jar_two").Liquid), "jar_two is refilled with milk");

            // save and load
            inv.Canisters.SelectSlot(0);
            var save = e.Save();
            var h = make();
            h.Load(save);
            Check(h.Inventory.Canisters.ActiveSlot == 0 && h.CanisterContents.For("jar_one").Units == 1 && water.Equals(h.CanisterContents.For("jar_one").Liquid), "canister contents restore");
            Check(milk.Equals(h.CanisterContents.For("jar_two").Liquid), "every canister's contents restore");   // milk.Equals(...) so a miss fails the check instead of crashing
            Check(h.CanisterContents.For("jar_one").Quality == clean, "and their quality");

            // And a canister that was emptied before the save loads empty, not with a ghost of what it held.
            Liquid drawnLiquid; CraftingSystem.Cooking.Liquids.WaterQuality drawnQuality;
            e.CanisterContents.For("jar_two").TryDraw(out drawnLiquid, out drawnQuality);
            var h2 = make();
            h2.Load(e.Save());
            Check(h2.CanisterContents.For("jar_two").IsEmpty && h2.CanisterContents.For("jar_two").Liquid == null, "a canister that was emptied loads empty");
        }

        static GameEngine ActiveCanisterEngine()
        {
            var g = new GameEngine(new QuestNodeDef("root", "Game"));
            g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_a", "Jar A"));
            g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_b", "Jar B"));
            g.ItemDb.Register(InventorySystem.ItemDefinition.Canister("jar_c", "Jar C"));
            return g;
        }

        static int StashSlotOf(GameEngine g, string itemId)
        {
            for (int i = 0; i < g.Inventory.Stash.Capacity; i++) if (g.Inventory.Stash[i].ItemId == itemId) return i;
            return -1;
        }

        static void ActiveCanisterTest()
        {
            log.AppendLine("choosing the active canister");
            var g = ActiveCanisterEngine();
            string toast = null;
            g.Toast += delegate (string s) { toast = s; };
            var inv = g.Inventory;
            inv.Canisters.Unlock(0);
            inv.Canisters.Unlock(1);                                   // slot 3 is still locked
            Check(g.ActiveCanisterSummary() == null && g.ActiveCanister == null, "with nothing equipped there is no active canister");

            // Slot 1 is the default selection, so prove the rule with a canister that goes into slot 2.
            var early = ActiveCanisterEngine();
            early.Inventory.Canisters.Unlock(0);
            early.Inventory.Canisters.Unlock(1);
            early.Inventory.StashAccess = true;
            early.Inventory.Stash.Add("jar_b", 1);
            early.Inventory.EquipCanisterFromStash(StashSlotOf(early, "jar_b"), 1);
            Check(early.Inventory.Canisters.ActiveSlot == 1 && early.Inventory.Canisters.ActiveItemId == "jar_b", "a canister equipped into an empty-handed loadout becomes active, whichever slot it goes in");

            inv.StashAccess = true;
            inv.Stash.Add("jar_a", 1); inv.Stash.Add("jar_b", 1);
            inv.EquipCanisterFromStash(StashSlotOf(g, "jar_a"), 0);
            Check(inv.Canisters.ActiveItemId == "jar_a", "the first canister you equip becomes the active one");
            inv.EquipCanisterFromStash(StashSlotOf(g, "jar_b"), 1);
            inv.StashAccess = false;
            Check(inv.Canisters.ActiveItemId == "jar_a", "equipping a second canister does not take over");

            Check(g.CycleCanister() && inv.Canisters.ActiveItemId == "jar_b", "cycling moves to the next equipped canister");
            Check(g.CycleCanister() && inv.Canisters.ActiveItemId == "jar_a", "cycling wraps around");
            Check(g.CycleCanister(-1) && inv.Canisters.ActiveItemId == "jar_b", "cycling backwards works");

            Check(!g.SelectCanister(2) && toast == "That canister slot is still locked." && inv.Canisters.ActiveItemId == "jar_b", "a locked slot can't be selected");
            inv.Canisters.Unlock(2);
            Check(!g.SelectCanister(2) && toast == "There is no canister in that slot." && inv.Canisters.ActiveItemId == "jar_b", "an empty slot can't be selected");
            Check(g.SelectCanister(0) && inv.Canisters.ActiveItemId == "jar_a", "selecting a slot makes its canister active");
            Check(g.ActiveCanister == g.CanisterContents.For("jar_a"), "the engine's active canister follows the selection");

            Check(g.ActiveCanisterSummary() == "Canister: Jar A (empty)", "the summary says what is active and that it is empty");
            g.ActiveCanister.TryFill(GameModel.Liquid.Water, CraftingSystem.Cooking.Liquids.WaterQuality.Clean, 1);
            Check(g.ActiveCanisterSummary() == "Canister: Jar A (Clean Water 1/2)", "the summary shows the contents");
            Check(toast == "Canister: Jar A (empty)", "selecting announces the canister");

            // The bag screen can pick the active canister anywhere, not only at the stash.
            var screen = new GameCore.Ui.InventoryScreenModel(g, false);
            Check(screen.Slots()[0].Active && !screen.Slots()[1].Active && screen.Slots()[0].Contents == "Clean Water 1/2", "the screen marks the active slot and shows its contents");
            screen.SelectCanister(1);
            Check(inv.Canisters.ActiveItemId == "jar_b" && screen.Slots()[1].Active && !screen.Slots()[0].Active, "picking a slot on the screen makes it active");
            Check(!inv.StashAccess, "and no stash is needed for that");

            // Unequipping the active canister leaves nothing active, as before.
            inv.StashAccess = true;
            inv.UnequipCanisterToStash(1);
            inv.StashAccess = false;
            Check(g.ActiveCanister == null && g.ActiveCanisterSummary() == null, "an unequipped active canister leaves nothing active");
            Check(g.CycleCanister() && inv.Canisters.ActiveItemId == "jar_a", "cycling finds the canister that is left");
            Check(!g.CycleCanister() && toast == "You have no other canister to switch to.", "with only one canister there is nothing to cycle to");

            // The selection survives a save.
            g.SelectCanister(0);
            inv.StashAccess = true;
            inv.EquipCanisterFromStash(StashSlotOf(g, "jar_b"), 2);
            inv.StashAccess = false;
            g.SelectCanister(2);
            var h = ActiveCanisterEngine();
            h.Load(g.Save());
            Check(h.Inventory.Canisters.ActiveSlot == 2 && h.Inventory.Canisters.ActiveItemId == "jar_b", "the active canister is saved");
            Check(h.CanisterContents.For("jar_a").Units == 1 && h.CanisterContents.For("jar_a").Liquid.Equals(GameModel.Liquid.Water), "and what is inside each canister");
        }

        static void CanisterTest()
        {
            log.AppendLine("canister loadout and stash");
            var ember = InventorySystem.ItemDefinition.Canister("ember_canister", "Ember Canister", 0, new Dictionary<string, float> { { "Fire", 5 } });
            var frost = InventorySystem.ItemDefinition.Canister("frost_canister", "Frost Canister");
            var gale = InventorySystem.ItemDefinition.Canister("gale_canister", "Gale Canister");

            System.Func<QuestNodeDef> makeQuest = () => Q.Group("root", "Root").Sequential().Add(
                Q.Manual("first", "First").Grants(new Unlock(InventorySystem.CanisterLoadout.UnlockId(0)), 1),
                Q.Manual("second", "Second").Grants(new Unlock(InventorySystem.CanisterLoadout.UnlockId(1)), 1));
            var g = new GameEngine(makeQuest());
            g.ItemDb.Register(ember); g.ItemDb.Register(frost); g.ItemDb.Register(gale);
            g.StartGame();
            var inv = g.Inventory;

            Check(inv.Canisters.UnlockedCount == 0, "every canister slot starts locked");
            inv.Stash.Add("ember_canister", 1); inv.Stash.Add("frost_canister", 1); inv.Stash.Add("gale_canister", 1);
            Check(inv.EquipCanisterFromStash(0, 0) == InventorySystem.EquipResult.NoStashAccess, "nothing swaps away from the stash");

            inv.StashAccess = true;
            Check(inv.EquipCanisterFromStash(0, 0) == InventorySystem.EquipResult.SlotLocked, "a locked slot refuses a canister");

            g.Quests.Complete("first");
            Check(inv.Canisters.IsUnlocked(0) && !inv.Canisters.IsUnlocked(1), "a quest unlock reward opens exactly its slot");
            g.Quests.Complete("second");
            Check(inv.Canisters.IsUnlocked(1) && !inv.Canisters.IsUnlocked(2), "the second quest opens the second slot; the third stays locked");

            Check(inv.EquipCanisterFromStash(0, 0) == InventorySystem.EquipResult.Success && inv.Canisters.Get(0) == "ember_canister", "equips from the stash");
            Check(inv.Stash.CountOf("ember_canister") == 0, "the equipped canister leaves the stash");
            Check(Near(inv.Canisters.GetTotalBonus("Fire"), 5f), "an equipped canister's bonus counts");

            int frostSlot = -1;
            for (int i = 0; i < inv.Stash.Capacity; i++) if (inv.Stash[i].ItemId == "frost_canister") frostSlot = i;
            Check(inv.EquipCanisterFromStash(frostSlot, 0) == InventorySystem.EquipResult.Success && inv.Canisters.Get(0) == "frost_canister", "swapping replaces the slot");
            Check(inv.Stash.CountOf("ember_canister") == 1 && inv.Stash.CountOf("frost_canister") == 0, "the swapped-out canister goes back to the stash");

            int emberSlot = -1;
            for (int i = 0; i < inv.Stash.Capacity; i++) if (inv.Stash[i].ItemId == "ember_canister") emberSlot = i;
            inv.EquipCanisterFromStash(emberSlot, 1);
            int frostAgain = -1;
            inv.UnequipCanisterToStash(0);
            for (int i = 0; i < inv.Stash.Capacity; i++) if (inv.Stash[i].ItemId == "frost_canister") frostAgain = i;
            inv.EquipCanisterFromStash(frostAgain, 0);
            inv.Stash.Add("ember_canister", 1);   // a second copy
            int copy = -1;
            for (int i = 0; i < inv.Stash.Capacity; i++) if (inv.Stash[i].ItemId == "ember_canister") copy = i;
            Check(inv.Canisters.CanEquip(2, "ember_canister") == InventorySystem.EquipResult.SlotLocked, "slot three is still locked");
            Check(inv.EquipCanisterFromStash(copy, 0) == InventorySystem.EquipResult.Duplicate, "the same canister cannot fill two slots");

            Check(inv.EquipCanisterFromStash(-1, 0) == InventorySystem.EquipResult.EmptySlot, "an empty stash slot is refused");

            // save and load
            inv.StashAccess = false;
            var save = g.Save();
            var h = new GameEngine(makeQuest());
            h.ItemDb.Register(ember); h.ItemDb.Register(frost); h.ItemDb.Register(gale);
            h.Load(save);
            Check(h.Inventory.Canisters.IsUnlocked(0) && h.Inventory.Canisters.IsUnlocked(1) && !h.Inventory.Canisters.IsUnlocked(2), "unlocked slots restore");
            Check(h.Inventory.Canisters.Get(0) == inv.Canisters.Get(0) && h.Inventory.Canisters.Get(1) == inv.Canisters.Get(1), "equipped canisters restore");
            Check(h.Inventory.Stash.CountOf("ember_canister") == inv.Stash.CountOf("ember_canister"), "the stash restores");

            // the router is plain C# too: a fake backend is all it needs
            var router = new GameCore.Ui.UiRouter(g);
            var fake = new FakeBackend();
            router.AddBackend(fake);
            router.Register(GameCore.Ui.UiPanelIds.Stash, ge => new GameCore.Ui.InventoryScreenModel(ge, true));
            Check(router.Open(GameCore.Ui.UiPanelIds.Stash) && g.UiBlocking && inv.StashAccess && fake.Shown == 1, "opening the stash screen blocks input and grants stash access");
            router.Close(GameCore.Ui.UiPanelIds.Stash);
            Check(!g.UiBlocking && !inv.StashAccess && fake.Hidden == 1, "closing it gives input and access back");

            // tabs: asking for the Food tab opens it and closes the Bag, with input blocked the whole time
            GameCore.Ui.InventoryScreenModel bagModel = null;
            router.Register(GameCore.Ui.UiPanelIds.Bag, ge => bagModel = new GameCore.Ui.InventoryScreenModel(ge, false));
            router.Register(GameCore.Ui.UiPanelIds.Food, ge => new GameCore.Ui.FoodScreenModel(ge));
            router.Open(GameCore.Ui.UiPanelIds.Bag);
            bagModel.RequestSwitch(GameCore.Ui.UiPanelIds.Food);
            Check(router.IsOpen(GameCore.Ui.UiPanelIds.Food) && !router.IsOpen(GameCore.Ui.UiPanelIds.Bag) && g.UiBlocking, "the Food tab swaps the Bag for the food screen without letting input back in");
            router.Close(GameCore.Ui.UiPanelIds.Food);
            Check(!g.UiBlocking && !router.AnyOpen, "closing the food screen gives input back");
            router.Dispose();
        }

        static bool Near(float a, float b) { return a - b < 0.001f && b - a < 0.001f; }

        sealed class FakeBackend : GameCore.Ui.IUiBackend
        {
            public int Shown, Hidden;
            public string Name { get { return "fake"; } }
            public bool Supports(string panelId) { return true; }
            public void Show(GameCore.Ui.IUiModel model) { Shown++; }
            public void Hide(GameCore.Ui.IUiModel model) { Hidden++; }
        }

        static void CraftTableTest()
        {
            log.AppendLine("crafting tables (grid and stove)");
            var g = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("a", "A")));
            g.ItemDb.Register(new InventorySystem.ItemDefinition("loaf", "Loaf", InventorySystem.ItemCategory.Consumable));
            g.Recipes.Add(new Recipe("make_loaf", "Loaf").Need("flour", 2).Give("loaf", 1).At("workbench"));
            g.StartGame();
            g.Inventory.Bag.Add("flour", 3);

            Check(g.Stations.Get("stove") != null && g.Stations.Get("workbench") != null && g.Stations.Get("alchemy") != null, "the default tables exist");

            // the grid
            var bench = new GameCore.Ui.CraftScreenModel(g, "bench_1", "workbench");
            Check(bench.SlotCount == 9 && bench.Layout == "UI/CraftLayout_Grid3x3", "a workbench has nine slots and its own layout");
            bench.ClickInventory("flour");
            Check(bench.Session.Match() == null, "one flour is not a recipe yet");
            bench.ClickInventory("flour");
            Check(bench.Session.Match() != null && bench.Output().HasItem && bench.Output().Ready, "two flour make the loaf");
            Check(g.Inventory.Bag.CountOf("flour") == 3, "placing only claims; nothing left the bag");
            bench.ClickOutput();
            Check(g.Inventory.Bag.CountOf("flour") == 1 && g.Inventory.Bag.CountOf("loaf") == 1, "taking the output spends the ingredients and gives the loaf");
            Check(bench.Session.Placed("flour") == 1, "claims are trimmed to what the bag still has");

            bench.ClickRecipe("make_loaf");
            Check(bench.Message != null && bench.Message.StartsWith("Missing"), "the recipe book fills what it can and says what is missing");
            bench.Session.ClearAll();

            // slot rules
            var alchemy = new GameCore.Ui.CraftSession(g, new GameCore.Ui.CraftStationDef("only_weapons", "T", "x").WithSlot("w", d => d.Category == InventorySystem.ItemCategory.Weapon), "t");
            Check(alchemy.Place("flour") == GameCore.Ui.CraftPlaceResult.NotAccepted, "a slot that only takes weapons refuses flour");

            // a plain recipe never shows at a table whose station it isn't, and a liquid recipe never shows on the grid
            g.Recipes.Add(new Recipe("on_forge", "Forge thing").Need("flour", 1).At("forge"));
            Check(!bench.Session.RecipesHere().Exists(r => r.Id == "on_forge"), "a recipe for another station is not in this book");

            // the stove
            g.Recipes.Add(new CookedRecipe("stew", "Stew", 5f, 5f, new QualityTable<int>(1, 2, 3, 4))
                .NeedLiquid(GameModel.Liquid.Water, 1).Need("flour", 1));
            Check(!bench.Session.RecipesHere().Exists(r => r.Id == "stew"), "a cooked recipe is not on the workbench");

            var stoveScreen = new GameCore.Ui.CraftScreenModel(g, "stove", null);
            Check(stoveScreen.StationId == "stove" && stoveScreen.Session is GameCore.Ui.StoveCraftSession, "no target means the stove");
            stoveScreen.Opened();
            stoveScreen.ClickInventory("flour");
            Check(stoveScreen.Message != null && stoveScreen.Message.Contains("liquid"), "ingredients need liquid first");

            var stove = g.GetStove("stove");
            var jar = new Canister();
            jar.TryFill(GameModel.Liquid.Water, WaterQuality.Clean, 2);
            stove.PourFrom(jar);
            int flourBefore = g.Inventory.Bag.CountOf("flour");
            stoveScreen.ClickInventory("flour");
            Check(g.Inventory.Bag.CountOf("flour") == flourBefore - 1 && stoveScreen.Slot(0).ItemId == "flour", "an ingredient goes from the bag into the pot and shows in slot 0");
            Check(stove.Phase == StovePhase.Cooking && stoveScreen.Output().HasItem && !stoveScreen.Output().Ready, "the finished recipe starts cooking and the output shows it, not ready");

            stoveScreen.Press("heat");
            Check(stove.IsOn, "the Light button lights the stove");
            g.Tick(5.1f, 0f, 0f);
            Check(stove.Phase == StovePhase.Done && stoveScreen.Output().Ready, "heat finishes the dish and the output becomes ready");
            stoveScreen.ClickOutput();
            Check(g.Food.Count == 1 && stove.Phase == StovePhase.Empty && stoveScreen.Message.StartsWith("Served"), "taking the output serves the dish and empties the pot");

            // the food screen shows what was served, and eating it removes it and raises DishEaten
            var foodScreen = new GameCore.Ui.FoodScreenModel(g);
            Check(foodScreen.Foods().Count == 1 && foodScreen.Foods()[0].Quantity == 1, "the food screen lists the served dish");
            Dish eaten = null;
            g.DishEaten += d => eaten = d;
            var firstFood = foodScreen.Foods()[0];
            foodScreen.Eat(firstFood.RecipeId, firstFood.Quality);
            Check(g.Food.Count == 0 && eaten != null && foodScreen.Message.StartsWith("You ate"), "eating a dish takes it off the food screen and raises DishEaten");

            bool lit = false;
            foreach (var c in stoveScreen.Controls()) if (c.Id == "progress") lit = c.Text == "Empty";
            Check(lit, "the progress gauge reports an empty pot");
            stoveScreen.Closed();
        }

        static void ArmorTableTest()
        {
            log.AppendLine("armor table (categories, result details)");
            var g = new GameEngine(Q.Group("root", "Root").Sequential().Add(Q.Manual("a", "A")));
            SampleArmor.AddTo(g);
            // A recipe declared with plain ids still sorts by what the item database says the result is.
            g.Recipes.Add(new Recipe("make_boots_plain", "Plain Boots").Need("flour", 1).Give("iron_boots", 1).At("armor"));
            g.StartGame();
            g.Inventory.Bag.Add("rabbit_fur", 5);

            var def = g.Stations.Get("armor");
            Check(def != null && def.Slots.Count == 4 && def.Layout == "UI/CraftLayout_Armor", "the armor table exists with four slots and its own layout");
            Check(def.Styles.Contains("UI/CraftLayout_Armor") && def.Categories.Count == 6, "it names its own stylesheet and has six book tabs");

            var screen = new GameCore.Ui.CraftScreenModel(g, "armor_table_1", "armor");
            screen.Opened();
            Check(screen.Session.Category == "all" && screen.Book().Count == 6, "the first tab (All) starts selected and shows every armor recipe");

            // tabs only filter the book
            screen.Press("cat-head");
            var head = screen.Book();
            Check(head.Count == 1 && head[0].Recipe.Id == "make_fur_cap", "the Head tab shows only head armor");
            Check(head[0].Summary == "Head  Def +1", "a book row says where the piece is worn and its stats");
            screen.Press("cat-feet");
            var feet = screen.Book();
            Check(feet.Count == 2 && feet.Exists(x => x.Recipe.Id == "make_fur_boots"), "the Feet tab shows only the feet recipes");
            Check(feet.Exists(x => x.Recipe.Id == "make_boots_plain"), "a recipe declared with a plain id sorts by what it really gives");
            bool allOff = false, feetOn = false;
            foreach (var c in screen.Controls()) { if (c.Id == "cat-all") allOff = !c.Active; if (c.Id == "cat-feet") feetOn = c.Active; }
            Check(allOff && feetOn, "the selected tab is published as the active control");
            Check(!screen.Session.SelectCategory("no_such_tab") && screen.Session.Category == "feet", "an unknown tab changes nothing");
            Check(screen.Session.RecipesHere().Exists(x => x.Id == "make_fur_cap"), "tabs never remove recipes from matching, only from the book");

            // the paper doll's Chest tab is selected, yet three furs in the slots still make the cap
            screen.Press("cat-chest");
            screen.ClickInventory("rabbit_fur");
            screen.ClickInventory("rabbit_fur");
            screen.ClickInventory("rabbit_fur");
            var preview = screen.Output();
            Check(preview.HasItem && preview.Ready && preview.Name == "Fur Cap", "the slots still match a recipe the current tab is hiding");
            Check(preview.Detail != null && preview.Detail.Contains("Def +1") && preview.Detail.Contains("Worn now: nothing"), "the output says its stats and that nothing is worn there");

            // what is worn now shows up in the comparison
            string replaced;
            g.Inventory.Bag.Add("iron_helm", 1);
            g.Inventory.Equipment.Equip("iron_helm", out replaced);
            Check(screen.Output().Detail.Contains("Worn now: Iron Helm (Def +3)"), "the output compares against the armor in that slot");

            // taking it works like any table
            screen.ClickOutput();
            Check(g.Inventory.Bag.CountOf("fur_cap") == 1 && g.Inventory.Bag.CountOf("rabbit_fur") == 2, "taking the output spends the fur and gives the cap");
            Check(screen.Message == "Made Fur Cap.", "and says so");

            // a table with no tabs is unchanged
            var bench = new GameCore.Ui.CraftScreenModel(g, "bench_9", "workbench");
            bool anyTab = false;
            foreach (var c in bench.Controls()) if (c.Id.StartsWith("cat-")) anyTab = true;
            Check(!anyTab && bench.Session.Category == null, "a table without categories publishes no tabs");
            screen.Closed();
        }

        static void SaveTest()
        {
            log.AppendLine("save / load");
            var a = SaturdayWorld.Create();

            Item herb = new Item("herb", "leaf");
            Item flour = new Item("flour", "leaf");
            
            a.StartGame();
            a.Facts.Give(herb, 3);
            a.Facts.SetFlag("met_dad");
            a.Interactions.Get("pasture_gate").Used = true;
            var save = a.Save();

            var b = SaturdayWorld.Create();
            b.Load(save);
            Check(b.Facts.Count(herb) == 3 && b.Facts.HasFlag("met_dad"), "facts restore");
            Check(b.Facts.Count(flour) == 2, "starting items are not doubled by loading");
            Check(b.Interactions.Get("pasture_gate").Used, "used interactables restore");
            Check(b.Quests.Get("cattle_dad").State == NodeState.Active, "quest state restores");
        }
    }
}

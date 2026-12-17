using GameModel;
using System.Collections.Generic;
using System.Text;

namespace Quests
{
    /// <summary>
    /// No test framework needed: call QuestSelfTest.Run() from a console app, a Unity menu item or a Debug.Log.
    /// Returns a report; it ends with "ALL PASSED" when everything held.
    /// </summary>
    public static class QuestSelfTest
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

            SequentialParallelAndRewards();
            ThresholdChoiceLocksOut();
            OrderingCanShift();
            SaveAndLoad();
            TutorialPlaythrough();
            TypedIds();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        static void SequentialParallelAndRewards()
        {
            log.AppendLine("sequential / parallel / immediate rewards");
            var m = new QuestManager(SampleQuests.FinishTheGame());
            var rewards = new List<string>();
            m.RewardGranted += (n, r) => rewards.Add(n.Id + ":" + r.Type.GetId());
            m.Start();

            Check(m.Get("talk_whiskers").State == NodeState.Active, "first sequential child starts Active");
            Check(m.Get("clear_meadow").State == NodeState.Locked, "second sequential child waits Locked");

            m.Raise("Defeat", "slime", 5); // wrong time: slimes are not active yet
            Check(m.Get("slimes").Progress == 0, "events are ignored while a node is not Active");

            m.Raise("Talk", "old_whiskers");
            Check(rewards.Count == 1 && rewards[0] == "talk_whiskers:XP", "reward fires the moment the node completes");
            Check(m.Get("slimes").State == NodeState.Active && m.Get("herbs").State == NodeState.Active, "parallel children both start");

            m.Raise("Defeat", "slime", 3);
            Check(m.Get("slimes").Progress == 3, "partial progress counts");
            m.Raise("Defeat", "slime", 9);
            Check(m.Get("slimes").State == NodeState.Completed && m.Get("slimes").Progress == 5, "progress caps at the target");
            Check(m.Get("clear_meadow").State == NodeState.Active, "'All' parent waits for every child");

            m.Raise("Collect", "basic_herb", 3);
            Check(m.Get("clear_meadow").State == NodeState.Completed, "'All' parent completes with its last child");
            Check(rewards.Contains("clear_meadow:wooden_sword"), "group reward fires on its own completion");
            Check(m.Get("act1").State == NodeState.Completed && m.Get("act2").State == NodeState.Active, "completion bubbles up, next act opens");
        }

        static void ThresholdChoiceLocksOut()
        {
            log.AppendLine("threshold + player choice + lockout");
            var m = new QuestManager(SampleQuests.FinishTheGame());
            var rewards = new List<string>();
            m.RewardGranted += (n, r) => rewards.Add(n.Id);
            m.Start();
            m.Raise("Talk", "old_whiskers");
            m.Raise("Defeat", "slime", 5);
            m.Raise("Collect", "basic_herb", 3);

            Check(m.Get("ally_witch").State == NodeState.Available, "choice children wait Available");
            Check(m.Choices().Count == 3, "Choices() lists what the player can pick");

            m.Raise("Defeat", "bat", 4);
            Check(m.Get("ally_witch").Progress == 0, "an unpursued choice gets no progress");

            Check(m.Pursue("ally_witch"), "Pursue starts a choice");
            m.Raise("Defeat", "bat", 4);
            Check(m.Get("ally_witch").State == NodeState.Completed, "pursued choice completes");
            Check(m.Get("act2").State == NodeState.Active, "threshold of 2 not met yet");

            m.Pursue("ally_smith");
            m.Raise("Collect", "common_ore", 3);
            Check(m.Get("act2").State == NodeState.Completed, "threshold met: parent completes");
            Check(m.Get("ally_thief").State == NodeState.LockedOut, "the unpursued third choice locks out");
            Check(!m.Pursue("ally_thief"), "a locked-out choice cannot be pursued");
            Check(m.Get("act3").State == NodeState.Active, "story moves on to the next act");
            Check(rewards.IndexOf("ally_witch") < rewards.IndexOf("act2"), "child reward fires before the parent's");
        }

        static void OrderingCanShift()
        {
            log.AppendLine("ordering shifts at runtime");
            var def = Q.Group("root", "Root").Parallel().Choice().Add(
                Q.Manual("a", "A"), Q.Manual("b", "B"), Q.Manual("c", "C"));
            var m = new QuestManager(def);
            m.Start();
            Check(m.Get("a").State == NodeState.Available && m.Get("c").State == NodeState.Available, "parallel: all Available");

            m.SetOrdering("root", Ordering.Sequential);
            Check(m.Get("a").State == NodeState.Available && m.Get("b").State == NodeState.Locked && m.Get("c").State == NodeState.Locked,
                "parallel -> sequential: only the first stays open");

            m.Pursue("a");
            m.Complete("a");
            Check(m.Get("b").State == NodeState.Available, "sequential: next child opens after completion");

            m.SetOrdering("root", Ordering.Parallel);
            Check(m.Get("c").State == NodeState.Available, "sequential -> parallel: everything left opens");
        }

        static void SaveAndLoad()
        {
            log.AppendLine("save / load");
            var m = new QuestManager(SampleQuests.FinishTheGame());
            m.Start();
            m.Raise("Talk", "old_whiskers");
            m.Raise("Defeat", "slime", 2);
            var save = m.Save();

            var m2 = new QuestManager(SampleQuests.FinishTheGame());
            int rewardsOnLoad = 0;
            m2.RewardGranted += (n, r) => rewardsOnLoad++;
            m2.Load(save);

            Check(m2.Get("talk_whiskers").State == NodeState.Completed, "completed nodes restore");
            Check(m2.Get("slimes").Progress == 2 && m2.Get("slimes").State == NodeState.Active, "progress restores");
            Check(rewardsOnLoad == 0, "loading never re-fires rewards");

            m2.Raise("Defeat", "slime", 3);
            Check(m2.Get("slimes").State == NodeState.Completed, "a loaded quest keeps playing normally");
        }

        static void TutorialPlaythrough()
        {
            log.AppendLine("disguised tutorial: a full Saturday");
            var m = new QuestManager(TutorialQuests.ANormalSaturday());
            int xp = 0, storyHandoffs = 0;
            m.RewardGranted += (n, r) =>
            {
                if (r.Type == Experience.XP) xp += r.Amount;
                if (r.Type is StoryChapter && r.Type.GetId() == "chapter_1") storyHandoffs++;
            };
            m.Start();

            // Events that arrive too early must not leak through.
            m.Raise("Draw", "z", 5);
            m.Raise("Defeat", "boar", 1);
            Check(m.Get("dish_polish").Progress == 0 && m.Get("hunt_boar").Progress == 0, "later chores ignore early events");

            // 1. cattle (controls)
            m.Raise("Talk", "dad");
            m.Raise("Use", "pasture_gate");
            m.Raise("Herd", "cow", 4);
            Check(m.Get("cattle_bull").State == NodeState.Active, "after the herd, the bull step opens");
            m.Raise("Dodge", "bull", 2);
            m.Raise("Use", "barn_door");
            Check(m.Get("chore_cattle").State == NodeState.Completed, "cattle chore done");

            // 2. dishes (pattern system)
            m.Raise("Use", "wash_basin");
            m.Raise("Draw", "v", 3);
            Check(m.Get("dish_rinse").Progress == 0, "patterns must be done in order");
            m.Raise("Draw", "swipe", 3);
            m.Raise("Draw", "v", 3);
            m.Raise("Draw", "l", 3);
            m.Raise("Draw", "z", 2);
            Check(m.Get("chore_dishes").State == NodeState.Completed, "dishes chore done");

            // 3. hunting (combat)
            m.Raise("Talk", "dad");
            m.Raise("Collect", "rabbit_meat", 2);
            m.Raise("Defeat", "rabbit", 3);
            Check(m.Get("hunt_rabbits").State == NodeState.Completed, "parallel rabbit tasks finish in any order");
            m.Raise("Defeat", "crow", 3);
            m.Raise("Defeat", "boar", 1);
            Check(m.Get("chore_hunt").State == NodeState.Completed, "hunting chore done");

            // 4. supper (crafting)
            m.Raise("Collect", "basic_herb", 2);
            m.Raise("Craft", "rabbit_stew");
            Check(m.Get("side_bread").State == NodeState.Available, "side dishes wait for the player's pick");
            m.Pursue("side_bread");
            m.Pursue("side_salad");
            m.Raise("Craft", "bread");
            m.Raise("Craft", "salad");
            Check(m.Get("side_pickles").State == NodeState.LockedOut, "the third side is dropped");
            m.Raise("Talk", "dad");
            Check(m.Get("chore_supper").State == NodeState.Completed, "supper chore done");

            Check(m.Get("evening_knock").State == NodeState.Active, "the knock at the gate is next");
            Check(xp == 70, "chores granted 70 XP in total (got " + xp + ")");
            m.Complete("evening_knock");
            Check(m.Root.State == NodeState.Completed, "the Saturday quest completes");
            Check(storyHandoffs == 1, "the story hand-off reward fired exactly once");
        }

        static bool Throws(System.Action action)
        {
            try { action(); }
            catch (System.Exception) { return true; }
            return false;
        }

        // Id, title, condition and children: what a save and the engine care about.
        static string Shape(QuestNodeDef n)
        {
            var text = n.Id + "|" + n.Title + "|" + (n.Condition == null ? "-" : n.Condition.Type + "/" + n.Condition.Key + "/" + n.Condition.Count) + "[";
            for (int i = 0; i < n.Children.Count; i++) text += Shape(n.Children[i]) + ",";
            return text + "]";
        }

        static void TypedIds()
        {
            log.AppendLine("typed quest ids");
            var rootId = new QuestId("ti_root");
            var talkId = new QuestId("ti_talk");
            var fetchId = new QuestId("ti_fetch");
            var doneId = new QuestId("ti_done");
            var herb = new Item("ti_herb", "Herb");
            var dad = new InteractableId("ti_dad");

            // The id type itself.
            Check(new QuestId("a") == new QuestId("a") && new QuestId("a") != new QuestId("b")
                  && new QuestId("a").GetHashCode() == new QuestId("a").GetHashCode(), "two QuestIds with the same text are equal");
            Check(new QuestId("a").ToString() == "a" && !default(QuestId).IsValid && default(QuestId).ToString() == "", "ToString gives the text; a default QuestId is not valid");
            Check(Throws(() => new QuestId("")) && Throws(() => new QuestId(null)), "a QuestId needs text");

            // Building a tree with QuestIds gives the same tree as building it with text.
            var typed = Q.Group(rootId, "Root").Sequential().Add(
                Q.Talk(talkId, "Talk", dad),
                Q.Collect(fetchId, "Fetch", herb, 2),
                Q.Manual(doneId, "Done"));
            var plain = Q.Group("ti_root", "Root").Sequential().Add(
                Q.Talk("ti_talk", "Talk", dad),
                Q.Collect("ti_fetch", "Fetch", herb, 2),
                Q.Manual("ti_done", "Done"));
            Check(Shape(typed) == Shape(plain), "a tree built from QuestIds is the same tree as one built from text");

            var x = new QuestId("ti_x");
            Check(Shape(Q.Leaf(x, "T", "Craft", "bread", 3)) == Shape(Q.Leaf("ti_x", "T", "Craft", "bread", 3))
                  && Shape(Q.Defeat(x, "T", "rabbit", 3)) == Shape(Q.Defeat("ti_x", "T", "rabbit", 3))
                  && Shape(Q.Reach(x, "T", "gate")) == Shape(Q.Reach("ti_x", "T", "gate"))
                  && Shape(Q.Cutscene(x, "T", "intro")) == Shape(Q.Cutscene("ti_x", "T", "intro"))
                  && Shape(Q.Collect(x, "T", "ti_herb", 2)) == Shape(Q.Collect("ti_x", "T", "ti_herb", 2))
                  && Shape(Q.Talk(x, "T", "ti_dad")) == Shape(Q.Talk("ti_x", "T", "ti_dad"))
                  && Shape(Q.Group(x, "T")) == Shape(Q.Group("ti_x", "T")), "every QuestId helper builds what its text twin builds");
            Check(Throws(() => Q.Group(default(QuestId), "x")) && Throws(() => Q.Manual(default(QuestId), "x")), "the helpers reject an empty QuestId at once");

            // Looking steps up and driving them by QuestId.
            var m = new QuestManager(typed);
            m.Start();
            Check(m.Get(talkId).State == NodeState.Active && m.Get(fetchId).State == NodeState.Locked, "Get finds a step by QuestId");
            Check(m.Get(new QuestId("ti_nope")) == null && m.Get(default(QuestId)) == null, "an unknown or empty QuestId finds nothing instead of throwing");
            Check(!m.Complete(default(QuestId)) && !m.Pursue(default(QuestId)), "Complete and Pursue with an empty QuestId do nothing");
            Check(!m.Pursue(talkId), "Pursue by QuestId follows the same rules as by text (this step is Active, not Available)");
            Check(!m.Complete(doneId), "Complete by QuestId only works on an Active step");
            m.Raise(ConditionTypes.Talk, "ti_dad");
            m.Raise(ConditionTypes.Collect, "ti_herb", 2);
            Check(m.Get(doneId).State == NodeState.Active, "the steps advance as before");
            Check(m.Complete(doneId) && m.Root.State == NodeState.Completed, "Complete by QuestId completes an Active step");
        }
    }
}

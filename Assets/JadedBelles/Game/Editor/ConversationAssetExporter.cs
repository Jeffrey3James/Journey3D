using System;
using System.Collections.Generic;
using System.IO;
using Conversations;
using GameCore;
using GameModel;
using GameUnity;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>
    /// One-time migration: turns every conversation built in code (JourneyToTheEnd, SaturdayWorld) into ConversationAsset files.
    /// It never overwrites an existing asset, and it proves each export by rebuilding the conversation from the asset and
    /// comparing its flowchart with the original's. Menu: Journey 3D > Conversations > Export code conversations to assets.
    /// </summary>
    public static class ConversationAssetExporter
    {
        const string Root = "Assets/JadedBelles/Game/Content/Conversations";

        [MenuItem("Journey 3D/Conversations/Export code conversations to assets")]
        public static void ExportAll()
        {
            var sources = new List<KeyValuePair<string, GameEngine>>();
            try { sources.Add(new KeyValuePair<string, GameEngine>("JourneyToTheEnd", JourneyToTheEnd.Create())); }
            catch (Exception e) { Debug.LogError("[Export] Could not create the JourneyToTheEnd engine: " + e.Message); }
            try { sources.Add(new KeyValuePair<string, GameEngine>("Saturday", SaturdayWorld.Create())); }
            catch (Exception e) { Debug.LogError("[Export] Could not create the Saturday engine: " + e.Message); }

            EnsureFolder(Root);
            var libraryPath = Root + "/ConversationLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<ConversationLibraryAsset>(libraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<ConversationLibraryAsset>();
                AssetDatabase.CreateAsset(library, libraryPath);
            }

            var speakers = new Dictionary<string, SpeakerAsset>();
            int exported = 0, skipped = 0, failed = 0;

            foreach (var source in sources)
            {
                var folder = Root + "/" + source.Key;
                EnsureFolder(folder);
                foreach (var pair in source.Value.ConversationLibrary)
                {
                    var path = folder + "/" + pair.Key.Value + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<ConversationAsset>(path) != null)
                    {
                        Debug.Log("[Export] '" + pair.Key + "' already has an asset; left alone.");
                        skipped++;
                        continue;
                    }

                    try
                    {
                        var asset = Export(pair.Value, path, speakers);
                        if (!library.conversations.Contains(asset)) library.conversations.Add(asset);
                        exported++;
                    }
                    catch (Exception e)
                    {
                        AssetDatabase.DeleteAsset(path);   // no half-made asset left behind
                        Debug.LogError("[Export] '" + pair.Key + "' was not exported: " + e.Message);
                        failed++;
                    }
                }
            }

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Export] Done: " + exported + " exported, " + skipped + " already existed, " + failed + " failed. " +
                      "Assign " + libraryPath + " to EngineBootstrap > Conversation Assets; the assets then replace the code-built ones.");
        }

        static ConversationAsset Export(ConversationDef def, string path, Dictionary<string, SpeakerAsset> speakers)
        {
            // Collect every reachable node, in a stable order.
            var order = new List<ConversationNode>();
            var seen = new HashSet<ConversationNode>();
            var pending = new Stack<ConversationNode>();
            pending.Push(def.Start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node)) continue;
                order.Add(node);
                var branch = node as Branch;
                if (branch != null)
                {
                    for (int i = branch.Cases.Count - 1; i >= 0; i--) pending.Push(branch.Cases[i].Next);
                    continue;
                }
                var line = (Line)node;
                for (int i = line.Choices.Count - 1; i >= 0; i--) pending.Push(line.Choices[i].Next);
                pending.Push(line.Next);
            }

            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.conversationId = def.Id.Value;
            AssetDatabase.CreateAsset(conversation, path);

            // Nodes live inside the conversation's own file as sub-assets: one file per conversation, still real references.
            var assets = new Dictionary<ConversationNode, ConversationNodeAsset>();
            for (int i = 0; i < order.Count; i++)
            {
                ConversationNodeAsset made;
                var line = order[i] as Line;
                if (line != null) made = ScriptableObject.CreateInstance<LineAsset>();
                else made = ScriptableObject.CreateInstance<BranchAsset>();
                made.name = (i + 1).ToString("00") + (line != null ? " " + Shorten(line.Text) : " Branch");
                AssetDatabase.AddObjectToAsset(made, conversation);
                assets[order[i]] = made;
            }

            Func<ConversationNode, ConversationNodeAsset> find = delegate (ConversationNode n) { return n == null ? null : assets[n]; };

            for (int i = 0; i < order.Count; i++)
            {
                var line = order[i] as Line;
                if (line != null)
                {
                    var a = (LineAsset)assets[line];
                    a.speaker = SpeakerFor(line.Speaker, speakers, path);
                    a.text = line.Text;
                    a.next = find(line.Next);
                    if (line.ShowIf != null) a.showIf = ToSpec(line.ShowIf);
                    a.onEnter = ToSpecs(line.OnEnter);
                    for (int c = 0; c < line.Choices.Count; c++)
                    {
                        var choice = line.Choices[c];
                        var data = new ChoiceData { text = choice.Text, next = find(choice.Next), effects = ToSpecs(choice.Effects) };
                        if (choice.When != null) data.showIf = ToSpec(choice.When);
                        a.choices.Add(data);
                    }
                    EditorUtility.SetDirty(a);
                    continue;
                }

                var branch = (Branch)order[i];
                var b = (BranchAsset)assets[branch];
                for (int c = 0; c < branch.Cases.Count; c++)
                {
                    var bc = branch.Cases[c];
                    if (bc.When == null) { b.hasElse = true; b.elseNext = find(bc.Next); }
                    else b.cases.Add(new BranchCaseData { when = ToSpec(bc.When), next = find(bc.Next) });
                }
                EditorUtility.SetDirty(b);
            }

            conversation.start = assets[def.Start];
            conversation.onEnd = ToSpecs(def.OnEnd);
            EditorUtility.SetDirty(conversation);
            AssetDatabase.SaveAssets();

            // Proof: rebuild from the asset and compare flowcharts with the original.
            var rebuilt = conversation.Build();
            if (rebuilt.ToMermaid() != def.ToMermaid())
                throw new InvalidOperationException("the asset does not rebuild to the same conversation (flowcharts differ). Nothing was kept.");
            return conversation;
        }

        static SpeakerAsset SpeakerFor(Speaker speaker, Dictionary<string, SpeakerAsset> cache, string conversationPath)
        {
            if (speaker.Name.Length == 0) return null;   // narrator
            SpeakerAsset asset;
            if (cache.TryGetValue(speaker.Name, out asset) && asset != null) return asset;

            var folder = Root + "/Speakers";
            EnsureFolder(folder);
            var path = folder + "/" + Safe(speaker.Name) + ".asset";
            asset = AssetDatabase.LoadAssetAtPath<SpeakerAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SpeakerAsset>();
                asset.displayName = speaker.Name;
                AssetDatabase.CreateAsset(asset, path);
            }
            cache[speaker.Name] = asset;
            return asset;
        }

        // ---- pure model -> Inspector data. Anything the flat Inspector form can't hold throws, so nothing is silently changed. ----

        static ConditionSpec ToSpec(Condition c)
        {
            var spec = new ConditionSpec();
            var all = c as AllCondition;
            var any = c as AnyCondition;
            if (all != null) { spec.combine = CombineMode.All; for (int i = 0; i < all.Parts.Count; i++) spec.terms.Add(ToTerm(all.Parts[i])); }
            else if (any != null) { spec.combine = CombineMode.Any; for (int i = 0; i < any.Parts.Count; i++) spec.terms.Add(ToTerm(any.Parts[i])); }
            else spec.terms.Add(ToTerm(c));
            return spec;
        }

        static ConditionTerm ToTerm(Condition c)
        {
            var term = new ConditionTerm();
            var negated = c as NegatedCondition;
            if (negated != null) { term.negate = true; c = negated.Inner; }

            var flag = c as FlagCondition;
            var item = c as ItemCondition;
            var active = c as QuestActiveCondition;
            var done = c as QuestDoneCondition;
            if (flag != null) { term.kind = ConditionKind.HasFlag; term.key = flag.Flag.Name; }
            else if (item != null) { term.kind = ConditionKind.HasItem; term.key = item.Item.Id; term.amount = item.Amount; }
            else if (active != null) { term.kind = ConditionKind.QuestActive; term.key = active.NodeId; }
            else if (done != null) { term.kind = ConditionKind.QuestDone; term.key = done.NodeId; }
            else throw new NotSupportedException("the condition '" + c.Describe() + "' is nested deeper than the Inspector form allows (one All/Any of terms, each optionally negated)");
            return term;
        }

        static List<EffectSpec> ToSpecs(List<Effect> effects)
        {
            var list = new List<EffectSpec>();
            for (int i = 0; i < effects.Count; i++) list.Add(ToSpec(effects[i]));
            return list;
        }

        static EffectSpec ToSpec(Effect e)
        {
            var raise = e as RaiseEffect;
            var set = e as SetFlagEffect;
            var clear = e as ClearFlagEffect;
            var give = e as GiveEffect;
            var take = e as TakeEffect;
            var quest = e as CompleteQuestEffect;
            var cutscene = e as PlayCutsceneEffect;
            if (raise != null) return new EffectSpec { kind = EffectKind.RaiseEvent, eventType = raise.EventType, key = raise.Key, amount = raise.Amount };
            if (set != null) return new EffectSpec { kind = EffectKind.SetFlag, key = set.Flag.Name };
            if (clear != null) return new EffectSpec { kind = EffectKind.ClearFlag, key = clear.Flag.Name };
            if (give != null) return new EffectSpec { kind = EffectKind.Give, key = give.Item.Id, amount = give.Amount };
            if (take != null) return new EffectSpec { kind = EffectKind.Take, key = take.Item.Id, amount = take.Amount };
            if (quest != null) return new EffectSpec { kind = EffectKind.CompleteQuest, key = quest.NodeId };
            if (cutscene != null) return new EffectSpec { kind = EffectKind.PlayCutscene, key = cutscene.CutsceneId };
            throw new NotSupportedException("the effect type " + e.GetType().Name + " has no Inspector form yet");
        }

        // ---- small helpers ----

        static string Shorten(string text)
        {
            text = Safe(text);
            return text.Length > 40 ? text.Substring(0, 40) : text;
        }

        static string Safe(string text)
        {
            var bad = Path.GetInvalidFileNameChars();
            var chars = text.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (Array.IndexOf(bad, chars[i]) >= 0 || chars[i] == '/' || chars[i] == '\\' || chars[i] == ':') chars[i] = '_';
            return new string(chars).Trim();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}

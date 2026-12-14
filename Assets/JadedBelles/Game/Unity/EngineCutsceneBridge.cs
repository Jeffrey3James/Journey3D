using System;
using System.Collections.Generic;
using Cutscenes.Core;
using Cutscenes.Runtime;
using GameCore;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The link between the engine and the CutsceneSystem. Put one in your scene next to the Cutscene System object.
    ///
    ///   gameplay  ->  engine.PlayCutscene("intro")  ->  this plays the matching CutsceneAsset  ->  engine.CutsceneFinished
    ///                                                                                         ->  the player gets control back
    ///
    /// While a cutscene is queued or playing, engine.UiBlocking is true, so the player cannot move, attack, interact or
    /// draw patterns. When it ends (watched OR skipped) the engine sets the flag "cutscene:{id}" and raises a
    /// Cutscene quest event, so a Q.Cutscene(...) step completes.
    ///
    /// Triggers, no code needed: an interactable (CutsceneAuthoring), the Quest Triggers list below.
    /// Triggers, in code: engine.PlayCutscene(id), Effect.PlayCutscene(id) inside a conversation, InteractionAction.Cutscene(id).
    /// </summary>
    // TODO(fantacode): once the Fantacode Studios cutscene package is imported, add a sibling bridge for it.
    //   - On engine.CutsceneRequested(id), play the matching Fantacode cutscene (CutsceneManager.PlayCutscene).
    //   - Call engine.CutsceneFinished(id, skipped) when it ends or is skipped, or the player stays locked.
    //     Their docs showed no end event on the pages checked, so it may need adding to their source.
    //   - Start cutscenes through the engine, not Fantacode's trigger components, so quests and "seen" flags update.
    //   - Use one bridge per scene, not both. Decide which system owns dialogue and input.
    public sealed class EngineCutsceneBridge : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The id gameplay uses, e.g. \"intro\".")]
            public string id;
            public CutsceneAsset asset;
        }

        [Serializable]
        public sealed class QuestTrigger
        {
            [Tooltip("Quest node id, e.g. \"hen_return\".")]
            public string questNodeId;
            [Tooltip("Plays when the node reaches this state. Active = when the step opens, Completed = when it is done.")]
            public NodeState when = NodeState.Completed;
            [Tooltip("Id from the library above.")]
            public string cutsceneId;
            [Tooltip("Play only the first time, so loading a save never replays it.")]
            public bool onlyOnce = true;
        }

        [Header("Cutscene system (found automatically if left empty)")]
        [SerializeField] CutsceneBootstrapper cutscenes;

        [Header("Library: which asset plays for which id")]
        [SerializeField] List<Entry> library = new List<Entry>();

        [Header("Quest triggers (optional)")]
        [SerializeField] List<QuestTrigger> questTriggers = new List<QuestTrigger>();

        GameEngine engine;
        string playing;   // the id this bridge asked the CutsceneBootstrapper to play

        public bool Has(string id) { return Find(id) != null; }

        /// <summary>For your own input code (keyboard, gamepad): finish the line, then go to the next one.</summary>
        public void Advance() { if (cutscenes != null) cutscenes.Advance(); }

        /// <summary>For your own input code: end the cutscene now.</summary>
        public void Skip() { if (cutscenes != null) cutscenes.Skip(); }

        void Update()
        {
            if (engine != null) return;
            var e = EngineBootstrap.Engine;
            if (e != null) Hook(e);
        }

        void Hook(GameEngine e)
        {
            engine = e;
            if (cutscenes == null) cutscenes = FindAnyObjectByType<CutsceneBootstrapper>();

            if (cutscenes == null)
            {
                // Without a cutscene system the engine skips every cutscene instantly, so quests still move on.
                Debug.LogError("EngineCutsceneBridge: no CutsceneBootstrapper in the scene (GameObject > Cutscenes > Create Cutscene System). Cutscenes will be skipped.", this);
            }
            else
            {
                cutscenes.CutsceneEnded += OnEnded;
                e.CutsceneRequested += OnRequested;
            }

            for (int i = 0; i < questTriggers.Count; i++)
            {
                var t = questTriggers[i];
                if (string.IsNullOrEmpty(t.questNodeId) || string.IsNullOrEmpty(t.cutsceneId))
                {
                    Debug.LogWarning("EngineCutsceneBridge: quest trigger #" + i + " needs a quest node id and a cutscene id.", this);
                    continue;
                }
                if (e.Quests.Get(t.questNodeId) == null)
                    Debug.LogError("EngineCutsceneBridge: quest trigger #" + i + " names '" + t.questNodeId + "', but there is no quest node with that id.", this);
                if (!Has(t.cutsceneId))
                    Debug.LogError("EngineCutsceneBridge: quest trigger #" + i + " names cutscene '" + t.cutsceneId + "', which is not in the library.", this);
                e.PlayCutsceneWhen(t.questNodeId, t.when, t.cutsceneId, t.onlyOnce);
            }
        }

        void OnRequested(string id)
        {
            var asset = Find(id);
            if (asset == null)
            {
                Debug.LogWarning("EngineCutsceneBridge: no cutscene '" + id + "' in the library. Skipping it.", this);
                engine.CutsceneFinished(id, true);
                return;
            }

            playing = null;   // cleared first: replacing something else that was playing must not end THIS one
            if (!cutscenes.Play(asset))
            {
                engine.CutsceneFinished(id, true);   // nothing to show (no lines): treat as skipped so play carries on
                return;
            }
            playing = id;
        }

        void OnEnded(CutsceneEndReason reason)
        {
            if (playing == null) return;   // a cutscene somebody else started
            string id = playing;
            playing = null;
            if (engine != null) engine.CutsceneFinished(id, reason != CutsceneEndReason.Completed);
        }

        void OnDestroy()
        {
            if (cutscenes != null) cutscenes.CutsceneEnded -= OnEnded;
            if (engine != null) engine.CutsceneRequested -= OnRequested;
        }

        CutsceneAsset Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < library.Count; i++)
                if (library[i] != null && library[i].id == id && library[i].asset != null) return library[i].asset;
            return null;
        }
    }
}

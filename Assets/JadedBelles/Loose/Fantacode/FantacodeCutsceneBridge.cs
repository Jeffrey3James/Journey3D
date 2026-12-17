using System;
using System.Collections.Generic;
using FC_CutsceneSystem;
using GameCore;
using GameUnity;
using Quests;
using UnityEngine;

/// <summary>
/// Plays Fantacode Studios cutscenes for the engine, in place of EngineCutsceneBridge (use one per scene).
///
///   gameplay -> engine.PlayCutscene("intro") -> this starts the CutscenePlayer "intro" -> engine.CutsceneFinished
///
/// Lives outside the JadedBelles asmdefs because the Fantacode scripts compile into Assembly-CSharp.
/// </summary>
public sealed class FantacodeCutsceneBridge : MonoBehaviour, ICutsceneLibrary
{
    [Serializable]
    public sealed class Entry
    {
        [Tooltip("The id gameplay uses, e.g. \"intro\".")]
        public string id;
        public CutscenePlayer cutscene;
    }

    [Serializable]
    public sealed class QuestTrigger
    {
        public string questNodeId;
        public NodeState when = NodeState.Completed;
        public string cutsceneId;
        public bool onlyOnce = true;
    }

    [Header("Library (optional: a graph whose name equals the id is found on its own)")]
    [SerializeField] List<Entry> library = new List<Entry>();

    [Header("Quest triggers (optional)")]
    [SerializeField] List<QuestTrigger> questTriggers = new List<QuestTrigger>();

    // A cutscene whose branches all fail their conditions stops without raising an end event.
    const float StallSeconds = 1f;

    GameEngine engine;
    CutsceneManager manager;
    CutscenePlayer player;
    CutsceneGraph graph;
    string playing;
    float stalled;

    // What to put back afterwards.
    readonly List<Camera> cameras = new List<Camera>();
    Behaviour follow;
    bool canvasWasActive, menuWasOpen;
    CursorLockMode cursorWas;

    public bool Has(string id) { return Find(id) != null; }

    void Start()
    {
        if (FindAnyObjectByType<EngineCutsceneBridge>() != null)
        {
            Debug.LogError("Both EngineCutsceneBridge and FantacodeCutsceneBridge are in the scene. Keep one; this one is switching off.", this);
            enabled = false;
        }
    }

    void Update()
    {
        var latest = EngineBootstrap.Engine;
        if (latest != engine)
        {
            Abort();
            Unhook();
            if (latest != null) Hook(latest);
        }
        if (playing == null) return;

        if (!engine.CutsceneActive) { Abort(); return; }   // a save was loaded under us

        stalled = AnyNodeWorking() ? 0f : stalled + Time.unscaledDeltaTime;
        if (!graph.IsExecuting) Finish(false);
        else if (stalled > StallSeconds)
        {
            Debug.LogWarning("Cutscene '" + playing + "' has nothing left to run but never ended (check its conditions). Ending it.", player);
            Halt();
            Finish(false);
        }
    }

    void OnDestroy()
    {
        Abort();
        Unhook();
    }

    void Hook(GameEngine e)
    {
        engine = e;
        e.CutsceneRequested += OnRequested;
        foreach (var t in questTriggers)
        {
            if (string.IsNullOrEmpty(t.questNodeId) || string.IsNullOrEmpty(t.cutsceneId)) continue;
            if (e.Quests.Get(t.questNodeId) == null)
                Debug.LogError("FantacodeCutsceneBridge: there is no quest node '" + t.questNodeId + "'.", this);
            e.PlayCutsceneWhen(t.questNodeId, t.when, t.cutsceneId, t.onlyOnce);
        }
    }

    void Unhook()
    {
        if (engine != null) engine.CutsceneRequested -= OnRequested;
        engine = null;
    }

    void OnRequested(string id)
    {
        var found = Find(id);
        if (found == null || CutsceneManager.instance == null || !found.isActiveAndEnabled)
        {
            Debug.LogWarning("FantacodeCutsceneBridge: can't play '" + id + "' (no such graph, or no Cutscene Manager in the scene). Skipping it.", this);
            engine.CutsceneFinished(id, true);
            return;
        }

        player = found;
        graph = found.GetComponent<CutsceneGraph>();
        manager = CutsceneManager.instance;
        playing = id;
        stalled = 0f;
        TakeOver();
        manager.OnCutsceneEnd += OnEnded;

        try { player.StartCutscene(); }
        catch (Exception ex)
        {
            Debug.LogException(ex, player);
            Halt();
            Finish(true);
        }
    }

    // Raised for any graph, so only act when ours is the one that stopped.
    void OnEnded()
    {
        if (playing != null && !graph.IsExecuting) Finish(false);
    }

    void Finish(bool skipped)
    {
        string id = playing;
        HandBack();
        if (engine != null) engine.CutsceneFinished(id, skipped);
    }

    // Stops without telling the engine: it has already moved on.
    void Abort()
    {
        if (playing == null) return;
        Halt();
        HandBack();
    }

    void Halt()
    {
        if (player != null) player.StopAllCoroutines();
        if (graph == null) return;
        graph.IsExecuting = false;
        if (graph.nodes != null)
            foreach (var n in graph.nodes) n.working = false;
    }

    bool AnyNodeWorking()
    {
        if (graph.nodes != null)
            foreach (var n in graph.nodes)
                if (n.working) return true;
        return false;
    }

    // Fantacode moves and swaps cameras, which the follow camera would overwrite, and its choices need a mouse.
    void TakeOver()
    {
        cameras.Clear();
        cameras.AddRange(Camera.allCameras);

        follow = null;
        var main = Camera.main;
        if (main != null)
        {
            follow = main.GetComponent<ThirdPersonCamera>();
            if (follow == null) follow = main.GetComponent<CameraFollow2D>();
            if (follow != null && follow.enabled) follow.enabled = false;
            else follow = null;
        }

        canvasWasActive = manager.canvas != null && manager.canvas.gameObject.activeSelf;

        menuWasOpen = PlayerInputSource3D.MenuOpen;
        cursorWas = Cursor.lockState;
        PlayerInputSource3D.MenuOpen = true;
        PlayerInputSource3D.ApplyCursor(false);
    }

    void HandBack()
    {
        playing = null;
        if (manager != null)
        {
            manager.OnCutsceneEnd -= OnEnded;
            if (manager.canvas != null) manager.canvas.gameObject.SetActive(canvasWasActive);
        }

        foreach (var c in Camera.allCameras)
            if (!cameras.Contains(c)) c.gameObject.SetActive(false);
        foreach (var c in cameras)
            if (c != null) c.gameObject.SetActive(true);
        if (follow != null) follow.enabled = true;

        PlayerInputSource3D.MenuOpen = menuWasOpen;
        PlayerInputSource3D.ApplyCursor(cursorWas == CursorLockMode.Locked);
    }

    CutscenePlayer Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var e in library)
            if (e != null && e.id == id && e.cutscene != null) return e.cutscene;
        foreach (var p in FindObjectsByType<CutscenePlayer>(FindObjectsSortMode.None))
        {
            var g = p.GetComponent<CutsceneGraph>();
            if (g != null && (g.graphName == id || p.name == id)) return p;
        }
        return null;
    }
}

using GameUnity;
using UnityEngine;

/// <summary>
/// Quick test hook for FantacodeCutsceneBridge. Put it on any object in the scene next to the bridge.
/// It only asks the engine to play a cutscene (engine.PlayCutscene); the bridge does the actual playing,
/// so quests, the "seen" flag and input locking behave exactly as in the real game.
///
///   plays at game start  |  F9 plays it again  |  button in the top-right corner  |  right-click this component > Play Test Cutscene
///
/// The id is the name of the GameObject that holds your CutsceneGraph + CutscenePlayer (or an id from the bridge's library).
/// Remove this component when you are done testing.
/// </summary>
public sealed class FantacodeCutsceneTest : MonoBehaviour
{
    [Tooltip("The cutscene id: the name of the graph's GameObject, or an id from the bridge's library.")]
    [SerializeField] string cutsceneId = "TestCutscene";

    [Tooltip("Play it as soon as the game starts.")]
    [SerializeField] bool playOnStart = true;

    [Tooltip("Press this key to play it again (the old Input Manager is enabled in this project).")]
    [SerializeField] KeyCode key = KeyCode.F9;

    [Tooltip("Show a 'Play cutscene' button in the top-right corner.")]
    [SerializeField] bool showButton = true;

    bool started;

    void Start()
    {
        if (FindAnyObjectByType<FantacodeCutsceneBridge>() == null)
            Debug.LogError("FantacodeCutsceneTest: there is no FantacodeCutsceneBridge in the scene, so nothing will play the cutscene. "
                + "Add an empty object with the bridge.", this);
    }

    void Update()
    {
        var engine = EngineBootstrap.Engine;
        if (engine == null) return;

    if(!started) {
      started = true;
      if(playOnStart && !engine.HasSeenCutscene(cutsceneId)) Play();
    }

#if ENABLE_LEGACY_INPUT_MANAGER
    if (key != KeyCode.None && Input.GetKeyDown(key)) Play();
#endif
    }

    void OnGUI()
    {
        var engine = EngineBootstrap.Engine;
        if (!showButton || engine == null || engine.CutsceneBusy) return;
        if (GUI.Button(new Rect(Screen.width - 208, 8, 200, 26), "Play cutscene: " + cutsceneId)) Play();
    }

    [ContextMenu("Play Test Cutscene")]
    public void Play()
    {
        var engine = EngineBootstrap.Engine;
        if (engine == null || string.IsNullOrEmpty(cutsceneId)) return;
        engine.PlayCutscene(cutsceneId);
    }
}

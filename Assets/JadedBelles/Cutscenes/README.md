# Cutscene System

Two-character 2D dialogue cutscenes: portraits on each side, speaker highlighted.

    Core/     pure C#, no UnityEngine: script data, player, validation
    Runtime/  Unity: asset, view, audio, bootstrapper
    Editor/   cutscene editor window and one-click scene setup

## Setup (Unity 2022.3 or newer)

1. Drop the `CutsceneSystem` folder into `Assets/`.
2. Import TextMeshPro essentials: Window > TextMeshPro > Import TMP Essential Resources.
3. In your scene: GameObject > Cutscenes > Create Cutscene System.
4. Window > Cutscene Editor > New. Set both names and portraits, then add lines.
   Tick or untick "Flip X" until each character faces the middle.
5. Drag the asset into the bootstrapper's "Starting Cutscene" and press Play.

Click anywhere to finish the current line, click again for the next one.

## Triggering from game code

```csharp
using Cutscenes.Runtime;
using UnityEngine;

public class CutsceneTrigger : MonoBehaviour
{
    [SerializeField] private CutsceneBootstrapper cutscenes;
    [SerializeField] private CutsceneAsset intro;

    public void Begin()
    {
        if (cutscenes.Play(intro))
        {
            // disable player input here
        }
    }

    private void OnEnable() => cutscenes.CutsceneEnded += OnEnded;
    private void OnDisable() => cutscenes.CutsceneEnded -= OnEnded;

    private void OnEnded(Cutscenes.Core.CutsceneEndReason reason)
    {
        // re-enable player input here
    }
}
```

For keyboard or gamepad, call `Advance()` and `Skip()` from your input code.

## Audio

- Optional music per cutscene (loops) and optional voice clip per line.
- Toggle with the on-screen button, `ToggleAudio()`, or `AudioEnabled = false`.
  The choice is saved in PlayerPrefs.
- Off: everything stops immediately. On again mid-scene: music restarts, voice
  resumes from the next line.
- A missing clip is silence. No audio component at all uses `NullCutsceneAudio`.
  If an audio backend throws, you get a warning and the dialogue carries on.

## Behaviour notes

- An expression override stays on that character until they speak again.
- Speaker `None` is narration: both characters dim.
- Cutscenes ignore `Time.timeScale`, so they run while the game is paused.
- The typewriter counts rich-text tag characters, so a line with tags has a short
  dead pause at the end.
- The editor preview shows layout and highlighting; it does not play audio.
  Use "Play In Scene" in Play mode to hear it.
- Re-running the setup menu adds a second system; keep one per scene.

## Using it with the GameEngine

If you use the `2.5D-RPG-Engine`, do not call `Play` yourself. Add an `EngineCutsceneBridge` to the scene, list your
cutscenes in its Library (id -> asset), and untick **Play On Start** on the `CutsceneBootstrapper`. Then gameplay
asks for a cutscene by id (an interactable, a quest step, a conversation effect or `engine.PlayCutscene("id")`).
The engine freezes the player while it plays and gives control back when it ends, whether watched or skipped.
See section 6 of the engine's README.

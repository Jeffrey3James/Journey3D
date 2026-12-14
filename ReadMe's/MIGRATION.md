# JadedBelles restructure + 3D controller

## Apply it (Unity CLOSED, commit to git first)
1. Extract this zip into your project root so `Assets/JadedBelles/` appears.
2. DELETE these old folders and their .meta files from Assets/ (everything in them now lives under JadedBelles):
   - `2.5D-RPG-Engine (C#)`
   - `GameSystems`
   - `InventorySystem`
   - `SceneSystem`
   - `SceneLoading` (deleted for good, not moved)
   - `CutsceneSystem`
   Leave alone: `Cutscenes` (your DadIntro asset), `GameEngine/Generated`, `Scenes`, SPUM, TextMesh Pro, MedievalVillage25D_Starter.
3. Open Unity. Run Tools > Engine > Run self-tests; the new section is "player core 3D + controller toggle".

Every moved file kept its .meta, so scene/prefab references survive. Both old and new folders existing at once = duplicate GUID / assembly errors.

## Assembly map (old -> new)
Game.Model -> JadedBelles.Game.Model
Game.Core -> JadedBelles.Game.Core
Game.Combat / Vitals / Progression / Puzzles / Weapons / WeaponLink -> JadedBelles.Game.<same>
InventorySystem -> JadedBelles.Game.Inventory
Quests.Core -> JadedBelles.Game.Quests
Conversation.Core -> JadedBelles.Game.Conversation
Interaction.Core -> JadedBelles.Game.Interaction
GameEngine.Core -> JadedBelles.Game.Engine
GameEngine.Unity -> JadedBelles.Game.Unity
GameEngine.SceneBridge -> JadedBelles.Game.SceneBridge
GameEngine.Editor -> JadedBelles.Game.Editor
Player.Core -> JadedBelles.Controllers   (Core/, Controller2D/, Controller3D/ inside)
Gestures.Core -> JadedBelles.Input.Gestures
(new) JadedBelles.Input.2D   (PlayerInputSource moved here)
(new) JadedBelles.Input.3D   (PlayerInputSource3D)
SceneSystem / SceneSystem.Unity -> JadedBelles.Scenes.Flow / JadedBelles.Scenes.Flow.Unity
SceneLoading.* -> REMOVED (SceneSystem is the scene system; nothing referenced SceneLoading)
Cutscenes.Core/Runtime/Editor -> JadedBelles.Cutscenes.<same>

C# namespaces were NOT changed (asmdef names and namespaces are independent). 

## Using the 3D controller
1. EngineBootstrap > Controller Mode = ThirdPerson3D (or set `engine.ControllerMode` at runtime).
2. Player object: CharacterController + PlayerInputSource3D + PlayerController3D. Assign the model, optional Animator.
3. Camera: add ThirdPersonCamera (not parented to the player); assign it to PlayerController3D.cameraRig.
4. Optional: ControllerModeSelector lists what is on/off per mode and points EngineBootstrap.player at the right player.
5. Interactables and the player use the x/z ground plane in 3D mode automatically (GroundSpace).

Animator parameters PlayerController3D drives if present: Speed (float), Grounded (bool), Dead (bool), Jump/Attack/Roll/Hurt (triggers).

## Not 3D yet
EnemyController, PlayerCombat, WorldPickup, SpumVisual, CameraFollow2D are still 2D (Rigidbody2D / Vector2).

## AI brains (new: Assets/JadedBelles/AI + Game/Unity/BrainHost.cs)
Pure C# assembly `JadedBelles.AI` (no UnityEngine): AIBrain (base), EnemyBrain, AttackBrain, FollowBrain, FleeBrain, WanderBrain, PatrolBrain, BrainFactory, BrainSelfTest.
Unity component: `BrainHost`. Add it to any AI object, pick a Brain Type, tune the ranges.
- With an `EnemyController` on the same object, EnemyController keeps weapons/health/knockback and asks the brain what to do (it also calls Provoke() when hurt).
- Without one, BrainHost moves the object itself (Rigidbody2D, CharacterController, Rigidbody or plain transform) and raises `AttackRequested`.
- Plane = FollowEngine uses x/y in 2D mode and x/z in 3D mode, like the player controller.
- Your own brain: subclass AIBrain, override OnThink, assign `host.Brain = new MyBrain()`.
This zip also overwrites `Assets/Editor/RunEngineTests.cs` (one added line so the menu runs the brain tests). Its .meta is untouched.

## Brains on interactables
- Every InteractableAuthoring (Talk/Use/Pick/Pursue/Open...) now has `Auto Brain` (on by default). If the object has no BrainHost, a stationary one is added at registration: it stands still and never touches the object; the interaction works exactly as before.
- To give one a real brain (companion = Follow, guard = Patrol, villager = Wander), add a BrainHost to the same object and pick the type. Auto Brain then leaves it alone.
- BrainHost keeps the engine's interact point on the object every frame (`Sync Interactable`), using the id from the InteractableAuthoring on the same object. You no longer need InteractableMarker for walking NPCs and companions.
- Stationary Brain can optionally turn to look at you (`Look At Target`, 3D). Off by default so props are never rotated.
- BrainType.Stationary was appended to the enum (serialized numbers unchanged).

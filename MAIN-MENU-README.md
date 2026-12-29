# Main menu, Home button, settings, save slots, character builder

## Apply
    git apply main-menu.patch
Open Unity, let it compile, then run **JadedBelles > Menu > Set Up Main Menu** once. It creates
`Assets/Scenes/MainMenu.unity` (first in Build Settings) and
`Assets/JadedBelles/Menu/Resources/CharacterCatalog.asset`. Open MainMenu and press Play.
Commit those and the new .meta files.

## What you get
- **Main menu:** Continue, New Game, Load Game, Settings, Quit.
- **Home button** (top of screen) in the game. Also Esc, or Start + Select on a controller.
  The mouse is captured during play, so press Esc to reach it. The pause menu has Resume, Save, Load, Settings, Main Menu.
- **3 save slots** (`slot1.json` to `slot3.json`), with overwrite and delete confirmation. A new game writes its slot
  once any opening conversation or cutscene ends. After that, saving is manual.
- **Settings**
  - Sound: master, music, effects, voice.
  - Accessibility: color blind mode (protanopia, deuteranopia, tritanopia) with strength, brightness, menu text size,
    high contrast menus, camera sensitivity, invert up/down, sprint toggle.
  - Display: fullscreen, V-Sync, quality.
- **Character builder:** name, male or female, clothes, clothes color, hair or hat, height, voice.
  Switching male/female swaps the clothes, hair and voice lists.

## You need to add
- **Voice clips.** There are three voice slots per sex with pitch set and no audio. Drop clips into
  `CharacterCatalog > Voices`. They play in the builder and on jump and attack. Dialogue lines do not change with the voice.
- **Menu music** (optional): `CharacterCatalog > Menu Music`.

## Story: the player is no longer always male
You described the player as male, and these lines assume it. They need a female variant or neutral wording:
- `Game/Conversation/JourneyToTheEndConversations.cs` line 50: "Careful, son."
- Same file, line 78: "Alright Son, ..."

That search only covered "son", "my boy" and "young man" in code. Check your cutscene assets for "he" and "him".

## Limits
- **Color blind filter and brightness** affect the 3D picture, not screen-space overlay UI (menus and some HUD).
- **Text size and high contrast** affect the new menus only, not the existing HUD.
- **Saved too:** bought skill tree nodes and the ability hotbar. Skill points spent before this was added are not in old saves.
- **Not saved:** cooked food (it was not saved before either).
- **Sound channels:** looping sources count as Music, others as Effects. To change one, add `AudioChannel` to it.
- **Cutscenes** that use their own actors will not show the character you built.
- `Loose/SaveSystem/SaveLoadSystem.cs` is not used by these menus. It had saving commented out. It still compiles.

## Check in Play mode
This compiled against stand-in Unity types, not Unity itself, and the screens have not been seen running.
The character builder rules, slot read/write/delete and color blind math passed tests outside Unity.
1. The builder preview stands, idles and faces the camera. Q and E turn it.
2. In game, the outfit follows idle, run and attack. Your Player skeleton is the Witch's, so male outfits may look narrow.
3. Hair and hats sit on the head. If not, set Position and Rotation in the catalog.
4. Save, quit to the menu, load: same zone, position, quest step and character.
5. Pause during a conversation: make sure the dialogue box does not sit over the menu.

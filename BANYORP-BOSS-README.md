# Banyorp boss fight

## PR description
- Boss health bar (UI Toolkit) at the top of the screen, one section per phase. Banyorp 2, others 3.
- Banyorp: 600 HP, two phases, transforms at 50%.
  - Phase 1: wall fire (2 of 5 lanes), ember brand (circle under you).
  - Phase 2: floor vents erupt (4 of 9, plus one under you), cinder ring (safe close or far).
- Fire can be dodge-rolled. Every attack blinks for 1.3 s first.
- Story XP floors, and a "+XP" toast on kills.
- EngineBootstrap: a second engine loaded by a zone (Chapter3) no longer replaces the running one.

## Rule: every boss room has a feast or pantry outside it
It restores full health. A BossDef cannot be created without one (Game/Combat/BossBook.cs).
Dying in a boss fight wakes you beside it.

## TODO
- Banyorp intro and transformation cutscenes (BossEncounter.Engaged / Transforming). banyorp_1 no longer plays.
- Real VFX (All In 1 VFX Toolkit) and a transformed model; primitives for now.
- Legendary actions for Mary, Antzy and the Alpha.

## Check in Unity (not yet compiled or played)
- Banyorp: room fits (wall mouths, vents, pantry placement; tune on a BossEncounter component).
- Lose once, win once, and check the XP toast after the wolves.

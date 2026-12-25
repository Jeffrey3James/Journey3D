# Main questline patch (base: feat/Life-Animator)

Apply: `git checkout -b fix/main-questline origin/feat/Life-Animator && git am main-questline.patch`

## PR description
**Join story tabs 1-8 into one campaign**

- Tabs 3-8 are now attached after Reign of Glory and their conversations are registered.
- Tab 1: added the family opening, the gate and eight fighters, and the Weather tower unlocks last.
- Tab 3: added Joshua the Jailer. Jedburg's board and Bobbi's cell talk now complete their steps.
- Tab 4: the six fire puzzles are replaced by the doc's rescue, investigation, Maddrick Manor and Valeria.
- Tab 5: added the second books, the rigged election and the inventory containment.
- Tab 7: new. Tab 8: full mission; Jedburg wakes you instead of "Junberg".
- Fixed the dialogue validator rejecting looping hubs (`bobbi_square` threw on load).
- Removed the six old fire-puzzle NPCs (Dilys, Anselm, Hollis, Perrin, Tamsin, Maud).

## Tests (compiled with .NET 8, not run in Unity)
- Pass: MainStorySelfTest (new), WinthorpeSelfTest, LaterStorySelfTest.
- EngineSelfTest still fails as it did before this patch: a NullReferenceException in InterruptTest,
  and, with that call skipped, two step-id declaration checks.

## Still needed
- Unity setup: NPCs, triggers, enemies and puzzles for the new ids. Without them the campaign stops at the first new step.
- Boss phases (combat code).
- Tab 3 ending (Jedburg takes Bobbi's picture down), tab 5 shelter tasks, tab 6 tattooed prisoners.
- Placeholders: eight fighter names, the Royal Guard watcher, enemy counts, draft dialogue.
- Docs/Winthorpe-Valley.md still describes the old fire mission.

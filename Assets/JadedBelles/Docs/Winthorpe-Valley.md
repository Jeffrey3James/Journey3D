# Winthorpe Valley (after Bouncing Bobbi)

Two missions, built in the same style as Skojoldborg and Bouncing Bobbi. Everything is pure C# (`Game.Model`, `Game.Quests`, `Game.Conversation`, `Game.Engine`); nothing here touches Unity.

| File | What it holds |
|---|---|
| `Model/WinthorpeModel.cs` | Every id: items, flags, quest steps, NPCs, places, enemy key, puzzle keys, story events |
| `Quests/WinthorpeQuest.cs` | `Campaign()` = `EmbersOnTheRoad()` then `WinthorpeValleyMission()` |
| `Conversation/WinthorpeConversations.cs` | All 30 conversations and every line of dialogue |
| `Engine/WinthorpeContent.cs` | Registers the conversations and the interruptions that start them |
| `Engine/WinthorpeSelfTest.cs` | Plays the whole beat through the real engine. Menu: Tools > Game Engine > Run Winthorpe self-test |

## Hooking it up

1. Where the campaign engine is built, call `WinthorpeContent.AddContent(e);`
2. Attach `WinthorpeQuest.Campaign()` right after `BouncingBobbiQuest.Mission()` under your chapter group. (Neither is attached yet in the repo; the Skojoldborg content notes say the same.)
3. Run the self-test. It must end in ALL PASSED.

## Mission 1: Embers on the Road

Bobbi spots smoke while you escape Hrafsnby. Six puzzles, then she opens up, then Jedburg sends everyone home.

| Step id | Kind | What completes it |
|---|---|---|
| `embers_follow_smoke` | `Reach` | `burning_town` (emitter at the edge of the burning town). Interruption `bobbi_smoke_sighted` when it becomes Active |
| `embers_fight_fire` | Group, parallel, all | The three groups below. Interruption `garrick_intro` when it becomes Active |
| `embers_save_people` | Group | `embers_save_tenement`, `embers_save_almshouse` |
| `embers_save_animals` | Group | `embers_save_stable`, `embers_save_flock` |
| `embers_save_property` | Group | `embers_save_granary`, `embers_save_mill` |
| `embers_town_thanks` | `Talk` | Garrick, after the fire is out |
| `embers_bobbi_opens_up` | `Talk` | Bobbi, "I haven't been home since I left to join the resistance". Interruption `jedburg_leave_offer` when it completes |
| `embers_leave_offer` | Leaf | Event `Leave`/`winthorpe`, raised when the Jedburg conversation ends. Sets `winthorpe_bound` |

### The six puzzles

Each puzzle's Unity adapter raises `Puzzle`/`<key>` when solved (the same event the library and tower puzzles use). The puzzle itself is yours to design with `Game.Puzzles`; the quest only needs the key.

| Group | Puzzle step | Event key | NPC (id / conversation) | Suggested puzzle |
|---|---|---|---|---|
| People | `embers_save_tenement` | `fire_tenement` | `dilys` / `dilys_1` | Floor-by-floor route: find the unburned path to the third-floor back room |
| People | `embers_save_almshouse` | `fire_almshouse` | `anselm` / `anselm_1` | Sequencing: get walkers out first, then carry the bedridden |
| Animals | `embers_save_stable` | `fire_stable` | `hollis` / `hollis_1` | Sliding doors/latches (a `SlidingPuzzle`): free the grey mare first |
| Animals | `embers_save_flock` | `fire_flock` | `perrin` / `perrin_1` | Herding: steer the lead ewe past the flames |
| Property | `embers_save_granary` | `fire_firebreak` | `tamsin` / `tamsin_1` | Firebreak: pick what to tear down so the fire can't jump the gap |
| Property | `embers_save_mill` | `fire_bucket_line` | `maud` / `maud_1` | Rebuild the bucket line / sluice (pipe-style reconnect) |

Each of those NPCs pleads before their puzzle and says thanks after (their conversation branches on `Condition.QuestDone(<their step>)`).

## Mission 2: Winthorpe Valley

Discover what Burgomaster Lucille has done, and overthrow her.

| Part | Step id | Kind | What completes it |
|---|---|---|---|
| Travel | `wv_travel` | `Reach` | `winthorpe_valley_gate`. Lore interruption `bobbi_winthorpe_lore` on Active, `bobbi_arrives_home` on Completed |
| 1.1 | `wv_notice_market` / `wv_notice_school` / `wv_notice_watch_post` | `Reach` x3 (any order) | `winthorpe_market_row`, `winthorpe_schoolhouse`, `winthorpe_watch_post`. Each plays a short notice; the third sets off the mugging |
| 1.1 | `wv_catch_thief` | `Defeat` | 1 defeat, key `winthorpe_thief`. Interruption `winthorpe_mugging` starts it; `fenn_caught` plays when it completes (a takedown or a catch both count) |
| 1.1 | `wv_recover_bag` | `Collect` | `sylvesters_bag`. `fenn_caught` gives the bag and raises the Collect event |
| 1.2 | `wv_ask_neighbor` | `Talk` | Ines (`ines_1`). Points to the shelter |
| 1.3 | `wv_reach_shelter` | `Reach` | `winthorpe_shelter` |
| 1.3 | `wv_talk_sylvester` / `_marta` / `_tobias` / `_wren` / `_grace` | `Talk` x5 (any order) | Each NPC's conversation raises Talk on the line where they hand over their information |
| 2.1 | `wv_meet_bobbi` | `Talk` | Bobbi at the Founder's Fountain (`bobbi_square`): four topics, any order |
| 2.1 | `wv_reach_quarters` | `Reach` | `winthorpe_quarters` |
| 2.1 | `wv_confront_lucille` | `Talk` | `lucille_1`: lay the evidence in front of her |
| 2.2 | `wv_banish_lucille` | Leaf | Event `Verdict`/`lucille_banished`, raised when `bobbi_banishes_lucille` ends. Sets `lucille_banished` |
| 2.2 | `wv_proclaim_grace` | Leaf | Event `Verdict`/`grace_proclaimed`, raised when `grace_proclaimed` ends. Sets `grace_burgomaster` |

The interruption chain is: confront completes, then the banishment plays, then the proclamation plays.

## Quest item ids

All four are `ItemKind.Quest`, stack of 1, listed in `[InteractableIds]` so a scene pickup could use them too.

| Item | Id | Where it comes from | Where it goes |
|---|---|---|---|
| Sylvester's Bag | `sylvesters_bag` | Fenn drops it when caught | Taken by Sylvester |
| Treasury Ledger Pages | `treasury_pages` | Sylvester | Shown to Lucille; handed to Grace at the end |
| Emergency Levy Decree | `levy_decree` | Wren | Shown to Lucille; handed to Grace |
| Tonic Purchase Invoice | `tonic_invoice` | Marta | Shown to Lucille; handed to Grace |

A second visit to any shelter NPC hands out nothing (guarded by `shelter_*_helped` flags). If a paper is missing when Lucille is confronted, that paper is skipped, so the talk can never get stuck.

## Flags

| Flag | Set by |
|---|---|
| `winthorpe_bound` | `embers_leave_offer` |
| `lucille_banished`, `grace_burgomaster` | The two part 2.2 steps. Later content can branch on these |
| `shelter_sylvester_helped`, `shelter_marta_helped`, `shelter_tobias_helped`, `shelter_wren_helped`, `shelter_grace_helped` | Each shelter conversation, so rewards are given once |
| `explained_shelter`, `explained_watch`, `explained_alchemists`, `explained_election` | The four topics in `bobbi_square` |
| `presented_pages`, `presented_decree`, `presented_invoice` | The three papers shown to Lucille |

## Scene setup in Unity

NPCs: put the id in the Inspector's interactable id, and the conversation id in `TalkAuthoring.conversation`.

| NPC | Interactable id | Conversation |
|---|---|---|
| Garrick (reeve) | `garrick` | `garrick_1` |
| Dilys, Anselm, Hollis, Perrin, Tamsin, Maud | `dilys`, `anselm`, `hollis`, `perrin`, `tamsin`, `maud` | `dilys_1`, `anselm_1`, `hollis_1`, `perrin_1`, `tamsin_1`, `maud_1` |
| Bobbi (burning town) | `bobbi` | `bobbi_not_home` |
| Ines | `ines` | `ines_1` |
| Sylvester, Marta, Tobias, Wren, Grace | `sylvester`, `marta`, `tobias`, `wren`, `grace` | `sylvester_1`, `marta_1`, `tobias_1`, `wren_1`, `grace_1` |
| Bobbi (Founder's Fountain) | `bobbi` | `bobbi_square` |
| Lucille | `lucille` | `lucille_1` |

Bobbi appears twice with two different conversations. Use one object per scene (burning town, then the Valley's square), or swap her `TalkAuthoring.conversation` when the scene loads.

Interruptions need these in the scene, but only as speakers (the player turns to face them if close): `bobbi`, `jedburg`, `garrick`, `sylvester`, `fenn`, `tobias`, `grace`. If one is absent the line is shown as a voice.

Reach emitters (a `QuestEventEmitter` raising `Reach`/`<id>`): `burning_town`, `winthorpe_valley_gate`, `winthorpe_market_row`, `winthorpe_schoolhouse`, `winthorpe_watch_post`, `winthorpe_shelter`, `winthorpe_quarters`.

Enemy: the thief needs Quest Key `winthorpe_thief`. For a chase that ends in a catch rather than a fight, trigger the defeat on a successful tackle.

## Open questions for design

- The brief calls the town "outreach"; it is unnamed in dialogue (Garrick is just "the reeve"). Name it in `WinthorpeConversations` if you want one.
- The brief says "his own business" for the Burgomaster but names her Lucille, so she is written as a woman.
- "Sylvester" is the old man. Fenn (thief), Ines, Marta, Tobias, Wren, and every burning-town NPC are invented to fill the five-person shelter and the six puzzles. Rename freely: the ids in `WinthorpeModel` are what the scene matches.
- The jail, tonic, and "Autumn Radiance" details are flavor I added; none are load-bearing.
- No rewards (XP, gold) are granted yet. Add `.Grants(...)` to the steps once the numbers exist.
- No cutscenes are used; the confrontation and the proclamation are conversations. Swap in `Q.Cutscene` steps if you want them filmed.

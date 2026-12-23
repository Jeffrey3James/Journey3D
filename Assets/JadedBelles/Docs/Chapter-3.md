# Chapter 3: Banyorp's Castle

The player travels to the castle, fights through Banyorp's elites, then Penelope (mini boss, speaks in a whisper), then Banyorp. After Banyorp falls he chooses: take the money and go home to his dad, or find out why he was jumped.

## Steps (all in `JourneyToTheEndQuest.Chapter3()`)

| Step id | Kind | What completes it |
|---|---|---|
| `travel_to_castle` | `Q.Reach` | `Reach` event, key `banyorp_castle` (an emitter at the castle entrance) |
| `defeat_elites` | `Q.Defeat` | 3 defeats with key `banyorp_elite` |
| `defeat_penelope` | `Q.Defeat` | 1 defeat, key `penelope`. Conversation `penelope_1` interrupts when this step becomes Active |
| `defeat_banyorp` | `Q.Defeat` | 1 defeat, key `banyorp`. Conversation `banyorp_1` interrupts when it becomes Active, `banyorp_aftermath` when it completes |
| `banyorp_fate` | Group, at least 1 | Either `take_the_money` (event `Ending`/`take_money`, sets `took_the_money`) or `seek_the_truth` (event `Ending`/`seek_truth`, sets `seeking_truth`). The other locks out |

The choice is the two options in `banyorp_aftermath`. Later chapters branch on the flags `took_the_money` / `seeking_truth`.

## Setup in Unity

1. The way from the open world into the `BanyorpCastle` scene (a `SceneTransitionTrigger` or similar), and a `QuestEventEmitter` at the castle entrance: `Reach`, key `banyorp_castle`.
2. Enemies with Quest Keys `banyorp_elite` (at least 3), `penelope`, `banyorp`.
3. Penelope and Banyorp as interactables with ids `penelope` and `banyorp`, so the interruptions can turn to face them.
4. Penelope's voice direction: whisper (she has a lung condition; the reason is later lore, nothing in the text says it).

## Not built here

- Elite / mini boss / boss tiers as enemy behaviour. The quest only needs the Defeat keys, so this works with whatever the enemies are.
- What happens after the choice (the next chapter, or heading home).


## Layout change (Dec 2026)
Chapter 3 is three parts: travel + Elites, dungeon + Penelope, throne hall + Banyorp. The town in BanyorpCastle.unity has a trigger for each part: the outer gate, the chapel and the keep.

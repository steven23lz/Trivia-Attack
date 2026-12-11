# Trivia Attack: Test Log

How the game was tested, what was found and what was fixed. Unity 6000.5.9f1, tested in the Unity Editor on Windows.

## 1. Automated tests (EditMode, Unity Test Framework)

72 tests in `Assets/TriviaAttack/Scripts/Editor/Tests`. Run them from **Window > General > Test Runner > EditMode > Run All**.
All 72 passed in under a second on 2026-12-11. A rerun after that day's last changes (World 1's backdrop, the map's
start stage, one icon's position) could not finish (an Editor dialog blocked it); those changes were checked in Play Mode instead.

| Test file | What it proves | Tests |
|---|---|---|
| `DamageFormulaTests` | Base damage by difficulty, the three speed-bonus tiers, combo growth and its ×2.0 cap, enemy combo damage, Survival's levelled health and damage | 19 |
| `AdaptiveDifficultyTests` | Starts at the easiest allowed level, moves up after two right answers and down after a miss, never leaves the allowed range | 5 |
| `MathQuestionGeneratorTests` | 1,500 generated questions per run: four different positive whole-number choices; each marked answer re-solved from the question text; the explanation reaches the answer; no awkward wordings | 7 |
| `QuestionBankTests` | Never-asked questions come first, then the oldest asked; the asked list updates; a requested difficulty is dealt, repeated when it runs out, with a fallback when the pool has none; shuffled choices keep the right answer marked | 5 |
| `SaveTests` | Best stars and scores (higher is better, and lower is better for Boss Rush times); a safe save keeps the previous file as a backup; a damaged save (cut off or garbage) is recovered from the backup; a write that fails reports it instead of crashing | 9 |
| `GameRulesTests` | The accuracy star (80% exactly earns it, 79.5% doesn't, no answers doesn't), subject titles, the m:ss clock, each enemy gimmick's warning (none for the bat when there is no timer) | 8 |
| `QuestionDataTests` | All 1,449 questions in the six JSON files: valid JSON, unique ids, known difficulty, 4 different choices, answer index in range, an explanation; the right answer never stands out as the longest choice; at least 40 questions per difficulty per subject | 19 |

**Bugs and false alarms the tests turned up:** the data test first flagged `english-153` as having duplicate choices. It
asks which book title is capitalised correctly, so its choices rightly differ only in capital letters. The test
was wrong (it ignored case) and was corrected.

## 2. Playtests (Editor, driven step by step and checked with screenshots)

| Area | What was done | Result |
|---|---|---|
| Scene changes | Intro to Menu, Menu to Map, Map to Battle, Next Stage, Graduate!, Quit from pause, Boss Rush quit | Every change fades (0.36 s out, load, 0.33 s in, recorded frame by frame); double presses ignored; always arrives unpaused |
| Adventure | Stages 1-1 to 1-4 and the World 1 boss | Win with 3 stars, loss, retry; counter "Enemy 2/3" and "Boss 3/3" update as enemies enter |
| Power-ups | Shield, Counter Mirror, Mega Pencil, Starfall, Extra Life, drops into slots | Shield blocked the hit (HP unchanged); Mirror sent 8 damage back; Mega Pencil one-hit KO; Starfall halved the boss (150 to 75); Extra Life revived at 50 HP |
| Graduation | World 1 and World 2 ceremonies, On to World / Map buttons | Plays fully; each world's own gown (see bug 1 below) |
| Practice | History practice | No timer, no damage, Next button, Quit shows the summary |
| Time Attack | Math, run to the end of the clock | Score counted, "New high score!" |
| Survival | Wave status line, play until Quill falls | "Wave 1 · 2 defeated", "New record!" |
| Boss Rush | Start, counter "Boss 1/6", quit | Works; quit returns to the menu |
| How to Play | All five lessons from the menu's "?" | 12 lines in order, game frozen during each, finished by itself |
| Pause | Pause during a question | Question and power-ups hidden; last answer and explanation shown |
| Enemy gimmicks (2026-12-11) | Pop-Quiz Ghost (2-2), Inkling (5-1), Grimoire Bat (3-1), Red Slime (1-3), answers clicked through the game's buttons | Ghost sheet covers one answer and leaves at half time (answer back, timer at half); ink blot covers the question then shrinks away; bat questions last 10 s with the winged clock shown; Red Slime regrew 40 to 50 HP after a miss, with bubbles and a green "+10" |
| Review fixes (2026-12-11) | Mega Potion with max HP raised to 120; Practice Quit while the enemy lunged (time slowed to 8%); Esc on the result panel (a real key press); Time Attack Quit; map after Reset Progress with a World 3 stage remembered | Mega Potion heals to 120 (was capped at 100); enemy back home and the summary shown; Esc took the Menu button; asked questions saved (21 to 23); map opens on World 1 (see bug 7) |
| World 1 backdrop (2026-12-11) | Stage 1-2 battle and the World 1 map | Fighters stand on the grass line; HUD and power-up labels read; map buttons read over the meadow |
| Console | After every session | 0 errors; the only warnings are the deliberate ones from the save-recovery tests |

## 3. Bugs found and fixed during testing (2026-12-10)

1. **Wrong graduation gown.** Worlds 1, 2, 4 and 5 could show World 3's dark gown. The ceremony picked the world's
   gown, then Quill's own start-up code replaced it, depending on which ran first. Fixed in `SpriteAnimator.Start`
   (the default clip plays only if nothing has played yet). Retested: World 1 white gown and World 2 maroon gown, twice each.
2. **Tutorial mentioned a Heal Potion the player didn't have** when replayed with other power-ups. Fixed: the line
   appears only when a Heal Potion is held.
3. **A doubled Quit press during a fade** could unpause the old scene for a moment. Fixed: Quit is ignored while leaving.
4. **Guessable answers.** In 88 questions the right answer was clearly the longest choice, so players could guess
   it. Each was rebalanced by hand (facts kept, wrong choices made as specific as the right one), one ambiguous hint
   (history-188) was reworded, and every choice over 34 characters was measured against its button: all fit at 6 px
   or larger. A test now stops the problem coming back.
5. **Earlier the same day:** the save could be lost if the game closed mid-write (now written safely with a backup);
   quitting a losing battle returned spent power-ups; seven hints gave the answer away; four over-long answers.
6. **UI found in playtesting:** see-through result panel, unreadable power-up messages over the sky, the first
   power-up slot showing through the pause screen, the timer keeping its last value during an enemy's entrance,
   no on-screen enemy count, no sign of the 1-4 answer keys. All fixed and checked in Play Mode.

7. **(2026-12-11) Map opened on a locked world.** Found while testing the review fix: after Reset Progress, a
   remembered World 3 stage still chose the map's world, so a new game opened on World 3 with every stage padlocked
   (Play did nothing, so no locked stage could be entered). Fixed in `WorldMap.Start`; retested: opens on World 1.
8. **(2026-12-11) Clock icon touching the speed label.** The Grimoire Bat's clock was moved 1 px at a time until it
   cleared both the timer bar and the "x1.5" label.

## 4. Not yet tested

- A player build (Windows or Android) of the current version.
- Worlds 3 to 5 and their bosses in full, and Boss Rush to the end.
- The exact explanation read time (it is longer for longer explanations, but was only measured roughly).
- The confetti itself on a new Time Attack record (the record path ran; the effect was too brief to capture).
- The Phoenix Feather reviving to a raised max HP (same code path as the Mega Potion, which was tested).
- Pausing at the exact moment a battle ends or a lesson starts (fixed in code, too narrow to hit by hand).
- The "Couldn't save the game" pop-up (needs a full or read-only disk) and saving when Android sends the app to the
  background (needs a phone build).
- Gimmicks in Survival (levelled regrowth) and the Petal Ghost, Final Exam Phantom, Shadow Grimoire and Ink Slime,
  which share the tested code with the four enemies above.

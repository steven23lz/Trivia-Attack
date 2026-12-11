# Trivia Attack: Code Walkthrough for the Defense

For every team member. The panel can ask anyone to explain any part (criteria 7 and 8), so each person should be
able to walk through sections 1 to 5 with the code open. File names are under `Assets/TriviaAttack/Scripts/`.

---

## 1. The big picture

- **One Battle scene plays every mode.** `BattleSetup` (a small static class) tells the Battle scene what to play:
  the mode (Adventure, Practice, Time Attack, Survival, Boss Rush), the stage, and the subjects. The menu or map sets
  it, then loads the Battle scene.
- **Data lives in assets, not in code.** Enemies (`EnemyData`), stages (`StageData`), worlds and the campaign
  (`CampaignData`) and power-ups (`PowerUpData`) are ScriptableObjects: data files you edit in the Inspector.
  Questions are JSON files in `Assets/StreamingAssets/Questions/`, one per subject, 1,449 in total.
- **Scenes are built by code.** Each scene has a builder in `Scripts/Editor/` (for example `BattleSceneBuilder`),
  run from the menu *Tools > TriviaAttack > Build ... Scene*. To change the battle screen, you change the builder and
  rebuild, so the layout is reproducible and reviewable instead of hidden in hand-placed objects.

**Why it matters:** adding an enemy or a stage is a data change, not new code. That is how five worlds were built.

## 2. How a battle turn flows (`BattleManager.cs`)

`BattleManager` is a **state machine** run by coroutines (Unity's way to write code that waits across frames).
The states are `Intro`, `Question`, `Resolve`, `EnemyTurn`, `Victory` and `Defeat` (the `BattleState` enum).

1. **`Start()`** reads `BattleSetup`, loads the save, applies the equipped badges' perks, puts the saved power-ups in
   their slots, starts the music and loads the questions (`QuestionBank.Load`). Then, for each enemy of the wave:
2. **`SendIn(enemy)`** (state `Intro`): sets the enemy up from its `EnemyData`, updates the "Enemy 2/3" counter,
   shows "A wild Typo Slime appears!" and walks it in from the right.
3. **`Fight()`** (state `Question`) loops until the enemy or Quill falls:
   - picks the difficulty (`AdaptiveDifficulty`), takes a question (`QuestionBank.Next`) and shows it (`QuestionUI`);
   - waits until the player answers, the timer runs out, or a power-up like Skip or Starfall ends the question;
   - right answer: **`PlayerHits()`** works out the damage (section 3) and Quill attacks;
   - wrong answer or timeout: **`EnemyHits()`** (state `EnemyTurn`): the enemy attacks, unless a Shield or Counter
     Mirror blocks it; if Quill falls, Extra Life or Phoenix Feather revive him;
   - then **`ReadPause()`** keeps the explanation on screen long enough to read (longer for longer explanations).
4. When the enemy falls: coins and a possible power-up drop (`DropLoot`), then the next enemy.
5. **`Finish()`** (state `Victory` or `Defeat`): stars, coins and records are saved and the result panel appears.

**Input:** the four answer buttons, or the keys 1-4 (`QuestionUI.Update`). **Pause:** `PauseMenu` sets
`Time.timeScale = 0`, which freezes everything that uses game time, and shows the last answer's explanation.

## 3. The damage formula (`DamageFormula.cs`)

```
damage = base × speed × combo × power-up        (rounded to a whole number)
```

| Part | Rule |
|---|---|
| base | easy 10, medium 15, hard 25 |
| speed | ×1.5 if answered in the first third of the timer, ×1.2 in the second third, ×1.0 after |
| combo | 1 + 0.1 × right answers in a row, capped at ×2.0; a miss resets it |
| power-up | ×2 Double Damage, ×3 Mega Pencil on a boss (a normal enemy is knocked out at once) |

Example: a hard question answered fast on a 10-answer streak: 25 × 1.5 × 2.0 = **75**.
Enemies have their own combo: their damage × (1 + 0.1 × hits in a row), also capped at ×2.0.
These rules are checked by `Editor/Tests/DamageFormulaTests.cs`.

## 4. How questions are chosen

- **`QuestionBank`** deals **never-asked questions first**, in random order, then the ones **asked longest ago**.
  The ids of asked questions are kept in the save file, so this works across play sessions. Every question comes
  out with its four choices **shuffled**, so the right answer is never in a fixed place.
- **`MathQuestionGenerator`**: half of the math questions are made on the spot with fresh random numbers (addition,
  percentages, simple equations...), with a worked explanation. Players cannot memorise them.
- **`AdaptiveDifficulty`**: starts easy, goes up a level after about two right answers (+0.35 each) and down after a
  miss (-0.5), always within what the stage allows.

**Why:** the game is educational; players should learn the answers, not memorise the button position.

## 5. Saving (`SaveSystem.cs`)

- Everything the game remembers (coins, stars per stage, power-up slots, asked questions, badges, stats) is one
  `SaveData` object, written as JSON to `save.json` in the player's app-data folder.
- **Safe writing:** the save is first written to `save.json.tmp`, then swapped in, and the old one is kept as
  `save.json.bak`. If the game is closed mid-write, the next start loads the backup instead of losing progress.
  Tested in `Editor/Tests/SaveTests.cs` with deliberately damaged files.

## 6. Other parts worth knowing

| Part | File(s) | One-line explanation |
|---|---|---|
| Sprite animation | `SpriteAnimator.cs` | Plays frames from a sprite strip in code (fps, loop, an "event frame" when the hit lands), instead of Unity's Animator |
| Fighters | `Combatant.cs` | Health, attack dash, hurt, death, shield; fires the `Struck` event when hit |
| Game feel | `BattleFeel.cs`, `Ease.cs` | Listens to `Struck`: hit burst, floating damage number, shake, hit-stop, confetti |
| Power-ups | `PowerUpManager.cs`, `PowerUpData.cs` | 18 power-ups in 8 rarity tiers; drops roll a tier by weight |
| Badges | `Badges.cs`, `HonoursHall.cs` | 22 Honours with requirements and perks (Cum Laude, Summa Cum Laude...) |
| Tutorial | `Tutorial.cs` | Ma'am Tala's lessons, triggered at each "first time" moment in the battle |
| Scene changes | `SceneFader.cs` | Fades every scene change and blocks double clicks |
| Audio | `AudioManager.cs` | Chiptune music and effects synthesised by a Python script in the project (`Docs/make_audio.py`), no outside audio files |

## 7. Technical decisions to be ready to defend

- **ScriptableObjects + JSON** instead of hard-coding: content can grow without touching code.
- **Coroutines for the turn flow**: a turn is a sequence over time (show, wait, attack, wait), which reads top to
  bottom in a coroutine.
- **Events** (`Struck`, `HealthChanged`): the health bar and effects react to a hit without the fighter knowing they
  exist (loose coupling).
- **Unity Test Framework**: 63 automated tests for the rules, the save and the question data.
- **Domain reload is off** in the Editor for faster testing, so every static value is reset by hand at start-up
  (`[RuntimeInitializeOnLoadMethod]`). A good example of understanding Unity's internals.

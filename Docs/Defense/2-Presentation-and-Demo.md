# Trivia Attack: Presentation Outline and Live Demo Script

For the team, for criterion 6 (presentation and live demonstration) and criterion 8 (every member takes part).
About 15 minutes before questions. Times are a guide; rehearse once with a timer.

---

## Before the defense (the day before)

1. **Load the demo save** so the demo never depends on luck or on a fresh game:
   - Close the game / stop Play Mode.
   - Copy `Docs/Defense/demo_save.json` to
     `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Trivia Attack\save.json` (keep a copy of the old one first).
   - It has World 1 cleared with 3 stars (so the World 1 graduation can be replayed from the map), World 2 stages 1-3
     cleared, 350 coins, and a Heal Potion, Shield and Mega Pencil in the slots.
2. **Open the project in Unity**, open the Intro scene, press Play once to check that everything loads (or use a
   Windows build, made with *Tools > TriviaAttack > Build > Windows*, and test it on the presentation laptop).
3. **Open the Test Runner** (*Window > General > Test Runner*, EditMode tab) so it is ready for step 8.
4. **Have `BattleManager.cs` and `DamageFormula.cs` open** in the code editor for questions.
5. Turn the volume up: sound is part of the game feel.

## Who presents what (suggested; adjust to what each member actually did)

| Part | Presenter | Matches their credited role |
|---|---|---|
| Introduction, concept, what is original | Kaye Velez | Creative Direction & Presentation |
| Live demo: battle, power-ups, modes | Steven Sendrijas | Founder, Game Director & Lead Developer |
| The questions: subjects, research, fact-checking, how they are dealt | Adryl Diaz | Question Research & Fact-Checking |
| Testing: test log, automated tests, bugs found and fixed | Jedidiah Flores | Playtesting & Quality Assurance |

Every member should still be able to answer questions on any part (see `1-Code-Walkthrough.md`).

## Outline

### 1. Introduction (2 min)
- Title screen and studio intro (Unggois Corporation).
- One sentence: *a 2D trivia battle game where answering school questions correctly is how you fight*.
- Who it is for: Filipino students; six subjects (Math, Science, English, History, Geography, Arts), 1,449 questions.

### 2. What is original (1 min): lead with this
- A **Philippine school setting**: worlds are school levels, from Meadow School to the Inkwell Library.
- **Graduations after each world** following K-12 (Elementary, Junior High Moving-Up, Senior High, College,
  Doctorate), with **DepEd-style honours** (With Honors, With High Honors, With Highest Honors).
- **Honours badges with perks**, from subject awards to Summa Cum Laude.
- **Ma'am Tala**, the owl teacher who teaches the game.
- **Filipino-focused content**: 138 Philippine History questions, 73 Philippine Arts and 70 Philippine Geography.
- Be honest that the battle idea is in the spirit of Bookworm Adventures; the setting, content and systems are ours.

### 3. Live demo (8 min): follow the script below

### 4. How it was built and tested (3 min)
- Unity 6, C#, data-driven design (ScriptableObjects and JSON), scenes built by editor scripts.
- 63 automated tests, the test log, the bugs found and fixed (`Docs/TestLog.md`).

### 5. Closing (30 s)
- What we would add next: more enemy types with special tricks, a Play Store release.

## Live demo script

| # | Do this | Say / point out |
|---|---|---|
| 1 | Main menu | The five modes; Boss Rush unlocks after the final graduation. Open the Honours Hall briefly. |
| 2 | Press "?" (How to Play), tap through two or three lessons, then **Skip** | The tutorial teaches by pointing at each part of the screen; it freezes the battle while it talks. |
| 3 | Adventure > World 2 > **Stage 2-4** > Play | The world map, stars per stage, the enemy list. Note the fade between scenes. |
| 4 | Answer one question **quickly and correctly** (keys 1-4 or click) | Speed bonus ×1.5 shown by the timer; damage number; the "Enemy 1/4" counter. |
| 5 | Answer the next ones correctly | The combo meter grows (×1.1, ×1.2...). |
| 6 | Answer one **wrong on purpose** | The enemy attacks, the combo resets, and the **explanation teaches the answer**. |
| 7 | Press **Pause** (II or Esc) | The question is hidden (no free thinking time) and the last answer is shown to study. Resume. |
| 8 | Use the **Shield**, then answer wrong | "Shield blocks the hit!" Then use the **Mega Pencil** with a right answer: one-hit knockout. |
| 9 | Finish the stage | Result panel: stars appear one by one, coins, confetti. |
| 10 | Back to the map, press **<** to show World 1, then **Graduation** (top bar) | The Elementary Graduation ceremony: gown, diploma, stats, honours. |
| 11 | (If time) Main menu > **Time Attack** for 20 seconds | A different mode reusing the same battle scene. Quit from pause. |
| 12 | Switch to Unity > Test Runner > **Run All** | 63 tests pass in under a second: damage rules, question dealing, saving, all question data. |

**If something goes wrong:** stay calm, say what you expected, Retry the stage or reload the demo save. A crash
should not happen (tested); a hard question is fine: answering it wrong shows the explanation, which is part of the design.

## Rehearsal checklist
- [ ] Demo save loaded and checked (map opens on World 2, the World 1 Graduation button shows).
- [ ] Each presenter has run through their part once with the timer.
- [ ] Every member can explain section 2 (the battle turn) and section 3 (the damage formula) of the walkthrough.
- [ ] Everyone has read `3-Panel-Questions.md`, including the question on AI tools.

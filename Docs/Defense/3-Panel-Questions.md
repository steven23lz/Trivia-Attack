# Trivia Attack: Likely Panel Questions

For the whole team. Each answer is short enough to say aloud in under a minute. Read them all, then practise
answering in your own words. Never read an answer word for word, and never claim something that is not true:
a panel can tell, and an honest "I don't know, but this is where it is in the code" is better than a guess.

Lines marked **[fill in]** need your own true answer. Agree on them as a team before the defense.

---

## A. The game and its design

**1. What is the game, in one sentence?**
A 2D trivia battle game: you fight monsters by answering multiple-choice questions from six school subjects.
A right answer makes Quill attack; a wrong answer or running out of time lets the enemy attack.

**2. Isn't this just Bookworm Adventures?**
The battle idea is in the same spirit (knowledge as your weapon), and we say so. What is ours: the Philippine
school setting, five worlds that are school levels with a graduation after each (Elementary to Doctorate, following
K-12), DepEd-style honours, the Honours badges with perks, Ma'am Tala's tutorial, adaptive difficulty, five game
modes and 1,449 questions with a Filipino focus. Bookworm uses spelling; we use school subjects.

**3. Who is it for, and why is it educational and not just a quiz?**
Filipino students. Three things make it teach rather than test:
- every wrong answer shows an explanation of the solution;
- the pause screen shows the last answer to study;
- questions you have not seen come first, and half of the math questions are generated with fresh numbers, so
  you cannot just memorise answers.

**4. How does a battle work?**
Each turn: a question appears with a 15-second timer. A right answer deals
damage = base × speed × combo × power-up. Base is 10/15/25 for easy/medium/hard. Speed is ×1.5 in the first
third of the timer. Combo grows ×0.1 per right answer in a row, up to ×2. A wrong answer resets your combo and
the enemy hits you. Clear all enemies to finish the stage and earn up to three stars.

**5. How do the stars work?**
1 star for clearing, +1 for 80% accuracy or better, +1 for finishing with half your HP or more.

**6. What is adaptive difficulty?**
The game keeps a level that goes up 0.35 for each right answer and down 0.5 for each miss, rounded to easy,
medium or hard within what the stage allows. A struggling player gets easier questions; a strong one gets harder
ones. Misses count more than hits so a player does not get stuck on questions that are too hard.

**7. Why these game modes?**
Adventure is the main story. Practice lets you study one subject with no timer and no damage. Time Attack is
for speed and high scores. Survival is endless and gets harder every five enemies. Boss Rush, unlocked after the
last graduation, is for players who have finished.

## B. The questions

**8. How many questions, and where do they come from?**
1,449 in six subjects, about 240 each, split into easy, medium and hard. They are JSON files, one per subject, in
`Assets/StreamingAssets/Questions`. Philippine content: 138 Philippine History, 73 Philippine Arts and 70
Philippine Geography questions.
**[fill in]** How the questions were written and from which sources.

**9. How do you know the answers are correct?**
**[fill in]** What the fact-checking actually involved and who did it.
On the technical side, an automated test checks every question file each time the tests run:
- exactly four different choices and a valid answer;
- no repeated ids and no duplicate questions;
- the right answer is not given away by being much longer than the others;
- at least 40 questions per difficulty in each subject.

**10. How do you stop players from memorising the answers?**
Three ways. The game remembers which questions you have been asked (in the save file) and deals ones you have
never seen first, then the ones asked longest ago. The four choices are shuffled every time. Half of the math
questions are generated with new numbers each time.

**11. What if the right answer is always the longest choice?**
We checked: about 90 questions had that giveaway and were rewritten so the choices are similar lengths. A test
now fails if one comes back.

## C. The code

**12. How is the code organised?**
Data and logic are kept apart:
- **Data** is in ScriptableObjects (stages, enemies, power-ups, the campaign) and JSON files (questions), so new
  content needs no new code.
- **One Battle scene** serves every stage and mode. `BattleSetup` tells it what to play.
- **`BattleManager`** runs the turns as a state machine with coroutines: Intro, Question, Resolve, Enemy Turn,
  then Victory or Defeat.
- **Editor scripts build the scenes**, so the layout is in code and can be rebuilt.
See `1-Code-Walkthrough.md` for the full tour.

**13. Why ScriptableObjects and JSON?**
ScriptableObjects are edited in the Unity Inspector, which suits stats like an enemy's HP and damage. Questions
are JSON because there are 1,449 of them, they are text, and a script can add and check them in bulk.

**14. Show us where the damage is calculated.**
`DamageFormula.cs`: `BaseDamage`, `SpeedBonus`, `ComboMultiplier` and `Calculate`, which multiplies them. It is a small static class with no
Unity objects, which is why it is easy to test (19 tests).

**15. How does saving work? What if the game crashes while saving?**
The save is JSON in the player's data folder. It is written to a temporary file first, then swapped in, and the
previous save is kept as a backup. If the save is damaged, the game loads the backup. Tests cover this, including
a damaged save.

**16. Why do scenes fade, and what was hard about it?**
A 0.3-second fade hides the scene change. While it runs, the game blocks input and stops time, so a question
can't time out and a double-click can't start two loads. Testing found that a second Quit press during the fade
restarted time, and we fixed it.

**17. What platforms does it run on?**
Windows and Android (an APK, installed directly). A web build was tested once but is not a target.

## D. Testing

**18. How did you test the game?**
Two ways. There are 63 automated tests in Unity's Test Runner: the damage rules, adaptive difficulty, the math
generator, how questions are dealt, saving and backups, and all the question data. We also playtested every mode,
power-up and the tutorial. `Docs/TestLog.md` lists what was tested, the bugs found and what is still untested.
**[fill in]** The playtests each member ran (on which device, what you found).

**19. Name a bug you found and how you fixed it.**
The World 1 graduation sometimes showed Quill in World 3's gown. Two scripts chose an animation at startup, and
the one that ran last won. We changed `SpriteAnimator` so its default clip only plays if nothing else has chosen
one. Another: the tutorial mentioned the Heal Potion even when you didn't have one.

**20. What is not tested yet?**
Be honest (see the end of `Docs/TestLog.md`): Worlds 3 to 5 played all the way through, Boss Rush to the end,
and the latest Windows and Android builds.

## E. Tools, AI and assets: answer these truthfully

**21. Did you use AI? How?**
Answer this plainly; it is better said by you than found by the panel. What is true of this project:
- **Code:** Claude (an AI assistant from Anthropic) helped write and review much of the code, the tests and these
  documents. The team decided what to build, tested it and directed the changes.
  **[fill in]** What each member did themselves, and that you can explain the parts you present.
- **Art:** the newer characters, bosses, backgrounds, badges and the tutorial owl were made with an AI image
  generator (Blueprint Studio), then fitted to the game's pixel size by Python scripts in `Docs/`.
- **Audio:** the music and sound effects were generated by a Python script that builds the sound waves
  (`Docs/make_audio.py`), not by recording.
If asked "then what did you do?", talk about the decisions (the Philippine setting, graduations, honours, the
rules), the question research, the testing, and what you understand in the code.

**22. Can you explain this code if we point at it?**
Every member should be able to explain at least the battle turn and the damage formula (walkthrough sections 2
and 3). If you are asked about a part you don't know: say so, then show where it is and read it with the panel.

**23. The theme song is a commercial song. Can you use it?**
For a class project it is credited to its owners in the game. It is not cleared for public release; publishing
the game would need the rights holder's permission or a different song.

**24. Where is the art from? Is it yours?**
**[fill in]** truthfully: the starter pixel-art pack (`Docs/Assets_README.md`) and the AI-generated art (question 21).
Note: the in-game credits say "Original pixel art made for Trivia Attack". If anyone on the panel asks how that
fits with the generated art, explain it the way it really happened.

**25. What did each member do?**
**[fill in]** each member, in one or two true sentences. The credits list: Steven Sendrijas (Founder, Game
Director & Lead Developer), Adryl Diaz (Question Research & Fact-Checking), Jedidiah Flores (Playtesting & QA),
Kaye Velez (Creative Direction & Presentation).

## F. Looking back

**26. What would you improve?**
- `BattleManager` is long (over 900 lines). We would split it into a turn controller, a reward handler and HUD code.
- Enemies with special tricks, for example one that hides a choice until half the timer has passed.
- A Play Store release, which needs a signed build, a privacy policy and the theme song's permission.

**27. What was the hardest part?**
**[fill in]** your own experience. Possible true examples: balancing damage and HP across five worlds; fitting
long answers on small buttons; making the scene fade safe against double clicks.

**28. What did you learn?**
**[fill in]** your own answer.

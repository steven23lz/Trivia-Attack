# TriviaAttack

2D educational trivia battle game in Unity. Similar in spirit to Bookworm Adventures, but the player answers
multiple-choice questions from any school subject (Math, Science, English, History, Geography, Arts)
instead of spelling words. Correct answer = the hero attacks. Wrong answer or timeout = the enemy attacks.

Full design plan: `Docs/TriviaAttack_Plan.html` (open in a browser). This file is the working summary.

## Project facts
- Unity 6.5 (6000.5.9f1 since 2026-12-10; 6000.5.8f1 before), URP with 2D Renderer (scene has Global Light 2D).
- Pixel art: 64 px = 1 unit (PPU 64), reference resolution 320x180, Pixel Perfect Camera.
- Animation is code-driven with `SpriteAnimator.cs`. Do NOT build Animator Controllers unless asked.
- UI: uGUI + TextMeshPro. Answer buttons and panels are 9-sliced sprites. Canvas Scaler 320x180 (Expand,
  reference PPU 64); all UI sits under a 16:9 `Screen` AspectRatioFitter so it matches the camera's Stretch Fill area.
- Fonts: display font Lilita One (OFL, `Art/Fonts`, TMP asset "LilitaOne SDF", made by
  `GameDataBuilder.LoadOrCreateDisplayFont`, falls back to the default font) for titles, buttons and HUD labels
  (`SceneBuilderKit` LabelSize 8, TitleSize 16, LogoSize 20; `CreateText(display: true)` autosizes down to 70%).
  The default TMP font (LiberationSans) is for long text: questions, answers (`displayLabel: false`), explanations,
  stats. Logos use `SceneBuilderKit.CreateLogo` with "LilitaOne SDF Logo.mat" (SDF outline + drop shadow).
  The user found the pixel font (Jersey 10) unreadable, so don't go back to a pixel font for text.
- Input System only (no legacy Input). EventSystem uses `InputSystemUIInputModule`.
- Enter Play Mode runs with domain reload DISABLED: static fields keep their values between plays.
  Reset statics explicitly (e.g. `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`).
- Version control is Unity Version Control (Plastic), not git.
- Live Editor access: the project has `com.unity.pipeline` (Unity CLI Pipeline package). With the Editor open,
  `unity status`, `unity command` (lists ~160 commands), `unity command editor_status`, and `unity command eval` /
  `eval_file` (C# in the Editor) drive it from the shell. To SEE the game: `unity command capture_game_view
  --width 1280 --height 720 --format json` and decode `data.result.base64` to a PNG outside the project, then Read
  it (includes overlay UI; `screenshot` only renders the camera, and capture's `save_path` writes into Assets/).
  Rebuild scenes without dialogs by invoking the builders' internal static `Build()` via eval (reflection); eval
  replies time out after 5 s but the work continues, so watch Logs/Editor.log for "SceneBuilderKit: built".
  Claude Code also has the `unity-editor-mcp` server registered (local scope; `unity mcp`, the same Pipeline
  commands as tools; they load only in sessions started after it was added). Prefer these over asking the user
  for screenshots. Right after open_scene the Game view can miss the overlay UI: `editor_focus`, then
  `InternalEditorUtility.RepaintAllViews()` via eval a few times, then capture. After a recompile, wait for the domain reload (editor_status) before running builders.
  If editor_status says "playing", the user may be playtesting: don't stop Play Mode, open scenes or rebuild.
  Automated playtests (editor_play, then eval calls such as MainMenu.StartPicked / answer buttons' onClick, with
  BattleManager's private state read by reflection) write to the user's save: copy
  `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Trivia Attack/save.json` (and save.json.bak) first and restore them after (the product
  was renamed from "Trivia_Attack" on 2026-09-30; that old folder still holds the pre-rename save as a backup). From
  PowerShell 5.1, put C# containing double quotes in a file for `eval_file`; inline `eval` loses the quotes.
  The project's Run In Background is off, so Play Mode barely ticks while the Editor isn't the focused window:
  right after editor_play and after each scene load, eval `UnityEngine.Application.runInBackground = true;`
  (runtime only, not a project setting). Never edit scripts during an automated Play Mode test: the Editor
  recompiles mid-play and running coroutines (e.g. BattleManager.Start) silently stop. The Editor's "Script Changes
  While Playing" is Recompile And Continue Playing, so don't even write .cs files while the user is in Play Mode:
  stage them outside Assets and copy them in afterwards.
  Long jobs (player builds): `unity command eval_file <file> --detach` and watch Logs/Editor.log.
  Before a build, open the Intro scene (EditorSceneManager.OpenScene): the MainMenu scene turns dirty right after
  its builder saves it, and BuildPlayer's "save modified scenes?" prompt then cancels the build ("Build was canceled").
  `EditorApplication.delayCall` stopped firing once the Editor lost focus, so don't rely on it.
  The user is often at the Editor during tests: clicks in the Game view (or on a launched build's window, which
  pops up in front of them) are theirs, not bugs. Screenshot a build's window with PrintWindow (scratchpad
  shot_window.ps1 launches it windowed with -screen-fullscreen 0).

## Asset layout (from the starter pack, imported to Assets/TriviaAttack/Art)
- `Characters/Player` — Quill, 64x64 frames, faces RIGHT.
  idle 4 · run 6 · jump 4 · attack 6 (hit on frame 3) · cast 6 (beam on frame 3) · hurt 3 · death 6 · victory 4 · block 2
- `Characters/Enemies/{TypoSlime, GrimoireBat, PopQuizGhost}` — 48x48, face LEFT.
  idle or fly 4 · attack 4 (hit on frame 2) · hurt 2 · death 4
- `Characters/Bosses/ProfessorBlot` — 128x128, faces LEFT. idle 4 · attack 6 (frame 3) · cast 4 (frame 3) · hurt 2 · death 6
  He is 97 px tall and a fighter only has ~60 px between the grass (y 30) and the question panel (y 91), so the game
  uses `ProfessorBlot/battle/` (80x80 frames, x0.625, colour-preserving downscale) and the thrown orb
  `VFX/vfx_f_grade_orb.png` (20x20), both made by `Docs/make_battle_blot.py`. Bosses taller than ~60 px need the same.
- Each character folder: `strips/<name>_<anim>.png` (one horizontal strip per animation),
  `<name>_atlas.png`, and `<name>_animations.json` (frames, fps, loop flags). Use the strips.
- `PowerUps` 32x32, `UI` (buttons 64x24 with 6px borders, panels 48x48 with 8px borders, bars, icons),
  `VFX/vfx_hit_burst.png` (4 frames of 32x32), `Backgrounds` (sky/far/ground layers, 320x180), `Tiles` 32x32.
- Never import `_previews/` (4x enlarged, for viewing only).
- New art (bosses, mobs, world backgrounds): the user set up the Blueprint Studio asset-generator MCP for this.
  Free plan: 20 credits a month (a default 1K image costs 3, so about 6 images), resetting on the 1st, so plan each
  generation and ask before spending. Generated images are high-res: fit them to the pack (48x48 mobs, 128x128
  bosses, 320x180 layers, point-filtered pixel art) with a `Docs/make_*.py` script like the existing ones.
  What worked for World 2 (all first try, 1360x768 at 16:9): ask for "16-bit pixel art sprite sheet", flat colours,
  thick dark outline, big simple shapes, the SAME character in N poses in one row facing LEFT, on "solid flat pure
  magenta (#FF00FF)" with no text; backgrounds with "no text or letters", calm middle, and a straight floor band in
  the bottom sixth. Keep the raw images in `Docs/generated/` (not imported). `Docs/make_world2_art.py` is the
  pipeline to copy: key magenta, split poses, shared palette (weight small must-keep items), colour-preserving
  downscale, then build strips from poses (idle bob, attack wind-up/lunge, hurt flash, death sink+fade).
- World 2 art (from the generator): `Backgrounds/stage2_lab/stage2_lab_sky.png` (whole backdrop, floor top 35 px
  above the bottom; no far/ground layers), `Characters/Enemies/MoleculeMite` (48x48, floats), 
  `Characters/Bosses/Erlenmayhem` (80x80 battle size, cast = potion), `VFX/vfx_potion.png`.
- World 3 art and the tier power-up icons (generator, `Docs/make_world3_art.py`, which reuses make_world2_art's
  helpers): `Backgrounds/stage3_museum/stage3_museum_sky.png` (history museum hall, floor moved down 9 px to the
  same line), `Characters/Bosses/Knightmare` (96x96 frames because his sword thrust reaches far; figure 58 px),
  `VFX/vfx_bronze_shield.png`, and `PowerUps/powerup_{mega_potion, lucky_clover, counter_mirror, combo_charm,
  answer_key, chrono_crystal, phoenix_feather, starfall}.png` (one 4x2 icon sheet, split by rows then columns).
- World 4 art (generator, 2026-10-01, all first try; `Docs/make_world4_art.py`): `Backgrounds/stage4_garden/
  stage4_garden_sky.png` (Globe Garden: continent topiaries, globe fountain, easels; path top 35 px above the bottom
  after a 3 px shift), `Characters/Enemies/Brushling` (48x48 living paintbrush, frame bottom = feet),
  `Characters/Bosses/Globulous` (88x88 living globe in a beret; the sheet's attack and cast poses touched, so
  `split_touching` separates them by connected pieces; the sheet's cast holds the ball overhead, too high for the
  ~61 px under the question panel, so the cast frames grow the ball in front of him at chest height instead),
  `VFX/vfx_paint_ball.png`. World 5 uses the pack's `Backgrounds/stage_boss_library` (sky/far/ground) and one
  generated enemy, `Characters/Enemies/Inkling` (a living ink blot with a gold pen-nib horn; 56x56 frames, bigger
  than the pack's 48 so its eyes survive and it reads on the dark shelves; floats; `Docs/make_world5_art.py`).
- Later generator art (2026-10-01, all first try): `Characters/Enemies/Mapmoth` (56x56 moth with old-map wings,
  flies; poses lined up on its eye; `make_world4_art.py make_mapmoth`), `Characters/Bosses/GradeReaper` (96x96
  hooded reaper with a red-pen scythe, figure ~59 px, hovers; idle/attack/cast overlapped on the sheet, so
  `split_touching`) and `VFX/vfx_red_crescent.png` (`Docs/make_grade_reaper.py`), and the 22 Honours badges
  (three sheets of medals, rosettes, laurels and crests; `Docs/make_badge_art.py`, `--drawn` for the old drawn rosettes).
  Then (same day) the tutorial's owl teacher sheet, the title-screen school campus and the Grade Reaper's lair.

## Required sprite import settings
Texture Type Sprite (2D and UI) · Filter Point · Compression None · PPU 64 · Pivot Bottom (characters) ·
Sprite Mode Multiple for strips/sheets, sliced by grid at the frame size above.
Applied automatically to everything under `Assets/TriviaAttack/Art` by
`Scripts/Editor/ArtImportPostprocessor.cs` (overrides hand edits; bump its `Version` after changing a rule,
or use Tools > TriviaAttack > Reimport Art). Buttons get 6px 9-slice borders, panels 8px, bar_frame 2px.
A file name ending `_<N>f` (e.g. `vfx_ghost_fog_6f.png`) is sliced into N equal frames that need not be square;
other strips are sliced into square frames of the strip's height.

## Battle rules (starting values)
damage = base × speed × combo × powerUp
- base: easy 10, medium 15, hard 25
- speed: ×1.5 answered in first third of timer, ×1.2 second third, ×1.0 after
- combo: 1 + 0.1 × (correct answers in a row before this one), max ×2.0, reset on wrong answer or timeout
- question timer: 15 s (`BattleManager.questionSeconds`)
- feedback (`BattleFeel`, on the canvas's "Feel" rect, made by `BattleSceneBuilder.CreateFeel`): every hit fires
  `Combatant.Struck`, answered with the tinted hit burst (`VFX/vfx_hit_burst.png`), a floating damage number (copied
  from an inactive logo-style label; gold with "!" for a fast answer or heavy hit), and a 2 px sideways shake of the
  fighter that was hit. Heavy (25+ damage) or finishing hits add 0.06 s of hit-stop (time scale 0.05; it only undoes
  its own slow-down, so it can't unfreeze the pause menu or tutorial). The fighter shakes, not the camera: backdrops
  are exactly 320 px wide, so a camera shake shows black edges. Health and combo bars slide over 0.3 s (`Ease`), the
  combo label pops when it grows, a win gets a gold flash and confetti (`BattleFeel.Celebrate`), and the result panel
  pops in with its stars one by one. `BattleManager.feel` may be null (an old scene): the battle plays the same.
- answers: click, or keys 1-4 / numpad 1-4 (`QuestionUI.Update`; ignored while timeScale is 0; no letter keys,
  because some questions have letters as choices).
- after each answer the explanation stays up `ReadPause`: words × 0.15 s, at least `readSeconds` (1.5) and at most
  `maxReadSeconds` (6); Space / Enter / a click moves on sooner (after 0.4 s). Time Attack keeps its fixed 1 s.
- enemy damage: Slime 8, Ghost 10, Grimoire 12, Boss 18. Player HP 100 (5 hearts).
- enemy combo: enemy damage × (1 + 0.1 × that enemy's hits in a row), max ×2.0; reset by a correct answer and
  when the next enemy enters. The player's combo carries across enemies. One combo meter shows whichever side
  has a streak (they can't both have one).
- enemy HP: Slime 40, Red Slime 55, Pop-Quiz Ghost 50, Molecule Mite 50 (dmg 10), Grimoire Bat 60, Big Slime (boss)
  150, Erlenmayhem (boss) 200, Knightmare (boss) 210, Professor Blot (boss) 220 (kept the strongest: final boss).
- ranged attacks: `EnemyData.castChance` / `castProjectile` / `castOrigin`. Professor Blot (castChance 0.5) plays
  "cast" where he stands and throws an F-grade orb in a low arc (`Combatant.Cast`); otherwise he dashes in.
  Erlenmayhem (0.4) throws a blue potion; Knightmare (0.4) throws his bronze shield; Grade Reaper (0.45) a red
  crescent from (-20, 34).
- stars: 1 for clearing, +1 for 80%+ accuracy, +1 for finishing with half HP or more. Best stars are kept.
- coins: each enemy's `coins` (Slime 5, Red 7, Ghost 8, Mite 8, Grimoire 10, Big Slime 30, Erlenmayhem 40,
  Knightmare 45, Professor Blot 50) + 10 per star at clear, + coins for drops sold because the slots were full.
Implemented in `DamageFormula.cs` and `BattleManager.Finish`.

## Stages and progression
A stage (`StageData` in `Data/Stages`: background layers, subjects, difficulties, wave) is fought one enemy at a
time; the scene's single enemy fighter is set up from each `EnemyData` (`Data/Enemies`: stats, restHeight, scale,
bulk, isBoss, tint, coins, drops, clips) and walks in from the right. Player HP carries through the wave.
`CampaignData` (`Data/Campaign.asset`) lists the `worlds` (`WorldData`: displayName + stages, boss last) in order;
`Stages` is all of them in play order (each unlocks when the previous has stars, across worlds; the last stage of
the last world ends the game and sets `graduated`), plus every power-up and the new-game coins (20) and power-ups
(Heal Potion). `GameDataBuilder` appends worlds missing from an existing Campaign asset (matched by displayName).
World 1 (Meadow School, Math + English): 1-1…1-5 plus 1-Boss (Slime, Red Slime, Big Slime = Typo Slime ×2 scale).
Red Slime art is a recolour made by `Docs/make_red_slime.py`. World 1's backdrop is
`Backgrounds/stage1_school/stage1_school_sky.png` (one layer, grass top 35 px above the bottom), drawn by code in
`Docs/make_meadow_school.py` (no generator credits; 2026-12-11): morning sky, mountains, the meadow with a schoolhouse,
a Philippine flag on its pole, an acacia on the left and a wooden fence. It replaced the pack's plain three-layer
meadow (`stage1_meadow`, kept on disk); `GameDataBuilder`'s `MeadowStage` swaps it into existing stage assets.
World 2 (Science Lab, Science only): 2-1…2-5 plus 2-Boss (Molecule Mite, Slime, Red Slime, Pop-Quiz Ghost;
boss Erlenmayhem). World 3 (History Halls, History only, mostly Philippine): 3-1…3-5 plus 3-Boss (Pop-Quiz Ghost,
Grimoire Bat, Red Slime; boss Knightmare, a haunted suit of museum armour). World 4 (Globe Garden, Geography + Arts):
4-1…4-5 plus 4-Boss (Brushling 55/11, Petal Ghost = Pop-Quiz Ghost tinted pink 60/11, Mapmoth 65/12 (generated; it
replaced the Atlas Grimoire, a tinted Grimoire Bat whose asset GameDataBuilder deletes; `GardenStage` swapped it into
the existing stage assets), Red Slime; boss Globulous 230/19, coins 48, cast 0.45 paint ball from (-28, 34)). World 5
(Inkwell Library, every subject, medium/hard): 5-1…5-5 plus 5-Boss (Inkling 70/13, generated; elite tinted variants
Shadow Grimoire 80/14, Final Exam Phantom 75/14 and once Ink Slime 70/13, which stood in for the Inkling until
`LibraryStage` swapped it into the existing stage assets; boss Professor Blot, raised to 250 HP so the last boss stays the strongest,
`GameDataBuilder.BlotHealth`, migrated from 220 once). Worlds 4–5 were added 2026-10-01 as the first content update;
they're appended to existing saves and unlock after the previous world's boss; the last stage is now 5-Boss.
`SaveSystem` stores coins, best stars, power-up slots, asked question ids and `graduated` as JSON in
`Application.persistentDataPath/save.json`, written to save.json.tmp then swapped in with the previous save kept
as save.json.bak (read when save.json is damaged; when neither reads, the damaged file is kept as
save.json.damaged before a new game starts). A failed write never throws: `SaveSystem.SaveFailed` makes `BadgeToast`
show "Couldn't save the game". `SaveOnExit` saves when the app is paused (Android home) or quits. `graduated` is worked out again on every load
(`CampaignData.IsGraduated`: the last world's last stage has stars), because a flag saved before World 3 existed
kept showing "Graduated!" (the user's report, 2026-10-01). Tools > TriviaAttack > Delete Save File / Show Save File.
Data assets are created by `GameDataBuilder` when missing and never overwritten.

## Scenes and flow
Intro (build index 0; the build list is ordered Intro, MainMenu, then the rest by `SceneBuilderKit.SaveScene`) →
MainMenu (index 1) → Adventure: WorldMap → Battle → result panel (Map / Retry / Next Stage / Graduate!) →
WorldMap or Graduation. MainMenu → Practice / Time Attack / Survival → Battle → Menu.
- `BattleSetup` (static, reset on Play) tells Battle what to play: `Mode` (GameMode), `Stage` (Adventure),
  `Subjects` (Practice, Time Attack) / `Difficulties` (Practice), and `ScoreKey` for high scores. Opening Battle
  directly plays Adventure's first uncleared stage.
- MainMenu: banner with the logo, Quill at 2x, a 2x3 grid of mode cards with icons (Boss Rush locked with a
  padlock until `graduated`), a progress card (stars, coins, Graduated!), and the subject picker shared by
  Practice and Time Attack (6 subjects + Mixed; the Adaptive/Easy/Medium/Hard row is Practice only). The Survival
  and Boss Rush cards show their bests. Title intro: once per launch (`MainMenu.started`) the cards wait hidden
  behind a pulsing "Press any key to start" / "Tap to start"; the first press makes Quill slash and fades them in
  (on the web that first press also unlocks sound). A gear button (top right, `Art/UI/Icons/gear.png`) opens the
  settings and a "?" button left of it starts How to Play (see below). The backdrop is a generated sunny school
  campus, `Backgrounds/title_school/title_school_sky.png` (`Docs/make_menu_art.py`; grass top 34 px above the bottom,
  where Quill stands). Esc / Android back closes the top panel (credits, Hall, settings, picker) or, with none open (title
  screen included), asks "Exit Trivia Attack?" (Exit saves and quits, Stay; the user asked for it after testing on
  his phone). On the World Map back closes the shop or goes to the menu; at a graduation it goes to the map; in
  battle it pauses.
- How to Play (`Tutorial`, built last in the Battle scene so it covers everything): Ma'am Tala, an owl teacher in
  glasses and a teal cardigan (`Art/UI/Tutorial/owl_{talk,point,cheer}.png`, generated, `Docs/make_menu_art.py`),
  teaches during stage 1-1. BattleManager calls `Teach(Lesson)` at each first moment: Welcome (after the first enemy
  walks in: hello, your HP, the monster's HP), FirstQuestion (answers, timer and speed bonus, power-up slots with a
  Heal Potion line if one is held, pause to study, good luck), FirstHit (combo), FirstMiss (the explanation teaches
  you), FirstWin (coins and drops, the three stars), then it ends. Each lesson freezes the battle (timeScale 0,
  PauseMenu disabled), puts the bubble on the half of the screen away from a glowing outline
  (`UI/Tutorial/highlight_frame.png`, drawn by the script, 9-sliced 5 px) around the HUD part it explains, and waits
  for a tap anywhere, Space, Enter or Esc; Skip ends it. It starts by itself in Adventure on the first stage while
  `SaveData.tutorialDone` is false and that stage has no stars (so existing players don't get it), and from the main
  menu's "?" (`MainMenu.HowToPlay`: stage 1-1 with `Tutorial.Requested`). Finishing or skipping sets `tutorialDone`
  and saves at once.
- Practice, Time Attack and Survival fight `BattleManager.endlessEnemies` (every non-boss EnemyData, including
  Pop-Quiz Ghost and Grimoire Bat) in random order on a random world's backdrop. The Battle builder finds all
  EnemyData in `Data/Enemies`, so new enemies and bosses join these modes and Boss Rush after a rebuild.
- Battle HUD: a soft dark "HUD Shade" strip under the bottom bars and a dark name strip under the power-up slots
  (white names), so labels read over light and busy backdrops. The power-up status line is white on a darker strip
  (`PowerUpManager.statusBacking`, shown only with text) so tier-coloured names read over the sky. "Enemy 2/3" /
  "Boss 2/6" sits on a matching plate under the question panel's right corner (`BattleManager.enemyCounter`, may be
  null; Adventure and Boss Rush only). Each answer button shows its key, 1-4, at its left (`QuestionUI.keyHints`,
  hidden on phones). A new enemy's intro shows a full timer (Time Attack's run clock keeps its value). The result
  panel has a second panel_dark copy inside it ("Backing"): one alone is 92% opaque and the battle showed through.
- Subject Practice: no question timer, enemies deal 0 damage (no game over), explanation stays until Next /
  Space / Enter, no power-ups, no coins or stars; pause > Quit shows a summary. Asked questions are still saved.
- Time Attack: a 60 s clock (`GameRules.TimeAttackSeconds`) that only runs while a question waits, shown on the timer bar
  with the seconds left; speed bonus still counts per question. Score = damage dealt, shown on Quill's HP bar
  (Quill can't be hurt); wrong answer = -3 s (`GameRules.WrongAnswerPenalty`). Adaptive difficulty over all three levels,
  no power-ups, coins from defeated enemies. Best score per subject ("timeattack:<subject>" / "timeattack:mixed").
- Survival: every subject, endless until Quill falls. Every 5 enemies a new wave: enemies are Lv = wave
  (+20% HP, +10% damage per level, `DamageFormula.LevelledHealth/LevelledDamage`, "Lv2" in the name) and the
  questions allowed widen then rise (wave 1 easy+medium, 2 all, 3–4 medium+hard, 5+ hard, via
  `AdaptiveDifficulty.SetAllowed`). Power-up slots start empty (saved slots untouched) and fill from drops, the
  only healing. Status line shows "Wave N · X defeated". Score = enemies defeated ("survival"); coins kept.
- Boss Rush (after graduating): `BattleManager.bossRushBosses` (every isBoss EnemyData, weakest first: Big Slime,
  Erlenmayhem, Knightmare, Globulous, Professor Blot, then the secret Grade Reaper 280/20, coins 60, in no stage)
  back to back, each on its home stage's backdrop (`HomeStage`), or its own `EnemyData.arena` (the Grade Reaper's
  lair, `Backgrounds/reaper_lair/reaper_lair_sky.png`, a generated haunted exam hall at midnight, made by
  `Docs/make_grade_reaper.py`; a boss with neither fights in the last stage's library),
  medium+hard questions from every subject, the saved power-ups (what is left is
  saved, like Adventure), +30 HP between bosses (`bossRushHeal`), bosses' coins. Record = best clear time in
  seconds ("bossrush", lower is better; scaled time, so pauses don't count), shown as m:ss.
- High scores live in `SaveData.bestScores` (key + score; `RecordScore(..., lowerIsBetter)` for times).
- WorldMap: one world at a time (its first stage's backdrop, its name on a cream plate between < and >; > opens
  once the next world's first stage is unlocked). It opens on the world of `BattleSetup.Stage` or the first
  uncleared stage. One set of stage buttons (as many as the biggest world has) along a dotted path, relabelled
  per world (locked / open / cleared); Quill walks to the selected one; info panel (best stars, enemies, subjects,
  difficulties) with Play, coins, Shop overlay (buy power-ups into the 3 saved slots) and a Graduation button once
  `graduated`.
- Graduation: every world's boss leads to that world's own ceremony (the user's idea, 2026-10-01), one school
  level per world after Philippine K-12: `WorldData.graduationTitle` / `award` / `graduateClip` (World 1
  "Elementary Graduation", white toga with a green stole, `graduate_elementary`; World 2 "Junior High Moving-Up",
  maroon toga, silver stole, `graduate_juniorhigh`; World 3 "Senior High Graduation", dark toga, gold stole,
  `graduate`; World 4 "College Graduation", Bachelor's Degree, black toga with a maroon stole, `graduate_college`;
  World 5 "Doctorate Graduation", Doctorate (PhD), royal blue toga with a gold stole, `graduate_doctorate`, the final
  one). `GraduationScreen` (static `World`, set by BattleManager.Graduate and the map)
  plays it as an outro: banner drops, a diploma flies into Quill's hand (he holds his first frame until then),
  confetti, the stats panel slides in, the honours medal pops (`CampaignData.WorldHonours` from the world's stars:
  100% With Highest Honors / gold medal, 85% High / silver, 70% With Honors / bronze), then On to World N or, at the
  final world, a cap toss and Roll Credits (MainMenu.RollCreditsOnStart opens the credits). The result panel after a
  world's boss shows "World N Complete!" with Graduate! (Next Stage hidden). The map's Graduation button shows on any
  cleared world and replays its ceremony. Gowns: `Docs/make_graduate_quill.py` (OUTFITS); diploma, cap and medals:
  `Docs/make_ceremony_art.py` (Art/UI/Icons).
- Scene changes go through `SceneFader.Load(name)` (never `SceneManager.LoadScene`): a 0.3 s fade to ink, the load,
  a 0.3 s fade in, on its own DontDestroyOnLoad overlay canvas (sort order 400, under BadgeToast's 500). During it the
  cover swallows clicks, the old scene's EventSystem is off, the time scale is 0 (so no question times out or key
  answers behind the dark) and a second Load is ignored; the new scene starts at time scale 1. Methods that set
  hand-off statics (BattleSetup, GraduationScreen.World, Tutorial.Requested) return early while `SceneFader.Busy`,
  and so does Esc in PauseMenu.
- Scene names live in `SceneNames`. Each scene has a builder (Tools > TriviaAttack > Build ... Scene) and
  "Build All Scenes" rebuilds all five (Intro, MainMenu, WorldMap, Battle, Graduation); shared builder helpers are in `Editor/SceneBuilderKit.cs`.
- Pause menu: Resume / Settings / Quit (Quit abandons an Adventure stage, Time Attack or Boss Rush run with no
  stars, coins or score, but Adventure and Boss Rush save the power-up slots as they are, as after a defeat, so
  quitting can't win back power-ups spent; in Practice and Survival it ends the run with the summary).
- Studio: the game is by **Unggois Corporation** (the user's team; see Credits). Intro scene (`IntroBuilder`,
  `StudioIntro`): the logo `Art/Studio/unggois_logo.png`, the "Monkey Cool" photo the user asked for (a chimp in
  sunglasses from the generator, `Docs/generated/monkey_cool.png`; `Docs/make_studio_logo.py` cuts its black
  background out by flood fill from the top and upper sides, keeping the sunglasses; `--pixel` redraws the old
  pixel-art stand-in; Art/Studio imports smooth, with mipmaps),
  "UNGGOIS CORPORATION", "presents", for exactly the theme part's length (`AudioManager.ThemeLength`) or 3 s
  without it; skippable after 1 s; the song fades with the logo.
- Credits (top-left button on the MainMenu, `CreditsPanel`): the logo, then `Resources/Credits.txt` (TMP rich text,
  edit freely; lines starting `[theme]` only show when the theme song exists) in a ScrollRect with a slim gold
  scrollbar. It rolls down by itself for exactly the theme part's length (else 16 px/s); a drag, swipe, wheel or
  scrollbar move takes over (the user wanted to scroll up and down) and the song plays on. Close / Esc restores
  the previous music.
  Roles: Steven Floyd F. Sendrijas (the user) "Founder, Game Director & Lead Developer" (a title the user let
  Claude pick); team roles (the user let Claude assign them, 2026-10-01): Adryl Louise Augustine P. Diaz "Question
  Research & Fact-Checking", Jedidiah A. Flores "Playtesting & Quality Assurance", Kaye Z. Velez "Creative
  Direction & Presentation" (kept to group-project roles, none claiming the art or code).
  Licences listed: Unity Personal, Lilita One and Liberation Sans (SIL OFL 1.1), original starter pixel art
  (Docs/Assets_README.md), original chiptune audio, theme song credit. The user had the lines crediting Claude's
  help and the Blueprint Studio AI art removed (worried it looks like he isn't a programmer): don't add them back.
  He also asked to credit that AI work to his group mates instead; Claude declined to write that they made it
  (untrue) and gave them group-project roles instead.
- Settings (`SettingsPanel`, built by `SceneBuilderKit.CreateSettingsPanel`): Music and Sounds sliders (dragging
  Sounds plays a coin to preview), Full Screen On/Off (hidden on phones); the main menu's also has Reset Progress
  (second tap erases the save and reloads the menu), Quit Game (desktop builds) and the version. Volumes and screen
  mode are per device (PlayerPrefs), so Reset Progress keeps them. Icons `music.png`, `speaker.png` and `gear.png`
  in `Art/UI/Icons` are drawn by `Docs/make_ui_icons.py`.
- Graduation art: `strips/player_quill_graduate.png` (victory frames in a dark gown and gold stole) and its
  "graduate" entry in player_quill_animations.json are generated by `Docs/make_graduate_quill.py`.

## Honours (badges with perks)
The user's idea: "real life" school awards with requirements, and perks while equipped; Summa Cum Laude the grandest.
- `Badges.cs`: `Badges.All` (22, in Hall order): six subject awards (150 right answers in the subject; +25% damage on
  it), Elementary Graduate / Junior High Completer / Senior High Graduate / College Graduate / Doctor of Philosophy
  (finish World 1/2/3/4/5; +10 max HP / +2 s timer / +10% coins / +15 max HP / +10% damage and +10% coins), Cum Laude / Magna / Summa (graduate with 70% of stars; 85% and 80% accuracy; every star and
  90% accuracy, accuracy needing 100+ answers; +10% damage / +15% and +10 HP / +20%, +3 s and a 3rd slot), Perfect
  Attendance (7 days; +15 coins per stage), Scholarship Grant (1,000 coins earned; shop 20% off), Quiz Bee Champion
  (Time Attack 400; speed bonus ×1.6), Streak Master (20 in a row; combo counts 1.5×), Iron Scholar (Survival wave 5;
  +20 HP), Thesis Defender (4 bosses; +25% vs bosses), Lucky Student (a Legendary+ drop; +10% drop chance), Class
  Valedictorian (every star in one world; battles start with a Shield).
- `SaveData.stats` (`PlayerStats`: answers per subject, accuracy, best streak, coins earned, bosses, days played,
  Survival wave, Legendary found), `badges` (earned, for good), `equippedBadges` (2 slots, 3 with Summa worn; the
  first is Quill's title). `SaveSystem.FillStats` backfills an older save (days, cleared bosses, Survival record as a
  wave, coins held). `Badges.CheckNew` runs at every battle's end and on the MainMenu; `BadgeToast` (its own
  DontDestroyOnLoad overlay canvas) pops "Honour earned!" for each.
- Perks (`Badges.EquippedPerks`) apply in Adventure, Survival and Boss Rush (not Time Attack; harmless in Practice):
  BattleManager damage (`perks.DamageFor(subject, boss)`, combo rate, top speed bonus), `QuestionSeconds`, max HP
  and Shield at the start, coin bonus, stage coins, drop chance (`EnemyData.RollDrop(luck, extraChance)`); the shop
  discount in `ShopPanel.PriceOf`.
- UI: the MainMenu progress card is a button ("Honours N/22 >", "Graduated!" in gold once earned) opening
  `HonoursHall` (grid 11 x 2, worn slots, requirement with progress bar, perk, Wear / Take off); a title plate under
  Quill ("Quill, <badge>"). Icons: `Art/UI/Badges/badge_<id>.png` (48x56, generated medals and crests fitted by
  `Docs/make_badge_art.py`), listed in `Resources/BadgeCatalog.asset` (GameDataBuilder.LoadOrCreateBadgeCatalog,
  rewritten by the MainMenu builder; also holds the pop-up's font and panel).

## Enemy gimmicks
The user's choice (2026-12-11): some enemies bend the rules, each with its own animated effect drawn by
`Docs/make_gimmick_art.py` (strips in `Art/VFX`). `EnemyData.gimmick` (`EnemyGimmick`, stored as a number: add new
ones at the end), set by `GameDataBuilder`'s `Gimmicks` table (also on existing assets); numbers in `GimmickRules`
(EnemyData.cs); played by `GimmickEffects` (on the canvas, made by `BattleSceneBuilder.CreateGimmicks`;
`BattleManager.gimmicks` may be null in an old scene). The intro line warns about each ("It hides an answer!").
- Vanishing choice (Pop-Quiz Ghost, Petal Ghost, Final Exam Phantom): a little ghost sheet (`vfx_ghost_fog_6f`)
  covers one random answer, the right one included, until half the timer (5 s untimed), then poofs away
  (`vfx_ghost_fog_clear_5f`). `QuestionUI.HiddenChoice`; 50/50 and the Answer Key count it.
- Speed read (Grimoire Bat, Shadow Grimoire): 10 s questions while it is out (`QuestionSeconds`; perks still add),
  a winged clock (`vfx_speed_clock`) flaps by the speed label. Not in Practice or Time Attack.
- Regenerate (Red Slime): each hit it lands (a miss or timeout) regrows 10 HP (levelled in Survival), with rising
  bubbles and plus signs (`vfx_regen`) and a green "+N" (`BattleFeel.ShowHeal`).
- Ink splat (Inkling, Ink Slime): an ink blot (`vfx_ink_splat_8f`) lands on the question for 3 s, then shrinks away.

## Pause
Pause button (right of the timer) or Esc: `Time.timeScale = 0`, the screen is dimmed (hiding the current
question, so pausing gives no free thinking time, and the power-up slots, whose tier colours showed through the
dimmer: `PauseMenu.hiddenWhilePaused` is a list of CanvasGroups) and the last answered question's answer and explanation are
shown for study (`PauseMenu`). The music drops to 35% while paused (`AudioManager.Duck`).

## Audio
Chiptune music and effects synthesized from scratch by `Docs/make_audio.py` (plain Python: PolyBLEP squares,
triangle bass, noise drums), written to `Assets/TriviaAttack/Resources/Audio/{SFX,Music}` as 32 kHz mono WAV;
`Editor/AudioImportPostprocessor.cs` makes effects ADPCM / decompress-on-load and music Vorbis / compressed in
memory. Any clip can be replaced by a file with the same name (e.g. a CC0 track).
- `AudioManager` (made before the first scene, DontDestroyOnLoad; static API, safe to call when absent):
  `Play(Sfx, pitch, volume)` on 8 voices with per-effect levels, `PlayMusic(Music)` crossfades (0.6 s, unscaled),
  `StopMusic`, `Duck`, `MusicVolume` / `SfxVolume` (sliders 0..1, amplitude = square, PlayerPrefs; defaults 0.7/0.8).
- Theme song (`Music.Theme`, file `Resources/Audio/Music/music_theme.*`): the user wants "Alabang" by RAPROJECT
  SIX (commercial, 2026) under the intro and credits. The user supplied it (music_theme.mp3, 4:36, stereo) and chose
  0:00–1:35: `AudioManager.ThemeStart` 0 / `ThemeSeconds` 95, so the intro and the credits roll each last 95 s
  (the intro shows "Tap to skip" after 1 s). It needs the rights holder's permission before any public release.
  Stereo kept (the importer only forces effects to mono); the whole file ships (no ffmpeg here to trim it).
- Music: MainMenu menu (C major), WorldMap map (F), Battle battle (A minor) or boss (D minor; Boss Rush from the
  start, Adventure when a boss enters, with the bossappear sting), Graduation graduation (anthem). Set on scene
  load, except Battle (`BattleManager.Start`). A battle's end fades the music and plays victory or defeat.
- Every Button clicks (hooked on scene load) except the answer buttons (under QuestionUI) and power-up slots.
- Hooks: correct (pitch rises with the combo) / wrong; Combatant: hit on enemies, hurt on Quill (`isHero`), block,
  enemydefeat, heal (any HP gain, revive), throw (casts), whoosh (Mega Pencil); tick for the last 3 s of a question
  or 5 s of Time Attack's clock (rising pitch); powerupuse, a soft wrong for a refused power-up, powerupget, coin
  (coins, a sold drop, shop purchases), starfall.

## Power-ups
Tiers (asked for by the user; `PowerUpTier` + `PowerUpTiers` in PowerUpData.cs: name, colour, drop weight, price,
sell value). 18 power-ups, 3 slots in battle, from drops and the shop:
| Tier (drop weight, price, sell) | Power-ups |
|---|---|
| Common (40, 15, 5) | Heal Potion +30 HP · Hint Bulb · Extra Time +10 s |
| Uncommon (25, 25, 8) | Skip · Time Freeze · Shield · Combo Charm (next miss keeps your combo) |
| Rare (15, 40, 12) | 50/50 · Double Damage · Lucky Clover (rest of the battle: every enemy drops, luck 1) |
| Very Rare (9, 60, 18) | Mega Potion (Heal, value 100) · Counter Mirror (next hit is blocked and turned on the enemy) |
| Epic (6, 90, 25) | Extra Life (revive at 50 HP) · Answer Key (removes every wrong answer) |
| Legendary (3, drop only, 40) | Mega Pencil (user's idea: one-hit KO, ×3 on bosses) · Chrono Crystal (timer frozen for the whole enemy, so ×1.5 speed) |
| Mythical (1.5, drop only, 60) | Phoenix Feather (revive at full HP, clears the enemy combo) |
| Astral (0.5, drop only, 100) | Starfall (stars rain down: normal enemy KO, boss -50% max HP, Quill fully healed) |
- `PowerUpData` assets in `Data/PowerUps`: icon, effect, tier, value, description. `PowerUpEffect` is stored as a
  number: only add new effects at the end. GameDataBuilder writes tier and description to existing assets too, and
  appends new power-ups to the Campaign and to every enemy's drops.
- Used by clicking a slot during a question (`BattleManager.Apply`). Shield, Double Damage, Mega Pencil, Counter
  Mirror, Combo Charm stay armed until they trigger (status line: "Ready: ..."); Extra Life / Phoenix trigger by
  themselves when Quill falls (Extra Life first). Chrono lasts until the enemy is defeated, Lucky for the battle.
  Starfall ends the question at once (like Skip, it doesn't count) and plays `PowerUpManager.RainDown`.
  A blocked hit doesn't build the enemy combo. Skip doesn't count as answered.
- Drops (`EnemyData.RollDrop(luck)`): normal enemies `dropChance` 0.5 (was 0.35; the user found drops too rare),
  bosses 1.0 with `minDropTier` Rare. A tier is rolled by weight (luck doubles each tier's weight per step up),
  then a power-up of that tier. The icon flies into a free slot; with all slots full it is sold for coins
  (`DropSold`). Pickup message: "Rare! <tier-coloured name>: description".
- Battle slots: frame tinted and name coloured by tier. Shop: stocks Common to Epic in tier order (7 × 2 grid,
  a tier-colour strip under each icon); first tap shows name, tier and description, second tap buys.
- Mega Pencil art (`Art/VFX/vfx_mega_pencil.png`, 9-sliced 8/11 px, pivot left; `Art/PowerUps/powerup_mega_pencil.png`)
  is generated by `Docs/make_mega_pencil.py`, not part of the starter pack.

## Modes
Adventure (world map, 5 worlds × 5 stages + boss) · Subject Practice · Time Attack (60 s) · Survival · Boss Rush.

## Questions
JSON per subject in `Assets/StreamingAssets/Questions/<subject>.json`, one question per line, ordered easy, medium,
hard: `{ "subject": "...", "questions": [ { "id", "difficulty", "topic", "question", "choices"[4], "answer" (index),
"hint", "explanation" } ] }`. Shuffle choices at runtime and avoid repeats until the pool is used up.
1,449 questions (the user asked for 1,000–2,000 across all subjects): history 248 (138 Philippine History, the
user wants it Filipino-focused), science 246 (branches: Zoology 51, Chemistry, Human Body, Physics, Astronomy,
Botany, Earth Science, Ecology, Biology), arts 243 (73 Philippine Arts), geography 238 (70 Philippines), math 238,
english 236. About 80 easy, 80 medium and 76–82 hard each (216 hard ones added 2026-10-01, since World 5, Boss
Rush and Survival's later waves ask hard questions and the 40 per subject would soon repeat). `topic` shows beside the difficulty tag ("MEDIUM · Zoology");
generated math questions get topics too. Add questions with `Docs/questions/add_questions.py <subject> <chunk.py>`
(appends with the next ids, re-sorts, validates: 4 distinct choices, no duplicate prompt+answer). Ids never change
(saves remember asked ids). List the correct choice first; `QuestionBank` shuffles. Keep text to Latin-1 plus the
en dash: the TMP fonts may lack others (the peso sign became "PHP"; no √, π or ≈). Loaded with UnityWebRequest
(StreamingAssets isn't a folder on Android/WebGL).
Adaptive difficulty (the user asked for it): `AdaptiveDifficulty` starts at the easiest allowed level, +0.35 per
correct and -0.5 per miss, rounded to easy/medium/hard within the battle's allowed difficulties; `QuestionBank.Next`
deals that difficulty. Practice's "Adaptive" level allows all three. Each question shows an EASY/MEDIUM/HARD tag.
The user wants players unable to memorise answers between plays:
- `QuestionBank` deals never-asked questions first, then the ones asked longest ago (ids kept in the save file).
- Half of math questions are generated with fresh numbers by `MathQuestionGenerator` (explanations show the working).
- Every explanation should teach the solution, since the pause screen shows it for study.

## Architecture
Scenes: Intro, MainMenu, WorldMap, Battle (one scene reused by all stages), Graduation.
ScriptableObjects: CampaignData, StageData, EnemyData, PowerUpData, BadgeCatalog.
Scripts: SpriteAnimator, BattleManager (state machine Intro → Question → Resolve → EnemyTurn → Victory/Defeat),
QuestionBank, QuestionUI, Combatant (both Quill and the enemy), GimmickEffects, BattleFeel, PowerUpManager,
SaveSystem, SaveOnExit, AudioManager, SettingsPanel, and more. `GameRules` holds the shared numbers (pixels per unit,
3 power-up slots, 3 stars, the 80% accuracy star, 5 enemies a Survival wave, Time Attack's 60 s and -3 s, the six
subjects) and the shared `Title` / `Clock` text helpers: use it instead of repeating them.
`Resources/Audio` holds the clips AudioManager loads by name.
Namespace: `TriviaAttack`. Folders: `Assets/TriviaAttack/{Art,Scripts,Prefabs,Data,Scenes}`.
The Battle scene is generated by Tools > TriviaAttack > Build Battle Scene (`Scripts/Editor/BattleSceneBuilder.cs`);
change layout there, not by hand, until the scene is handed over to manual editing. SpriteAnimator clips are
filled from `<name>_animations.json` by `SpriteAnimatorClipBuilder` (also on the component's context menu).

## Builds
`Editor/BuildMenu.cs` (Tools > TriviaAttack > Build > Windows / Android APK / Apply Player Settings) applies the
shared player settings, then builds into `Builds/` (ignored by Plastic):
- Product "Trivia Attack" v1.3.0, Android version code 4 (1.1.0: worlds 4–5, graduations, Honours; 1.2.0:
  Mapmoth, Grade Reaper, badge art; 1.3.0: How to Play, 216 hard questions, title backdrop, the Reaper's lair)
  (company still DefaultCompany), landscape only, desktop full screen window (or a
  resizable 1280x720 window), app icon `Assets/TriviaAttack/Icon/app_icon.png` (Quill at the meadow school, made by
  `Docs/make_app_icon.py`). Only scenes under Assets/TriviaAttack go in (the build list also has the template's
  SampleScene).
- Windows: x64 Mono, `Builds/Windows/TriviaAttack.exe`, zipped to `Builds/TriviaAttack-<version>-Windows.zip`
  (~40 MB). The first build compiled shaders for ~10 min; later ones take under a minute.
- Android: `Builds/TriviaAttack-<version>.apk`, package `com.triviaattack.game` (neutral, the user gave no studio
  name; fixed forever once on the Play Store), IL2CPP ARM64 + ARMv7, min API 26, debug-signed (install directly;
  the Play Store needs an .aab with an upload key). Raise `AndroidVersionCode` for each release. ~64 MB, ~12 min;
  BuildPlayer leaves the Editor on Android, so BuildAndroid switches back to the previous target afterwards.
  Builds/ also gets IL2CPP/Burst symbol folders ("..._BackUpThisFolder_ButDontShipItWithYourGame", "...DoNotShip"):
  keep them for crash reports, never ship them. Check an APK with the SDK's build-tools aapt: `aapt dump badging`.
- Web: NOT a target. The user only wanted to see that it works (2026-10-01; tested fine, build deleted); focus is
  Android and Windows. The web code below stays dormant (it only runs in browsers). Web Build Support was installed
  with `unity install-modules -e 6000.5.8f1 -m webgl` (now 6000.5.9f1) (5.5 GB; removable in Unity Hub): `Builds/Web/` (index.html + Build/) zipped to `Builds/TriviaAttack-<version>-Web.zip` with
  index.html at the root (itch.io's layout). Gzip + decompression fallback, so any static host works; it must be
  served over http(s), never opened as a file. BuildWeb switches the Editor back afterwards. Web specifics:
  StudioIntro waits for a "Click to play" first (browsers only allow sound after a click, and the theme must start
  with the logo); SaveSystem calls `Plugins/WebGL/BrowserStorage.jslib` (FS.syncfs) after saving or deleting so
  the save reaches IndexedDB; GameBoot leaves the frame rate to the browser. Quit Game is hidden on the web.
  Hosting the theme song publicly needs the rights holder's permission (keep an itch.io page restricted).
  A module installed while the Editor is open reports "supported" but its build step only loads at startup (the
  build "succeeds" writing nothing; Build() now checks the output exists): restart with `unity projects close
  <path>` (saves nothing, so save scenes first) and `unity open <path>`. On the web the theme's length is only
  known once the browser has decoded it, so `AudioManager.LoadTheme` waits for Loaded (the intro logs "StudioIntro:
  theme part 95.0 s"). Test a web build headlessly: serve Builds/Web with `python -m http.server`, start Chrome
  `--headless=new --use-angle=swiftshader --enable-unsafe-swiftshader --remote-debugging-port=9333`, then the
  scratchpad's `cdp_test.mjs` (Node 24's WebSocket) waits for Unity, clicks through and screenshots each stage
  and prints the console. First web build ~10 min, then ~3 min.
- `GameBoot` sets 60 fps (Android defaults to 30) and keeps the screen awake.

## Build order
1. Import settings postprocessor + sprite slicing. Battle scene with Quill vs one Typo Slime and 5 hard-coded questions.
2. JSON question bank, QuestionUI, timer, damage formula, combo.
3. Power-ups, multi-enemy waves, drops, stage-clear screen.
4. StageData, world map, shop, stars, save file.
5. Other modes reusing the Battle scene.
6. More worlds (1–3), 1,000+ questions, audio, title screen and settings, builds (Windows, Android).
   Worlds 4–5 follow as content updates after the first builds.

Current step: 6 (steps 1–4 playtested; 5A MainMenu + Subject Practice and the Lilita One font playtested; 5B Time
Attack + Survival and 5C Boss Rush + Professor Blot auto-tested by Claude, awaiting the user's playtest).
6A World 2 · Science Lab done and auto-tested: worlds in CampaignData, world switching on the map, generated
backdrop + Molecule Mite + Erlenmayhem. 6B done and auto-tested: World 3 · History Halls (museum backdrop,
Knightmare), power-up tiers with 8 new power-ups, 1,233 questions with topics (18 of 20 September credits used).
6C (the user chose to finish the game on three worlds first): audio, title intro and settings, auto-tested
(the pause screen now also hides the question: the 90% dimmer showed it through in linear colour). 6D builds:
Windows built and launched fine; Android APK built and checked with aapt; the user played it on his phone. The user installs it by copying
the APK to his phone over USB file transfer (no USB debugging, so no adb/logcat from here); awaiting his phone test. 6E (2026-10-01, the user said GO): per-world graduations and the Honours (see their sections) built and
auto-tested in the Editor (each ceremony, On to World N, Roll Credits, the map's replay button, badge pop-ups on
the user's save, the Hall, wearing a badge, Quill's title, +10 HP in battle). Plan notes kept for reference:
1. Per-world graduations (the user's idea): each world's boss ends in its own ceremony and the game carries on,
   following Philippine K-12: World 1 elementary graduation, World 2 Junior High moving-up, World 3 Senior High
   graduation (the final one until updates add College worlds). Its own outfit, diploma or medal, confetti,
   world stats, and a replay button on the map.
   Each ceremony shows a DepEd-style honour for that world from its stars (With Honors / With High Honors / With
   Highest Honors).
2. Honours & Badges (the user's idea: "real life" badges with requirements and perks you equip, Summa Cum Laude the
   grandest). Earned for good; 2 equip slots (Summa adds a 3rd); perks stack, off in Time Attack (fair scores).
   Proposed 20: six subject awards (Math Genius, Science Specialist, English Wordsmith, History Buff, Geography
   Explorer, Arts Virtuoso: N correct in the subject, +25% damage on it); Elementary Graduate / Junior High
   Completer / Senior High Graduate (+10 max HP / +2 s timer / +10% coins); Cum Laude, Magna Cum Laude, Summa Cum
   Laude (graduate with 70% / 85% / all stars and accuracy; growing all-damage perks, Summa +3 s and a 3rd slot);
   Perfect Attendance, Scholarship Grant, Quiz Bee Champion, Streak Master, Iron Scholar, Thesis Defender, Lucky
   Student, Class Valedictorian. Honours Hall on the MainMenu (progress bars, equip), unlock toast, equipped badge
   as Quill's title. Badge art drawn by script from the pack's icons (no credits) unless the user wants generated.
3. Updates: World 4 · Globe Garden and World 5 · Inkwell Library, built 2026-10-01 (the user said "continue") and
   auto-tested (battles in both worlds, Globulous's paint-ball cast, every new enemy, both new ceremonies, the
   22-badge Hall), with the Android exit dialog the user asked for.
4. 2026-10-01, after the user asked "what's next" and chose items 2–4 (not the Play Store release: it costs money
   to publish): How to Play with Ma'am Tala, 216 more hard questions (now 1,449), and generated art for the
   tutorial, the title screen and the Grade Reaper's lair (11 credits left until 2026-11-01). Auto-tested in the
   Editor: every lesson from the menu's "?", the auto start for a new save, Skip, the arena; builds 1.3.0.
   Still open: the store release (theme-song permission, company name with a save move, signed .aab, privacy
   policy) whenever the user wants it.
5. 2026-12-10 review fixes (cloned from GitHub to C:\Users\User\VSC\Trivia-Attack, opened with 6000.5.9f1): safe saves
   with a .bak, Quit keeps spent power-ups spent, length-based explanation time, keyboard answers, seven hints that
   gave the answer away rewritten, four over-long answer choices shortened, generated-math wording, a Shop index
   guard, and HashSet lookups in QuestionBank. Playtested in the Editor the same day (Stage 1-1 cleared, 3 stars; keys, Space to continue, Quit, shop and
   save all worked; no console errors).
   The ~90 questions where the right answer was clearly the longest choice were rebalanced the same evening (88,
   all subjects but math); `QuestionDataTests` now fails if one comes back. All 107 choices over 34 characters fit
   their buttons at 6 px or more (measured with TMP's GetPreferredValues in the 124x14 label box).
6. 2026-12-10 feedback pass (after scoring the game with Unity's craft-game-floors skill: feedback visibility 2/5):
   BattleFeel, sliding bars, the result panel's pop-in (see the feedback line under Battle rules). The Battle scene
   must be rebuilt (Tools > TriviaAttack > Build Battle Scene) for `BattleManager.feel` to be set. The scene
   fades, the HUD enemy counter, the solid result panel, the status line's backing, 1-4 key labels on the answers,
   the pause screen hiding the slots and the full timer during an enemy's intro followed the same day (playtested
   in the Editor). World 1's backdrop against the title screen's, the last item from that score, was redrawn on
   2026-12-11 (see item 8).
   Note: Python 3.15 is installed but without Pillow, which the Docs/make_*.py art scripts need (`pip install pillow`).
7. 2026-12-10 backlog session (Claude Code on the PC, real shell and the unity CLI): EditMode tests (63, in
   `Scripts/Editor/Tests`, compiled into Assembly-CSharp-Editor with no asmdef, so they see the game code; Test
   Runner > EditMode, or `unity command run_tests --mode EditMode --filter Assembly-CSharp-Editor --filter_type
   assembly`): DamageFormula, AdaptiveDifficulty, MathQuestionGenerator (re-solves each generated question from its
   text), QuestionBank, SaveData, the save's backup (`SaveSystem.ReadWithBackup` / `WriteSafely` take paths for this)
   and every question file. `Docs/TestLog.md` is the test log for the defense. Fixed: `SpriteAnimator.Start` played
   `startClip` over a clip another Start had already chosen, so ceremonies could show World 3's gown; the tutorial's
   Heal Potion line now needs a Heal Potion held. Playtested every mode, the boss, power-ups and How to Play.
   Automation notes: `unity command simulate_key` doesn't reach the game's Keyboard here (drive buttons through
   onClick instead); the scratchpad drivers answer via BattleManager's private `current` question.
   Defense documents in `Docs/Defense/`: 1-Code-Walkthrough, 2-Presentation-and-Demo (team parts, demo script),
   3-Panel-Questions (honest answers about AI use, with [fill in] lines the members must answer themselves; don't
   write claims for them), and `demo_save.json` (World 1 cleared, W2-1..3, 350 coins; copy over save.json).
8. 2026-12-11 review and gimmicks session (Claude Code on the PC): a code-standards review of Scripts (four
   perspectives plus an adversarial check; no P0/P1). Its seven P2 fixes: the World Map and Battle never start a
   locked stage (BattleSetup.Stage outlives Reset Progress, which now clears it), Mega Potion / Phoenix heal to the
   real max HP (badges raise it), saving never throws and reports failure, a battle that ends or a lesson that
   starts while the pause menu is open waits for Resume (it used to unfreeze under the menu), Esc on the result panel takes its leave button, Quit mid-attack puts both
   fighters back (`Combatant.Interrupt`), and every Quit and app exit saves. Plus `GameRules`, dead code removed,
   the enemy gimmicks and World 1's drawn backdrop. 72 EditMode tests (GameRulesTests, a failed-write test).
   Playtested in the Editor by driving the game: each gimmick on screen (ghost cover and reveal at half time, ink
   splat, the bat's 10 s timer and clock, the Red Slime's regrowth 40 -> 50 HP), the Mega Potion amount with a raised
   max HP, Practice Quit mid-lunge, Esc on the result panel, Time Attack Quit saving, and the map after Reset
   Progress with a stale World 3 stage (opens World 1).
   Automation notes: a real key press reaches the game with `InputSystem.QueueStateEvent(Keyboard.current, new
   KeyboardState(Key.Escape))` from eval WITHOUT calling InputSystem.Update() (the next frame reads it); slowing
   time (`Time.timeScale = 0.08`) catches mid-attack moments. `run_tests` while a scene is dirty opens a modal
   "Scene(s) Have Been Modified" dialog that blocks the Editor (and every Pipeline command after it): open the Intro
   scene or save first.

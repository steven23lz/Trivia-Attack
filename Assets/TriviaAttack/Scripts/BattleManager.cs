using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TriviaAttack
{
    public enum BattleState { Intro, Question, Resolve, EnemyTurn, Victory, Defeat }

    /// <summary>
    /// Plays one battle in the mode set in BattleSetup. Each enemy enters in turn (Intro), then
    /// Question → Resolve (the hero attacks on a correct answer) or EnemyTurn (the enemy attacks on a wrong
    /// answer or timeout), until the enemies run out (Victory) or the hero falls (Defeat).
    /// Adventure: a stage's wave, with power-ups, coins and stars saved at the end.
    /// Practice: endless enemies from the chosen subject, no timer, no damage to Quill, and the explanation stays
    /// up until Next; it ends when the player quits from the pause menu.
    /// Time Attack: endless enemies against a clock that only runs while a question waits. The score is the damage
    /// dealt; a wrong answer costs clock time instead of HP; no power-ups. Best score kept per subject.
    /// Survival: endless enemies from every subject until Quill falls. Every 5 enemies a new wave levels the
    /// enemies up and makes the questions harder. The power-up slots start empty and fill only from drops, the
    /// only healing. The best number of enemies defeated is kept.
    /// Boss Rush (after graduating): every boss back to back with medium and hard questions from every subject,
    /// the saved power-ups, and some HP back between bosses. The best clear time is kept.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        const float MegaPencilBossMultiplier = 3f;
        public const int EnemiesPerWave = 5;
        // The timer ticks for the last seconds of a question, or of Time Attack's clock.
        const int QuestionTickSeconds = 3, ClockTickSeconds = 5;
        static readonly string[] AllSubjects = { "math", "science", "english", "history", "geography", "arts" };
        static readonly string[] BossRushDifficulties = { "medium", "hard" };

        public CampaignData campaign;
        [Tooltip("Practice, Time Attack and Survival: the enemies that keep coming, in random order.")]
        public EnemyData[] endlessEnemies;
        [Tooltip("Boss Rush: every boss, fought in this order.")]
        public EnemyData[] bossRushBosses;
        [Tooltip("Practice: shown after each answer; the next question waits for it (or Space / Enter).")]
        public Button nextButton;
        public Combatant player;
        [Tooltip("The scene's enemy fighter; it is set up from each EnemyData of the wave in turn.")]
        public Combatant enemy;
        [Tooltip("Ground point where enemies stand; each enemy's restHeight is added to it.")]
        public Transform enemySpot;
        [Tooltip("Sky, far and ground layers, set from the stage.")]
        public SpriteRenderer[] backgroundLayers = new SpriteRenderer[3];
        [Tooltip("Quill's health bar. Time Attack shows the score on it instead, since Quill can't be hurt there.")]
        public HealthBar playerBar;
        [Tooltip("Time Attack: the fill sprite for the score.")]
        public Sprite scoreFill;
        public QuestionUI questionUI;
        public ComboMeter comboMeter;
        public PowerUpManager powerUps;
        public PauseMenu pauseMenu;
        public ResultPanel result;
        [Tooltip("How to Play: Ma'am Tala's lessons, on a new game's first stage or from the main menu's ? button.")]
        public Tutorial tutorial;
        [Tooltip("Seconds to answer each question.")]
        public float questionSeconds = 15f;
        [Tooltip("Seconds the answer and explanation stay on screen after the attack finishes.")]
        public float readSeconds = 1.5f;

        [Header("Time Attack")]
        [Tooltip("Seconds on the clock. It only runs while a question waits for an answer.")]
        public float timeAttackSeconds = 60f;
        [Tooltip("Seconds a wrong answer takes off the clock.")]
        public float wrongAnswerPenalty = 3f;
        [Tooltip("Replaces readSeconds, to keep the pace up.")]
        public float timeAttackReadSeconds = 1f;

        [Header("Boss Rush")]
        [Tooltip("HP Quill gets back after each boss but the last.")]
        public int bossRushHeal = 30;

        public BattleState State { get; private set; }
        public GameMode Mode { get; private set; }
        /// <summary>The Adventure stage being played; null in the other modes.</summary>
        public StageData Stage { get; private set; }

        SaveData save;
        QuestionBank bank;
        AdaptiveDifficulty adaptive;
        IEnumerable<EnemyData> enemies;
        int enemyCount;    // 0 when the enemies never run out
        EnemyData currentEnemy;
        bool continueRequested;
        int streak;        // the player's correct answers in a row; carries over between enemies
        int enemyStreak;   // the current enemy's hits in a row
        int answered, correct, bestStreak, defeated, coinsEarned;
        float clockLeft;   // Time Attack
        int lastTick;      // the whole second the timer last ticked on
        int score;         // Time Attack: damage dealt
        int wave = 1;      // Survival
        float runStart;    // Boss Rush: Time.time when the first boss came in (scaled, so pauses don't count)

        // The question being answered, and what power-ups have changed about it.
        Question current;
        float elapsed;
        bool timerFrozen, skipRequested;
        PowerUpData starfall;   // set when Starfall is used; strikes as the question ends
        // Armed until they trigger: the next correct answer (damage, Mega Pencil), the next enemy hit (Counter
        // Mirror, Combo Charm).
        float damageMultiplier = 1f;
        bool megaPencilArmed, counterArmed, comboGuard;
        bool chronoActive;      // Chrono Crystal: every question against this enemy has its timer frozen
        bool luckyBattle;       // Lucky Clover: every enemy for the rest of the battle drops, and rarer tiers
        Perks perks = new Perks();   // from the equipped Honours badges (none in Time Attack)

        /// <summary>The question timer, with the badges' extra seconds.</summary>
        float QuestionSeconds => questionSeconds + perks.timerSeconds;

        bool TimeUp => Mode == GameMode.TimeAttack && clockLeft <= 0f;
        /// <summary>Practice has no game over and Time Attack costs clock time instead, so Quill takes no damage.</summary>
        bool QuillTakesDamage => Mode != GameMode.Practice && Mode != GameMode.TimeAttack;

        IEnumerator Start()
        {
            result.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
            save = SaveSystem.Get(campaign);
            Mode = BattleSetup.Mode;
            // The equipped badges' perks; off in Time Attack, so its scores stay fair.
            perks = Mode == GameMode.TimeAttack ? new Perks() : Badges.EquippedPerks(save);
            result.leaveLabel.text = Mode == GameMode.Adventure ? "Map" : "Menu";

            string[] subjects = BattleSetup.Subjects.Length > 0 ? BattleSetup.Subjects : AllSubjects;
            string[] difficulties = new string[0];
            string[] allowed = difficulties;   // what AdaptiveDifficulty may ask
            if (Mode == GameMode.Adventure || Mode == GameMode.BossRush)
            {
                if (Mode == GameMode.Adventure)
                {
                    Stage = BattleSetup.Stage != null ? BattleSetup.Stage : campaign.FirstUnclearedStage(save);
                    BattleSetup.Stage = Stage;
                    subjects = Stage.subjects;
                    difficulties = allowed = Stage.difficulties;
                    enemies = Stage.wave;
                    enemyCount = Stage.wave.Length;
                    ShowBackground(Stage);
                    questionUI.ShowMessage($"Stage {Stage.displayName}. Get ready!");
                }
                else
                {
                    difficulties = allowed = BossRushDifficulties;
                    enemies = bossRushBosses;
                    enemyCount = bossRushBosses.Length;
                    ShowArena(bossRushBosses[0]);   // each boss then fights at home (SendIn)
                    questionUI.ShowMessage($"Boss Rush: {enemyCount} bosses back to back, every subject. Get ready!");
                }

                // Both play with the saved power-ups and save what is left at the end.
                powerUps.SlotClicked += UsePowerUp;
                foreach (string assetName in save.powerUps)
                {
                    var powerUp = campaign.FindPowerUp(assetName);
                    if (powerUp != null) powerUps.TryAdd(powerUp);
                }
                RefreshArmed();
            }
            else
            {
                enemies = RandomEnemies(endlessEnemies);
                // A random world's backdrop.
                ShowBackground(campaign.worlds[Random.Range(0, campaign.worlds.Length)].stages[0]);
                switch (Mode)
                {
                    case GameMode.Practice:
                        difficulties = allowed = BattleSetup.Difficulties;
                        powerUps.gameObject.SetActive(false);   // practice never uses up saved power-ups
                        questionUI.ShowTimer(false);
                        questionUI.ShowMessage($"{PracticeTitle(subjects, difficulties)}. No timer, no game over. Get ready!");
                        break;
                    case GameMode.TimeAttack:
                        powerUps.gameObject.SetActive(false);   // no power-ups, so scores compare fairly
                        clockLeft = timeAttackSeconds;
                        questionUI.SetTimer(1f, DamageFormula.SpeedBonus(0f));
                        questionUI.SetClock(clockLeft);
                        playerBar.enabled = false;
                        playerBar.fill.sprite = scoreFill;
                        ShowScore();
                        questionUI.ShowMessage($"Time Attack: {SubjectTitle(subjects)}. Deal as much damage as you can in " +
                            $"{timeAttackSeconds:0} seconds! Wrong answers cost {wrongAnswerPenalty:0} s.");
                        break;
                    case GameMode.Survival:
                        allowed = SurvivalDifficulties(wave);   // the bank loads every difficulty; each wave allows more
                        powerUps.SlotClicked += UsePowerUp;     // the slots start empty and fill from drops
                        RefreshArmed();
                        questionUI.ShowMessage("Survival: every subject, endless enemies. Only drops can heal you. Get ready!");
                        break;
                }
            }

            powerUps.DropSold += OnDropSold;
            if (QuillTakesDamage && perks.maxHealth > 0) player.SetMaxHealth(player.maxHealth + perks.maxHealth);
            if (QuillTakesDamage && perks.startShield) player.Shielded = true;   // Class Valedictorian
            RefreshArmed();
            StartTutorial();
            AudioManager.PlayMusic(Mode == GameMode.BossRush ? Music.Boss : Music.Battle);
            adaptive = new AdaptiveDifficulty(allowed);
            yield return QuestionBank.Load(subjects, difficulties, save.seenQuestions, loaded => bank = loaded);
            if (bank.Count == 0)
            {
                questionUI.ShowMessage("No questions found. Add JSON files to StreamingAssets/Questions.");
                yield break;
            }

            int index = 0;
            runStart = Time.time;
            foreach (var data in enemies)
            {
                if (player.IsDead || TimeUp) break;
                yield return SendIn(data, index++);
                if (index == 1) yield return Teach(Tutorial.Lesson.Welcome);
                yield return Fight();
                if (enemy.IsDead)
                {
                    defeated++;
                    if (currentEnemy.isBoss) save.stats.RecordBoss(currentEnemy.name);
                    if (Mode != GameMode.Practice) DropLoot();
                    RefreshArmed();
                    yield return enemy.FadeOut(0.4f);
                    yield return Teach(Tutorial.Lesson.FirstWin);
                    if (Mode == GameMode.BossRush && defeated < enemyCount) yield return CatchBreath();
                }
            }
            yield return Finish(won: !player.IsDead);
        }

        /// <summary>
        /// How to Play runs in Adventure on a new game's first stage (until it is finished or skipped) and whenever the
        /// main menu's ? button asks for it.
        /// </summary>
        void StartTutorial()
        {
            if (!tutorial) return;
            bool firstTime = Mode == GameMode.Adventure && !save.tutorialDone && Stage == campaign.Stages[0] &&
                             save.StarsFor(Stage.name) == 0;
            if (Mode == GameMode.Adventure && (Tutorial.Requested || firstTime))
            {
                tutorial.Finished += OnTutorialFinished;
                tutorial.Begin();
            }
            Tutorial.Requested = false;
        }

        /// <summary>A How to Play lesson, if the tutorial is running and hasn't taught it yet.</summary>
        IEnumerator Teach(Tutorial.Lesson lesson, bool hasPowerUps = false) =>
            tutorial && tutorial.Active ? tutorial.Teach(lesson, hasPowerUps) : null;

        void OnTutorialFinished()
        {
            save.tutorialDone = true;
            SaveSystem.Save();   // a skip counts even if the stage is then abandoned
        }

        /// <summary>Boss Rush: Quill gets some HP back before the next boss.</summary>
        IEnumerator CatchBreath()
        {
            player.Heal(bossRushHeal);
            questionUI.ShowMessage($"Quill catches his breath: +{bossRushHeal} HP. The next boss is coming!");
            yield return new WaitForSeconds(1.5f);
        }

        void ShowBackground(StageData stage) => ShowBackground(stage.sky, stage.far, stage.ground);

        void ShowBackground(Sprite sky, Sprite far, Sprite ground)
        {
            backgroundLayers[0].sprite = sky;
            backgroundLayers[1].sprite = far;
            backgroundLayers[2].sprite = ground;
        }

        /// <summary>Boss Rush: a boss fights in its own arena if it has one (the Grade Reaper), else at its home stage.</summary>
        void ShowArena(EnemyData boss)
        {
            if (boss.arena != null) ShowBackground(boss.arena, null, null);
            else ShowBackground(HomeStage(boss));
        }

        /// <summary>
        /// The Adventure stage whose wave has this enemy (a boss's own stage), or the last stage, the final world's
        /// boss stage, for an enemy no stage uses (the Grade Reaper, Boss Rush's secret last boss).
        /// </summary>
        StageData HomeStage(EnemyData data) => campaign.Stages.FirstOrDefault(s => s.wave.Contains(data)) ?? campaign.Stages.Last();

        /// <summary>The pool's enemies in random order, forever, never the same one twice in a row.</summary>
        static IEnumerable<EnemyData> RandomEnemies(EnemyData[] pool)
        {
            EnemyData last = null;
            while (true)
            {
                var next = pool[Random.Range(0, pool.Length)];
                if (next == last && pool.Length > 1) continue;
                yield return last = next;
            }
        }

        /// <summary>Survival's question difficulties by wave: easy and medium, then all three, then medium and hard, then hard.</summary>
        static string[] SurvivalDifficulties(int wave) => wave switch
        {
            1 => new[] { "easy", "medium" },
            2 => new[] { "easy", "medium", "hard" },
            3 or 4 => new[] { "medium", "hard" },
            _ => new[] { "hard" },
        };

        /// <summary>Coins, and maybe a power-up, pop out of the defeated enemy.</summary>
        void DropLoot()
        {
            int coins = Mathf.RoundToInt(currentEnemy.coins * (1f + perks.coinBonus));
            coinsEarned += coins;
            Vector3 body = enemy.transform.position + Vector3.up * (0.3f * currentEnemy.scale);
            // Time Attack hides the power-up bar, and a coroutine can't run on an inactive object.
            bool slots = powerUps.isActiveAndEnabled;
            (slots ? (MonoBehaviour)powerUps : this).StartCoroutine(powerUps.ShowCoins(coins, body + Vector3.right * 0.3f));
            if (!slots) return;
            var drop = currentEnemy.RollDrop(luckyBattle ? 1f : 0f, perks.dropChance);
            if (drop == null) return;
            if (drop.tier >= PowerUpTier.Legendary) save.stats.foundLegendary = true;
            powerUps.StartCoroutine(powerUps.CollectDrop(drop, body));
        }

        static string SubjectTitle(string[] subjects) => subjects.Length == 1 ? MainMenu.Title(subjects[0]) : "Mixed";

        static string PracticeTitle(string[] subjects, string[] difficulties)
        {
            string level = difficulties.Length == 0 ? "adaptive" : string.Join(", ", difficulties);
            return $"Practice: {SubjectTitle(subjects)} ({level})";
        }

        void OnDestroy()
        {
            if (tutorial) tutorial.Finished -= OnTutorialFinished;
            if (!powerUps) return;
            powerUps.SlotClicked -= UsePowerUp;
            powerUps.DropSold -= OnDropSold;
        }

        /// <summary>A drop found no free slot and was sold (PowerUpTiers.SellValue).</summary>
        void OnDropSold(int coins) => coinsEarned += coins;

        IEnumerator SendIn(EnemyData data, int index)
        {
            State = BattleState.Intro;
            currentEnemy = data;
            if (Mode == GameMode.Survival && index > 0 && index % EnemiesPerWave == 0)
            {
                wave++;
                adaptive.SetAllowed(SurvivalDifficulties(wave));
                RefreshArmed();
                questionUI.ShowMessage($"Wave {wave}! Tougher enemies and harder questions from now on.");
                yield return new WaitForSeconds(1.5f);
            }
            if (Mode == GameMode.BossRush) ShowArena(data);
            enemy.Setup(data, Mode == GameMode.Survival ? wave : 1);
            enemyStreak = 0;
            chronoActive = false;   // the Chrono Crystal lasts for one enemy
            RefreshArmed();
            comboMeter.Show(streak, enemyStreak);
            if (data.isBoss)
            {
                AudioManager.PlayMusic(Music.Boss);
                AudioManager.Play(Sfx.BossAppear);
            }
            string count = enemyCount > 0 ? $" ({index + 1}/{enemyCount})" : "";
            questionUI.ShowMessage(data.isBoss
                ? $"Boss battle! {enemy.displayName} appears!{count}"
                : $"A wild {enemy.displayName} appears!{count}");
            Vector3 spot = enemySpot.position + Vector3.up * data.RestOffset;
            yield return enemy.Enter(spot + Vector3.right * 3f, spot);   // from just off the right edge
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>Asks questions until the current enemy or the player is defeated, or Time Attack's clock runs out.</summary>
        IEnumerator Fight()
        {
            while (!player.IsDead && !enemy.IsDead && !TimeUp)
            {
                State = BattleState.Question;
                current = bank.Next(adaptive.Current);
                int chosen = -1;
                elapsed = 0f;
                skipRequested = false;
                starfall = null;
                questionUI.Show(current, choice => chosen = choice);
                timerFrozen = chronoActive;   // the Chrono Crystal freezes every question against this enemy
                questionUI.SetTimerFrozen(timerFrozen);
                yield return Teach(Tutorial.Lesson.FirstQuestion,
                    powerUps.isActiveAndEnabled && powerUps.SlotNames().Count > 0);
                powerUps.SetInteractable(true);

                // Practice has no timer. Time Attack has one clock for the whole run instead of one per question,
                // but the speed bonus still counts from when each question appears.
                bool timed = Mode != GameMode.Practice;
                bool perQuestion = timed && Mode != GameMode.TimeAttack;
                if (perQuestion) lastTick = -1;
                while (chosen < 0 && !skipRequested && starfall == null && !TimeUp && (!perQuestion || elapsed < QuestionSeconds))
                {
                    if (timed && !timerFrozen)
                    {
                        elapsed += Time.deltaTime;
                        float used = Mathf.Clamp01(elapsed / QuestionSeconds);
                        if (Mode == GameMode.TimeAttack)
                        {
                            clockLeft = Mathf.Max(0f, clockLeft - Time.deltaTime);
                            questionUI.SetTimer(clockLeft / timeAttackSeconds, DamageFormula.SpeedBonus(used, perks.topSpeedBonus));
                            questionUI.SetClock(clockLeft);
                        }
                        else
                            questionUI.SetTimer(1f - used, DamageFormula.SpeedBonus(used, perks.topSpeedBonus));
                        TickTimer(perQuestion ? QuestionSeconds - elapsed : clockLeft, perQuestion ? QuestionTickSeconds : ClockTickSeconds);
                    }
                    yield return null;
                }
                powerUps.SetInteractable(false);
                if (starfall != null)
                {
                    yield return Starfall();   // like Skip, the question doesn't count
                    continue;
                }
                if (skipRequested) continue;   // Skip: a new question, no penalty

                if (chosen < 0 && TimeUp)
                {
                    // The run ended mid-question: show its answer, but it doesn't count as answered.
                    pauseMenu.SetLastQuestion(current);
                    questionUI.Reveal(current.answer, -1, $"Time's up! {current.explanation}");
                    yield return new WaitForSeconds(readSeconds);
                    break;
                }

                State = BattleState.Resolve;
                answered++;
                adaptive.Record(chosen == current.answer);
                save.stats.RecordAnswer(current.subject, chosen == current.answer);
                pauseMenu.SetLastQuestion(current);
                if (chosen == current.answer)
                    yield return PlayerHits();
                else
                    yield return EnemyHits(chosen);

                if (player.IsDead) break;
                yield return Teach(chosen == current.answer ? Tutorial.Lesson.FirstHit : Tutorial.Lesson.FirstMiss);
                if (Mode == GameMode.Practice) yield return WaitForNext();
                else yield return new WaitForSeconds(Mode == GameMode.TimeAttack ? timeAttackReadSeconds : readSeconds);
            }
        }

        /// <summary>Ticks once per second in the last `from` seconds, higher as time runs out.</summary>
        void TickTimer(float secondsLeft, int from)
        {
            int left = Mathf.CeilToInt(secondsLeft);
            if (left < 1 || left > from || left == lastTick) return;
            lastTick = left;
            AudioManager.Play(Sfx.Tick, 1f + 0.12f * (from - left));
        }

        /// <summary>Practice: keeps the answer and explanation up until Next, Space or Enter.</summary>
        IEnumerator WaitForNext()
        {
            continueRequested = false;
            nextButton.gameObject.SetActive(true);
            yield return new WaitUntil(() => continueRequested || (!pauseMenu.IsPaused && Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)));
            nextButton.gameObject.SetActive(false);
        }

        IEnumerator PlayerHits()
        {
            bool mega = megaPencilArmed;
            float powerUp = mega ? MegaPencilBossMultiplier : damageMultiplier;
            int damage = mega && !currentEnemy.isBoss
                ? enemy.Health   // the Mega Pencil knocks out any normal enemy
                : DamageFormula.Calculate(current.difficulty, Mathf.Clamp01(elapsed / QuestionSeconds),
                    Mathf.FloorToInt(streak * perks.comboRate), powerUp * perks.DamageFor(current.subject, currentEnemy.isBoss),
                    perks.topSpeedBonus);
            AudioManager.Play(Sfx.Correct, 1f + 0.05f * Mathf.Min(streak, 8));   // the chime climbs with the combo
            correct++;
            streak++;
            bestStreak = Mathf.Max(bestStreak, streak);
            save.stats.bestStreak = Mathf.Max(save.stats.bestStreak, streak);
            enemyStreak = 0;
            comboMeter.Show(streak, enemyStreak);
            if (Mode == GameMode.TimeAttack)
            {
                score += damage;
                ShowScore();
            }

            if (mega)
            {
                megaPencilArmed = false;
                RefreshArmed();
                string hit = currentEnemy.isBoss ? $"{damage} damage" : "One hit";
                questionUI.Reveal(current.answer, current.answer, $"Correct! MEGA PENCIL! {hit}. {current.explanation}");
                yield return player.PencilStrike(enemy, damage);
            }
            else
            {
                damageMultiplier = 1f;
                RefreshArmed();
                questionUI.Reveal(current.answer, current.answer, $"Correct! {damage} damage. {current.explanation}");
                yield return player.Attack(enemy, damage);
            }
        }

        IEnumerator EnemyHits(int chosen)
        {
            // Counter Mirror: Quill blocks this hit (the block animation, as with Shield) and the enemy takes it.
            bool reflected = counterArmed;
            bool hadShield = player.Shielded;
            if (reflected)
            {
                counterArmed = false;
                player.Shielded = true;
            }
            bool blocked = player.Shielded;
            // Without damage to Quill (Practice, Time Attack) the enemy still attacks, for the feedback.
            int damage = QuillTakesDamage ? DamageFormula.EnemyDamage(enemy.attackDamage, enemyStreak) : 0;
            bool keepCombo = comboGuard;   // Combo Charm: this miss doesn't break the player's combo
            comboGuard = false;
            if (!keepCombo) streak = 0;
            if (!blocked) enemyStreak++;   // a blocked hit doesn't build the enemy's combo
            comboMeter.Show(streak, enemyStreak);

            AudioManager.Play(Sfx.Wrong);
            string lead = chosen < 0 ? "Time's up!" : "Not quite.";
            if (reflected) lead += " The Counter Mirror turns the hit back!";
            else if (blocked) lead += " Shield blocks the hit!";
            if (keepCombo) lead += " The Combo Charm keeps your combo.";
            if (Mode == GameMode.TimeAttack)
            {
                clockLeft = Mathf.Max(0f, clockLeft - wrongAnswerPenalty);
                questionUI.SetTimer(clockLeft / timeAttackSeconds, DamageFormula.SpeedBonus(0f));
                questionUI.SetClock(clockLeft);
                lead += $" -{wrongAnswerPenalty:0} s.";
            }
            questionUI.Reveal(current.answer, chosen, $"{lead} {current.explanation}");
            State = BattleState.EnemyTurn;
            yield return enemy.Attack(player, damage);
            if (reflected)
            {
                player.Shielded = hadShield;   // a Shield raised before the mirror is still up
                enemy.TakeHit(damage);
                powerUps.Flash($"Counter Mirror: {enemy.displayName} takes {damage} damage!");
                yield return new WaitWhile(() => enemy.IsReacting);
            }
            RefreshArmed();

            if (player.IsDead)
            {
                // The cheaper revive goes first: Extra Life (half HP), then the Phoenix Feather (full HP).
                var revive = powerUps.Take(PowerUpEffect.ExtraLife) ?? powerUps.Take(PowerUpEffect.Phoenix);
                if (revive != null)
                {
                    yield return new WaitForSeconds(0.5f);
                    player.Revive(Mathf.RoundToInt(revive.value));
                    if (revive.effect == PowerUpEffect.Phoenix)
                    {
                        enemyStreak = 0;   // reborn from the flames: the enemy's combo is gone too
                        comboMeter.Show(streak, enemyStreak);
                    }
                    powerUps.Flash($"{revive.ColouredName}! Quill is back with {player.Health} HP.", 3f);
                }
            }
        }

        /// <summary>
        /// Starfall: stars rain onto the enemy. A normal enemy is defeated, a boss loses half its max HP, and Quill
        /// is healed to full.
        /// </summary>
        IEnumerator Starfall()
        {
            State = BattleState.Resolve;
            questionUI.ShowMessage("STARFALL! Stars rain down from the sky!");
            AudioManager.Play(Sfx.Starfall);
            yield return powerUps.RainDown(starfall.icon, enemy.transform.position + Vector3.up * (0.35f * currentEnemy.scale));
            starfall = null;
            int damage = currentEnemy.isBoss ? Mathf.CeilToInt(enemy.maxHealth * 0.5f) : enemy.Health;
            enemy.TakeHit(damage);
            player.Heal(player.maxHealth);
            powerUps.Flash(currentEnemy.isBoss ? $"Starfall! {damage} damage, and Quill is fully healed." : "Starfall! Quill is fully healed.", 3f);
            yield return new WaitWhile(() => enemy.IsReacting);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>Time Attack: Quill's health bar shows the score instead, filling up towards the best score.</summary>
        void ShowScore()
        {
            int best = save.BestScore(BattleSetup.ScoreKey(Mode, BattleSetup.Subjects));
            playerBar.fill.fillAmount = best > 0 ? Mathf.Min(1f, (float)score / best) : 0f;
            playerBar.label.text = best > 0 ? $"Score {score}  Best {best}" : $"Score {score}";
        }

        IEnumerator Finish(bool won)
        {
            int seconds = Mathf.RoundToInt(Time.time - runStart);
            State = won ? BattleState.Victory : BattleState.Defeat;
            pauseMenu.enabled = false;
            pauseMenu.pauseButton.interactable = false;
            if (won) player.Celebrate();
            // Practice and Time Attack always end well; Survival always ends with Quill down.
            AudioManager.StopMusic();
            AudioManager.Play(won || Mode == GameMode.Practice ? Sfx.Victory : Sfx.Defeat);
            yield return new WaitForSeconds(1f);
            questionUI.answersRoot.SetActive(false);   // they'd show through the result panel

            int accuracy = answered > 0 ? Mathf.RoundToInt(100f * correct / answered) : 0;
            string answers = $"Accuracy {accuracy}% ({correct}/{answered})   Best streak {bestStreak}";
            if (Mode == GameMode.Practice)
            {
                AwardBadges();
                SaveSystem.Save();   // remembers the asked questions
                result.Show("Practice complete", -1,
                    $"{answers}\nEnemies defeated {defeated}\n\n" +
                    "Pause during a battle to review the last solution.",
                    canContinue: false, canGraduate: false);
                yield break;
            }
            if (Mode == GameMode.TimeAttack || Mode == GameMode.Survival)
            {
                ShowHighScore(answers);
                yield break;
            }
            if (Mode == GameMode.BossRush)
            {
                ShowBossRushResult(won, seconds, answers);
                yield break;
            }

            // One star for clearing, one for 80%+ accuracy, one for finishing with half HP or more.
            int stars = won ? 1 + (accuracy >= 80 ? 1 : 0) + (player.Health * 2 >= player.maxHealth ? 1 : 0) : 0;
            coinsEarned += 10 * stars + (won ? perks.stageCoins : 0);   // Perfect Attendance adds to every clear
            save.coins += coinsEarned;
            save.stats.coinsEarned += coinsEarned;
            bool beatGame = won && campaign.IsFinal(Stage);
            bool worldCleared = won && campaign.IsLastOfWorld(Stage);   // a world's boss: its graduation comes next
            if (won) save.RecordStars(Stage.name, stars);
            if (beatGame) save.graduated = true;
            save.powerUps = powerUps.SlotNames();
            AwardBadges();
            SaveSystem.Save();

            string title = beatGame ? "You beat the game!"
                : worldCleared ? $"World {campaign.WorldIndexOf(Stage) + 1} Complete!"
                : won ? $"Stage {Stage.displayName} Clear!" : "Defeated...";
            result.Show(title, stars,
                $"{answers}\n" +
                $"Enemies {defeated}/{Stage.wave.Length}   HP left {player.Health}/{player.maxHealth}\n" +
                $"Coins +{coinsEarned} (total {save.coins})\n" +
                "Stars: clear it, 80% right, half HP left",
                canContinue: won && !worldCleared && campaign.NextStage(Stage) != null,   // after a boss: the graduation first
                canGraduate: worldCleared);
        }

        /// <summary>Time Attack and Survival: keeps the best score and the coins of the enemies defeated.</summary>
        void ShowHighScore(string answers)
        {
            bool timeAttack = Mode == GameMode.TimeAttack;
            string key = BattleSetup.ScoreKey(Mode, BattleSetup.Subjects);
            bool record = save.RecordScore(key, timeAttack ? score : defeated);
            save.coins += coinsEarned;
            save.stats.coinsEarned += coinsEarned;
            if (!timeAttack) save.stats.bestSurvivalWave = Mathf.Max(save.stats.bestSurvivalWave, wave);
            AwardBadges();
            SaveSystem.Save();   // the power-up slots are left alone: these modes don't use the saved ones

            string title = record ? (timeAttack ? "New high score!" : "New record!") : timeAttack ? "Time's up!" : "Game over";
            string scoreLine = timeAttack
                ? $"Score {score}   Best {save.BestScore(key)}   Enemies defeated {defeated}"
                : $"Enemies defeated {defeated} (wave {wave})   Best {save.BestScore(key)}";
            result.Show(title, -1, $"{scoreLine}\n{answers}\nCoins +{coinsEarned} (total {save.coins})",
                canContinue: false, canGraduate: false);
        }

        /// <summary>Boss Rush: keeps the best clear time, the bosses' coins and the power-ups left.</summary>
        void ShowBossRushResult(bool won, int seconds, string answers)
        {
            string key = BattleSetup.ScoreKey(Mode, BattleSetup.Subjects);
            bool record = won && save.RecordScore(key, seconds, lowerIsBetter: true);
            save.coins += coinsEarned;
            save.stats.coinsEarned += coinsEarned;
            save.powerUps = powerUps.SlotNames();
            AwardBadges();
            SaveSystem.Save();

            int best = save.BestScore(key);
            string title = !won ? "Defeated..." : record ? "New best time!" : "Boss Rush clear!";
            string timeLine = $"Bosses {defeated}/{enemyCount}" + (won ? $"   Time {Clock(seconds)}" : "") +
                (best > 0 ? $"   Best {Clock(best)}" : "");
            result.Show(title, -1, $"{timeLine}\n{answers}\n" +
                $"HP left {player.Health}/{player.maxHealth}   Coins +{coinsEarned} (total {save.coins})",
                canContinue: false, canGraduate: false);
        }

        /// <summary>Awards the Honours badges now earned (BadgeToast announces each); the caller saves.</summary>
        void AwardBadges() => Badges.CheckNew(save, campaign);

        /// <summary>Seconds as m:ss.</summary>
        public static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        void UsePowerUp(int slot)
        {
            if (State != BattleState.Question || pauseMenu.IsPaused) return;
            if (Apply(powerUps.Get(slot)))
            {
                AudioManager.Play(Sfx.PowerUpUse);
                powerUps.RemoveAt(slot);
            }
            RefreshArmed();
        }

        /// <summary>Applies a power-up to the current question. Returns false, keeping it, when it can't be used now.</summary>
        bool Apply(PowerUpData powerUp)
        {
            switch (powerUp.effect)
            {
                case PowerUpEffect.Heal:   // Heal Potion +30, Mega Potion +100 (full)
                    if (player.Health >= player.maxHealth) return Refuse("HP is already full.");
                    int before = player.Health;
                    player.Heal(Mathf.RoundToInt(powerUp.value));
                    powerUps.Flash($"+{player.Health - before} HP");
                    return true;
                case PowerUpEffect.Shield:
                    if (player.Shielded) return Refuse("The shield is already up.");
                    player.Shielded = true;
                    return true;
                case PowerUpEffect.DoubleDamage:
                    if (damageMultiplier > 1f) return Refuse("Double Damage is already active.");
                    damageMultiplier = powerUp.value;
                    return true;
                case PowerUpEffect.MegaPencil:
                    if (megaPencilArmed) return Refuse("The Mega Pencil is already ready.");
                    megaPencilArmed = true;
                    return true;
                case PowerUpEffect.TimeFreeze:
                    if (timerFrozen) return Refuse("The timer is already frozen.");
                    timerFrozen = true;
                    questionUI.SetTimerFrozen(true);
                    return true;
                case PowerUpEffect.ExtraTime:
                    if (elapsed < 1f) return Refuse("The timer is still full.");
                    elapsed = Mathf.Max(0f, elapsed - powerUp.value);
                    return true;
                case PowerUpEffect.Hint:
                    return questionUI.ShowHint(current.hint) || Refuse("The hint is already shown.");
                case PowerUpEffect.FiftyFifty:
                    return questionUI.RemoveWrongChoices(current.answer) || Refuse("There aren't two wrong answers left.");
                case PowerUpEffect.Skip:
                    skipRequested = true;
                    powerUps.Flash("Skipped!");
                    return true;
                case PowerUpEffect.ExtraLife:
                    return Refuse("Extra Life works by itself when Quill falls.");
                case PowerUpEffect.Phoenix:
                    return Refuse("The Phoenix Feather works by itself when Quill falls.");
                case PowerUpEffect.LuckyClover:
                    if (luckyBattle) return Refuse("Lucky Clover is already working this battle.");
                    luckyBattle = true;
                    powerUps.Flash("Lucky Clover: every enemy in this battle drops a power-up, often a rare one!", 3f);
                    return true;
                case PowerUpEffect.CounterMirror:
                    if (counterArmed) return Refuse("The Counter Mirror is already up.");
                    counterArmed = true;
                    return true;
                case PowerUpEffect.ComboCharm:
                    if (comboGuard) return Refuse("The Combo Charm is already on.");
                    comboGuard = true;
                    return true;
                case PowerUpEffect.AnswerKey:
                    return questionUI.RemoveWrongChoices(current.answer, 3) || Refuse("Only the right answer is left.");
                case PowerUpEffect.ChronoCrystal:
                    if (chronoActive) return Refuse("Time already stands still for this enemy.");
                    chronoActive = timerFrozen = true;
                    questionUI.SetTimerFrozen(true);
                    powerUps.Flash("Chrono Crystal: the timer stays frozen until this enemy is defeated!", 3f);
                    return true;
                case PowerUpEffect.Starfall:
                    if (starfall != null) return Refuse("The stars are already falling.");
                    starfall = powerUp;   // strikes as soon as the question loop ends (Fight)
                    return true;
                default:
                    return false;
            }
        }

        bool Refuse(string reason)
        {
            AudioManager.Play(Sfx.Wrong, 1.3f, 0.5f);   // a short, soft "no"
            powerUps.Flash(reason);
            return false;
        }

        /// <summary>Shows the power-ups waiting for their trigger on the status line, after Survival's wave and count.</summary>
        void RefreshArmed()
        {
            var armed = new List<string>();
            if (player.Shielded) armed.Add("Shield");
            if (damageMultiplier > 1f) armed.Add($"×{damageMultiplier:0} damage");
            if (megaPencilArmed) armed.Add("Mega Pencil");
            if (counterArmed) armed.Add("Mirror");
            if (comboGuard) armed.Add("Charm");
            if (chronoActive) armed.Add("Chrono");
            if (luckyBattle) armed.Add("Lucky");
            var parts = new List<string>();
            if (Mode == GameMode.Survival) parts.Add($"Wave {wave} · {defeated} defeated");
            if (armed.Count > 0) parts.Add("Ready: " + string.Join(", ", armed));
            powerUps.SetArmed(string.Join("   ", parts));
        }

        /// <summary>Hooked to the result panel's Retry button: the same stage or mode again.</summary>
        public void Retry() => SceneManager.LoadScene(SceneNames.Battle);

        /// <summary>Hooked to the result panel's Next button.</summary>
        public void NextStage()
        {
            BattleSetup.Stage = campaign.NextStage(Stage);
            Retry();
        }

        /// <summary>Hooked to the result panel's Map / Menu button: the world map in Adventure, else the main menu.</summary>
        public void Leave() => SceneManager.LoadScene(Mode == GameMode.Adventure ? SceneNames.WorldMap : SceneNames.MainMenu);

        /// <summary>Hooked to the Graduate! button shown after a world's boss: that world's graduation.</summary>
        public void Graduate()
        {
            GraduationScreen.World = campaign.WorldIndexOf(Stage);
            SceneManager.LoadScene(SceneNames.Graduation);
        }

        /// <summary>
        /// Hooked to the pause menu's Quit button. Practice and Survival end with their summary (Survival keeps its
        /// count); an Adventure stage, Time Attack or Boss Rush run is abandoned (nothing from it is saved).
        /// </summary>
        public void Quit()
        {
            pauseMenu.Resume();
            if (Mode != GameMode.Practice && Mode != GameMode.Survival)
            {
                Leave();
                return;
            }
            StopAllCoroutines();
            nextButton.gameObject.SetActive(false);
            StartCoroutine(Finish(won: false));
        }

        /// <summary>Hooked to the Next button shown in Practice after each answer.</summary>
        public void Continue() => continueRequested = true;
    }
}

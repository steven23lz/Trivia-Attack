using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static TriviaAttack.SceneBuilderKit;

namespace TriviaAttack
{
    /// <summary>
    /// Tools > TriviaAttack > Build Battle Scene generates the Battle scene (Quill vs the stage's enemies,
    /// question panel with timer and pause button, health bars, combo meter, power-up slots, result panel,
    /// pause screen) and creates any missing data assets through GameDataBuilder. Rebuilding replaces the
    /// scene, so move hand edits into this builder first.
    /// </summary>
    public static class BattleSceneBuilder
    {
        const string ScenePath = "Assets/TriviaAttack/Scenes/Battle.unity";
        static readonly Color HudShade = new Color(0.08f, 0.06f, 0.12f, 0.45f);
        // Darker, for the small plates that sit on the sky (status line, enemy counter): tier colours and white
        // 6 px text need more contrast there than the bottom bars do over the floor.
        static readonly Color PlateShade = new Color(0.08f, 0.06f, 0.12f, 0.7f);
        static readonly Color KeyHintColour = new Color32(107, 103, 128, 255);

        // Greys the menu item out in Play Mode, where scenes can't be created or saved.
        [MenuItem("Tools/TriviaAttack/Build Battle Scene", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build Battle Scene")]
        static void BuildFromMenu() => BuildScene(ScenePath, Build);

        internal static void Build()
        {
            var campaign = GameDataBuilder.LoadOrCreateCampaign();
            var firstStage = campaign.Stages[0];   // what the scene shows in the editor; Battle loads the chosen stage

            var scene = NewScene();
            CreateCamera();
            CreateGlobalLight();
            var background = CreateBackground(firstStage.sky, firstStage.far, firstStage.ground);

            // Fighters stand right of centre, leaving the left of the stage for the power-up slots.
            var quill = CreatePlayer(World(136, GroundY - QuillFeet));
            var enemySpot = new GameObject("Enemy Spot").transform;
            enemySpot.position = World(244, GroundY);
            var enemy = CreateEnemy(firstStage.wave[0], enemySpot.position);

            var screen = CreateCanvas();
            // A soft dark strip under the bottom bars, so their white labels read over any floor (the lab's is light).
            var shade = CreateImage("HUD Shade", screen, null);
            shade.color = HudShade;
            shade.raycastTarget = false;
            Band(shade.rectTransform, top: false, sideMargin: 0f, edgeMargin: 0f, height: 27f);
            var playerBar = CreateHealthBar(screen, "Player Health", quill, "UI/Bars/bar_fill_hp_player.png", anchorX: 0f);
            var enemyBar = CreateHealthBar(screen, "Enemy Health", enemy, "UI/Bars/bar_fill_hp_enemy.png", anchorX: 1f);

            var battle = new GameObject("Battle").AddComponent<BattleManager>();
            battle.campaign = campaign;
            // Every enemy, including ones no stage uses yet (Pop-Quiz Ghost, Grimoire Bat, Professor Blot): the
            // normal ones for the endless modes, the bosses weakest first for Boss Rush.
            var allEnemies = AssetDatabase.FindAssets("t:EnemyData", new[] { "Assets/TriviaAttack/Data/Enemies" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(e => e.maxHealth).ToArray();
            battle.endlessEnemies = allEnemies.Where(e => !e.isBoss).ToArray();
            battle.bossRushBosses = allEnemies.Where(e => e.isBoss).ToArray();
            battle.playerBar = playerBar;
            battle.scoreFill = LoadSprite("UI/Bars/bar_fill_combo.png");
            battle.player = quill;
            battle.enemy = enemy;
            battle.enemySpot = enemySpot;
            battle.backgroundLayers = background;
            battle.comboMeter = CreateComboMeter(screen);
            battle.enemyCounter = CreateEnemyCounter(screen);
            battle.powerUps = CreatePowerUpSlots(screen);
            battle.questionUI = CreateQuestionPanel(screen, out var pauseButton);

            // Practice only: shown after each answer, above the combo meter.
            battle.nextButton = CreateButton("Next", screen, "Next", out _);
            Place((RectTransform)battle.nextButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(60f, 16f));
            UnityEventTools.AddPersistentListener(battle.nextButton.onClick, battle.Continue);
            battle.nextButton.gameObject.SetActive(false);

            battle.gimmicks = CreateGimmicks(screen, battle.questionUI);
            battle.feel = CreateFeel(screen, quill, enemy);   // over the HUD, under the result, pause and tutorial screens
            battle.result = CreateResultPanel(screen, battle);
            battle.pauseMenu = CreatePauseMenu(screen, pauseButton, battle);   // its dimmer covers the battle
            battle.tutorial = CreateTutorial(screen, battle, enemyBar, pauseButton);   // last: over everything

            SaveScene(scene, ScenePath);
        }

        static Combatant CreatePlayer(Vector3 position)
        {
            var animator = CreateQuill(position);
            var quill = animator.gameObject.AddComponent<Combatant>();
            quill.displayName = "Quill";
            quill.maxHealth = 100;
            quill.strikeDistance = 0.65f;
            quill.isHero = true;

            // Starts in Quill's hand on the slash frame (18, 27 px from his pivot) and stretches right.
            var pencil = new GameObject("Mega Pencil").AddComponent<SpriteRenderer>();
            pencil.transform.SetParent(animator.transform, false);
            pencil.transform.localPosition = new Vector3(18f, 27f) / PixelsPerUnit;
            pencil.sprite = LoadSprite("VFX/vfx_mega_pencil.png");
            pencil.drawMode = SpriteDrawMode.Sliced;
            pencil.size = pencil.sprite.rect.size / PixelsPerUnit;
            pencil.sortingOrder = 11;
            pencil.gameObject.SetActive(false);
            quill.megaPencil = pencil;
            return quill;
        }

        /// <summary>
        /// The scene's one enemy fighter, shown as the wave's first enemy. BattleManager sets it up from each
        /// EnemyData in turn at runtime.
        /// </summary>
        static Combatant CreateEnemy(EnemyData first, Vector3 groundPoint)
        {
            var go = new GameObject("Enemy");
            go.transform.position = groundPoint + Vector3.up * first.RestOffset;
            var animator = go.AddComponent<SpriteAnimator>();
            animator.artFacesRight = false;
            animator.clips = new List<SpriteAnimator.Clip>(first.clips);
            animator.startClip = first.startClip;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = 10;
            renderer.color = first.tint;
            renderer.sprite = first.clips.First(c => c.name == first.startClip).frames[0];

            var enemy = go.AddComponent<Combatant>();
            enemy.displayName = first.displayName;
            enemy.maxHealth = first.maxHealth;
            enemy.attackDamage = first.attackDamage;
            enemy.strikeDistance = first.strikeDistance;
            return enemy;
        }

        static HealthBar CreateHealthBar(RectTransform screen, string name, Combatant target, string fillSprite, float anchorX)
        {
            var root = CreateBottomBar(screen, name, anchorX, fillSprite, out var fill, out var label);
            label.text = $"{target.displayName}  {target.maxHealth}/{target.maxHealth}";
            var bar = root.gameObject.AddComponent<HealthBar>();
            bar.target = target;
            bar.fill = fill;
            bar.label = label;
            return bar;
        }

        static ComboMeter CreateComboMeter(RectTransform screen)
        {
            var root = CreateBottomBar(screen, "Combo", 0.5f, "UI/Bars/bar_fill_combo.png", out var fill, out var label);
            label.text = "Combo ×1.0";
            fill.fillAmount = 0f;
            var meter = root.gameObject.AddComponent<ComboMeter>();
            meter.fill = fill;
            meter.label = label;
            meter.playerFill = fill.sprite;
            meter.enemyFill = LoadSprite("UI/Bars/bar_fill_hp_enemy.png");
            return meter;
        }

        /// <summary>
        /// "Enemy 1/3" in white on a dark plate under the question panel's right corner, mirroring the power-ups'
        /// status line on the left, so the stage's goal stays in view. Hidden until BattleManager has a count to show.
        /// </summary>
        static TMP_Text CreateEnemyCounter(RectTransform screen)
        {
            var plate = CreateImage("Enemy Counter", screen, null);
            plate.color = PlateShade;
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(1f, 0f), new Vector2(-4f, 78f), new Vector2(50f, 10f));
            var label = CreateText("Label", plate.rectTransform, 7f, TextAlignmentOptions.Center, Color.white, display: true);
            label.text = "Enemy 1/3";
            Stretch(label.rectTransform, 2f, 0f);
            plate.gameObject.SetActive(false);
            return label;
        }

        /// <summary>Left of Quill, above the grass: a status line, three 34x34 slots, and their names underneath.</summary>
        static PowerUpManager CreatePowerUpSlots(RectTransform screen)
        {
            var root = CreateRect("Power-Ups", screen);
            Place(root, Vector2.zero, new Vector2(4f, 34f), new Vector2(108f, 54f));
            var manager = root.gameObject.AddComponent<PowerUpManager>();
            manager.screen = screen;
            manager.coinIcon = LoadSprite("UI/Icons/coin.png");

            // White on a dark strip (shown only with text), so the tier-coloured names read over the sky.
            var strip = CreateImage("Status Strip", root, null);
            strip.color = PlateShade;
            strip.raycastTarget = false;
            Band(strip.rectTransform, top: true, sideMargin: 0f, edgeMargin: 0f, height: 10f);
            manager.statusBacking = strip;
            var status = CreateText("Status", strip.rectTransform, 6f, TextAlignmentOptions.Center, Color.white);
            status.enableAutoSizing = true;
            status.fontSizeMin = 4f;
            status.fontSizeMax = 6f;
            Stretch(status.rectTransform, 2f, 0f);
            manager.status = status;

            // The slot names sit in white on a dark strip, readable over any backdrop.
            var names = CreateImage("Name Strip", root, null);
            names.color = HudShade;
            names.raycastTarget = false;
            Place(names.rectTransform, Vector2.zero, new Vector2(-1f, 0f), new Vector2(110f, 8f));

            for (int i = 0; i < manager.slotButtons.Length; i++)
            {
                float x = i * 37f;
                var slot = CreateImage($"Slot {i + 1}", root, LoadSprite("UI/Panels/panel_dark.png"));
                slot.type = Image.Type.Sliced;
                Place(slot.rectTransform, Vector2.zero, new Vector2(x, 8f), new Vector2(34f, 34f));
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot;

                var icon = CreateImage("Icon", slot.rectTransform, null);
                icon.raycastTarget = false;
                icon.enabled = false;
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));

                var label = CreateText("Name", root, 6f, TextAlignmentOptions.Center, Color.white);
                label.enableAutoSizing = true;
                label.fontSizeMin = 4f;
                label.fontSizeMax = 6f;
                Place(label.rectTransform, Vector2.zero, new Vector2(x - 1f, 0f), new Vector2(36f, 8f));

                manager.slotButtons[i] = button;
                manager.slotIcons[i] = icon;
                manager.slotLabels[i] = label;
            }
            return manager;
        }

        /// <summary>
        /// A label over a 96x12 bar on the dirt strip at the bottom of the screen. anchorX 0, 0.5 and 1
        /// put it at the left edge, the centre and the right edge.
        /// </summary>
        static RectTransform CreateBottomBar(RectTransform screen, string name, float anchorX, string fillSprite,
            out Image fill, out TMP_Text label)
        {
            var root = CreateRect(name, screen);
            float edgeInset = anchorX < 0.5f ? 6f : anchorX > 0.5f ? -6f : 0f;
            Place(root, new Vector2(anchorX, 0f), new Vector2(edgeInset, 3f), new Vector2(96f, 22f));

            var frame = CreateImage("Frame", root, LoadSprite("UI/Bars/bar_frame.png"));
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(96f, 12f));
            fill = CreateFill(frame.rectTransform, fillSprite);

            var alignment = anchorX < 0.5f ? TextAlignmentOptions.BottomLeft
                : anchorX > 0.5f ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Bottom;
            label = CreateText("Label", root, LabelSize, alignment, Color.white, display: true);
            Band(label.rectTransform, top: true, sideMargin: 1f, edgeMargin: 0f, height: 10f);
            return root;
        }

        /// <summary>A horizontally filled bar inside a bar_frame, which has 2 px borders.</summary>
        static Image CreateFill(RectTransform frame, string fillSprite)
        {
            var fill = CreateImage("Fill", frame, LoadSprite(fillSprite));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform, 2f, 2f);
            return fill;
        }

        static QuestionUI CreateQuestionPanel(RectTransform screen, out Button pauseButton)
        {
            // 85 px tall so it ends at y = 91, above Quill's tallest frame (the victory pose reaches y = 87).
            var panel = CreateImage("Question Panel", screen, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Band(panel.rectTransform, top: true, sideMargin: 4f, edgeMargin: 4f, height: 85f);

            var question = CreateText("Question", panel.rectTransform, 8f, TextAlignmentOptions.Center, Ink);
            question.enableAutoSizing = true;
            question.fontSizeMin = 6f;
            question.fontSizeMax = 8f;
            question.text = "Question text";
            Band(question.rectTransform, top: true, sideMargin: 8f, edgeMargin: 5f, height: 19f);

            // Timer bar, then the current speed bonus and the pause button to its right.
            var timer = CreateRect("Timer", panel.rectTransform);
            Band(timer, top: true, sideMargin: 8f, edgeMargin: 26f, height: 12f);
            var timerFrame = CreateImage("Frame", timer, LoadSprite("UI/Bars/bar_frame.png"));
            timerFrame.type = Image.Type.Sliced;
            Stretch(timerFrame.rectTransform, 0f, 0f);
            timerFrame.rectTransform.offsetMax = new Vector2(-42f, 0f);
            var timerFill = CreateFill(timerFrame.rectTransform, "UI/Bars/bar_fill_time.png");
            // Time Attack's seconds left, at the bar's right end (dark once the clock runs down).
            var clock = CreateText("Clock", timerFrame.rectTransform, 7f, TextAlignmentOptions.Right, Color.white, display: true);
            clock.text = "";
            Stretch(clock.rectTransform, 4f, 0f);
            var speed = CreateText("Speed Bonus", timer, LabelSize, TextAlignmentOptions.Right, Ink, display: true);
            speed.text = "×1.5";
            Place(speed.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(24f, 12f));
            pauseButton = CreateButton("Pause", timer, "II", out _);
            Place((RectTransform)pauseButton.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(14f, 12f));

            var answers = CreateRect("Answers", panel.rectTransform);
            Band(answers, top: false, sideMargin: 8f, edgeMargin: 5f, height: 39f);
            var grid = answers.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(146f, 18f);
            grid.spacing = new Vector2(4f, 3f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var ui = panel.gameObject.AddComponent<QuestionUI>();
            ui.questionText = question;
            ui.timerFill = timerFill;
            ui.speedLabel = speed;
            ui.clockLabel = clock;
            ui.answersRoot = answers.gameObject;
            ui.correctSprite = LoadSprite("UI/Buttons/answer_button_correct.png");
            ui.wrongSprite = LoadSprite("UI/Buttons/answer_button_wrong.png");
            for (int i = 0; i < ui.answerButtons.Length; i++)
            {
                var button = CreateButton($"Answer {i + 1}", answers, $"Answer {i + 1}", out var label, displayLabel: false);
                Stretch(label.rectTransform, 11f, 2f);   // room for the key number on the left, still centred
                // Its keyboard key (1-4), so players find the shortcut; QuestionUI hides these on phones.
                var key = CreateText("Key", button.transform, 6f, TextAlignmentOptions.Center, KeyHintColour, display: true);
                key.text = (i + 1).ToString();
                Place(key.rectTransform, new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(7f, 12f));
                ui.keyHints[i] = key;
                // Drawn over the button but under its label: shows the correct / wrong sprite after answering.
                var feedback = CreateImage("Feedback", button.transform, ui.correctSprite);
                feedback.type = Image.Type.Sliced;
                feedback.raycastTarget = false;
                Stretch(feedback.rectTransform, 0f, 0f);
                feedback.transform.SetSiblingIndex(0);
                feedback.gameObject.SetActive(false);

                ui.answerButtons[i] = button;
                ui.answerLabels[i] = label;
                ui.answerFeedback[i] = feedback;
            }
            return ui;
        }

        /// <summary>
        /// The enemy gimmicks' visuals (GimmickEffects): the ghost's fog (moved onto the answer it hides), the ink blot
        /// on the question text, the winged clock in the gap between the timer bar and the speed bonus, and the
        /// regrowing bubbles, a sprite in the world over the enemy. Their frames come from Docs/make_gimmick_art.py.
        /// </summary>
        static GimmickEffects CreateGimmicks(RectTransform screen, QuestionUI questionUI)
        {
            var effects = CreateRect("Gimmicks", screen).gameObject.AddComponent<GimmickEffects>();
            effects.questionUI = questionUI;
            effects.fogFrames = Frames("VFX/vfx_ghost_fog_6f.png");
            effects.fogClearFrames = Frames("VFX/vfx_ghost_fog_clear_5f.png");
            effects.inkFrames = Frames("VFX/vfx_ink_splat_8f.png");
            effects.speedFrames = Frames("VFX/vfx_speed_clock.png");
            effects.regenFrames = Frames("VFX/vfx_regen.png");

            // Reparented onto the hidden answer's button when it is used.
            effects.fog = CreateImage("Ghost Fog", questionUI.answerButtons[0].transform, effects.fogFrames.FirstOrDefault());
            effects.fog.raycastTarget = false;
            Stretch(effects.fog.rectTransform, 0f, 0f);

            effects.questionArea = questionUI.questionText.rectTransform;
            var inkSize = effects.inkFrames.Length > 0 ? effects.inkFrames[0].rect.size : new Vector2(96f, 28f);
            effects.ink = CreateImage("Ink Blot", effects.questionArea, effects.inkFrames.FirstOrDefault());
            effects.ink.raycastTarget = false;
            Place(effects.ink.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, inkSize);

            // The timer row: its frame ends 42 px from the right, and the right-aligned "×1.5" text reaches about 30 px
            // from it, which leaves a 12 px gap for the clock.
            var timer = questionUI.timerFill.transform.parent.parent;
            effects.speedIcon = CreateImage("Speed Read", timer, effects.speedFrames.FirstOrDefault());
            effects.speedIcon.raycastTarget = false;
            Place(effects.speedIcon.rectTransform, new Vector2(1f, 0.5f), new Vector2(-31f, 0f), new Vector2(12f, 12f));

            effects.regen = new GameObject("Regen").AddComponent<SpriteRenderer>();
            effects.regen.sprite = effects.regenFrames.FirstOrDefault();
            effects.regen.sortingOrder = 13;   // over the enemy (10), like the hit bursts
            return effects;
        }

        /// <summary>A strip's frames in order (by the number after the last _; plain name order puts _10 before _2).</summary>
        static Sprite[] Frames(string artPath)
        {
            var frames = AssetDatabase.LoadAllAssetsAtPath(ArtFolder + artPath).OfType<Sprite>()
                .OrderBy(sprite => int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1), out int n) ? n : 0)
                .ToArray();
            if (frames.Length == 0) Debug.LogError($"BattleSceneBuilder: no frames in {artPath}");
            return frames;
        }

        /// <summary>
        /// The feedback layer (BattleFeel): a rect over the whole screen for damage numbers, the win's flash and
        /// confetti, with the label the numbers are copied from and the hit-burst frames.
        /// </summary>
        static BattleFeel CreateFeel(RectTransform screen, Combatant player, Combatant enemy)
        {
            var layer = CreateRect("Feel", screen);
            Stretch(layer, 0f, 0f);
            var feel = layer.gameObject.AddComponent<BattleFeel>();
            feel.player = player;
            feel.enemy = enemy;
            feel.layer = layer;
            feel.burstFrames = AssetDatabase.LoadAllAssetsAtPath(ArtFolder + "VFX/vfx_hit_burst.png")
                .OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
            if (feel.burstFrames.Length == 0) Debug.LogError("BattleSceneBuilder: no frames in VFX/vfx_hit_burst.png");

            // The logo style (outline and drop shadow) keeps a number readable over any backdrop.
            var number = CreateLogo("Damage Number", layer, "12", Color.white, 10f);
            Place(number, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 14f));
            number.gameObject.SetActive(false);
            feel.numberTemplate = number.GetComponent<TMP_Text>();
            return feel;
        }

        static ResultPanel CreateResultPanel(RectTransform screen, BattleManager battle)
        {
            var panel = CreateImage("Result Panel", screen, LoadSprite("UI/Panels/panel_dark.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 112f));
            // panel_dark is 92% opaque, and with linear blending Quill, the timer and the slots showed through the
            // stats. A second copy inside it (drawn before the text) makes it all but solid, with the same corners.
            var backing = CreateImage("Backing", panel.rectTransform, panel.sprite);
            backing.type = Image.Type.Sliced;
            backing.raycastTarget = false;
            Stretch(backing.rectTransform, 0f, 0f);
            var result = panel.gameObject.AddComponent<ResultPanel>();

            result.title = CreateText("Title", panel.rectTransform, TitleSize, TextAlignmentOptions.Center, Gold, display: true);
            result.title.text = "Stage 1-1 Clear!";
            Band(result.title.rectTransform, top: true, sideMargin: 8f, edgeMargin: 4f, height: 20f);

            var starRow = CreateRect("Stars", panel.rectTransform);
            Band(starRow, top: true, sideMargin: 0f, edgeMargin: 25f, height: 16f);
            result.starFull = LoadSprite("UI/Icons/star_full.png");
            result.starEmpty = LoadSprite("UI/Icons/star_empty.png");
            for (int i = 0; i < result.stars.Length; i++)
            {
                result.stars[i] = CreateImage($"Star {i + 1}", starRow, result.starFull);
                Place(result.stars[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 20f, 0f), new Vector2(16f, 16f));
            }

            result.stats = CreateText("Stats", panel.rectTransform, 6f, TextAlignmentOptions.Center, Color.white);
            result.stats.enableAutoSizing = true;
            result.stats.fontSizeMin = 4f;
            result.stats.fontSizeMax = 6f;
            result.stats.text = "Accuracy 100% (10/10)   Best streak 10\nEnemies 3/3   HP left 100/100\nCoins +45 (total 65)\nStars: clear it, 80% right, half HP left";
            Band(result.stats.rectTransform, top: true, sideMargin: 8f, edgeMargin: 43f, height: 38f);

            // Buttons in a centred row, so the rest close up when Next or Graduate is hidden.
            var buttons = CreateRect("Buttons", panel.rectTransform);
            Band(buttons, top: false, sideMargin: 8f, edgeMargin: 7f, height: 18f);
            var row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 6f;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            Button RowButton(string text, UnityEngine.Events.UnityAction onClick, out TMP_Text label)
            {
                var button = CreateButton(text, buttons, text, out label);
                ((RectTransform)button.transform).sizeDelta = new Vector2(56f, 18f);
                UnityEventTools.AddPersistentListener(button.onClick, onClick);
                return button;
            }
            RowButton("Map", battle.Leave, out result.leaveLabel);   // relabelled "Menu" outside Adventure
            RowButton("Retry", battle.Retry, out _);
            result.nextButton = RowButton("Next Stage", battle.NextStage, out _).gameObject;
            result.graduateButton = RowButton("Graduate!", battle.Graduate, out _).gameObject;

            panel.gameObject.SetActive(false);
            return result;
        }

        /// <summary>
        /// How to Play (Tutorial): a light full-screen dimmer that takes a tap to move on, a glowing outline for what a
        /// lesson is about, and Ma'am Tala's speech bubble (her portrait, name, words, a "Tap to continue" hint and Skip).
        /// </summary>
        static Tutorial CreateTutorial(RectTransform screen, BattleManager battle, HealthBar enemyBar, Button pauseButton)
        {
            var root = CreateRect("Tutorial", screen);
            Stretch(root, 0f, 0f);
            var tutorial = root.gameObject.AddComponent<Tutorial>();
            tutorial.pauseMenu = battle.pauseMenu;
            tutorial.playerBar = (RectTransform)battle.playerBar.transform;
            tutorial.enemyBar = (RectTransform)enemyBar.transform;
            tutorial.questionText = battle.questionUI.questionText.rectTransform;
            tutorial.answers = (RectTransform)battle.questionUI.answersRoot.transform;
            tutorial.timer = (RectTransform)battle.questionUI.timerFill.transform.parent;   // the bar's frame
            tutorial.powerUpSlots = (RectTransform)battle.powerUps.transform;
            tutorial.pauseButton = (RectTransform)pauseButton.transform;
            tutorial.comboMeter = (RectTransform)battle.comboMeter.transform;
            tutorial.poses = new[]
            {
                LoadSprite("UI/Tutorial/owl_talk.png"), LoadSprite("UI/Tutorial/owl_point.png"), LoadSprite("UI/Tutorial/owl_cheer.png"),
            };

            var overlay = CreateRect("Overlay", root);
            Stretch(overlay, 0f, 0f);
            tutorial.overlay = overlay.gameObject;

            // Anywhere on the screen moves the lesson on; it also keeps clicks off the battle.
            var dimmer = CreateImage("Next Area", overlay, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.25f);
            Stretch(dimmer.rectTransform, 0f, 0f);
            tutorial.nextArea = dimmer.gameObject.AddComponent<Button>();
            tutorial.nextArea.transition = Selectable.Transition.None;

            var highlight = CreateImage("Highlight", overlay, LoadSprite("UI/Tutorial/highlight_frame.png"));
            highlight.type = Image.Type.Sliced;
            highlight.raycastTarget = false;
            tutorial.highlight = highlight.rectTransform;

            // Clicks on the bubble fall through to the Next Area, except on Skip.
            var bubble = CreateImage("Bubble", overlay, LoadSprite("UI/Panels/panel_question.png"));
            bubble.type = Image.Type.Sliced;
            bubble.raycastTarget = false;
            Place(bubble.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(240f, 54f));
            tutorial.bubble = bubble.rectTransform;

            tutorial.portrait = CreateImage("Portrait", bubble.rectTransform, tutorial.poses[0]);
            tutorial.portrait.preserveAspect = true;
            tutorial.portrait.raycastTarget = false;
            Place(tutorial.portrait.rectTransform, Vector2.zero, new Vector2(3f, 3f), new Vector2(48f, 48f));

            var name = CreateText("Name", bubble.rectTransform, LabelSize, TextAlignmentOptions.TopLeft,
                new Color32(140, 84, 30, 255), display: true);
            name.text = Tutorial.TeacherName;
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(54f, -5f), new Vector2(120f, 10f));

            tutorial.speech = CreateText("Speech", bubble.rectTransform, 7f, TextAlignmentOptions.TopLeft, Ink);
            tutorial.speech.enableAutoSizing = true;
            tutorial.speech.fontSizeMin = 5f;
            tutorial.speech.fontSizeMax = 7f;
            tutorial.speech.text = "Hello, Quill! I'm Ma'am Tala, your teacher.";
            Stretch(tutorial.speech.rectTransform, 0f, 0f);
            tutorial.speech.rectTransform.offsetMin = new Vector2(54f, 11f);
            tutorial.speech.rectTransform.offsetMax = new Vector2(-8f, -15f);

            tutorial.continueHint = CreateText("Continue", bubble.rectTransform, 5f, TextAlignmentOptions.BottomRight, Ink);
            tutorial.continueHint.text = "Tap to continue";
            Place(tutorial.continueHint.rectTransform, new Vector2(1f, 0f), new Vector2(-7f, 4f), new Vector2(80f, 7f));

            tutorial.skipButton = CreateButton("Skip", bubble.rectTransform, "Skip", out _);
            Place((RectTransform)tutorial.skipButton.transform, new Vector2(1f, 1f), new Vector2(-5f, -4f), new Vector2(32f, 12f));

            overlay.gameObject.SetActive(false);
            return tutorial;
        }

        /// <summary>
        /// Pause screen: a full-screen dimmer (which also blocks clicks on the battle) holding a panel with the
        /// last question's solution and Resume / Settings / Quit buttons. PauseMenu sits on an always-active parent so Esc works.
        /// </summary>
        static PauseMenu CreatePauseMenu(RectTransform screen, Button pauseButton, BattleManager battle)
        {
            var root = CreateRect("Pause", screen);
            Stretch(root, 0f, 0f);
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu.pauseButton = pauseButton;
            menu.hiddenWhilePaused = new[]
            {
                battle.questionUI.gameObject.AddComponent<CanvasGroup>(),
                battle.powerUps.gameObject.AddComponent<CanvasGroup>(),
            };

            var overlay = CreateImage("Overlay", root, null);
            overlay.color = new Color(0.05f, 0.04f, 0.1f, 0.9f);
            Stretch(overlay.rectTransform, 0f, 0f);
            menu.overlay = overlay.gameObject;

            var panel = CreateImage("Panel", overlay.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 132f));

            var title = CreateText("Title", panel.rectTransform, TitleSize, TextAlignmentOptions.Center, Ink, display: true);
            title.text = "Paused";
            Band(title.rectTransform, top: true, sideMargin: 8f, edgeMargin: 4f, height: 20f);

            menu.lastQuestionText = CreateText("Last Question", panel.rectTransform, 7f, TextAlignmentOptions.Top, Ink);
            menu.lastQuestionText.enableAutoSizing = true;
            menu.lastQuestionText.fontSizeMin = 5f;
            menu.lastQuestionText.fontSizeMax = 7f;
            menu.lastQuestionText.text = "Answer a question and its solution will show here.";
            Band(menu.lastQuestionText.rectTransform, top: true, sideMargin: 12f, edgeMargin: 26f, height: 74f);

            var resume = CreateButton("Resume", panel.rectTransform, "Resume", out _);
            Place((RectTransform)resume.transform, new Vector2(0.5f, 0f), new Vector2(-76f, 8f), new Vector2(68f, 18f));
            UnityEventTools.AddPersistentListener(resume.onClick, menu.Resume);
            var settings = CreateButton("Settings", panel.rectTransform, "Settings", out _);
            Place((RectTransform)settings.transform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(68f, 18f));
            UnityEventTools.AddPersistentListener(settings.onClick, menu.OpenSettings);
            var quit = CreateButton("Quit", panel.rectTransform, "Quit", out _);
            Place((RectTransform)quit.transform, new Vector2(0.5f, 0f), new Vector2(76f, 8f), new Vector2(68f, 18f));
            UnityEventTools.AddPersistentListener(quit.onClick, battle.Quit);

            overlay.gameObject.SetActive(false);
            menu.settings = CreateSettingsPanel(root, mainMenu: false);   // over the pause panel
            return menu;
        }
    }
}

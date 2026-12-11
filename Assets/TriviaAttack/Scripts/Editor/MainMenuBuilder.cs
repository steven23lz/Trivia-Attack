using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static TriviaAttack.SceneBuilderKit;

namespace TriviaAttack
{
    /// <summary>
    /// Tools > TriviaAttack > Build Main Menu Scene generates the title screen: a banner with the logo, Quill,
    /// a grid of mode cards with icons (Boss Rush locked until graduation), a progress card, "Press any key to start"
    /// over the cards, the settings gear, and the subject picker for Practice and Time Attack. It is listed first in
    /// the build settings, so builds start here. Rebuilding replaces the scene.
    /// </summary>
    public static class MainMenuBuilder
    {
        const string ScenePath = "Assets/TriviaAttack/Scenes/MainMenu.unity";
        static readonly Vector2 CardSize = new Vector2(102f, 32f);

        [MenuItem("Tools/TriviaAttack/Build Main Menu Scene", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build Main Menu Scene")]
        static void BuildFromMenu() => BuildScene(ScenePath, Build);

        internal static void Build()
        {
            var campaign = GameDataBuilder.LoadOrCreateCampaign();

            var scene = NewScene();
            CreateCamera();
            CreateGlobalLight();
            // A sunny school campus from the asset generator (Docs/make_menu_art.py), its grass where Quill stands.
            CreateBackground(LoadSprite("Backgrounds/title_school/title_school_sky.png"), null, null);
            // Twice his size (an exact 2x keeps the pixels square), on the grass at the left.
            var quill = CreateQuill(World(60, GroundY - QuillFeet * 2));
            quill.transform.localScale = Vector3.one * 2f;

            var screen = CreateCanvas();
            var menu = new GameObject("Main Menu").AddComponent<MainMenu>();
            menu.campaign = campaign;
            menu.quill = quill;

            CreateBanner(screen);

            // Two columns of mode cards right of Quill: Adventure, Practice / Time Attack, Survival / Boss Rush, progress.
            var cards = CreateRect("Modes", screen);
            Place(cards, Vector2.zero, new Vector2(104f, 32f), new Vector2(2 * CardSize.x + 4f, 3 * CardSize.y + 6f));
            menu.modes = cards.gameObject.AddComponent<CanvasGroup>();   // hidden by MainMenu until the first press
            Vector2 Cell(int column, int row) => new Vector2(column * (CardSize.x + 4f), (2 - row) * (CardSize.y + 3f));
            ModeCard(cards, Cell(0, 0), "Adventure", "World map, stars, coins and a boss.", "UI/SubjectIcons/subject_geography.png", menu.PlayAdventure);
            ModeCard(cards, Cell(1, 0), "Subject Practice", "Study one subject. No timer, no game over.", "PowerUps/powerup_hint_bulb.png", menu.OpenPractice);
            ModeCard(cards, Cell(0, 1), "Time Attack", $"{GameRules.TimeAttackSeconds:0} seconds. Score by damage, best per subject.", "PowerUps/powerup_extra_time.png", menu.OpenTimeAttack);
            menu.survivalCaption = ModeCard(cards, Cell(1, 1), "Survival", "Endless waves that get harder. Heal only from drops.", "PowerUps/powerup_extra_life.png", menu.PlaySurvival).description;
            // Locked here; MainMenu unlocks it once the player has graduated.
            (menu.bossRushCard, menu.bossRushCaption, menu.bossRushLock) = ModeCard(cards, Cell(0, 2), "Boss Rush",
                "Graduate to unlock: every boss, back to back.", "PowerUps/powerup_double_damage.png", menu.PlayBossRush, locked: true);
            CreateProgressCard(cards, Cell(1, 2), menu);

            // Where the cards will be, until the first press: on a dark plate so it reads over the schoolhouse.
            var plate = CreateImage("Press Start", screen, LoadSprite("UI/Panels/panel_dark.png"));
            plate.type = Image.Type.Sliced;
            Place(plate.rectTransform, Vector2.zero, new Vector2(133f, 69f), new Vector2(150f, 22f));
            menu.pressStart = plate.gameObject;
            menu.pressStartText = CreateLogo("Label", plate.rectTransform, "Press any key to start", Color.white, 12f).GetComponent<TMP_Text>();
            Stretch(menu.pressStartText.rectTransform, 6f, 2f);

            var gear = CreateButton("Settings Button", screen, "", out _);
            Place((RectTransform)gear.transform, Vector2.one, new Vector2(-4f, -4f), new Vector2(22f, 22f));
            var gearIcon = CreateImage("Icon", gear.transform, LoadSprite("UI/Icons/gear.png"));
            gearIcon.raycastTarget = false;
            Place(gearIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            UnityEventTools.AddPersistentListener(gear.onClick, menu.OpenSettings);

            // How to Play: the first stage with Ma'am Tala's lessons (Tutorial), left of the gear.
            var help = CreateButton("How To Play Button", screen, "?", out var helpLabel);
            helpLabel.fontSize = helpLabel.fontSizeMax = 14f;
            Place((RectTransform)help.transform, Vector2.one, new Vector2(-28f, -4f), new Vector2(22f, 22f));
            UnityEventTools.AddPersistentListener(help.onClick, menu.HowToPlay);

            var creditsButton = CreateButton("Credits Button", screen, "Credits", out _);
            Place((RectTransform)creditsButton.transform, new Vector2(0f, 1f), new Vector2(4f, -4f), new Vector2(46f, 22f));
            UnityEventTools.AddPersistentListener(creditsButton.onClick, menu.OpenCredits);

            CreateTitlePlate(screen, menu);
            GameDataBuilder.LoadOrCreateBadgeCatalog();   // badge icons for the hall and the badge pop-up
            CreatePicker(screen, menu);   // after the menu, so its dimmer covers it
            menu.honours = CreateHonoursHall(screen, campaign);
            menu.settings = CreateSettingsPanel(screen, mainMenu: true);
            menu.credits = CreateCredits(screen);   // covers the whole screen
            menu.exitDialog = CreateExitDialog(screen, menu);   // last: over everything
            SaveScene(scene, ScenePath);
        }

        /// <summary>
        /// The credits (CreditsPanel) on an opaque dark screen: a ScrollRect whose content has the Unggois Corporation
        /// logo and name at the top and the text from Resources/Credits.txt below, a slim scrollbar on the right, and a
        /// Close button.
        /// </summary>
        static CreditsPanel CreateCredits(RectTransform screen)
        {
            var backdrop = CreateImage("Credits", screen, null);
            backdrop.color = new Color(0.03f, 0.03f, 0.06f, 1f);
            Stretch(backdrop.rectTransform, -2f, -2f);   // a little past the screen's edges, so the menu can't peek through
            var credits = backdrop.gameObject.AddComponent<CreditsPanel>();

            var viewport = CreateRect("Viewport", backdrop.rectTransform);
            Stretch(viewport, 0f, 0f);
            viewport.offsetMin = new Vector2(20f, 26f);    // above the Close button
            viewport.offsetMax = new Vector2(-20f, -6f);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Invisible, but catches drags and the mouse wheel anywhere in the view.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            var roll = CreateRect("Roll", viewport);
            Place(roll, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(270f, 400f));
            credits.roll = roll;

            var logo = CreateImage("Logo", roll, LoadSprite(IntroBuilder.LogoPath));
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            Place(logo.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(56f, 56f));
            var company = CreateLogo("Company", roll, "UNGGOIS CORPORATION", Gold, 14f);
            Place(company, new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(260f, 18f));

            credits.header = 84f;
            credits.text = CreateText("Text", roll, 7f, TextAlignmentOptions.Top, Color.white);
            credits.text.text = "Credits";
            Place(credits.text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -credits.header), new Vector2(270f, 300f));

            // A 4 px track on the right with a gold handle; dragging it scrolls too.
            var track = CreateImage("Scrollbar", backdrop.rectTransform, null);
            track.color = new Color(1f, 1f, 1f, 0.12f);
            track.rectTransform.anchorMin = new Vector2(1f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 1f);
            track.rectTransform.offsetMin = new Vector2(-12f, 26f);
            track.rectTransform.offsetMax = new Vector2(-8f, -6f);
            var slidingArea = CreateRect("Sliding Area", track.rectTransform);
            Stretch(slidingArea, 0f, 0f);
            var handle = CreateImage("Handle", slidingArea, null);
            handle.color = Gold;
            Stretch(handle.rectTransform, 0f, 0f);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = roll;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.scrollSensitivity = 3f;   // reference pixels per wheel step, times the input module's 6
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            credits.scroll = scroll;

            var close = CreateButton("Close", backdrop.rectTransform, "Close", out _);
            Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(-6f, 5f), new Vector2(50f, 16f));
            UnityEventTools.AddPersistentListener(close.onClick, credits.Close);

            backdrop.gameObject.SetActive(false);
            return credits;
        }

        /// <summary>"Exit Trivia Attack?" with Exit and Stay on a dimmer, hidden (Android's back button opens it).</summary>
        static GameObject CreateExitDialog(RectTransform screen, MainMenu menu)
        {
            var dimmer = CreateImage("Exit Dialog", screen, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.8f);
            Stretch(dimmer.rectTransform, -2f, -2f);
            var panel = CreateImage("Panel", dimmer.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 74f));
            var title = CreateText("Title", panel.rectTransform, 12f, TextAlignmentOptions.Center, Ink, display: true);
            title.text = "Exit Trivia Attack?";
            Band(title.rectTransform, top: true, sideMargin: 8f, edgeMargin: 8f, height: 16f);
            var note = CreateText("Note", panel.rectTransform, 6.5f, TextAlignmentOptions.Center, Ink);
            note.text = "Your progress is saved.";
            Band(note.rectTransform, top: true, sideMargin: 8f, edgeMargin: 27f, height: 10f);
            var exit = CreateButton("Exit", panel.rectTransform, "Exit", out _);
            Place((RectTransform)exit.transform, new Vector2(0.5f, 0f), new Vector2(-40f, 8f), new Vector2(70f, 18f));
            UnityEventTools.AddPersistentListener(exit.onClick, menu.ConfirmExit);
            var stay = CreateButton("Stay", panel.rectTransform, "Stay", out _);
            Place((RectTransform)stay.transform, new Vector2(0.5f, 0f), new Vector2(40f, 8f), new Vector2(70f, 18f));
            UnityEventTools.AddPersistentListener(stay.onClick, menu.CancelExit);
            dimmer.gameObject.SetActive(false);
            return dimmer.gameObject;
        }

        /// <summary>A cream sign at the top holding the logo and a tagline, so they read clearly over the sky.</summary>
        static void CreateBanner(RectTransform screen)
        {
            var banner = CreateImage("Banner", screen, LoadSprite("UI/Panels/panel_question.png"));
            banner.type = Image.Type.Sliced;
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(212f, 38f));

            var logo = CreateLogo("Logo", banner.rectTransform, "TRIVIA ATTACK", Gold);
            Band(logo, top: true, sideMargin: 6f, edgeMargin: 4f, height: 22f);

            var tagline = CreateText("Tagline", banner.rectTransform, 6f, TextAlignmentOptions.Center, Ink);
            tagline.text = "Answer right to attack. Learn your way to graduation!";
            Band(tagline.rectTransform, top: true, sideMargin: 8f, edgeMargin: 27f, height: 8f);
        }

        /// <summary>
        /// A mode button: icon on the left, name and a one-line description on the right, and a lock over the icon,
        /// shown (with the button disabled) when locked.
        /// </summary>
        static (Button card, TMP_Text description, GameObject lockIcon) ModeCard(RectTransform parent, Vector2 position,
            string title, string caption, string icon, UnityAction onClick, bool locked = false)
        {
            var card = CreateButton(title, parent, title, out var name);
            Place((RectTransform)card.transform, Vector2.zero, position, CardSize);
            name.alignment = TextAlignmentOptions.Left;
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(38f, -4f), new Vector2(62f, 10f));

            var image = CreateImage("Icon", card.transform, LoadSprite(icon));
            image.raycastTarget = false;
            Place(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(32f, 32f));

            var description = CreateText("Description", card.transform, 5f, TextAlignmentOptions.TopLeft, Ink);
            description.enableAutoSizing = true;
            description.fontSizeMin = 4f;
            description.fontSizeMax = 5f;
            description.text = caption;
            Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(38f, 3f), new Vector2(60f, 14f));

            UnityEventTools.AddPersistentListener(card.onClick, onClick);
            var lockIcon = CreateImage("Lock", card.transform, LoadSprite("UI/Icons/lock.png"));
            lockIcon.raycastTarget = false;
            Place(lockIcon.rectTransform, new Vector2(0f, 0f), new Vector2(22f, 0f), new Vector2(16f, 16f));
            card.interactable = !locked;
            lockIcon.gameObject.SetActive(locked);
            return (card, description, lockIcon.gameObject);
        }

        /// <summary>
        /// A dark card with the player's stars and coins, and a line with Graduated! (once earned) and the Honours
        /// count. Tapping it opens the Honours Hall.
        /// </summary>
        static void CreateProgressCard(RectTransform parent, Vector2 position, MainMenu menu)
        {
            var card = CreateImage("Progress", parent, LoadSprite("UI/Panels/panel_dark.png"));
            card.type = Image.Type.Sliced;
            Place(card.rectTransform, Vector2.zero, position, CardSize);
            var open = card.gameObject.AddComponent<Button>();
            open.targetGraphic = card;
            UnityEventTools.AddPersistentListener(open.onClick, menu.OpenHonours);

            TMP_Text Counter(string iconPath, float x, string placeholder)
            {
                var icon = CreateImage("Icon", card.rectTransform, LoadSprite(iconPath));
                Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(x, -4f), new Vector2(16f, 16f));
                var amount = CreateText("Amount", card.rectTransform, LabelSize, TextAlignmentOptions.Left, Color.white, display: true);
                amount.text = placeholder;
                Place(amount.rectTransform, new Vector2(0f, 1f), new Vector2(x + 18f, -7f), new Vector2(30f, 10f));
                return amount;
            }
            menu.starsText = Counter("UI/Icons/star_full.png", 6f, "0/18");
            menu.coinsText = Counter("UI/Icons/coin.png", 54f, "20");

            menu.honoursLine = CreateText("Honours", card.rectTransform, 7f, TextAlignmentOptions.Center, Color.white, display: true);
            menu.honoursLine.text = "Honours 0/20  >";
            Place(menu.honoursLine.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(96f, 10f));
        }

        /// <summary>Quill's title from his first worn badge, on a dark plate on the ground under him.</summary>
        static void CreateTitlePlate(RectTransform screen, MainMenu menu)
        {
            var plate = CreateImage("Title Plate", screen, LoadSprite("UI/Panels/panel_dark.png"));
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            Place(plate.rectTransform, Vector2.zero, new Vector2(8f, 5f), new Vector2(112f, 14f));
            menu.titlePlate = plate.gameObject;
            menu.titleText = CreateText("Title", plate.rectTransform, 7f, TextAlignmentOptions.Center, Gold, display: true);
            menu.titleText.text = "Quill, Math Genius";
            Stretch(menu.titleText.rectTransform, 5f, 1f);
        }

        /// <summary>
        /// The Honours Hall (HonoursHall) on a dimmer, hidden: title and count, the worn badges' slots with a hint,
        /// an 11 x 2 grid of every badge (a lock until earned, a star when worn), and the chosen badge's requirement,
        /// progress bar, perk and Wear button.
        /// </summary>
        static HonoursHall CreateHonoursHall(RectTransform screen, CampaignData campaign)
        {
            var dimmer = CreateImage("Honours Hall", screen, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.8f);
            Stretch(dimmer.rectTransform, -2f, -2f);
            var hall = dimmer.gameObject.AddComponent<HonoursHall>();
            hall.campaign = campaign;

            var panel = CreateImage("Panel", dimmer.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(306f, 172f));
            var p = panel.rectTransform;
            var topLeft = new Vector2(0f, 1f);

            var title = CreateText("Title", p, TitleSize, TextAlignmentOptions.Left, Ink, display: true);
            title.text = "Honours Hall";
            Place(title.rectTransform, topLeft, new Vector2(10f, -3f), new Vector2(150f, 20f));
            hall.countText = CreateText("Count", p, 7f, TextAlignmentOptions.Right, Ink, display: true);
            hall.countText.text = "0/20 earned";
            Place(hall.countText.rectTransform, Vector2.one, new Vector2(-26f, -8f), new Vector2(80f, 11f));
            var close = CreateButton("Close", p, "X", out _);
            Place((RectTransform)close.transform, Vector2.one, new Vector2(-6f, -6f), new Vector2(16f, 14f));
            UnityEventTools.AddPersistentListener(close.onClick, hall.Close);

            var wearing = CreateText("Wearing", p, 7f, TextAlignmentOptions.Left, Ink, display: true);
            wearing.text = "Wearing";
            Place(wearing.rectTransform, topLeft, new Vector2(10f, -31f), new Vector2(40f, 10f));
            hall.slots = new Button[3];
            hall.slotIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                hall.slots[i] = CreateButton($"Slot {i + 1}", p, "", out _);
                Place((RectTransform)hall.slots[i].transform, topLeft, new Vector2(50f + i * 26f, -22f), new Vector2(24f, 28f));
                hall.slotIcons[i] = CreateImage("Icon", hall.slots[i].transform, null);
                hall.slotIcons[i].preserveAspect = true;
                hall.slotIcons[i].raycastTarget = false;
                Stretch(hall.slotIcons[i].rectTransform, 3f, 2f);
            }
            hall.hint = CreateText("Hint", p, 5.5f, TextAlignmentOptions.Left, new Color(0.35f, 0.33f, 0.45f));
            hall.hint.enableAutoSizing = true;
            hall.hint.fontSizeMin = 4.5f;
            hall.hint.fontSizeMax = 5.5f;
            hall.hint.text = "Perks work in Adventure, Survival and Boss Rush.";
            Place(hall.hint.rectTransform, topLeft, new Vector2(132f, -24f), new Vector2(164f, 24f));

            int count = Badges.All.Length;
            hall.cells = new Button[count];
            hall.cellIcons = new Image[count];
            hall.cellLocks = new Image[count];
            hall.cellWornMarks = new Image[count];
            hall.cellNormal = LoadSprite("UI/Buttons/answer_button_normal.png");
            hall.cellSelected = LoadSprite("UI/Buttons/answer_button_correct.png");
            for (int i = 0; i < count; i++)
            {
                var cell = CreateButton($"Badge {Badges.All[i].id}", p, "", out _);
                Place((RectTransform)cell.transform, topLeft, new Vector2(10f + (i % 11) * 26f, -52f - (i / 11) * 33f), new Vector2(25f, 31f));
                hall.cells[i] = cell;
                hall.cellIcons[i] = CreateImage("Icon", cell.transform, LoadSprite($"UI/Badges/badge_{Badges.All[i].id}.png"));
                hall.cellIcons[i].preserveAspect = true;
                hall.cellIcons[i].raycastTarget = false;
                Place(hall.cellIcons[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(21f, 25f));
                hall.cellLocks[i] = CreateImage("Lock", cell.transform, LoadSprite("UI/Icons/lock.png"));
                hall.cellLocks[i].raycastTarget = false;
                Place(hall.cellLocks[i].rectTransform, new Vector2(1f, 0f), new Vector2(-1f, 1f), new Vector2(8f, 8f));
                hall.cellWornMarks[i] = CreateImage("Worn", cell.transform, LoadSprite("UI/Icons/star_full.png"));
                hall.cellWornMarks[i].raycastTarget = false;
                Place(hall.cellWornMarks[i].rectTransform, topLeft, new Vector2(1f, -1f), new Vector2(8f, 8f));
            }

            hall.badgeName = CreateText("Name", p, 10f, TextAlignmentOptions.Left, Ink, display: true);
            hall.badgeName.text = "Math Genius";
            Place(hall.badgeName.rectTransform, topLeft, new Vector2(10f, -119f), new Vector2(210f, 12f));
            hall.requirement = CreateText("Requirement", p, 6.5f, TextAlignmentOptions.Left, Ink);
            hall.requirement.enableAutoSizing = true;
            hall.requirement.fontSizeMin = 5f;
            hall.requirement.fontSizeMax = 6.5f;
            hall.requirement.text = "Answer 150 Math questions right.";
            Place(hall.requirement.rectTransform, topLeft, new Vector2(10f, -132f), new Vector2(212f, 9f));
            var bar = CreateImage("Progress", p, LoadSprite("UI/Bars/bar_frame.png"));
            bar.type = Image.Type.Sliced;
            Place(bar.rectTransform, topLeft, new Vector2(10f, -143f), new Vector2(96f, 8f));
            hall.progressFill = CreateImage("Fill", bar.rectTransform, LoadSprite("UI/Bars/bar_fill_combo.png"));
            hall.progressFill.type = Image.Type.Filled;
            hall.progressFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(hall.progressFill.rectTransform, 2f, 2f);
            hall.progressText = CreateText("Progress Text", p, 6.5f, TextAlignmentOptions.Left, Ink, display: true);
            hall.progressText.text = "0/150";
            Place(hall.progressText.rectTransform, topLeft, new Vector2(110f, -142f), new Vector2(80f, 10f));
            hall.perk = CreateText("Perk", p, 6.5f, TextAlignmentOptions.Left, new Color32(46, 125, 50, 255));
            hall.perk.enableAutoSizing = true;
            hall.perk.fontSizeMin = 5f;
            hall.perk.fontSizeMax = 6.5f;
            hall.perk.text = "Perk: +25% damage on Math questions.";
            Place(hall.perk.rectTransform, topLeft, new Vector2(10f, -155f), new Vector2(212f, 10f));
            hall.equipButton = CreateButton("Wear", p, "Wear", out hall.equipLabel);
            Place((RectTransform)hall.equipButton.transform, Vector2.one, new Vector2(-10f, -130f), new Vector2(64f, 18f));

            dimmer.gameObject.SetActive(false);
            return hall;
        }

        /// <summary>
        /// A dimmer holding the subject picker shared by Practice and Time Attack: seven subject buttons with
        /// their icons (the last is Mixed), a row of four difficulty buttons (Adaptive first; Practice only), a line
        /// describing the choice, and Start / Back.
        /// </summary>
        static void CreatePicker(RectTransform screen, MainMenu menu)
        {
            var dimmer = CreateImage("Subject Picker", screen, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.75f);
            Stretch(dimmer.rectTransform, 0f, 0f);
            menu.pickerPanel = dimmer.gameObject;

            var panel = CreateImage("Panel", dimmer.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 140f));

            menu.pickerTitle = CreateText("Title", panel.rectTransform, TitleSize, TextAlignmentOptions.Center, Ink, display: true);
            menu.pickerTitle.text = "Subject Practice";
            Band(menu.pickerTitle.rectTransform, top: true, sideMargin: 8f, edgeMargin: 3f, height: 20f);

            menu.normalSprite = LoadSprite("UI/Buttons/answer_button_normal.png");
            menu.selectedSprite = LoadSprite("UI/Buttons/answer_button_correct.png");

            menu.subjectButtons = new Button[MainMenu.Subjects.Length];
            for (int i = 0; i < MainMenu.Subjects.Length; i++)
            {
                string id = MainMenu.Subjects[i];
                var button = CreateButton(GameRules.Title(id), panel.rectTransform, GameRules.Title(id), out var label, displayLabel: false);
                Place((RectTransform)button.transform, new Vector2(0.5f, 1f),
                    new Vector2((i - (MainMenu.Subjects.Length - 1) / 2f) * 38f, -24f), new Vector2(34f, 42f));
                var icon = CreateImage("Icon", button.transform, LoadSprite($"UI/SubjectIcons/subject_{id}.png"));
                icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(32f, 32f));
                label.fontSizeMax = 5f;
                label.fontSizeMin = 4f;
                Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(34f, 8f));
                menu.subjectButtons[i] = button;
            }

            var levelRow = CreateRect("Levels", panel.rectTransform);
            Stretch(levelRow, 0f, 0f);
            menu.levelRow = levelRow.gameObject;
            menu.levelButtons = new Button[MainMenu.Levels.Length];
            for (int i = 0; i < MainMenu.Levels.Length; i++)
            {
                string levelName = GameRules.Title(MainMenu.Levels[i]);
                var button = CreateButton(levelName, levelRow, levelName, out _);
                Place((RectTransform)button.transform, new Vector2(0.5f, 1f),
                    new Vector2((i - (MainMenu.Levels.Length - 1) / 2f) * 56f, -72f), new Vector2(50f, 16f));
                menu.levelButtons[i] = button;
            }

            menu.pickerChoice = CreateText("Choice", panel.rectTransform, 6f, TextAlignmentOptions.Center, Ink);
            menu.pickerChoice.enableAutoSizing = true;
            menu.pickerChoice.fontSizeMin = 4f;
            menu.pickerChoice.fontSizeMax = 6f;
            menu.pickerChoice.text = "Math: questions that get harder as you answer right. No timer and no game over.";
            Band(menu.pickerChoice.rectTransform, top: true, sideMargin: 10f, edgeMargin: 94f, height: 12f);

            var back = CreateButton("Back", panel.rectTransform, "Back", out _);
            Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(-40f, 8f), new Vector2(70f, 18f));
            UnityEventTools.AddPersistentListener(back.onClick, menu.ClosePicker);
            var start = CreateButton("Start", panel.rectTransform, "Start", out _);
            Place((RectTransform)start.transform, new Vector2(0.5f, 0f), new Vector2(40f, 8f), new Vector2(70f, 18f));
            UnityEventTools.AddPersistentListener(start.onClick, menu.StartPicked);

            dimmer.gameObject.SetActive(false);
        }
    }
}

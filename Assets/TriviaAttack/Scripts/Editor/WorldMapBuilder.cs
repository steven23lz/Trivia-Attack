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
    /// Tools > TriviaAttack > Build World Map Scene generates the WorldMap scene: a world's stages as buttons
    /// along a path over its backdrop, arrows to switch worlds, Quill, the stage info panel with Play, coins, the
    /// shop, and Menu. Rebuilding replaces the scene.
    /// </summary>
    public static class WorldMapBuilder
    {
        const string ScenePath = "Assets/TriviaAttack/Scenes/WorldMap.unity";
        const float StageButtonSize = 22f;

        [MenuItem("Tools/TriviaAttack/Build World Map Scene", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build World Map Scene")]
        static void BuildFromMenu() => BuildScene(ScenePath, Build);

        internal static void Build()
        {
            var campaign = GameDataBuilder.LoadOrCreateCampaign();
            var first = campaign.Stages[0];

            var scene = NewScene();
            CreateCamera();
            CreateGlobalLight();
            var background = CreateBackground(first.sky, first.far, first.ground);   // WorldMap swaps in each world's

            var screen = CreateCanvas();
            var map = new GameObject("World Map").AddComponent<WorldMap>();
            map.campaign = campaign;
            map.backgroundLayers = background;

            CreateTopBar(screen, map);
            CreateStagePath(screen, map);
            CreateInfoPanel(screen, map);
            map.shop = CreateShop(screen, campaign);   // last, so its dimmer covers the map

            SaveScene(scene, ScenePath);
        }

        /// <summary>Stage button centres in reference pixels: evenly spaced left to right, zigzagging over the hills.</summary>
        static Vector2 StageSpot(int index, int count) =>
            new Vector2(Mathf.Round(36f + index * 248f / Mathf.Max(1, count - 1)), index % 2 == 0 ? 64f : 86f);

        static void CreateTopBar(RectTransform screen, WorldMap map)
        {
            // The world's name between < and > (switch worlds), between the buttons on the left (which end at
            // x = 136) and the coins on the right (x 262 to 310, inside the plate's 8 px border), on a plate so they
            // read over busy backdrops.
            var plate = CreateImage("Top Plate", screen, LoadSprite("UI/Panels/panel_question.png"));
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0f, 1f), new Vector2(137f, -2f), new Vector2(181f, 20f));
            map.previousWorldButton = CreateButton("Previous World", screen, "<", out _);
            Place((RectTransform)map.previousWorldButton.transform, new Vector2(0f, 1f), new Vector2(140f, -4f), new Vector2(14f, 14f));
            map.worldTitle = CreateText("Title", screen, LabelSize, TextAlignmentOptions.Center, Ink, display: true);
            map.worldTitle.text = map.campaign.worlds[0].displayName;
            Place(map.worldTitle.rectTransform, new Vector2(0f, 1f), new Vector2(155f, -5f), new Vector2(90f, 12f));
            map.nextWorldButton = CreateButton("Next World", screen, ">", out _);
            Place((RectTransform)map.nextWorldButton.transform, new Vector2(0f, 1f), new Vector2(246f, -4f), new Vector2(14f, 14f));

            var menu = CreateButton("Menu", screen, "Menu", out _);
            Place((RectTransform)menu.transform, new Vector2(0f, 1f), new Vector2(4f, -4f), new Vector2(36f, 14f));
            UnityEventTools.AddPersistentListener(menu.onClick, map.OpenMenu);

            var shop = CreateButton("Shop", screen, "Shop", out _);
            Place((RectTransform)shop.transform, new Vector2(0f, 1f), new Vector2(44f, -4f), new Vector2(36f, 14f));
            UnityEventTools.AddPersistentListener(shop.onClick, map.OpenShop);

            var graduation = CreateButton("Graduation", screen, "Graduation", out _);
            Place((RectTransform)graduation.transform, new Vector2(0f, 1f), new Vector2(84f, -4f), new Vector2(52f, 14f));
            UnityEventTools.AddPersistentListener(graduation.onClick, map.OpenGraduation);
            map.graduationButton = graduation.gameObject;

            map.coinsText = CreateCoinCounter(screen, "Coins", new Vector2(-10f, -3f));
        }

        /// <summary>
        /// A coin icon and amount, pinned to the top-right corner of parent. The amount has room for five digits
        /// (and shrinks to fit beyond that), right-aligned against the counter's right edge.
        /// </summary>
        static TMP_Text CreateCoinCounter(RectTransform parent, string name, Vector2 offset)
        {
            var root = CreateRect(name, parent);
            Place(root, new Vector2(1f, 1f), offset, new Vector2(48f, 16f));
            var icon = CreateImage("Icon", root, LoadSprite("UI/Icons/coin.png"));
            Place(icon.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            var amount = CreateText("Amount", root, LabelSize, TextAlignmentOptions.Right, Ink, display: true);
            amount.text = "0";
            Place(amount.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(30f, 14f));
            return amount;
        }

        /// <summary>
        /// One button per stage of the biggest world, joined by a dotted path; WorldMap labels them for the world
        /// it shows and hides the ones a smaller world doesn't use.
        /// </summary>
        static void CreateStagePath(RectTransform screen, WorldMap map)
        {
            var stages = map.campaign.worlds.OrderByDescending(w => w.stages.Length).First().stages;
            int count = stages.Length;

            // Dotted path between neighbouring stages, drawn first so the buttons sit on top.
            var path = CreateRect("Path", screen);
            Stretch(path, 0f, 0f);
            for (int i = 0; i + 1 < count; i++)
            {
                Vector2 from = StageSpot(i, count), to = StageSpot(i + 1, count);
                float length = Vector2.Distance(from, to);
                for (float d = StageButtonSize / 2f + 3f; d < length - StageButtonSize / 2f - 2f; d += 6f)
                {
                    var dot = CreateImage("Dot", path, null);
                    dot.color = new Color(Ink.r, Ink.g, Ink.b, 0.6f);
                    dot.raycastTarget = false;
                    Vector2 p = Vector2.Lerp(from, to, d / length);
                    Place(dot.rectTransform, Vector2.zero, new Vector2(Mathf.Round(p.x) - 1f, Mathf.Round(p.y) - 1f), new Vector2(2f, 2f));
                }
            }

            map.openSprite = LoadSprite("UI/Buttons/answer_button_normal.png");
            map.clearedSprite = LoadSprite("UI/Buttons/answer_button_correct.png");
            map.stageButtons = new Button[count];
            map.stageLabels = new TMP_Text[count];
            map.stageLocks = new Image[count];
            map.quillSpots = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = StageSpot(i, count);
                string name = stages[i].displayName;
                var button = CreateButton($"Stage {name}", screen, name.Substring(name.IndexOf('-') + 1), out var label);
                Place((RectTransform)button.transform, Vector2.zero, spot - Vector2.one * (StageButtonSize / 2f),
                    new Vector2(StageButtonSize, StageButtonSize));

                var lockIcon = CreateImage("Lock", button.transform, LoadSprite("UI/Icons/lock.png"));
                lockIcon.raycastTarget = false;
                lockIcon.enabled = false;
                Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));

                map.stageButtons[i] = button;
                map.stageLabels[i] = label;
                map.stageLocks[i] = lockIcon;
                // Quill stands on top of the button: his feet on its top edge.
                map.quillSpots[i] = World(spot.x, spot.y + StageButtonSize / 2f - QuillFeet);
            }

            map.quill = CreateQuill(map.quillSpots[0]);
        }

        /// <summary>Bottom panel: the selected stage's name, best stars, enemies and questions, and Play.</summary>
        static void CreateInfoPanel(RectTransform screen, WorldMap map)
        {
            var panel = CreateImage("Stage Info", screen, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Band(panel.rectTransform, top: false, sideMargin: 4f, edgeMargin: 4f, height: 44f);

            map.stageTitle = CreateText("Stage", panel.rectTransform, LabelSize, TextAlignmentOptions.Left, Ink, display: true);
            map.stageTitle.text = "Stage 1-1";
            Place(map.stageTitle.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -5f), new Vector2(72f, 12f));

            map.starFull = LoadSprite("UI/Icons/star_full.png");
            map.starEmpty = LoadSprite("UI/Icons/star_empty.png");
            for (int i = 0; i < map.stars.Length; i++)
            {
                map.stars[i] = CreateImage($"Star {i + 1}", panel.rectTransform, map.starEmpty);
                Place(map.stars[i].rectTransform, new Vector2(0f, 1f), new Vector2(8f + i * 18f, -20f), new Vector2(16f, 16f));
            }

            map.stageDetails = CreateText("Details", panel.rectTransform, 6f, TextAlignmentOptions.Left, Ink);
            map.stageDetails.enableAutoSizing = true;
            map.stageDetails.fontSizeMin = 4f;
            map.stageDetails.fontSizeMax = 6f;
            map.stageDetails.text = "Typo Slime ×3\nMath, English · easy";
            Place(map.stageDetails.rectTransform, new Vector2(0f, 1f), new Vector2(84f, -6f), new Vector2(150f, 32f));

            var play = CreateButton("Play", panel.rectTransform, "Play", out _);
            Place((RectTransform)play.transform, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(60f, 20f));
            UnityEventTools.AddPersistentListener(play.onClick, map.PlaySelected);
        }

        /// <summary>
        /// The shop overlay: a dimmer (which blocks the map behind it) holding a grid of every power-up with its
        /// price and Buy button, the player's 3 slots, a message line, coins and Close.
        /// </summary>
        static ShopPanel CreateShop(RectTransform screen, CampaignData campaign)
        {
            var dimmer = CreateImage("Shop", screen, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.75f);
            Stretch(dimmer.rectTransform, 0f, 0f);
            var shop = dimmer.gameObject.AddComponent<ShopPanel>();
            shop.campaign = campaign;

            var panel = CreateImage("Panel", dimmer.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(312f, 172f));

            var title = CreateText("Title", panel.rectTransform, LabelSize, TextAlignmentOptions.Left, Ink, display: true);
            title.text = "Shop";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -5f), new Vector2(60f, 12f));
            shop.coinsText = CreateCoinCounter(panel.rectTransform, "Coins", new Vector2(-24f, -4f));
            var close = CreateButton("Close", panel.rectTransform, "X", out _);
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-6f, -5f), new Vector2(16f, 14f));
            UnityEventTools.AddPersistentListener(close.onClick, shop.Close);

            // Everything sold in the shop (Common to Epic), cheapest tier first, 7 to a row.
            shop.stock = campaign.powerUps.Where(p => p.InShop).OrderBy(p => p.tier).ToArray();
            var grid = CreateRect("Items", panel.rectTransform);
            Band(grid, top: true, sideMargin: 8f, edgeMargin: 20f, height: 104f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(40f, 50f);
            layout.spacing = new Vector2(2f, 4f);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 7;

            shop.buyButtons = new Button[shop.stock.Length];
            for (int i = 0; i < shop.stock.Length; i++)
            {
                var powerUp = shop.stock[i];
                var cell = CreateRect(powerUp.displayName, grid);
                var icon = CreateImage("Icon", cell, powerUp.icon);
                Place(icon.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(32f, 32f));
                // A strip in the tier's colour under the icon.
                var tier = CreateImage("Tier", cell, null);
                tier.color = PowerUpTiers.DarkColour(powerUp.tier);
                Place(tier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(30f, 2f));
                var name = CreateText("Name", cell, 5f, TextAlignmentOptions.Center, Ink);
                name.enableAutoSizing = true;
                name.fontSizeMin = 3.5f;
                name.fontSizeMax = 5f;
                name.text = powerUp.displayName;
                Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(40f, 5f));
                shop.buyButtons[i] = CreateButton("Buy", cell, $"Buy {powerUp.Price}", out _);
                Place((RectTransform)shop.buyButtons[i].transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(38f, 11f));
            }

            var bottom = CreateRect("Slots", panel.rectTransform);
            Band(bottom, top: false, sideMargin: 8f, edgeMargin: 6f, height: 36f);
            var slotsLabel = CreateText("Label", bottom, 6f, TextAlignmentOptions.Left, Ink);
            slotsLabel.text = "Slots";
            Place(slotsLabel.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 10f));
            for (int i = 0; i < shop.slotIcons.Length; i++)
            {
                var slot = CreateImage($"Slot {i + 1}", bottom, LoadSprite("UI/Panels/panel_dark.png"));
                slot.type = Image.Type.Sliced;
                Place(slot.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f + i * 37f, 0f), new Vector2(34f, 34f));
                shop.slotIcons[i] = CreateImage("Icon", slot.rectTransform, null);
                shop.slotIcons[i].enabled = false;
                Place(shop.slotIcons[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            }
            shop.message = CreateText("Message", bottom, 6f, TextAlignmentOptions.Left, Ink);
            shop.message.enableAutoSizing = true;
            shop.message.fontSizeMin = 4f;
            shop.message.fontSizeMax = 6f;
            shop.message.text = "Power-ups you buy go into your 3 battle slots.";
            Place(shop.message.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(160f, 30f));

            dimmer.gameObject.SetActive(false);
            return shop;
        }
    }
}

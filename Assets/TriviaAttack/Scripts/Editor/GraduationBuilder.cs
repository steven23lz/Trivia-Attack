using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static TriviaAttack.SceneBuilderKit;

namespace TriviaAttack
{
    /// <summary>
    /// Tools > TriviaAttack > Build Graduation Scene generates the graduation that follows each world's boss
    /// (GraduationScreen sets it up for the world): the world's backdrop, Quill at double size in his toga, a
    /// banner with the ceremony's title, a panel with the award, honours medal and stats, the diploma that flies
    /// in, confetti (and caps at the final one), and On to World N / Roll Credits / Map. Rebuilding replaces the scene.
    /// </summary>
    public static class GraduationBuilder
    {
        const string ScenePath = "Assets/TriviaAttack/Scenes/Graduation.unity";
        static readonly Color HonoursGold = new Color32(176, 112, 16, 255);   // reads on the cream panel

        [MenuItem("Tools/TriviaAttack/Build Graduation Scene", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build Graduation Scene")]
        static void BuildFromMenu() => BuildScene(ScenePath, Build);

        internal static void Build()
        {
            var campaign = GameDataBuilder.LoadOrCreateCampaign();
            var first = campaign.Stages[0];

            var scene = NewScene();
            CreateCamera();
            CreateGlobalLight();
            var layers = CreateBackground(first.sky, first.far, first.ground);

            // Twice his size (an exact 2x keeps the pixels square), feet on the floor, left of the stats.
            var quill = CreateQuill(World(100, GroundY - QuillFeet * 2), startClip: "graduate");
            quill.transform.localScale = Vector3.one * 2f;

            var screen = CreateCanvas();
            var ending = new GameObject("Graduation").AddComponent<GraduationScreen>();
            ending.campaign = campaign;
            ending.backgroundLayers = layers;
            ending.quill = quill;
            // His raised hand on the first frame of the pose: 2x frame offset from his feet, from the Screen's centre.
            ending.handPosition = new Vector2(100f - 160f + 10f, GroundY - QuillFeet * 2 - 90f + 70f);

            // Confetti and caps go behind the panels.
            ending.confettiArea = CreateRect("Confetti", screen);
            Stretch(ending.confettiArea, 0f, 0f);

            var banner = CreateImage("Banner", screen, LoadSprite("UI/Panels/panel_question.png"));
            banner.type = Image.Type.Sliced;
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(230f, 30f));
            ending.banner = banner.rectTransform;
            var title = CreateLogo("Title", banner.rectTransform, "Elementary Graduation", Gold, 16f);
            Band(title, top: true, sideMargin: 6f, edgeMargin: 2f, height: 18f);
            ending.title = title.GetComponent<TMP_Text>();
            ending.worldName = CreateText("World", banner.rectTransform, 6f, TextAlignmentOptions.Center, Ink);
            ending.worldName.text = "World 1 · Meadow School";
            Band(ending.worldName.rectTransform, top: true, sideMargin: 8f, edgeMargin: 20f, height: 8f);

            var panel = CreateImage("Stats Panel", screen, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(140f, 100f));
            ending.statsPanel = panel.rectTransform;
            ending.medalGold = LoadSprite("UI/Icons/medal_gold.png");
            ending.medalSilver = LoadSprite("UI/Icons/medal_silver.png");
            ending.medalBronze = LoadSprite("UI/Icons/medal_bronze.png");
            ending.honoursMedal = CreateImage("Medal", panel.rectTransform, ending.medalGold);
            ending.honoursMedal.raycastTarget = false;
            Place(ending.honoursMedal.rectTransform, new Vector2(0.5f, 1f), new Vector2(-56f, -5f), new Vector2(16f, 16f));
            ending.honoursText = CreateText("Honours", panel.rectTransform, 9f, TextAlignmentOptions.Center, HonoursGold, display: true);
            ending.honoursText.text = "With High Honors";
            Place(ending.honoursText.rectTransform, new Vector2(0.5f, 1f), new Vector2(8f, -7f), new Vector2(108f, 13f));
            ending.stats = CreateText("Stats", panel.rectTransform, 7f, TextAlignmentOptions.Top, Ink);
            ending.stats.enableAutoSizing = true;
            ending.stats.fontSizeMin = 5f;
            ending.stats.fontSizeMax = 7f;
            ending.stats.text = "<b>Elementary Diploma</b>\n\nStars  18/18\nStages cleared  6/6\nBoss defeated  Big Slime";
            ending.stats.rectTransform.anchorMin = Vector2.zero;
            ending.stats.rectTransform.anchorMax = Vector2.one;
            ending.stats.rectTransform.offsetMin = new Vector2(8f, 6f);
            ending.stats.rectTransform.offsetMax = new Vector2(-8f, -24f);

            ending.diploma = CreateImage("Diploma", screen, LoadSprite("UI/Icons/diploma.png"));
            ending.diploma.raycastTarget = false;
            Place(ending.diploma.rectTransform, new Vector2(0.5f, 0.5f), ending.handPosition, new Vector2(24f, 24f));
            ending.capSprite = LoadSprite("UI/Icons/cap.png");

            var buttonRow = CreateRect("Buttons", screen);
            Stretch(buttonRow, 0f, 0f);
            ending.buttons = buttonRow.gameObject.AddComponent<CanvasGroup>();
            var map = CreateButton("Map", buttonRow, "Map", out _);
            Place((RectTransform)map.transform, new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(46f, 18f));
            UnityEventTools.AddPersistentListener(map.onClick, ending.BackToMap);
            var next = CreateButton("Next World", buttonRow, "On to World 2", out ending.nextWorldLabel);
            Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(-58f, 6f), new Vector2(86f, 18f));
            UnityEventTools.AddPersistentListener(next.onClick, ending.NextWorld);
            ending.nextWorldButton = next.gameObject;
            var credits = CreateButton("Roll Credits", buttonRow, "Roll Credits", out _);
            Place((RectTransform)credits.transform, new Vector2(1f, 0f), new Vector2(-58f, 6f), new Vector2(86f, 18f));
            UnityEventTools.AddPersistentListener(credits.onClick, ending.RollCredits);
            ending.creditsButton = credits.gameObject;

            SaveScene(scene, ScenePath);
        }
    }
}

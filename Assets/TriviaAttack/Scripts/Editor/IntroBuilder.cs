using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static TriviaAttack.SceneBuilderKit;

namespace TriviaAttack
{
    /// <summary>
    /// Tools > TriviaAttack > Build Intro Scene generates the studio intro that opens the game (build index 0): the
    /// Unggois Corporation logo (Art/Studio/unggois_logo.png) and name on black, run by StudioIntro, which plays the
    /// theme song and then opens the main menu. Rebuilding replaces the scene.
    /// </summary>
    public static class IntroBuilder
    {
        const string ScenePath = "Assets/TriviaAttack/Scenes/Intro.unity";
        public const string LogoPath = "Studio/unggois_logo.png";

        [MenuItem("Tools/TriviaAttack/Build Intro Scene", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build Intro Scene")]
        static void BuildFromMenu() => BuildScene(ScenePath, Build);

        internal static void Build()
        {
            var scene = NewScene();
            CreateCamera();   // clears to black
            var screen = CreateCanvas();

            var content = CreateRect("Content", screen);
            Stretch(content, 0f, 0f);
            var group = content.gameObject.AddComponent<CanvasGroup>();

            var logo = CreateImage("Logo", content, LoadSprite(LogoPath));
            logo.preserveAspect = true;   // a photo of any shape fits the square
            logo.raycastTarget = false;
            Place(logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(92f, 92f));

            var company = CreateLogo("Company", content, "UNGGOIS CORPORATION", Gold, 16f);
            Place(company, new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(260f, 22f));

            var presents = CreateText("Presents", content, 7f, TextAlignmentOptions.Center, new Color(0.8f, 0.8f, 0.9f));
            presents.text = "presents";
            Place(presents.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(120f, 10f));

            var intro = new GameObject("Studio Intro").AddComponent<StudioIntro>();
            intro.content = group;
            intro.skipHint = CreateText("Skip Hint", screen, 6f, TextAlignmentOptions.Right, Color.white);
            intro.skipHint.text = "Tap to skip";
            Place(intro.skipHint.rectTransform, new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(100f, 8f));
            // Web only (StudioIntro shows it): browsers play sound only after a click.
            intro.clickToPlay = CreateLogo("Click To Play", screen, "Click to play", Color.white, 14f).GetComponent<TMP_Text>();
            Place(intro.clickToPlay.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 24f));
            intro.clickToPlay.gameObject.SetActive(false);

            SaveScene(scene, ScenePath);
        }
    }
}

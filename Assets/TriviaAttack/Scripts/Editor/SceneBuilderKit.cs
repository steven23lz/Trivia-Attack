using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Shared pieces for the scene builders: running a build (with TextMesh Pro's resources in place), the
    /// pixel-perfect camera, 2D light, background, Quill, the 320x180 canvas, uGUI helpers, and saving the scene
    /// into the build settings. Positions are in 320x180 reference pixels from the bottom-left of the screen.
    /// </summary>
    internal static class SceneBuilderKit
    {
        public const string ArtFolder = "Assets/TriviaAttack/Art/";
        public const int PixelsPerUnit = 64;
        public const int ScreenWidth = 320, ScreenHeight = 180;
        // Characters stand in the meadow's grass strip (27-33 px up); the dirt below holds bottom UI.
        public const int GroundY = 30;
        // Quill's feet are 7 px above the bottom of his frame.
        public const int QuillFeet = 7;
        public static readonly Color Ink = new Color32(40, 36, 60, 255);
        public static readonly Color Gold = new Color32(255, 206, 58, 255);
        // Display font sizes in reference pixels: labels and buttons, panel titles, and the big logo.
        public const float LabelSize = 8f, TitleSize = 16f, LogoSize = 20f;
        const string TmpEssentials = "TMP Essential Resources";

        static TMP_FontAsset displayFont;
        static Material logoMaterial;

        /// <summary>Lilita One, for titles, buttons and labels. Long text uses the default font.</summary>
        public static TMP_FontAsset DisplayFont =>
            displayFont != null ? displayFont : displayFont = GameDataBuilder.LoadOrCreateDisplayFont();

        /// <summary>The display font with an outline and drop shadow.</summary>
        static Material LogoMaterial =>
            logoMaterial != null ? logoMaterial : logoMaterial = GameDataBuilder.LoadOrCreateLogoMaterial(DisplayFont, Ink);

        [MenuItem("Tools/TriviaAttack/Build All Scenes", true)]
        static bool CanBuildAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/TriviaAttack/Build All Scenes")]
        static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog("Build all scenes?",
                    "Intro, MainMenu, WorldMap, Battle and Graduation will be replaced.", "Build", "Cancel"))
                return;
            Run(() =>
            {
                IntroBuilder.Build();
                BattleSceneBuilder.Build();
                GraduationBuilder.Build();
                WorldMapBuilder.Build();
                MainMenuBuilder.Build();   // last, so the menu is the open scene afterwards
            });
        }

        /// <summary>Menu entry point for one scene: confirms replacing it, then runs build.</summary>
        public static void BuildScene(string scenePath, Action build)
        {
            if (File.Exists(scenePath) && !EditorUtility.DisplayDialog(
                    $"Rebuild {Path.GetFileNameWithoutExtension(scenePath)}?", $"{scenePath} will be replaced.", "Replace", "Cancel"))
                return;
            Run(build);
        }

        /// <summary>Offers to save open changes, imports TextMesh Pro's essential resources if needed, then builds.</summary>
        static void Run(Action build)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                build();
                return;
            }

            void OnImported(string package)
            {
                if (package != TmpEssentials) return;
                Stop();
                build();
            }
            void OnFailed(string package, string error)
            {
                if (package != TmpEssentials) return;
                Stop();
                Debug.LogError($"SceneBuilderKit: importing {TmpEssentials} failed: {error}");
            }
            void Stop()
            {
                AssetDatabase.importPackageCompleted -= OnImported;
                AssetDatabase.importPackageFailed -= OnFailed;
            }
            AssetDatabase.importPackageCompleted += OnImported;
            AssetDatabase.importPackageFailed += OnFailed;
            TMP_PackageResourceImporter.ImportResources(importEssentials: true, importExamples: false, interactive: false);
        }

        public static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        /// <summary>The scenes the game opens with, in order; the build list starts with them (a build starts at 0).</summary>
        static readonly string[] LaunchOrder = { "Assets/TriviaAttack/Scenes/Intro.unity", "Assets/TriviaAttack/Scenes/MainMenu.unity" };

        /// <summary>Saves the scene and lists it in the build settings: the Intro, the MainMenu, then the rest.</summary>
        public static void SaveScene(Scene scene, string path)
        {
            GameDataBuilder.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, path);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Add(new EditorBuildSettingsScene(path, true));
            int Rank(EditorBuildSettingsScene s)
            {
                int i = Array.IndexOf(LaunchOrder, s.path);
                return i < 0 ? LaunchOrder.Length : i;
            }
            EditorBuildSettings.scenes = scenes.OrderBy(Rank).ToArray();   // stable: the rest keep their order
            AssetDatabase.SaveAssets();   // data assets and ProjectSettings/EditorBuildSettings.asset
            Debug.Log($"SceneBuilderKit: built {path}.");
        }

        public static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData), typeof(PixelPerfectCamera));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ScreenHeight / 2f / PixelsPerUnit;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var pixelPerfect = go.GetComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = PixelsPerUnit;
            pixelPerfect.refResolutionX = ScreenWidth;
            pixelPerfect.refResolutionY = ScreenHeight;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
        }

        public static void CreateGlobalLight()
        {
            // Sprites use the lit 2D material, so without a global light they render black.
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.targetSortingLayers = SortingLayer.layers.Select(layer => layer.id).ToArray();
        }

        /// <summary>The sky, far and ground layers, back to front.</summary>
        public static SpriteRenderer[] CreateBackground(Sprite sky, Sprite far, Sprite ground)
        {
            var root = new GameObject("Background").transform;
            string[] names = { "Sky", "Far", "Ground" };
            Sprite[] sprites = { sky, far, ground };
            var layers = new SpriteRenderer[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                layers[i] = new GameObject(names[i]).AddComponent<SpriteRenderer>();
                layers[i].transform.SetParent(root, false);
                layers[i].sprite = sprites[i];
                layers[i].sortingOrder = -30 + 10 * i;
            }
            return layers;
        }

        /// <summary>Quill with all his clips built from his animation JSON, resting on startClip.</summary>
        public static SpriteAnimator CreateQuill(Vector3 position, string startClip = "idle")
        {
            var go = new GameObject("Quill");
            go.transform.position = position;
            var animator = go.AddComponent<SpriteAnimator>();
            go.GetComponent<SpriteRenderer>().sortingOrder = 10;
            animator.startClip = startClip;
            SpriteAnimatorClipBuilder.Build(animator, ArtFolder + "Characters/Player/player_quill_animations.json");
            return animator;
        }

        /// <summary>The 320x180 canvas and EventSystem. Returns the 16:9 Screen rect that all UI goes under.</summary>
        public static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ScreenWidth, ScreenHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // One sprite pixel = one reference pixel, so 9-slice borders stay whole pixels.
            scaler.referencePixelsPerUnit = PixelsPerUnit;

            // The UI module assigns the default UI actions itself when enabled.
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // On screens that aren't 16:9 the camera adds black bars (Stretch Fill); this keeps the UI
            // inside the same 16:9 area as the world.
            var screen = CreateRect("Screen", go.transform);
            Stretch(screen, 0f, 0f);
            var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)ScreenWidth / ScreenHeight;
            return screen;
        }

        /// <param name="displayLabel">
        /// True for a display-font label at LabelSize (menus, short labels); false for the default font, auto-sized
        /// down to fit (answer choices and other longer text).
        /// </param>
        public static Button CreateButton(string name, Transform parent, string text, out TMP_Text label, bool displayLabel = true)
        {
            var image = CreateImage(name, parent, LoadSprite("UI/Buttons/answer_button_normal.png"));
            image.type = Image.Type.Sliced;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("UI/Buttons/answer_button_hover.png"),
                pressedSprite = LoadSprite("UI/Buttons/answer_button_pressed.png"),
                disabledSprite = LoadSprite("UI/Buttons/answer_button_disabled.png"),
            };

            var tmp = CreateText("Label", image.rectTransform, displayLabel ? LabelSize : 7f, TextAlignmentOptions.Center, Ink, displayLabel);
            if (!displayLabel)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 5f;
                tmp.fontSizeMax = 7f;
            }
            tmp.text = text;
            Stretch(tmp.rectTransform, displayLabel ? 4f : 6f, displayLabel ? 1f : 2f);
            label = tmp;
            return button;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        /// <param name="display">
        /// Use the display font (Lilita One); it shrinks to fit its rect, down to 70% of size.
        /// </param>
        public static TextMeshProUGUI CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment,
            Color color, bool display = false)
        {
            var text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = display ? DisplayFont : TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            if (display)
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = size * 0.7f;
            }
            return text;
        }

        /// <summary>A big display-font title with a dark outline and a drop shadow. Position the returned rect.</summary>
        public static RectTransform CreateLogo(string name, Transform parent, string text, Color fill, float size = LogoSize)
        {
            var logo = CreateText(name, parent, size, TextAlignmentOptions.Center, fill, display: true);
            logo.fontSharedMaterial = LogoMaterial;
            logo.text = text;
            return logo.rectTransform;
        }

        /// <summary>Pins rect to one point of its parent (used as anchor and pivot), offset by position, at a fixed size.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Stretches rect across its parent's width, height px tall, edgeMargin px from the top or bottom edge.</summary>
        public static void Band(RectTransform rect, bool top, float sideMargin, float edgeMargin, float height)
        {
            float edge = top ? 1f : 0f;
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(0.5f, edge);
            rect.anchoredPosition = new Vector2(0f, top ? -edgeMargin : edgeMargin);
            rect.sizeDelta = new Vector2(-2f * sideMargin, height);
        }

        /// <summary>Fills rect's parent, inset by the given margins.</summary>
        public static void Stretch(RectTransform rect, float horizontal, float vertical)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }

        /// <summary>World position of a point given in reference pixels from the bottom-left of the screen.</summary>
        public static Vector3 World(float x, float y) =>
            new Vector3((x - ScreenWidth / 2f) / PixelsPerUnit, (y - ScreenHeight / 2f) / PixelsPerUnit, 0f);

        public static Sprite LoadSprite(string artPath) => GameDataBuilder.LoadSprite(artPath);

        /// <summary>
        /// The settings (SettingsPanel) on a dimmer over the whole screen, hidden: music and sound sliders and full
        /// screen, plus Reset Progress, Quit Game and the version on the main menu.
        /// </summary>
        public static SettingsPanel CreateSettingsPanel(RectTransform parent, bool mainMenu)
        {
            var dimmer = CreateImage("Settings", parent, null);
            dimmer.color = new Color(0.05f, 0.04f, 0.1f, 0.75f);
            Stretch(dimmer.rectTransform, 0f, 0f);
            var settings = dimmer.gameObject.AddComponent<SettingsPanel>();

            var panel = CreateImage("Panel", dimmer.rectTransform, LoadSprite("UI/Panels/panel_question.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, mainMenu ? 146f : 114f));

            var title = CreateText("Title", panel.rectTransform, TitleSize, TextAlignmentOptions.Center, Ink, display: true);
            title.text = "Settings";
            Band(title.rectTransform, top: true, sideMargin: 8f, edgeMargin: 3f, height: 20f);

            // Rows 20 px apart: icon, label, then the control from x 84.
            (settings.musicSlider, settings.musicValue) = VolumeRow(panel.rectTransform, -26f, "Music", "UI/Icons/music.png", "UI/Bars/bar_fill_combo.png");
            (settings.sfxSlider, settings.sfxValue) = VolumeRow(panel.rectTransform, -46f, "Sounds", "UI/Icons/speaker.png", "UI/Bars/bar_fill_time.png");

            var fullScreen = CreateRect("Full Screen", panel.rectTransform);
            Stretch(fullScreen, 0f, 0f);
            settings.fullScreenRow = fullScreen.gameObject;
            RowLabel(fullScreen, -66f, "Full Screen");
            var toggle = CreateButton("Toggle", fullScreen, "Off", out settings.fullScreenLabel);
            Place((RectTransform)toggle.transform, new Vector2(0f, 1f), new Vector2(84f, -66f), new Vector2(40f, 16f));
            UnityEventTools.AddPersistentListener(toggle.onClick, settings.ToggleFullScreen);

            if (mainMenu)
            {
                settings.resetButton = CreateButton("Reset Progress", panel.rectTransform, "Reset Progress", out settings.resetLabel);
                Place((RectTransform)settings.resetButton.transform, new Vector2(0f, 1f), new Vector2(10f, -88f), new Vector2(112f, 16f));
                UnityEventTools.AddPersistentListener(settings.resetButton.onClick, settings.ResetProgress);
                settings.quitButton = CreateButton("Quit Game", panel.rectTransform, "Quit Game", out _);
                Place((RectTransform)settings.quitButton.transform, new Vector2(1f, 1f), new Vector2(-10f, -88f), new Vector2(80f, 16f));
                UnityEventTools.AddPersistentListener(settings.quitButton.onClick, settings.QuitGame);

                settings.versionText = CreateText("Version", panel.rectTransform, 5f, TextAlignmentOptions.Center, Ink);
                settings.versionText.text = "Trivia Attack";
                Band(settings.versionText.rectTransform, top: false, sideMargin: 8f, edgeMargin: 29f, height: 8f);
            }

            var close = CreateButton("Close", panel.rectTransform, "Close", out _);
            Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(70f, 18f));
            UnityEventTools.AddPersistentListener(close.onClick, settings.Close);

            dimmer.gameObject.SetActive(false);
            return settings;
        }

        static (Slider, TMP_Text) VolumeRow(RectTransform panel, float top, string name, string icon, string fillSprite)
        {
            var image = CreateImage(name + " Icon", panel, LoadSprite(icon));
            image.raycastTarget = false;
            Place(image.rectTransform, new Vector2(0f, 1f), new Vector2(12f, top), new Vector2(16f, 16f));
            RowLabel(panel, top, name);
            var slider = CreateSlider(name, panel, new Vector2(84f, top - 2f), new Vector2(96f, 12f), fillSprite);
            var value = CreateText(name + " Value", panel, LabelSize, TextAlignmentOptions.Right, Ink, display: true);
            value.text = "100%";
            Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, top - 2f), new Vector2(28f, 12f));
            return (slider, value);
        }

        static void RowLabel(RectTransform parent, float top, string text)
        {
            var label = CreateText(text + " Label", parent, LabelSize, TextAlignmentOptions.Left, Ink, display: true);
            label.text = text;
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(32f, top - 2f), new Vector2(50f, 12f));
        }

        /// <summary>
        /// A 0..1 slider (placed by its top-left corner): a bar_frame with a horizontally filled bar inside and a
        /// small button-shaped handle that stands 1 px proud of the frame.
        /// </summary>
        public static Slider CreateSlider(string name, Transform parent, Vector2 topLeft, Vector2 size, string fillSprite)
        {
            var frame = CreateImage(name, parent, LoadSprite("UI/Bars/bar_frame.png"));
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, new Vector2(0f, 1f), topLeft, size);

            // A Filled image: the Slider sets its fill amount instead of squeezing the sprite.
            var fill = CreateImage("Fill", frame.rectTransform, LoadSprite(fillSprite));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
            Stretch(fill.rectTransform, 2f, 2f);   // inside the frame's 2 px border

            var area = CreateRect("Handle Slide Area", frame.rectTransform);
            Stretch(area, 6f, -1f);   // the handle's centre stops half its width from each end
            var handle = CreateImage("Handle", area, LoadSprite("UI/Buttons/answer_button_normal.png"));
            handle.type = Image.Type.Sliced;
            handle.rectTransform.sizeDelta = new Vector2(12f, 0f);

            var slider = frame.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.SpriteSwap;
            slider.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("UI/Buttons/answer_button_hover.png"),
                pressedSprite = LoadSprite("UI/Buttons/answer_button_pressed.png"),
            };
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }
    }
}

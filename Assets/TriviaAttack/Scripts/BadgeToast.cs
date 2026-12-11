using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// "Honour earned!": slides down from the top of the screen for each badge earned (Badges.BadgeEarned), one after
    /// another, over whatever scene is showing. It builds its own overlay canvas at startup and lives across scenes;
    /// it never blocks clicks.
    /// </summary>
    public class BadgeToast : MonoBehaviour
    {
        const float Hidden = 34f, Shown = -4f;   // the panel's top edge, in reference pixels from the screen's top
        const float HoldSeconds = 2.6f;

        /// <summary>One pop-up: a small gold line over a big white one, with an optional icon.</summary>
        struct Notice
        {
            public string label, name;
            public Sprite icon;
        }

        readonly Queue<Notice> queue = new Queue<Notice>();
        RectTransform panel;
        Image icon;
        TMP_Text label, badgeName;
        bool showing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Badge Toast");
            DontDestroyOnLoad(go);
            go.AddComponent<BadgeToast>();
        }

        void Awake()
        {
            BuildUI();
            Badges.BadgeEarned += OnBadgeEarned;
            SaveSystem.SaveFailed += OnSaveFailed;
        }

        void OnDestroy()
        {
            Badges.BadgeEarned -= OnBadgeEarned;
            SaveSystem.SaveFailed -= OnSaveFailed;
        }

        void OnBadgeEarned(Badge badge) => Enqueue(new Notice
        {
            label = "Honour earned!",
            name = badge.name,
            icon = BadgeCatalog.Instance ? BadgeCatalog.Instance.Icon(badge.id) : null,
        });

        /// <summary>The game couldn't write its save (a full disk, a locked file): say so rather than fail silently.</summary>
        void OnSaveFailed() => Enqueue(new Notice { label = "Couldn't save the game", name = "Is the storage full?" });

        void Enqueue(Notice notice)
        {
            queue.Enqueue(notice);
            if (!showing) StartCoroutine(ShowAll());
        }

        IEnumerator ShowAll()
        {
            showing = true;
            while (queue.Count > 0)
            {
                var notice = queue.Dequeue();
                icon.sprite = notice.icon;
                icon.enabled = icon.sprite != null;
                label.text = notice.label;
                badgeName.text = notice.name;
                AudioManager.Play(notice.icon ? Sfx.PowerUpGet : Sfx.Wrong);
                yield return Slide(Hidden, Shown, 0.3f);
                yield return new WaitForSecondsRealtime(HoldSeconds);
                yield return Slide(Shown, Hidden, 0.3f);
            }
            showing = false;
        }

        // Unscaled, so it still moves while a game is paused.
        IEnumerator Slide(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t)));
                yield return null;
            }
            panel.anchoredPosition = new Vector2(0f, to);
        }

        /// <summary>A 320x180 overlay canvas like the scenes' own, with the pop-up above its top edge.</summary>
        void BuildUI()
        {
            var catalog = BadgeCatalog.Instance;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;   // over every scene's UI
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(320f, 180f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 64f;

            var screen = new GameObject("Screen", typeof(RectTransform)).GetComponent<RectTransform>();
            screen.SetParent(transform, false);
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.offsetMin = screen.offsetMax = Vector2.zero;
            var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            var background = new GameObject("Panel", typeof(RectTransform)).AddComponent<Image>();
            background.sprite = catalog ? catalog.panel : null;
            background.type = Image.Type.Sliced;
            background.color = catalog && catalog.panel ? Color.white : new Color(0.1f, 0.08f, 0.16f, 0.95f);
            background.raycastTarget = false;
            panel = background.rectTransform;
            panel.SetParent(screen, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
            panel.sizeDelta = new Vector2(150f, 30f);
            panel.anchoredPosition = new Vector2(0f, Hidden);

            icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconRect = icon.rectTransform;
            iconRect.SetParent(panel, false);
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(5f, 0f);
            iconRect.sizeDelta = new Vector2(22f, 26f);

            label = Text("Label", "Honour earned!", 6f, new Color32(255, 206, 58, 255), new Vector2(32f, -5f), new Vector2(112f, 8f));
            badgeName = Text("Name", "Math Genius", 10f, Color.white, new Vector2(32f, -12f), new Vector2(112f, 13f));
        }

        TMP_Text Text(string name, string text, float size, Color colour, Vector2 topLeft, Vector2 dimensions)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var catalog = BadgeCatalog.Instance;
            if (catalog && catalog.displayFont) label.font = catalog.displayFont;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.6f;
            label.fontSizeMax = size;
            label.color = colour;
            label.alignment = TextAlignmentOptions.Left;
            label.raycastTarget = false;
            label.text = text;
            var rect = label.rectTransform;
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = dimensions;
            return label;
        }
    }
}

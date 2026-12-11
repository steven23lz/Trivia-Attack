using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Every scene change goes through <see cref="Load"/>: the screen fades to the ink colour, the scene loads, then it
    /// fades back in, instead of a hard cut. It builds its own overlay canvas at startup and lives across scenes, like
    /// BadgeToast (which draws above it, so an honour earned at a battle's end stays readable through the fade).
    /// While it fades the screen swallows clicks and the old scene is frozen (time scale 0), so nothing can be pressed
    /// twice and a question can't time out behind the dark; the new scene always starts at time scale 1, even when it
    /// was left from the pause menu. Times are unscaled.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        /// <summary>Seconds for each half of the fade (out, then in).</summary>
        public const float FadeSeconds = 0.3f;

        // The first frame after a load can take far longer than one frame; capping the step keeps the fade-in visible.
        const float MaxStep = 1f / 30f;
        static readonly Color Ink = new Color32(40, 36, 60, 255);   // SceneBuilderKit.Ink

        static SceneFader instance;

        /// <summary>True from the start of a fade-out until the fade-in ends; a second Load meanwhile is ignored.</summary>
        public static bool Busy { get; private set; }

        Image cover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            Busy = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Scene Fader");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneFader>();
        }

        /// <summary>Fades out, loads <paramref name="sceneName"/>, fades in. Ignored while a fade is already running.</summary>
        public static void Load(string sceneName)
        {
            if (Busy) return;
            if (!instance)
            {
                // Only without the startup hook (an odd test setup): a plain cut is better than no scene change.
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
                return;
            }
            instance.StartCoroutine(instance.Run(sceneName));
        }

        void Awake() => BuildUI();

        IEnumerator Run(string sceneName)
        {
            Busy = true;
            cover.raycastTarget = true;
            Time.timeScale = 0f;
            // The cover stops clicks, but a selected button could still be pressed with Enter or reached with the
            // arrow keys; the old scene's EventSystem goes with the scene, and the new one starts enabled.
            var events = EventSystem.current;
            if (events) events.enabled = false;
            yield return Fade(0f, 1f);

            yield return SceneManager.LoadSceneAsync(sceneName);
            Time.timeScale = 1f;
            yield return null;   // let the new scene's Start run under the cover before revealing it

            yield return Fade(1f, 0f);
            cover.raycastTarget = false;
            Busy = false;
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, MaxStep) / FadeSeconds)
            {
                SetAlpha(Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetAlpha(to);
        }

        void SetAlpha(float alpha)
        {
            var colour = Ink;
            colour.a = alpha;
            cover.color = colour;
            cover.enabled = alpha > 0f;
        }

        /// <summary>An overlay canvas over every scene's UI with one full-screen image, clear and click-through at rest.</summary>
        void BuildUI()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;   // over every scene's UI, under BadgeToast (500)
            gameObject.AddComponent<GraphicRaycaster>();   // so the cover can swallow clicks during a fade

            cover = new GameObject("Cover", typeof(RectTransform)).AddComponent<Image>();
            var rect = cover.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            cover.raycastTarget = false;
            SetAlpha(0f);
        }
    }
}

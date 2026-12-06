using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TriviaAttack
{
    /// <summary>
    /// The first scene: the Unggois Corporation logo while the theme song plays, lasting exactly as long as the theme
    /// part (AudioManager.ThemeLength), or defaultSeconds without a theme, then the main menu. The logo fades in and
    /// out with the music. A key or tap skips it once it has been up for a moment. In a web browser it first waits for
    /// a click on "Click to play": browsers only allow sound after one, and the song must start with the logo.
    /// </summary>
    public class StudioIntro : MonoBehaviour
    {
        [Tooltip("The logo and names, faded in and out.")]
        public CanvasGroup content;
        [Tooltip("How long the intro lasts when there is no theme song.")]
        public float defaultSeconds = 3f;
        [Tooltip("\"Tap to skip\", shown once the intro can be skipped.")]
        public TMPro.TMP_Text skipHint;
        [Tooltip("Web builds only: shown until the first click, which lets the browser play sound.")]
        public TMPro.TMP_Text clickToPlay;

        const float FadeSeconds = 0.8f;
        const float SkippableAfter = 1f;

        IEnumerator Start()
        {
            content.alpha = 0f;
            skipHint.text = Application.isMobilePlatform ? "Tap to skip" : "Press any key to skip";
            skipHint.alpha = 0f;
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            clickToPlay.gameObject.SetActive(web);
            if (web)
            {
                while (MainMenu.PressedBy() == null)
                {
                    clickToPlay.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
                    yield return null;
                }
                clickToPlay.gameObject.SetActive(false);
            }
            yield return null;   // let the first frame draw before timing starts
            yield return AudioManager.LoadTheme();
            float length = AudioManager.ThemeLength;
            Debug.Log(length > 0f ? $"StudioIntro: theme part {length:0.0} s" : "StudioIntro: no theme song");
            if (length > 0f) AudioManager.PlayMusic(Music.Theme);
            else AudioManager.Play(Sfx.PowerUpGet);
            float total = length > 0f ? length : defaultSeconds;
            float fade = Mathf.Min(FadeSeconds, total / 3f);

            bool musicStopping = false;
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                content.alpha = Mathf.Clamp01(Mathf.Min(t, total - t) / fade);
                skipHint.alpha = t > SkippableAfter ? 0.5f * content.alpha : 0f;
                bool skipped = t > SkippableAfter && MainMenu.PressedBy() != null;
                // The song fades with the logo, so both end together.
                if (!musicStopping && (skipped || t >= total - fade))
                {
                    musicStopping = true;
                    AudioManager.StopMusic(skipped ? 0.3f : fade);
                }
                if (skipped) break;
                yield return null;
            }
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}

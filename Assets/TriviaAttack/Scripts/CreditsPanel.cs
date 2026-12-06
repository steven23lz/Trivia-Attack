using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The credits (the main menu's Credits button): the Unggois Corporation logo, then Resources/Credits.txt (rich
    /// text, editable without code; lines starting with [theme] show only when the theme song is in the game), in a
    /// ScrollRect. It rolls down by itself while the theme plays, taking exactly as long as the theme part (or at
    /// scrollSpeed without one). Dragging, swiping, the mouse wheel or the scrollbar take over: the roll stops there
    /// and the player scrolls up and down freely while the song plays on. Close (or Esc) brings back the music that
    /// was playing.
    /// </summary>
    public class CreditsPanel : MonoBehaviour
    {
        public ScrollRect scroll;
        [Tooltip("The ScrollRect's content: the logo and company name at its top, then the text.")]
        public RectTransform roll;
        public TMP_Text text;
        [Tooltip("Reference pixels above the text (the logo and company name).")]
        public float header = 80f;
        [Tooltip("Reference pixels per second when there is no theme song.")]
        public float scrollSpeed = 16f;

        const string ThemeTag = "[theme]";
        const float FadeSeconds = 0.8f;
        const float MovedByPlayer = 0.002f;   // normalised scroll the roll itself didn't set

        Music previousMusic;
        Coroutine rolling;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Hooked to the Credits button.</summary>
        public void Open()
        {
            gameObject.SetActive(true);
            float themeLength = AudioManager.ThemeLength;
            bool theme = themeLength > 0f;
            var source = Resources.Load<TextAsset>("Credits");
            var lines = (source != null ? source.text : "").Replace("\r", "").Split('\n')
                .Where(line => theme || !line.StartsWith(ThemeTag))
                .Select(line => line.StartsWith(ThemeTag) ? line.Substring(ThemeTag.Length) : line);
            text.text = string.Join("\n", lines);
            float textHeight = text.GetPreferredValues(text.text, text.rectTransform.rect.width, 0f).y;
            text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, textHeight);
            roll.sizeDelta = new Vector2(roll.sizeDelta.x, header + textHeight);
            Canvas.ForceUpdateCanvases();   // so the ScrollRect knows the new height
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;   // the top: the logo

            previousMusic = AudioManager.Current;
            if (theme) AudioManager.PlayMusic(Music.Theme);
            if (rolling != null) StopCoroutine(rolling);
            float distance = Mathf.Max(0f, roll.rect.height - scroll.viewport.rect.height);
            rolling = StartCoroutine(Roll(theme ? themeLength : distance / scrollSpeed, theme));
        }

        /// <summary>Hooked to the Close button.</summary>
        public void Close()
        {
            if (rolling != null) StopCoroutine(rolling);
            rolling = null;
            gameObject.SetActive(false);
            AudioManager.PlayMusic(previousMusic != Music.None && previousMusic != Music.Theme ? previousMusic : Music.Menu);
        }

        IEnumerator Roll(float seconds, bool theme)
        {
            bool following = true;   // until the player scrolls
            float set = 1f;
            bool musicStopping = false;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (following && Mathf.Abs(scroll.verticalNormalizedPosition - set) > MovedByPlayer)
                    following = false;   // the player took over
                if (following)
                {
                    set = 1f - t / seconds;
                    scroll.verticalNormalizedPosition = set;
                }
                if (theme && !musicStopping && t >= seconds - FadeSeconds)
                {
                    musicStopping = true;
                    AudioManager.StopMusic(FadeSeconds);   // the song ends with the roll
                }
                yield return null;
            }
            if (following) scroll.verticalNormalizedPosition = 0f;   // the last lines
            rolling = null;
        }
    }
}

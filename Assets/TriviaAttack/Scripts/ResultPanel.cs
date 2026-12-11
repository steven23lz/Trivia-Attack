using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>The end-of-battle panel: title, 0–3 stars, stats, and Map (or Menu) / Retry / Next / Graduate buttons.</summary>
    public class ResultPanel : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text stats;
        public Image[] stars = new Image[3];
        public Sprite starFull;
        public Sprite starEmpty;
        [Tooltip("Label of the leave button: \"Map\" in Adventure, \"Menu\" in the other modes.")]
        public TMP_Text leaveLabel;
        [Tooltip("Hidden when there is no next stage to go to.")]
        public GameObject nextButton;
        [Tooltip("Shown after beating a world's boss: that world's graduation.")]
        public GameObject graduateButton;
        [Tooltip("Seconds the panel takes to pop in.")]
        public float popSeconds = 0.35f;
        [Tooltip("Seconds before each earned star pops in, one after another.")]
        public float starDelay = 0.25f;

        /// <param name="starCount">0–3, or -1 to hide the stars (modes without stars).</param>
        public void Show(string titleText, int starCount, string statsText, bool canContinue, bool canGraduate)
        {
            title.text = titleText;
            stats.text = statsText;
            stars[0].transform.parent.gameObject.SetActive(starCount >= 0);
            for (int i = 0; i < stars.Length; i++) stars[i].sprite = starEmpty;   // PopIn fills the earned ones
            nextButton.SetActive(canContinue);
            graduateButton.SetActive(canGraduate);
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(PopIn(starCount));
        }

        /// <summary>
        /// Esc, and Android's back button: the Map / Menu button, as back does on every other screen. (The pause menu,
        /// Battle's other Esc handler, is switched off once the battle ends.)
        /// </summary>
        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || SceneFader.Busy) return;
            var leave = leaveLabel ? leaveLabel.GetComponentInParent<Button>() : null;
            if (leave && leave.interactable) leave.onClick.Invoke();
        }

        /// <summary>
        /// The panel pops in, then each earned star pops in with a rising chime. On unscaled time, so it plays
        /// whatever the time scale is; the buttons work throughout.
        /// </summary>
        IEnumerator PopIn(int starCount)
        {
            var panel = (RectTransform)transform;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / popSeconds)
            {
                panel.localScale = Vector3.one * Mathf.Max(0.01f, Ease.OutBack(t));
                yield return null;
            }
            panel.localScale = Vector3.one;

            for (int i = 0; i < stars.Length && i < starCount; i++)
            {
                yield return new WaitForSecondsRealtime(starDelay);
                stars[i].sprite = starFull;
                AudioManager.Play(Sfx.Coin, 1f + 0.15f * i);
                var star = stars[i].rectTransform;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
                {
                    star.localScale = Vector3.one * (1f + 0.5f * Ease.Pop(t));
                    yield return null;
                }
                star.localScale = Vector3.one;
            }
        }
    }
}

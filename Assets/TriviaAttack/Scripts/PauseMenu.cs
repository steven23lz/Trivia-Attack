using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Pause (the button or Esc) freezes the battle, dims the screen and shows the last answered question with
    /// its answer and explanation, so the player can study it. The current question is hidden (the dimmer alone
    /// lets it show through: blending is in linear colour), so pausing gives no extra thinking time. The music drops
    /// while paused, and Settings sets the volumes.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public Button pauseButton;
        [Tooltip("Full-screen dimmer holding the pause panel; it also blocks clicks on the battle behind it.")]
        public GameObject overlay;
        public TMP_Text lastQuestionText;
        public SettingsPanel settings;
        [Tooltip("Made invisible while paused: the question panel (no free thinking time) and the power-up slots, " +
                 "whose bright tier colours showed through the dimmer.")]
        public CanvasGroup[] hiddenWhilePaused = new CanvasGroup[0];

        public bool IsPaused { get; private set; }

        Question last;

        void Awake()
        {
            overlay.SetActive(false);
            pauseButton.onClick.AddListener(Pause);
        }

        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (SceneFader.Busy) return;   // leaving (or just arrived): pausing now would fight the fade's time scale
            if (settings.IsOpen) settings.Close();
            else if (IsPaused) Resume();
            else Pause();
        }

        // Never leave the game frozen, or the music quiet, when the scene changes.
        void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioManager.Duck(false);
        }

        /// <summary>Called after each answer so the pause screen can explain it.</summary>
        public void SetLastQuestion(Question question) => last = question;

        public void Pause()
        {
            if (IsPaused || !enabled) return;
            IsPaused = true;
            Time.timeScale = 0f;
            AudioManager.Duck(true);
            SetHidden(true);
            lastQuestionText.text = last == null
                ? "Answer a question and its solution will show here."
                : $"<b>Last question</b>\n{last.question}\n<color=#2e7d32>Answer: {last.choices[last.answer]}</color>\n{last.explanation}";
            overlay.SetActive(true);
        }

        /// <summary>Hooked to the Resume button.</summary>
        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioManager.Duck(false);
            SetHidden(false);
            overlay.SetActive(false);
            settings.Close();
        }

        void SetHidden(bool hidden)
        {
            foreach (var group in hiddenWhilePaused)
                if (group) group.alpha = hidden ? 0f : 1f;
        }

        /// <summary>Hooked to the Settings button.</summary>
        public void OpenSettings() => settings.Open();
    }
}

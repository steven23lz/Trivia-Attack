using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>The question panel: a question, the timer, four answer buttons, and the correct / wrong reveal.</summary>
    public class QuestionUI : MonoBehaviour
    {
        public TMP_Text questionText;
        [Tooltip("Image with Image Type: Filled, showing the time left.")]
        public Image timerFill;
        [Tooltip("Shows the speed bonus a correct answer would get right now.")]
        public TMP_Text speedLabel;
        [Tooltip("Seconds left, drawn on the timer bar (Time Attack's clock); empty otherwise.")]
        public TMP_Text clockLabel;
        [Tooltip("Parent of the answer buttons; hidden while a plain message is shown.")]
        public GameObject answersRoot;
        public Button[] answerButtons = new Button[4];
        public TMP_Text[] answerLabels = new TMP_Text[4];
        [Tooltip("Overlay on each button that shows the correct or wrong sprite after answering.")]
        public Image[] answerFeedback = new Image[4];
        [Tooltip("The small 1-4 on each answer button, telling players about the keys. Hidden on phones and tablets.")]
        public TMP_Text[] keyHints = new TMP_Text[4];
        public Sprite correctSprite;
        public Sprite wrongSprite;
        [Tooltip("Timer bar tint while Time Freeze is on.")]
        public Color frozenTint = new Color32(120, 230, 255, 255);

        /// <summary>
        /// Keyboard shortcuts for the four answers, top-left to bottom-right: 1-4, or the numpad. No letter keys:
        /// some questions have letters as their choices ("Which of these letters is a vowel?"), where A-D would
        /// pick by position, not by the letter shown.
        /// </summary>
        static readonly Key[][] AnswerKeys =
        {
            new[] { Key.Digit1, Key.Numpad1 },
            new[] { Key.Digit2, Key.Numpad2 },
            new[] { Key.Digit3, Key.Numpad3 },
            new[] { Key.Digit4, Key.Numpad4 },
        };

        Action<int> onAnswer;
        string shownQuestion;
        bool hintShown;

        /// <summary>
        /// The choice a Pop-Quiz Ghost is hiding (it can't be picked or read until it comes back), or -1. It may be
        /// the right answer: waiting for it costs speed bonus, guessing without it is a gamble.
        /// </summary>
        public int HiddenChoice { get; private set; } = -1;

        void Awake()
        {
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int index = i;
                answerButtons[i].onClick.AddListener(() => Choose(index));
            }
            if (Application.isMobilePlatform)
                foreach (var hint in keyHints)
                    if (hint) hint.gameObject.SetActive(false);
        }

        /// <summary>
        /// Answers from the keyboard. Nothing happens while the game is frozen (the pause menu or a tutorial lesson
        /// is up) or for a choice that 50/50 or the Answer Key took away.
        /// </summary>
        void Update()
        {
            var keyboard = Keyboard.current;
            if (onAnswer == null || keyboard == null || Time.timeScale == 0f || !answersRoot.activeInHierarchy) return;
            for (int i = 0; i < answerButtons.Length && i < AnswerKeys.Length; i++)
            {
                if (!answerButtons[i].interactable || !answerButtons[i].gameObject.activeInHierarchy) continue;
                foreach (var key in AnswerKeys[i])
                {
                    if (!keyboard[key].wasPressedThisFrame) continue;
                    Choose(i);
                    return;
                }
            }
        }

        /// <summary>Shows a message with the answer buttons hidden (intro and the like).</summary>
        public void ShowMessage(string message)
        {
            questionText.text = message;
            answersRoot.SetActive(false);
        }

        /// <summary>Shows a question and calls onAnswer once with the index of the chosen choice.</summary>
        public void Show(Question question, Action<int> onAnswer)
        {
            this.onAnswer = onAnswer;
            string topic = string.IsNullOrEmpty(question.topic) ? "" : $"<size=75%><color=#6b6780> · {question.topic}</color></size>";
            shownQuestion = $"{DifficultyTag(question.difficulty)}{topic} {question.question}";
            hintShown = false;
            questionText.text = shownQuestion;
            SetTimerFrozen(false);
            answersRoot.SetActive(true);
            HiddenChoice = -1;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                answerLabels[i].text = question.choices[i];
                answerLabels[i].enabled = true;
                answerFeedback[i].gameObject.SetActive(false);
                answerButtons[i].interactable = true;
            }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>A small coloured EASY / MEDIUM / HARD label in front of the question.</summary>
        static string DifficultyTag(string difficulty) => difficulty switch
        {
            "easy" => "<size=75%><color=#2e7d32>EASY</color></size>",
            "medium" => "<size=75%><color=#b26a00>MEDIUM</color></size>",
            "hard" => "<size=75%><color=#b3261e>HARD</color></size>",
            _ => "",
        };

        /// <summary>Adds the hint under the question (Hint power-up). Returns false if it is already shown.</summary>
        public bool ShowHint(string hint)
        {
            if (hintShown) return false;
            hintShown = true;
            questionText.text = $"{shownQuestion}\n<color=#5b4bb0>Hint: {hint}</color>";
            return true;
        }

        /// <summary>
        /// Disables random wrong choices: two for 50/50, all of them (count 3) for the Answer Key. Returns false if
        /// fewer wrong choices than that are left.
        /// </summary>
        public bool RemoveWrongChoices(int correct, int count = 2)
        {
            // A hidden choice is still in play (it comes back later), so a wrong one counts as removable.
            var wrong = new List<int>();
            for (int i = 0; i < answerButtons.Length; i++)
                if (i != correct && (answerButtons[i].interactable || i == HiddenChoice)) wrong.Add(i);
            // 50/50 needs two wrong choices left; the Answer Key clears whatever is left.
            bool enough = count >= 3 ? wrong.Count > 0 : wrong.Count >= count;
            if (!enough) return false;
            for (int n = 0; n < count && wrong.Count > 0; n++)
            {
                int pick = UnityEngine.Random.Range(0, wrong.Count);
                answerButtons[wrong[pick]].interactable = false;
                if (wrong[pick] == HiddenChoice) EndHiding(enable: false);   // gone for good, so the fog lifts
                wrong.RemoveAt(pick);
            }
            // The Answer Key leaves only the right answer: if the ghost hides it, it shows it too.
            if (count >= 3 && HiddenChoice == correct) ShowHiddenChoice();
            return true;
        }

        /// <summary>Pop-Quiz Ghost: hides a choice (unreadable and unpickable) until ShowHiddenChoice.</summary>
        public void HideChoice(int index)
        {
            if (index < 0 || index >= answerButtons.Length || !answerButtons[index].interactable) return;
            HiddenChoice = index;
            answerButtons[index].interactable = false;
            answerLabels[index].enabled = false;
        }

        /// <summary>Brings the hidden choice back (half the question time has passed). Does nothing if none is hidden.</summary>
        public void ShowHiddenChoice() => EndHiding(enable: true);

        void EndHiding(bool enable)
        {
            if (HiddenChoice < 0) return;
            answerLabels[HiddenChoice].enabled = true;
            if (enable && onAnswer != null) answerButtons[HiddenChoice].interactable = true;
            HiddenChoice = -1;
        }

        public void SetTimerFrozen(bool frozen) => timerFill.color = frozen ? frozenTint : Color.white;

        /// <summary>Shows or hides the timer bar and speed bonus (Practice has no timer).</summary>
        public void ShowTimer(bool visible)
        {
            timerFill.transform.parent.gameObject.SetActive(visible);   // the bar's frame
            speedLabel.gameObject.SetActive(visible);
        }

        /// <param name="remaining">Fraction of the timer left, 0 to 1.</param>
        public void SetTimer(float remaining, float speedBonus)
        {
            timerFill.fillAmount = remaining;
            speedLabel.SetText("×{0:1}", speedBonus);   // {0:1} = one decimal place
        }

        /// <summary>Writes the seconds left on the timer bar (Time Attack, where the bar is the whole run's clock).</summary>
        public void SetClock(float seconds) => clockLabel.SetText("{0:0}s", Mathf.CeilToInt(seconds));   // {0:0} = no decimals

        /// <summary>
        /// Locks the buttons, marks the correct choice and, if different, the chosen one.
        /// Pass chosen = -1 when the timer ran out.
        /// </summary>
        public void Reveal(int correct, int chosen, string message)
        {
            onAnswer = null;
            EndHiding(enable: false);   // the answer is shown, so nothing stays hidden
            questionText.text = message;
            foreach (var button in answerButtons) button.interactable = false;
            Mark(correct, correctSprite);
            if (chosen >= 0 && chosen != correct) Mark(chosen, wrongSprite);
        }

        void Mark(int index, Sprite sprite)
        {
            answerFeedback[index].sprite = sprite;
            answerFeedback[index].gameObject.SetActive(true);
        }

        void Choose(int index)
        {
            var callback = onAnswer;
            onAnswer = null;   // one answer per question
            callback?.Invoke(index);
        }
    }
}

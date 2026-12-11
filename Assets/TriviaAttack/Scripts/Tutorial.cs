using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// How to Play: Ma'am Tala, an owl teacher, explains the battle as it happens in the first stage. BattleManager
    /// calls Teach at each first moment (the first enemy, question, right answer, miss and win); each lesson shows
    /// once. A lesson freezes the battle, puts her speech bubble on the side of the screen away from what she talks
    /// about and outlines that part of the HUD; a tap, click, Space, Enter or Esc (Android back) moves on. Skip ends
    /// the tutorial. It runs on a new game's first stage until done or skipped, and again from the main menu's ? button.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public const string TeacherName = "Ma'am Tala";

        public enum Pose { Talk, Point, Cheer }
        public enum Lesson { Welcome, FirstQuestion, FirstHit, FirstMiss, FirstWin }

        [Tooltip("Shown while a lesson is up: blocks clicks on the battle and holds the bubble and outline.")]
        public GameObject overlay;
        public RectTransform bubble;
        public Image portrait;
        public TMP_Text speech;
        public TMP_Text continueHint;
        [Tooltip("A glowing frame put around the part of the screen a lesson is about.")]
        public RectTransform highlight;
        public Button skipButton;
        public Button nextArea;
        [Tooltip("Her portraits: talking, pointing, cheering (Art/UI/Tutorial, Docs/make_menu_art.py).")]
        public Sprite[] poses = new Sprite[3];
        [Tooltip("Turned off while a lesson is up, so Esc moves the lesson on instead of pausing.")]
        public PauseMenu pauseMenu;

        [Header("What the lessons point at")]
        public RectTransform playerBar;
        public RectTransform enemyBar;
        public RectTransform questionText;
        public RectTransform answers;
        public RectTransform timer;
        public RectTransform powerUpSlots;
        public RectTransform pauseButton;
        public RectTransform comboMeter;

        /// <summary>Set by the main menu's How to Play: the next battle teaches even if the tutorial was done.</summary>
        public static bool Requested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Requested = false;

        /// <summary>Raised once when the last lesson ends or the player skips; BattleManager remembers it in the save.</summary>
        public event Action Finished;

        public bool Active { get; private set; }

        readonly HashSet<Lesson> taught = new HashSet<Lesson>();
        bool advance;

        void Awake()
        {
            overlay.SetActive(false);
            skipButton.onClick.AddListener(Skip);
            nextArea.onClick.AddListener(() => advance = true);
        }

        void OnDestroy()
        {
            if (Active && overlay.activeSelf) Time.timeScale = 1f;   // never leave the game frozen
        }

        public void Begin() => Active = true;

        /// <summary>
        /// The lesson for this moment, the first time it comes up. hasPowerUps picks the power-up line, and
        /// holdsHealPotion adds what the Heal Potion does (only when one is in a slot: replayed from the menu's "?",
        /// the slots can hold anything).
        /// </summary>
        public IEnumerator Teach(Lesson lesson, bool hasPowerUps = false, bool holdsHealPotion = false)
        {
            if (!Active || !taught.Add(lesson)) yield break;
            switch (lesson)
            {
                case Lesson.Welcome:
                    yield return Say($"Hello, Quill! I'm {TeacherName}, your teacher. A monster is blocking the way. " +
                                     "Let's beat it with what you know!", Pose.Talk, onTop: true);
                    yield return Say("This is your HP. If it runs out, you lose the stage, so protect it!", Pose.Point, playerBar);
                    yield return Say("And this is the monster's HP. Bring it down to zero to win!", Pose.Point, enemyBar);
                    break;
                case Lesson.FirstQuestion:
                    yield return Say("Read the question, then tap the right answer. A right answer makes Quill attack!",
                        Pose.Point, answers);
                    yield return Say("This bar is your timer. Answer fast for bonus damage, up to ×1.5! If time runs out, " +
                                     "the monster attacks you.", Pose.Point, timer);
                    yield return Say(hasPowerUps
                        ? "These are your power-ups. Tap one during a question to use it." +
                          (holdsHealPotion ? " Your Heal Potion gives back 30 HP." : "")
                        : "Power-ups go in these slots. Monsters sometimes drop them; tap one during a question to use it.",
                        Pose.Point, powerUpSlots);
                    yield return Say("Need a break? Tap II or press Esc to pause. The pause screen shows the last answer " +
                                     "and how to solve it, so you can study.", Pose.Point, pauseButton);
                    yield return Say("Now, your first question. Good luck!", Pose.Cheer);
                    break;
                case Lesson.FirstHit:
                    yield return Say("Great job! Every right answer in a row builds your combo, and a bigger combo " +
                                     "hits harder. Keep it going!", Pose.Cheer, comboMeter);
                    break;
                case Lesson.FirstMiss:
                    yield return Say("Oops! A wrong answer, or running out of time, lets the monster attack. Read the " +
                                     "explanation up here: it teaches you the answer for next time.", Pose.Talk, questionText);
                    break;
                case Lesson.FirstWin:
                    yield return Say("You beat it! Monsters drop coins, and sometimes power-ups.", Pose.Cheer, onTop: true);
                    yield return Say($"Clear the stage to earn up to {GameRules.StarsPerStage} stars: one for winning, one " +
                                     $"for getting {GameRules.AccuracyStarPercent}% right, and one for keeping half your HP. " +
                                     "You can do it!", Pose.Cheer, onTop: true);
                    End();
                    break;
            }
        }

        /// <summary>
        /// One speech bubble, with the battle frozen until the player moves on. Without a target the bubble goes at the
        /// bottom, or at the top with onTop (over the question panel, leaving the fighters in view).
        /// </summary>
        IEnumerator Say(string text, Pose pose, RectTransform target = null, bool onTop = false)
        {
            if (!Active) yield break;
            // A pause pressed on the very frame this lesson came up: wait for Resume, or ending the lesson would set
            // the time scale back to 1 under the open pause screen (the question hidden, its timer running).
            while (pauseMenu.IsPaused) yield return null;
            speech.text = text;
            portrait.sprite = poses[(int)pose];
            bool pauseWasOn = pauseMenu.enabled;
            pauseMenu.enabled = false;
            Time.timeScale = 0f;
            Frame(target, onTop);
            overlay.SetActive(true);
            advance = false;
            yield return null;   // the press that started this lesson doesn't also end it

            while (!advance && Active)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                                         keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                    advance = true;
                float t = Time.unscaledTime;
                highlight.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 6f));
                continueHint.alpha = 0.55f + 0.45f * Mathf.Sin(t * 4f);
                yield return null;
            }

            overlay.SetActive(false);
            Time.timeScale = 1f;
            pauseMenu.enabled = pauseWasOn;
            yield return null;   // nor does the Esc that ended it open the pause menu
        }

        /// <summary>Outlines target and moves the bubble to the other half of the screen (onTop decides without a target).</summary>
        void Frame(RectTransform target, bool onTop)
        {
            highlight.gameObject.SetActive(target != null);
            bool bubbleOnTop = onTop;
            if (target != null)
            {
                var root = (RectTransform)highlight.parent;
                var corners = new Vector3[4];
                target.GetWorldCorners(corners);
                Vector2 min = root.InverseTransformPoint(corners[0]);
                Vector2 max = root.InverseTransformPoint(corners[2]);
                const float padding = 3f;
                highlight.anchorMin = highlight.anchorMax = highlight.pivot = new Vector2(0.5f, 0.5f);
                highlight.anchoredPosition = (min + max) / 2f - root.rect.center;
                highlight.sizeDelta = max - min + Vector2.one * (2f * padding);
                bubbleOnTop = (min.y + max.y) / 2f < root.rect.center.y;   // target low on screen: bubble at the top
            }
            float edge = bubbleOnTop ? 1f : 0f;
            bubble.anchorMin = bubble.anchorMax = bubble.pivot = new Vector2(0.5f, edge);
            bubble.anchoredPosition = new Vector2(0f, bubbleOnTop ? -4f : 4f);
        }

        /// <summary>Hooked to the Skip button.</summary>
        public void Skip() => End();

        void End()
        {
            if (!Active) return;
            Active = false;
            Finished?.Invoke();
        }
    }
}

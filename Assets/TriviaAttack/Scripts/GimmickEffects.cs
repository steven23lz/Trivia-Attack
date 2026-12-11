using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Shows the enemy gimmicks (EnemyGimmick) on screen, each with its own frame animation: the Pop-Quiz Ghost's fog
    /// over the answer it hides, the Inkling's blot over the question, the Grimoire Bat's flapping winged clock by the
    /// timer, and the Red Slime's regrowing bubbles. BattleManager decides when (and applies the rules); this only plays
    /// them. All of it runs on scaled time, so the pause menu and the tutorial freeze it too.
    /// </summary>
    public class GimmickEffects : MonoBehaviour
    {
        public QuestionUI questionUI;
        [Tooltip("Fog laid over the hidden answer button (stretched to fill it).")]
        public Image fog;
        [Tooltip("Ink blot over the question text; moved to a random spot on it each time.")]
        public Image ink;
        [Tooltip("The question text, which the ink blot lands on.")]
        public RectTransform questionArea;
        [Tooltip("Winged clock beside the timer bar while a SpeedRead enemy is up.")]
        public Image speedIcon;
        [Tooltip("World-space sprite played over a regenerating enemy.")]
        public SpriteRenderer regen;

        [Header("Frames (in order)")]
        public Sprite[] fogFrames;
        [Tooltip("The fog blowing away when the hidden answer comes back.")]
        public Sprite[] fogClearFrames;
        [Tooltip("Splat (the first 3), wobble while it covers the question (the next 2), then shrink away (the rest).")]
        public Sprite[] inkFrames;
        public Sprite[] speedFrames;
        public Sprite[] regenFrames;

        [Header("Timing")]
        public float fps = 8f;
        public float fastFps = 14f;

        const int InkSplatFrames = 3, InkHoldFrames = 2;

        Coroutine questionRoutine, regenRoutine;

        void Awake()
        {
            Hide(fog);
            Hide(ink);
            Hide(speedIcon);
            if (regen) regen.gameObject.SetActive(false);
        }

        static void Hide(Image image)
        {
            if (image) image.gameObject.SetActive(false);
        }

        /// <summary>A new enemy is up: the winged clock shows while it shortens the timer.</summary>
        public void SetEnemy(EnemyGimmick gimmick, bool timed)
        {
            if (speedIcon) speedIcon.gameObject.SetActive(gimmick == EnemyGimmick.SpeedRead && timed && HasFrames(speedFrames));
        }

        void Update()
        {
            if (speedIcon && speedIcon.gameObject.activeSelf)
                speedIcon.sprite = speedFrames[Mathf.FloorToInt(Time.time * fastFps) % speedFrames.Length];
        }

        /// <summary>
        /// A question is up: the Pop-Quiz Ghost hides one answer until revealSeconds have passed, the Inkling splats
        /// the question for GimmickRules.InkSeconds.
        /// </summary>
        public void BeginQuestion(EnemyGimmick gimmick, float revealSeconds)
        {
            EndQuestion();
            if (gimmick == EnemyGimmick.VanishingChoice && fog && HasFrames(fogFrames))
                questionRoutine = StartCoroutine(HideAnswer(revealSeconds));
            else if (gimmick == EnemyGimmick.InkSplat && ink && questionArea && HasFrames(inkFrames))
                questionRoutine = StartCoroutine(Splat(GimmickRules.InkSeconds));
        }

        /// <summary>The question is over (answered, skipped, timed out): clears its fog or ink at once.</summary>
        public void EndQuestion()
        {
            if (questionRoutine != null) StopCoroutine(questionRoutine);
            questionRoutine = null;
            Hide(fog);
            Hide(ink);
        }

        /// <summary>The Red Slime regrows: bubbles and sparkles rise over it.</summary>
        public void PlayRegen(Vector3 worldPosition, float scale)
        {
            if (!regen || !HasFrames(regenFrames) || !isActiveAndEnabled) return;
            if (regenRoutine != null) StopCoroutine(regenRoutine);
            regenRoutine = StartCoroutine(Regen(worldPosition, scale));
        }

        static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

        IEnumerator HideAnswer(float revealSeconds)
        {
            // Any answer may vanish, the right one included.
            int choice = Random.Range(0, questionUI.answerButtons.Length);
            questionUI.HideChoice(choice);
            if (questionUI.HiddenChoice != choice) yield break;   // already taken away (can't happen on a fresh question)

            var button = (RectTransform)questionUI.answerButtons[choice].transform;
            var rect = fog.rectTransform;
            rect.SetParent(button, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();   // over the label and the key number
            fog.color = Color.white;
            fog.gameObject.SetActive(true);

            // The fog swirls until the time is up, or until a power-up (50/50, Answer Key) settles that answer.
            for (float t = 0f; t < revealSeconds && questionUI.HiddenChoice == choice; t += Time.deltaTime)
            {
                fog.sprite = fogFrames[Mathf.FloorToInt(t * fps) % fogFrames.Length];
                yield return null;
            }
            questionUI.ShowHiddenChoice();
            AudioManager.Play(Sfx.Whoosh, 1.5f, 0.5f);
            yield return PlayOnce(fog, fogClearFrames, fastFps, fade: true);
            Hide(fog);
            questionRoutine = null;
        }

        IEnumerator Splat(float seconds)
        {
            var rect = ink.rectTransform;
            // Somewhere along the question, never quite at an edge.
            float halfRoom = Mathf.Max(0f, (questionArea.rect.width - rect.rect.width) * 0.5f);
            rect.anchoredPosition = new Vector2(Random.Range(-halfRoom, halfRoom) * 0.8f, rect.anchoredPosition.y);
            ink.color = Color.white;
            ink.gameObject.SetActive(true);
            AudioManager.Play(Sfx.Hit, 0.6f, 0.6f);   // a wet, low splat

            int splat = Mathf.Min(InkSplatFrames, inkFrames.Length);
            for (int i = 0; i < splat; i++)
            {
                ink.sprite = inkFrames[i];
                yield return new WaitForSeconds(1f / fastFps);
            }
            int hold = Mathf.Min(InkHoldFrames, inkFrames.Length - splat);
            for (float t = splat / fastFps; t < seconds; t += Time.deltaTime)
            {
                if (hold > 0) ink.sprite = inkFrames[splat + Mathf.FloorToInt(t * fps * 0.5f) % hold];
                yield return null;
            }
            var away = new Sprite[Mathf.Max(0, inkFrames.Length - splat - hold)];
            System.Array.Copy(inkFrames, splat + hold, away, 0, away.Length);
            yield return PlayOnce(ink, away, fps, fade: true);
            Hide(ink);
            questionRoutine = null;
        }

        IEnumerator Regen(Vector3 worldPosition, float scale)
        {
            regen.transform.position = worldPosition;
            regen.transform.localScale = Vector3.one * Mathf.Max(1f, scale * 0.75f);
            regen.gameObject.SetActive(true);
            foreach (var frame in regenFrames)
            {
                regen.sprite = frame;
                yield return new WaitForSeconds(1f / fps * 1.5f);
            }
            regen.gameObject.SetActive(false);
            regenRoutine = null;
        }

        /// <summary>Plays frames once on image, fading it out over them when fade is set.</summary>
        static IEnumerator PlayOnce(Image image, Sprite[] frames, float framesPerSecond, bool fade)
        {
            if (!HasFrames(frames)) yield break;
            for (int i = 0; i < frames.Length; i++)
            {
                image.sprite = frames[i];
                if (fade) image.color = new Color(1f, 1f, 1f, 1f - (float)i / frames.Length * 0.6f);
                yield return new WaitForSeconds(1f / framesPerSecond);
            }
        }
    }
}

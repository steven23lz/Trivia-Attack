using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The title screen: mode cards (Adventure, Subject Practice and Time Attack with their subject picker,
    /// Survival, and Boss Rush once graduated), the player's stars, coins and graduation, and the settings gear.
    /// When the game starts, the cards wait behind "Press any key to start"; the first press makes Quill slash and
    /// brings them in (on the web this first press also lets the browser play sound).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        /// <summary>Picker subjects: the question files, then "mixed" for all of them.</summary>
        public static readonly string[] Subjects = GameRules.Subjects.Append("mixed").ToArray();
        /// <summary>Practice levels: "adaptive" asks all three, moving with the player's answers (AdaptiveDifficulty).</summary>
        public static readonly string[] Levels = { "adaptive", "easy", "medium", "hard" };

        public CampaignData campaign;
        public TMP_Text starsText;
        public TMP_Text coinsText;
        [Tooltip("The progress card's bottom line: Graduated! once the final stage is cleared, and the Honours count.")]
        public TMP_Text honoursLine;
        [Tooltip("The progress card opens it.")]
        public HonoursHall honours;
        [Tooltip("Under Quill: his title from the first badge worn; hidden with none.")]
        public GameObject titlePlate;
        public TMP_Text titleText;
        [Tooltip("The Survival card's description; the best run is added to it.")]
        public TMP_Text survivalCaption;
        [Tooltip("The Boss Rush card: locked until the player graduates.")]
        public Button bossRushCard;
        public GameObject bossRushLock;
        public TMP_Text bossRushCaption;

        [Header("Title and settings")]
        [Tooltip("The mode cards; hidden until the first press after the game starts.")]
        public CanvasGroup modes;
        [Tooltip("The dark plate holding pressStartText; hidden after the first press.")]
        public GameObject pressStart;
        public TMP_Text pressStartText;
        public SpriteAnimator quill;
        public SettingsPanel settings;
        public CreditsPanel credits;
        [Tooltip("\"Exit Trivia Attack?\" with Exit and Stay: Android's back button (or Esc) with no panel open.")]
        public GameObject exitDialog;

        [Header("Subject picker (Practice and Time Attack)")]
        public GameObject pickerPanel;
        public TMP_Text pickerTitle;
        [Tooltip("One per entry of Subjects, in the same order.")]
        public Button[] subjectButtons;
        [Tooltip("Parent of the level buttons; Time Attack hides it (its questions adapt).")]
        public GameObject levelRow;
        [Tooltip("One per entry of Levels, in the same order.")]
        public Button[] levelButtons;
        public TMP_Text pickerChoice;
        public Sprite normalSprite;
        public Sprite selectedSprite;

        static bool started;   // the title's "press any key" is shown once per launch

        /// <summary>Set by the final graduation's Roll Credits: the menu opens straight into the credits.</summary>
        public static bool RollCreditsOnStart;

        SaveData save;
        float ignorePressesUntil;   // the tap that closes the exit dialog mustn't also start the title
        GameMode pickerMode = GameMode.Practice;
        int subject, level;
        Vector2 choicePosition;   // under the level row; Time Attack moves the line up into the row's place

        void Start()
        {
            save = SaveSystem.Get(campaign);
            int stars = campaign.Stages.Sum(s => save.StarsFor(s.name));
            starsText.text = $"{stars}/{campaign.Stages.Length * 3}";
            coinsText.text = save.coins.ToString();
            // Badges earned outside a battle (days played, or what an older save already shows).
            if (Badges.CheckNew(save, campaign).Count > 0) SaveSystem.Save();
            honours.Changed += RefreshHonours;
            RefreshHonours();
            int survivalBest = save.BestScore(BattleSetup.ScoreKey(GameMode.Survival, Subjects));
            if (survivalBest > 0) survivalCaption.text = $"Endless waves that get harder. Best: {survivalBest} enemies.";
            bossRushCard.interactable = save.graduated;
            bossRushLock.SetActive(!save.graduated);
            int bossRushBest = save.BestScore(BattleSetup.ScoreKey(GameMode.BossRush, Subjects));
            bossRushCaption.text = !save.graduated ? "Graduate to unlock: every boss, back to back."
                : bossRushBest > 0 ? $"Every boss, back to back. Best time {GameRules.Clock(bossRushBest)}."
                : "Every boss, back to back. Beat your best time!";

            for (int i = 0; i < subjectButtons.Length; i++)
            {
                int index = i;
                subjectButtons[i].onClick.AddListener(() => { subject = index; RefreshPicker(); });
            }
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int index = i;
                levelButtons[i].onClick.AddListener(() => { level = index; RefreshPicker(); });
            }
            choicePosition = pickerChoice.rectTransform.anchoredPosition;
            pickerPanel.SetActive(false);

            if (RollCreditsOnStart) started = true;   // no title prompt in front of the credits
            pressStartText.text = Application.isMobilePlatform ? "Tap to start" : "Press any key to start";
            pressStart.SetActive(!started);
            ShowModes(started ? 1f : 0f);
            if (RollCreditsOnStart)
            {
                RollCreditsOnStart = false;
                credits.Open();
            }
        }

        void OnDestroy()
        {
            if (honours) honours.Changed -= RefreshHonours;
        }

        void RefreshHonours()
        {
            int earned = Badges.All.Count(b => Badges.IsEarned(save, b));
            string count = $"Honours {earned}/{Badges.All.Length}";
            honoursLine.text = save.graduated ? $"<color=#FFCE3A>Graduated!</color>  {count}" : $"{count}  >";
            var title = Badges.Equipped(save).FirstOrDefault();
            titlePlate.SetActive(title != null);
            if (title != null) titleText.text = $"Quill, {title.name}";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            started = false;
            RollCreditsOnStart = false;
        }

        void Update()
        {
            // Esc, and Android's back button, which arrives as Esc.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Back();
                return;
            }
            if (!started)
            {
                pressStartText.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);   // a slow pulse
                if (exitDialog.activeSelf || Time.unscaledTime < ignorePressesUntil) return;
                string pressedBy = PressedBy();
                // A device can report a press as the window opens, so the first moments don't count.
                if (pressedBy == null || Time.timeSinceLevelLoad < 0.3f) return;
                Debug.Log($"MainMenu: started by {pressedBy}");
                StartCoroutine(Begin());
            }
        }

        /// <summary>Back: closes the top panel, or with none open asks whether to leave the game.</summary>
        void Back()
        {
            if (SceneFader.Busy) return;   // leaving or just arrived: the fade's cover takes no input either
            if (exitDialog.activeSelf) CancelExit();
            else if (credits.IsOpen) credits.Close();
            else if (honours.IsOpen) honours.Close();
            else if (settings.IsOpen) settings.Close();
            else if (pickerPanel.activeSelf) ClosePicker();
            else exitDialog.SetActive(true);
        }

        /// <summary>Hooked to the exit dialog's Exit button.</summary>
        public void ConfirmExit()
        {
            SaveSystem.Save();
            Application.Quit();   // does nothing in the Editor
        }

        /// <summary>Hooked to the exit dialog's Stay button.</summary>
        public void CancelExit()
        {
            exitDialog.SetActive(false);
            ignorePressesUntil = Time.unscaledTime + 0.25f;
        }

        /// <summary>The key or pointer pressed this frame, or null (also used to skip the studio intro).</summary>
        internal static string PressedBy()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
            {
                foreach (var key in keyboard.allKeys)
                    if (key != null && key.wasPressedThisFrame) return key.path;
                return keyboard.anyKey.path;
            }
            var pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame ? pointer.press.path : null;
        }

        /// <summary>The first press: Quill slashes and the mode cards fade in.</summary>
        IEnumerator Begin()
        {
            started = true;
            pressStart.SetActive(false);
            AudioManager.Play(Sfx.Whoosh);
            if (quill.HasClip("attack")) quill.Play("attack", restart: true, onComplete: () => quill.Play(quill.startClip));
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                ShowModes(t);
                yield return null;
            }
            ShowModes(1f);
        }

        void ShowModes(float alpha)
        {
            modes.alpha = alpha;
            modes.interactable = modes.blocksRaycasts = alpha >= 1f;
        }

        void RefreshPicker()
        {
            for (int i = 0; i < subjectButtons.Length; i++)
                ((Image)subjectButtons[i].targetGraphic).sprite = i == subject ? selectedSprite : normalSprite;
            for (int i = 0; i < levelButtons.Length; i++)
                ((Image)levelButtons[i].targetGraphic).sprite = i == level ? selectedSprite : normalSprite;

            string subjectName = GameRules.Title(Subjects[subject]);
            if (pickerMode == GameMode.TimeAttack)
            {
                int best = save.BestScore(BattleSetup.ScoreKey(GameMode.TimeAttack, PickedSubjects()));
                pickerChoice.text = $"{subjectName}: {GameRules.TimeAttackSeconds:0} seconds to deal as much damage as " +
                    $"you can. Fast answers hit harder; wrong ones cost {GameRules.WrongAnswerPenalty:0} s." +
                    (best > 0 ? $" Best: {best}." : "");
                return;
            }
            string levelText = Levels[level] == "adaptive"
                ? "questions that get harder as you answer right"
                : $"{Levels[level]} questions";
            pickerChoice.text = $"{subjectName}: {levelText}. No timer and no game over.";
        }

        string[] PickedSubjects() => Subjects[subject] == "mixed" ? new string[0] : new[] { Subjects[subject] };

        /// <summary>Hooked to the Adventure button.</summary>
        public void PlayAdventure() => SceneFader.Load(SceneNames.WorldMap);

        /// <summary>Hooked to the Subject Practice button.</summary>
        public void OpenPractice() => OpenPicker(GameMode.Practice, "Subject Practice");

        /// <summary>Hooked to the Time Attack button.</summary>
        public void OpenTimeAttack() => OpenPicker(GameMode.TimeAttack, "Time Attack");

        void OpenPicker(GameMode mode, string title)
        {
            pickerMode = mode;
            pickerTitle.text = title;
            levelRow.SetActive(mode == GameMode.Practice);
            pickerChoice.rectTransform.anchoredPosition = choicePosition + (levelRow.activeSelf ? Vector2.zero : new Vector2(0f, 12f));
            RefreshPicker();
            pickerPanel.SetActive(true);
        }

        /// <summary>Hooked to the gear button.</summary>
        public void OpenSettings() => settings.Open();

        /// <summary>Hooked to the progress card: the Honours Hall.</summary>
        public void OpenHonours() => honours.Open();

        /// <summary>Hooked to the ? button: the first stage with Ma'am Tala's lessons, even if the tutorial was done.</summary>
        public void HowToPlay()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            BattleSetup.Mode = GameMode.Adventure;
            BattleSetup.Stage = campaign.Stages[0];
            Tutorial.Requested = true;
            SceneFader.Load(SceneNames.Battle);
        }

        /// <summary>Hooked to the Credits button (top left).</summary>
        public void OpenCredits() => credits.Open();

        /// <summary>Hooked to the picker's Back button.</summary>
        public void ClosePicker() => pickerPanel.SetActive(false);

        /// <summary>Hooked to the picker's Start button: Practice or Time Attack with the picked subject.</summary>
        public void StartPicked()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            BattleSetup.Mode = pickerMode;
            BattleSetup.Subjects = PickedSubjects();
            BattleSetup.Difficulties = pickerMode == GameMode.Practice && Levels[level] != "adaptive"
                ? new[] { Levels[level] }
                : new string[0];
            SceneFader.Load(SceneNames.Battle);
        }

        /// <summary>Hooked to the Survival button: every subject, all difficulties by wave.</summary>
        public void PlaySurvival() => PlayAllSubjects(GameMode.Survival);

        /// <summary>Hooked to the Boss Rush button (interactable once graduated).</summary>
        public void PlayBossRush() => PlayAllSubjects(GameMode.BossRush);

        static void PlayAllSubjects(GameMode mode)
        {

            if (SceneFader.Busy) return;   // a fade already set up the next scene
            BattleSetup.Mode = mode;
            BattleSetup.Subjects = new string[0];
            BattleSetup.Difficulties = new string[0];
            SceneFader.Load(SceneNames.Battle);
        }
    }
}

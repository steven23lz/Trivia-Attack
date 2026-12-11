using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Settings, from the main menu's gear and the pause menu: music and sound volume, full screen (not on phones),
    /// and on the main menu Reset Progress (two taps) and Quit Game (desktop builds). Volumes and the screen mode
    /// belong to the device, not the save file.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public Slider musicSlider;
        public TMP_Text musicValue;
        public Slider sfxSlider;
        public TMP_Text sfxValue;
        [Tooltip("The full screen row; hidden on phones and tablets.")]
        public GameObject fullScreenRow;
        public TMP_Text fullScreenLabel;
        [Tooltip("Main menu only (null in the pause menu).")]
        public Button resetButton;
        public TMP_Text resetLabel;
        [Tooltip("Main menu only, and only in desktop builds.")]
        public Button quitButton;
        public TMP_Text versionText;

        const string ResetText = "Reset Progress";
        const float PreviewGap = 0.12f;   // seconds between sound previews while dragging

        bool resetArmed;
        float lastPreview = -1f;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            musicSlider.onValueChanged.AddListener(value =>
            {
                AudioManager.MusicVolume = value;
                Refresh();
            });
            sfxSlider.onValueChanged.AddListener(value =>
            {
                AudioManager.SfxVolume = value;
                Refresh();
                // Unscaled: the pause menu runs at timeScale 0.
                if (Time.unscaledTime - lastPreview < PreviewGap) return;
                lastPreview = Time.unscaledTime;
                AudioManager.Play(Sfx.Coin);   // a taste of the new level
            });
            fullScreenRow.SetActive(!Application.isMobilePlatform);
            if (quitButton) quitButton.gameObject.SetActive(!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer);
            if (versionText) versionText.text = $"Trivia Attack v{Application.version}";
        }

        /// <summary>Hooked to the gear and the pause menu's Settings button.</summary>
        public void Open()
        {
            resetArmed = false;
            musicSlider.SetValueWithoutNotify(AudioManager.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);
            Refresh();
            gameObject.SetActive(true);
        }

        /// <summary>Hooked to the Close button; Esc also closes it (MainMenu, PauseMenu).</summary>
        public void Close()
        {
            PlayerPrefs.Save();
            gameObject.SetActive(false);
        }

        /// <summary>Hooked to the full screen On/Off button.</summary>
        public void ToggleFullScreen()
        {
            bool full = !Screen.fullScreen;
            Screen.fullScreenMode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            fullScreenLabel.text = full ? "On" : "Off";   // Screen.fullScreen only changes at the end of the frame
        }

        /// <summary>Hooked to Reset Progress: the first tap asks, the second erases the save and restarts.</summary>
        public void ResetProgress()
        {
            if (!resetArmed)
            {
                resetArmed = true;
                resetLabel.text = "Tap again to erase all";
                return;
            }
            SaveSystem.Delete();
            BattleSetup.Clear();   // forget the last stage played, which the new game hasn't unlocked
            SceneFader.Load(SceneNames.MainMenu);
        }

        /// <summary>Hooked to Quit Game (desktop builds). Saves first, like the exit dialog.</summary>
        public void QuitGame()
        {
            SaveSystem.Save();
            Application.Quit();
        }

        void Refresh()
        {
            musicValue.text = $"{Mathf.RoundToInt(musicSlider.value * 100f)}%";
            sfxValue.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
            fullScreenLabel.text = Screen.fullScreen ? "On" : "Off";
            if (resetLabel && !resetArmed) resetLabel.text = ResetText;
        }
    }
}

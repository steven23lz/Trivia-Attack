using TMPro;
using UnityEngine;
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

        /// <param name="starCount">0–3, or -1 to hide the stars (modes without stars).</param>
        public void Show(string titleText, int starCount, string statsText, bool canContinue, bool canGraduate)
        {
            title.text = titleText;
            stats.text = statsText;
            stars[0].transform.parent.gameObject.SetActive(starCount >= 0);
            for (int i = 0; i < stars.Length; i++) stars[i].sprite = i < starCount ? starFull : starEmpty;
            nextButton.SetActive(canContinue);
            graduateButton.SetActive(canGraduate);
            gameObject.SetActive(true);
        }
    }
}

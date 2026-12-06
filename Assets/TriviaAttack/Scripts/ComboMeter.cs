using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// Shows the combo multiplier the next hit will get: the player's after correct answers in a row, or the
    /// enemy's after wrong ones. Only one side can have a streak at a time.
    /// </summary>
    public class ComboMeter : MonoBehaviour
    {
        [Tooltip("Image with Image Type: Filled. Empty at ×1.0, full at the maximum combo.")]
        public Image fill;
        public TMP_Text label;
        public Sprite playerFill;
        public Sprite enemyFill;

        public void Show(int playerStreak, int enemyStreak)
        {
            bool enemy = enemyStreak > 0;
            float multiplier = DamageFormula.ComboMultiplier(enemy ? enemyStreak : playerStreak);
            fill.sprite = enemy ? enemyFill : playerFill;
            fill.fillAmount = (multiplier - 1f) / (DamageFormula.MaxCombo - 1f);
            label.SetText(enemy ? "Enemy combo ×{0:1}" : "Combo ×{0:1}", multiplier);   // {0:1} = one decimal place
        }
    }
}

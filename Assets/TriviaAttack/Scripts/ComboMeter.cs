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
        [Tooltip("Seconds the bar takes to slide to a new value.")]
        public float slideSeconds = 0.3f;
        [Tooltip("How big the label pops when a combo grows, and for how long.")]
        public float popScale = 1.25f;
        public float popSeconds = 0.18f;

        float from, to;
        float progress = 1f, pop = 1f;   // 0 to 1 along the slide and the pop; 1 = at rest
        float lastMultiplier = 1f;
        bool lastEnemy;

        public void Show(int playerStreak, int enemyStreak)
        {
            bool enemy = enemyStreak > 0;
            float multiplier = DamageFormula.ComboMultiplier(enemy ? enemyStreak : playerStreak);
            fill.sprite = enemy ? enemyFill : playerFill;
            label.SetText(enemy ? "Enemy combo ×{0:1}" : "Combo ×{0:1}", multiplier);   // {0:1} = one decimal place

            float value = (multiplier - 1f) / (DamageFormula.MaxCombo - 1f);
            bool switched = enemy != lastEnemy;   // the streak changed sides: the new bar grows from empty
            if (!isActiveAndEnabled || slideSeconds <= 0f)
            {
                progress = 1f;
                fill.fillAmount = to = value;
            }
            else if (switched || !Mathf.Approximately(value, to))
            {
                from = switched ? 0f : fill.fillAmount;
                to = value;
                progress = 0f;
            }
            if (multiplier > lastMultiplier + 0.001f || (switched && multiplier > 1f)) pop = 0f;   // a growing combo pops
            lastMultiplier = multiplier;
            lastEnemy = enemy;
        }

        void Update()
        {
            if (progress < 1f)
            {
                progress = Mathf.Min(1f, progress + Time.deltaTime / slideSeconds);
                fill.fillAmount = Mathf.Lerp(from, to, Ease.OutCubic(progress));
            }
            if (pop < 1f)
            {
                pop = Mathf.Min(1f, pop + Time.deltaTime / Mathf.Max(0.01f, popSeconds));
                label.rectTransform.localScale = Vector3.one * (1f + (popScale - 1f) * Ease.Pop(pop));
            }
        }
    }
}

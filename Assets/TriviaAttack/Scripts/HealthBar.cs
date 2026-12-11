using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>Shows a Combatant's health as a filled bar and a "Name  hp/max" label.</summary>
    public class HealthBar : MonoBehaviour
    {
        public Combatant target;
        [Tooltip("Image with Image Type: Filled.")]
        public Image fill;
        public TMP_Text label;
        [Tooltip("Seconds the bar takes to slide to a new value, so damage is seen and not just read.")]
        public float slideSeconds = 0.3f;

        float from, to;
        float progress = 1f;   // 0 to 1 along the slide; 1 = at rest
        bool started;

        void OnEnable() => target.HealthChanged += Refresh;
        void OnDisable() => target.HealthChanged -= Refresh;

        void Start()
        {
            Refresh(target.Health, target.maxHealth);   // the first value is shown at once
            started = true;
        }

        void Refresh(int health, int maxHealth)
        {
            label.text = $"{target.displayName}  {health}/{maxHealth}";
            to = maxHealth > 0 ? (float)health / maxHealth : 0f;
            if (!started || slideSeconds <= 0f)
            {
                progress = 1f;
                fill.fillAmount = to;
                return;
            }
            from = fill.fillAmount;
            progress = 0f;
        }

        void Update()
        {
            if (progress >= 1f) return;
            progress = Mathf.Min(1f, progress + Time.deltaTime / slideSeconds);
            fill.fillAmount = Mathf.Lerp(from, to, Ease.OutCubic(progress));
        }
    }
}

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

        void OnEnable() => target.HealthChanged += Refresh;
        void OnDisable() => target.HealthChanged -= Refresh;
        void Start() => Refresh(target.Health, target.maxHealth);

        void Refresh(int health, int maxHealth)
        {
            fill.fillAmount = (float)health / maxHealth;
            label.text = $"{target.displayName}  {health}/{maxHealth}";
        }
    }
}

using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// The player's damage: base × speed × combo × powerUp, rounded to a whole number.
    /// Starting values from the design plan; tune them in playtests.
    /// </summary>
    public static class DamageFormula
    {
        public const float MaxCombo = 2f;

        public static int BaseDamage(string difficulty) => difficulty switch
        {
            "easy" => 10,
            "hard" => 25,
            _ => 15,
        };

        /// <param name="timeUsed">Fraction of the question timer used before answering, 0 to 1.</param>
        /// <param name="top">The first third's bonus: 1.5, or 1.6 with the Quiz Bee Champion badge.</param>
        public static float SpeedBonus(float timeUsed, float top = 1.5f) => timeUsed < 1f / 3f ? top : timeUsed < 2f / 3f ? 1.2f : 1f;

        /// <param name="streak">Correct answers in a row before this one; a wrong answer or timeout resets it to 0.</param>
        public static float ComboMultiplier(int streak) => Mathf.Min(MaxCombo, 1f + 0.1f * streak);

        public static int Calculate(string difficulty, float timeUsed, int streak, float powerUp = 1f, float topSpeed = 1.5f) =>
            Mathf.RoundToInt(BaseDamage(difficulty) * SpeedBonus(timeUsed, topSpeed) * ComboMultiplier(streak) * powerUp);

        /// <summary>An enemy's hit: its base damage × its own combo.</summary>
        /// <param name="enemyStreak">Hits this enemy landed in a row before this one; a correct answer resets it to 0.</param>
        public static int EnemyDamage(int baseDamage, int enemyStreak) =>
            Mathf.RoundToInt(baseDamage * ComboMultiplier(enemyStreak));

        /// <summary>An enemy's max health at a level (Survival's wave number): +20% per level above 1.</summary>
        public static int LevelledHealth(int baseHealth, int level) => Mathf.RoundToInt(baseHealth * (1f + 0.2f * (level - 1)));

        /// <summary>An enemy's damage per hit at a level: +10% per level above 1.</summary>
        public static int LevelledDamage(int baseDamage, int level) => Mathf.RoundToInt(baseDamage * (1f + 0.1f * (level - 1)));
    }
}

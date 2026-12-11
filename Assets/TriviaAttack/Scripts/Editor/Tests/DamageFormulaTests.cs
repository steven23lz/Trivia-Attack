using NUnit.Framework;

namespace TriviaAttack.Tests
{
    /// <summary>The battle maths in CLAUDE.md's "Battle rules": damage = base × speed × combo × power-up.</summary>
    public class DamageFormulaTests
    {
        [TestCase("easy", 10)]
        [TestCase("medium", 15)]
        [TestCase("hard", 25)]
        [TestCase("unknown", 15)]   // anything else counts as medium
        public void BaseDamage_ByDifficulty(string difficulty, int expected) =>
            Assert.AreEqual(expected, DamageFormula.BaseDamage(difficulty));

        [TestCase(0f, 1.5f)]
        [TestCase(0.33f, 1.5f)]
        [TestCase(0.34f, 1.2f)]
        [TestCase(0.66f, 1.2f)]
        [TestCase(0.67f, 1f)]
        [TestCase(1f, 1f)]
        public void SpeedBonus_ByThirdOfTheTimer(float timeUsed, float expected) =>
            Assert.AreEqual(expected, DamageFormula.SpeedBonus(timeUsed), 1e-5f);

        [Test]
        public void SpeedBonus_QuizBeeBadgeRaisesOnlyTheTopTier()
        {
            Assert.AreEqual(1.6f, DamageFormula.SpeedBonus(0.1f, 1.6f), 1e-5f);
            Assert.AreEqual(1.2f, DamageFormula.SpeedBonus(0.5f, 1.6f), 1e-5f);
        }

        [TestCase(0, 1f)]
        [TestCase(1, 1.1f)]
        [TestCase(5, 1.5f)]
        [TestCase(10, 2f)]
        [TestCase(25, 2f)]   // capped at ×2.0
        public void ComboMultiplier_GrowsByATenthAndCapsAtTwo(int streak, float expected) =>
            Assert.AreEqual(expected, DamageFormula.ComboMultiplier(streak), 1e-5f);

        [Test]
        public void Calculate_MultipliesEveryFactorAndRounds()
        {
            Assert.AreEqual(10, DamageFormula.Calculate("easy", 0.9f, 0));            // 10 × 1 × 1
            Assert.AreEqual(75, DamageFormula.Calculate("hard", 0f, 10));             // 25 × 1.5 × 2
            Assert.AreEqual(150, DamageFormula.Calculate("hard", 0f, 10, 2f));        // Double Damage
            Assert.AreEqual(20, DamageFormula.Calculate("medium", 0.5f, 1));          // 15 × 1.2 × 1.1 = 19.8
        }

        [Test]
        public void EnemyDamage_UsesTheEnemysOwnCombo()
        {
            Assert.AreEqual(8, DamageFormula.EnemyDamage(8, 0));
            Assert.AreEqual(13, DamageFormula.EnemyDamage(10, 3));    // 10 × 1.3
            Assert.AreEqual(36, DamageFormula.EnemyDamage(18, 50));   // capped at ×2
        }

        [Test]
        public void LevelledStats_SurvivalWavesAddTwentyPercentHealthAndTenPercentDamage()
        {
            Assert.AreEqual(40, DamageFormula.LevelledHealth(40, 1));
            Assert.AreEqual(56, DamageFormula.LevelledHealth(40, 3));   // +40%
            Assert.AreEqual(10, DamageFormula.LevelledDamage(10, 1));
            Assert.AreEqual(12, DamageFormula.LevelledDamage(10, 3));   // +20%
        }
    }
}

using NUnit.Framework;

namespace TriviaAttack.Tests
{
    /// <summary>The shared rules (GameRules) and the enemy gimmicks' wording (GimmickRules).</summary>
    public class GameRulesTests
    {
        [TestCase(8, 10, true)]
        [TestCase(4, 5, true)]
        [TestCase(35, 44, false)]   // 79.5%: shown as 80% but short of it
        [TestCase(0, 0, false)]     // no answers, no accuracy star
        public void TheAccuracyStarNeedsAFullEightyPercent(int correct, int answered, bool earned) =>
            Assert.AreEqual(earned, GameRules.EarnsAccuracyStar(correct, answered));

        [Test]
        public void TitleCapitalisesTheFirstLetter()
        {
            Assert.AreEqual("Math", GameRules.Title("math"));
            Assert.AreEqual("", GameRules.Title(""));
        }

        [Test]
        public void ClockShowsMinutesAndSeconds() => Assert.AreEqual("2:05", GameRules.Clock(125));

        [Test]
        public void EveryGimmickButNoneHasAWarning()
        {
            foreach (EnemyGimmick gimmick in System.Enum.GetValues(typeof(EnemyGimmick)))
                Assert.AreEqual(gimmick != EnemyGimmick.None, GimmickRules.Warning(gimmick, timed: true).Length > 0, gimmick.ToString());
        }

        [Test]
        public void SpeedReadSaysNothingWithoutAQuestionTimer() =>
            Assert.AreEqual("", GimmickRules.Warning(EnemyGimmick.SpeedRead, timed: false));
    }
}

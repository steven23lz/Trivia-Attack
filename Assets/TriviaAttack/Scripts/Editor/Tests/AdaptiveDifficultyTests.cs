using NUnit.Framework;

namespace TriviaAttack.Tests
{
    /// <summary>Adaptive difficulty: +0.35 per correct answer, -0.5 per miss, within the battle's allowed levels.</summary>
    public class AdaptiveDifficultyTests
    {
        [Test]
        public void StartsAtTheEasiestAllowedLevel()
        {
            Assert.AreEqual("easy", new AdaptiveDifficulty(new string[0]).Current);
            Assert.AreEqual("medium", new AdaptiveDifficulty(new[] { "medium", "hard" }).Current);
            Assert.AreEqual("hard", new AdaptiveDifficulty(new[] { "hard" }).Current);
        }

        [Test]
        public void TwoCorrectAnswersMoveUpALevel()
        {
            var adaptive = new AdaptiveDifficulty(new string[0]);
            adaptive.Record(true);
            Assert.AreEqual("easy", adaptive.Current);     // 0.35
            adaptive.Record(true);
            Assert.AreEqual("medium", adaptive.Current);   // 0.70
        }

        [Test]
        public void AMissMovesBackDown()
        {
            var adaptive = new AdaptiveDifficulty(new string[0]);
            adaptive.Record(true);
            adaptive.Record(true);
            adaptive.Record(false);
            Assert.AreEqual("easy", adaptive.Current);     // 0.20
        }

        [Test]
        public void NeverLeavesTheAllowedRange()
        {
            var adaptive = new AdaptiveDifficulty(new[] { "easy", "medium" });
            for (int i = 0; i < 20; i++) adaptive.Record(true);
            Assert.AreEqual("medium", adaptive.Current);
            for (int i = 0; i < 20; i++) adaptive.Record(false);
            Assert.AreEqual("easy", adaptive.Current);
        }

        [Test]
        public void SetAllowed_MovesTheLevelIntoTheNewRange()
        {
            // Survival's later waves allow only harder questions.
            var adaptive = new AdaptiveDifficulty(new[] { "easy", "medium" });
            adaptive.SetAllowed(new[] { "hard" });
            Assert.AreEqual("hard", adaptive.Current);
        }
    }
}

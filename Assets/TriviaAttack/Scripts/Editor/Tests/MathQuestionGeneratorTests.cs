using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TriviaAttack.Tests
{
    /// <summary>
    /// Generated math questions: each one is worked out again from its own text, so a wrong "correct" answer fails.
    /// Many runs per difficulty cover every template and many random numbers.
    /// </summary>
    public class MathQuestionGeneratorTests
    {
        const int Runs = 500;

        [SetUp]
        public void Seed() => UnityEngine.Random.InitState(1234);

        [TestCase("easy")]
        [TestCase("medium")]
        [TestCase("hard")]
        public void FourDistinctPositiveWholeNumberChoices(string difficulty)
        {
            for (int i = 0; i < Runs; i++)
            {
                var q = MathQuestionGenerator.Generate(difficulty);
                Assert.AreEqual(4, q.choices.Length, q.question);
                Assert.AreEqual(4, q.choices.Distinct().Count(), $"{q.question}: {string.Join(", ", q.choices)}");
                foreach (string choice in q.choices)
                    Assert.That(int.TryParse(choice, out int n) && n > 0, $"{q.question}: choice '{choice}' is not a positive whole number");
                Assert.AreEqual(0, q.answer, "the correct choice comes first; QuestionBank shuffles");
                Assert.AreEqual(difficulty, q.difficulty);
                Assert.IsNotEmpty(q.topic);
            }
        }

        [TestCase("easy")]
        [TestCase("medium")]
        [TestCase("hard")]
        public void TheMarkedAnswerIsCorrectAndTheExplanationReachesIt(string difficulty)
        {
            for (int i = 0; i < Runs; i++)
            {
                var q = MathQuestionGenerator.Generate(difficulty);
                int expected = Solve(q.question);
                Assert.AreEqual(expected.ToString(), q.choices[q.answer], q.question);
                StringAssert.Contains($"= {expected}", q.explanation, q.question);
            }
        }

        [Test]
        public void NoAwkwardWordings()
        {
            foreach (string difficulty in new[] { "easy", "medium", "hard" })
                for (int i = 0; i < Runs; i++)
                {
                    var q = MathQuestionGenerator.Generate(difficulty);
                    StringAssert.DoesNotContain(" and 0.", q.hint, q.question);     // "Split 20 into 20 and 0."
                    StringAssert.DoesNotContain("then 0.", q.hint, q.question);     // "Take away 30 first, then 0."
                }
        }

        /// <summary>Works out the answer from the question's text, one pattern per template.</summary>
        static int Solve(string text)
        {
            Match m;
            if ((m = Regex.Match(text, @"^What is (\d+) \+ (\d+) × (\d+)\?$")).Success) return N(m, 1) + N(m, 2) * N(m, 3);
            if ((m = Regex.Match(text, @"^What is (\d+) \+ (\d+)\?$")).Success) return N(m, 1) + N(m, 2);
            if ((m = Regex.Match(text, @"^What is (\d+) - (\d+)\?$")).Success) return N(m, 1) - N(m, 2);
            if ((m = Regex.Match(text, @"^What is (\d+) × (\d+)\?$")).Success) return N(m, 1) * N(m, 2);
            if ((m = Regex.Match(text, @"^What is (\d+) ÷ (\d+)\?$")).Success)
            {
                Assert.AreEqual(0, N(m, 1) % N(m, 2), $"{text} does not divide evenly");
                return N(m, 1) / N(m, 2);
            }
            if ((m = Regex.Match(text, @"^What is (\d+)% of (\d+)\?$")).Success)
            {
                Assert.AreEqual(0, N(m, 1) * N(m, 2) % 100, $"{text} is not a whole number");
                return N(m, 1) * N(m, 2) / 100;
            }
            if ((m = Regex.Match(text, @"^Solve for x: (\d+)x \+ (\d+) = (\d+)$")).Success) return (N(m, 3) - N(m, 2)) / N(m, 1);
            if ((m = Regex.Match(text, @"^What is (\d+)²\?$")).Success) return N(m, 1) * N(m, 1);
            Assert.Fail($"No solver for \"{text}\": a new template needs a pattern here.");
            return 0;
        }

        static int N(Match m, int group) => int.Parse(m.Groups[group].Value);
    }
}

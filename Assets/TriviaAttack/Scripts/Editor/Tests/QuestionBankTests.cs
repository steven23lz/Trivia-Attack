using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TriviaAttack.Tests
{
    /// <summary>
    /// How questions are dealt so players can't memorise them: never-asked ones first, then the ones asked longest ago,
    /// with the choices shuffled. Uses science questions (math may be swapped for generated ones at random).
    /// </summary>
    public class QuestionBankTests
    {
        [SetUp]
        public void Seed() => UnityEngine.Random.InitState(42);

        static Question Make(string id, string difficulty = "easy") => new Question
        {
            id = id,
            difficulty = difficulty,
            question = $"Question {id}?",
            choices = new[] { $"{id} right", $"{id} wrong 1", $"{id} wrong 2", $"{id} wrong 3" },
            answer = 0,
            explanation = "Because.",
            subject = "science",
        };

        [Test]
        public void NeverAskedQuestionsComeFirst_ThenTheOldestAsked()
        {
            var seen = new List<string> { "a", "b" };   // a was asked before b
            var bank = new QuestionBank(new[] { "a", "b", "c", "d", "e" }.Select(id => Make(id)), seen);

            var firstThree = Enumerable.Range(0, 3).Select(_ => bank.Next().id).ToList();
            CollectionAssert.AreEquivalent(new[] { "c", "d", "e" }, firstThree);
            Assert.AreEqual("a", bank.Next().id);
            Assert.AreEqual("b", bank.Next().id);
        }

        [Test]
        public void AskedQuestionsMoveToTheEndOfTheSeenList()
        {
            var seen = new List<string> { "a", "b" };
            var bank = new QuestionBank(new[] { Make("a"), Make("b") }, seen);
            bank.Next();   // a
            CollectionAssert.AreEqual(new[] { "b", "a" }, seen);
        }

        [Test]
        public void DealsTheRequestedDifficulty_AndRepeatsItWhenItRunsOut()
        {
            var bank = new QuestionBank(new[] { Make("e1"), Make("h1", "hard"), Make("e2") }, new List<string>());
            Assert.AreEqual("h1", bank.Next("hard").id);
            Assert.AreEqual("h1", bank.Next("hard").id);   // the only hard one comes round again
        }

        [Test]
        public void FallsBackToAnyQuestionWhenThePoolHasNoneOfThatDifficulty()
        {
            var bank = new QuestionBank(new[] { Make("e1") }, new List<string>());
            Assert.AreEqual("e1", bank.Next("hard").id);
        }

        [Test]
        public void ShuffledChoicesKeepTheRightAnswerMarked()
        {
            var bank = new QuestionBank(Enumerable.Range(0, 50).Select(i => Make("q" + i)), new List<string>());
            bool anyMoved = false;
            for (int i = 0; i < 50; i++)
            {
                var q = bank.Next();
                Assert.AreEqual($"{q.id} right", q.choices[q.answer]);
                anyMoved |= q.answer != 0;
            }
            Assert.IsTrue(anyMoved, "the right answer should not always stay first");
        }
    }
}

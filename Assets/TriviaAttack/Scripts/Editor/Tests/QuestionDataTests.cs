using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TriviaAttack.Tests
{
    /// <summary>
    /// Checks every question file in StreamingAssets/Questions, so a typo in the JSON is caught here and not by a
    /// player: valid JSON, unique ids, a known difficulty, four different choices, an answer index in range, and an
    /// explanation (the pause screen teaches from it).
    /// </summary>
    public class QuestionDataTests
    {
        static readonly string[] Subjects = { "math", "science", "english", "history", "geography", "arts" };
        static readonly string[] Difficulties = { "easy", "medium", "hard" };

        static QuestionFile Load(string subject)
        {
            string file = Path.Combine(Application.streamingAssetsPath, "Questions", subject + ".json");
            Assert.That(File.Exists(file), $"missing {file}");
            var data = JsonUtility.FromJson<QuestionFile>(File.ReadAllText(file));
            Assert.IsNotNull(data?.questions, $"{subject}.json did not parse");
            return data;
        }

        [TestCaseSource(nameof(Subjects))]
        public void EveryQuestionIsWellFormed(string subject)
        {
            var problems = new List<string>();
            foreach (var q in Load(subject).questions)
            {
                string where = $"{q.id}: ";
                if (string.IsNullOrWhiteSpace(q.id)) problems.Add("a question has no id");
                if (!Difficulties.Contains(q.difficulty)) problems.Add(where + $"difficulty '{q.difficulty}'");
                if (string.IsNullOrWhiteSpace(q.question)) problems.Add(where + "no question text");
                if (q.choices == null || q.choices.Length != 4) { problems.Add(where + "needs 4 choices"); continue; }
                if (q.choices.Any(string.IsNullOrWhiteSpace)) problems.Add(where + "an empty choice");
                // Case counts: english-153 asks which title is capitalised correctly, so its choices differ only in case.
                if (q.choices.Select(c => c.Trim()).Distinct().Count() != 4) problems.Add(where + "two choices are the same");
                if (q.answer < 0 || q.answer > 3) problems.Add(where + $"answer index {q.answer}");
                if (string.IsNullOrWhiteSpace(q.explanation)) problems.Add(where + "no explanation");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void IdsAreUniqueAcrossAllSubjects()
        {
            var duplicates = Subjects.SelectMany(s => Load(s).questions).GroupBy(q => q.id).Where(g => g.Count() > 1)
                .Select(g => g.Key).ToList();
            Assert.IsEmpty(duplicates, "duplicate ids: " + string.Join(", ", duplicates));
        }

        /// <summary>
        /// The right answer must not give itself away by being much longer than every wrong one (about 90 did, fixed
        /// 2026-12-10). Longer than the longest wrong choice by 30% and at least 8 characters counts as standing out.
        /// </summary>
        [TestCaseSource(nameof(Subjects))]
        public void TheRightAnswerIsNotTheGiveawayLongestChoice(string subject)
        {
            var giveaways = new List<string>();
            foreach (var q in Load(subject).questions)
            {
                int right = q.choices[q.answer].Length;
                int longestWrong = q.choices.Where((c, i) => i != q.answer).Max(c => c.Length);
                if (right > longestWrong * 1.3f && right - longestWrong >= 8) giveaways.Add(q.id);
            }
            Assert.IsEmpty(giveaways, "right answer clearly the longest: " + string.Join(", ", giveaways));
        }

        [TestCaseSource(nameof(Subjects))]
        public void EachDifficultyHasEnoughQuestions(string subject)
        {
            // Hard questions come up in World 5, Boss Rush and Survival's later waves; too few would soon repeat.
            var counts = Load(subject).questions.GroupBy(q => q.difficulty).ToDictionary(g => g.Key, g => g.Count());
            foreach (string difficulty in Difficulties)
                Assert.That(counts.TryGetValue(difficulty, out int n) && n >= 40, $"{subject}: only {n} {difficulty} questions");
        }
    }
}

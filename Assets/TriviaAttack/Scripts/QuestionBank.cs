using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace TriviaAttack
{
    /// <summary>
    /// Deals questions so a player sees new ones before repeats: never-asked questions first in random order,
    /// then the ones asked longest ago (tracked across sessions in the save file). Can deal a requested
    /// difficulty (for AdaptiveDifficulty). Half the math questions are swapped for generated ones with fresh
    /// numbers. Every question comes back with its choices shuffled.
    /// </summary>
    public class QuestionBank
    {
        /// <summary>Chance that a math question is replaced by a generated one.</summary>
        public const float GeneratedMathChance = 0.5f;

        readonly List<Question> pool;
        readonly List<string> seen;   // question ids, least recently asked first
        readonly HashSet<string> seenIds;   // the same ids, for fast lookups
        readonly List<Question> deck = new List<Question>();
        readonly HashSet<Question> inDeck = new HashSet<Question>();

        /// <param name="seen">Ids already asked, oldest first. The bank updates it; save it to remember between plays.</param>
        public QuestionBank(IEnumerable<Question> questions, List<string> seen)
        {
            pool = questions.ToList();
            this.seen = seen;
            seenIds = new HashSet<string>(seen);
        }

        public int Count => pool.Count;

        /// <summary>
        /// Loads StreamingAssets/Questions/&lt;subject&gt;.json for each subject, keeping the given difficulties
        /// (all when empty), and skipping missing files and malformed questions with a warning. Uses
        /// UnityWebRequest because StreamingAssets is not a plain folder on Android and WebGL.
        /// </summary>
        public static IEnumerator Load(IEnumerable<string> subjects, ICollection<string> difficulties, List<string> seen,
            Action<QuestionBank> onLoaded)
        {
            var questions = new List<Question>();
            foreach (string subject in subjects)
            {
                string path = $"{Application.streamingAssetsPath}/Questions/{subject}.json";
                using (var request = UnityWebRequest.Get(path.Contains("://") ? path : new Uri(path).AbsoluteUri))
                {
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning($"QuestionBank: could not load {path}: {request.error}");
                        continue;
                    }

                    QuestionFile file;
                    try
                    {
                        file = JsonUtility.FromJson<QuestionFile>(request.downloadHandler.text);
                    }
                    catch (ArgumentException e)
                    {
                        Debug.LogWarning($"QuestionBank: {path} is not valid JSON: {e.Message}");
                        continue;
                    }

                    foreach (var q in file?.questions ?? Array.Empty<Question>())
                    {
                        if (q.choices == null || q.choices.Length != 4 || q.answer < 0 || q.answer >= q.choices.Length)
                        {
                            Debug.LogWarning($"QuestionBank: skipping '{q.id}' in {subject}.json: it needs 4 choices and an answer index from 0 to 3.");
                            continue;
                        }
                        if (difficulties.Count > 0 && !difficulties.Contains(q.difficulty)) continue;
                        q.subject = subject;
                        questions.Add(q);
                    }
                }
            }
            onLoaded(new QuestionBank(questions, seen));
        }

        /// <param name="difficulty">
        /// The difficulty wanted, or null for any. When none of it is left this round, that difficulty's questions
        /// are dealt again (least recently asked first); if the pool has none at all, any question comes instead.
        /// </param>
        public Question Next(string difficulty = null)
        {
            int index = FindInDeck(difficulty);
            if (index < 0)
            {
                Deal(difficulty);
                index = FindInDeck(difficulty);
            }
            if (index < 0)
            {
                if (deck.Count == 0) Deal(null);
                index = 0;
            }

            var next = deck[index];
            if (next.subject == "math" && UnityEngine.Random.value < GeneratedMathChance)
                return WithShuffledChoices(MathQuestionGenerator.Generate(next.difficulty));

            deck.RemoveAt(index);
            inDeck.Remove(next);
            if (!seenIds.Add(next.id)) seen.Remove(next.id);
            seen.Add(next.id);
            return WithShuffledChoices(next);
        }

        int FindInDeck(string difficulty) =>
            difficulty == null ? (deck.Count > 0 ? 0 : -1) : deck.FindIndex(q => q.difficulty == difficulty);

        /// <summary>
        /// Adds the pool's questions (of one difficulty, or all when null) that aren't in the deck yet:
        /// never-asked ones first in random order, then the ones asked longest ago.
        /// </summary>
        void Deal(string difficulty)
        {
            var candidates = pool.Where(q => (difficulty == null || q.difficulty == difficulty) && !inDeck.Contains(q)).ToList();
            var unseen = candidates.Where(q => !seenIds.Contains(q.id)).ToList();
            Shuffle(unseen);
            // Each id's place in the seen list, worked out once instead of a List.IndexOf per question.
            var order = new Dictionary<string, int>(seen.Count);
            for (int i = 0; i < seen.Count; i++) order[seen[i]] = i;
            var asked = candidates.Where(q => seenIds.Contains(q.id)).OrderBy(q => order[q.id]).ToList();
            deck.AddRange(unseen);
            deck.AddRange(asked);
            inDeck.UnionWith(unseen);
            inDeck.UnionWith(asked);
        }

        static Question WithShuffledChoices(Question q)
        {
            var order = Enumerable.Range(0, q.choices.Length).ToList();
            Shuffle(order);
            return new Question
            {
                id = q.id,
                difficulty = q.difficulty,
                question = q.question,
                choices = order.Select(i => q.choices[i]).ToArray(),
                answer = order.IndexOf(q.answer),
                hint = q.hint,
                explanation = q.explanation,
                topic = q.topic,
                subject = q.subject,
            };
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

namespace TriviaAttack
{
    /// <summary>
    /// Makes arithmetic questions with fresh random numbers, so Math answers can't be memorised between plays.
    /// Explanations show the working. The correct choice is first; QuestionBank shuffles the choices.
    /// </summary>
    public static class MathQuestionGenerator
    {
        public const string Id = "math-generated";

        public static Question Generate(string difficulty)
        {
            (Func<Question> make, string topic)[] templates = difficulty switch
            {
                "easy" => new (Func<Question>, string)[] { (Addition, "Addition"), (Subtraction, "Subtraction"), (TimesTable, "Multiplication") },
                "hard" => new (Func<Question>, string)[] { (Equation, "Algebra"), (OrderOfOperations, "Order of Operations"), (Square, "Exponents") },
                _ => new (Func<Question>, string)[] { (TwoDigitTimesOneDigit, "Multiplication"), (Division, "Division"), (Percent, "Percentages") },
            };
            var (make, topic) = templates[Random.Range(0, templates.Length)];
            var question = make();
            question.difficulty = difficulty;
            question.topic = topic;
            return question;
        }

        static Question Addition()
        {
            int a = Random.Range(12, 60), b = Random.Range(12, 40), sum = a + b;
            int tens = a / 10 * 10 + b / 10 * 10, ones = a % 10 + b % 10;
            return Make($"What is {a} + {b}?", sum, new[] { sum + 1, sum - 1, sum + 10, sum - 10 },
                "Add the tens, then the ones.",
                $"Tens: {a / 10 * 10} + {b / 10 * 10} = {tens}. Ones: {a % 10} + {b % 10} = {ones}. {tens} + {ones} = {sum}.");
        }

        static Question Subtraction()
        {
            int a = Random.Range(40, 100), b = Random.Range(11, a - 9), difference = a - b;
            string hint = b % 10 == 0 ? $"Count back {b / 10} tens." : $"Take away {b / 10 * 10} first, then {b % 10}.";
            return Make($"What is {a} - {b}?", difference, new[] { difference + 1, difference - 1, difference + 10, difference - 10 },
                hint,
                $"{a} - {b} = {difference}. Check: {difference} + {b} = {a}.");
        }

        static Question TimesTable()
        {
            int a = Random.Range(3, 11), b = Random.Range(3, 11), product = a * b;
            return Make($"What is {a} × {b}?", product, new[] { a * (b + 1), a * (b - 1), (a + 1) * b, product + 1 },
                $"Count up in {b}s, {a} times.",
                $"{a} groups of {b} make {product}, so {a} × {b} = {product}.");
        }

        static Question TwoDigitTimesOneDigit()
        {
            int a = Random.Range(12, 50);
            if (a % 10 == 0) a++;   // 20, 30 or 40 would make "Split 20 into 20 and 0"
            int b = Random.Range(3, 10), product = a * b;
            int tens = a / 10 * 10, ones = a % 10;
            return Make($"What is {a} × {b}?", product, new[] { product + b, product - b, product + 10, tens * b + ones },
                $"Split {a} into {tens} and {ones}.",
                $"{tens} × {b} = {tens * b} and {ones} × {b} = {ones * b}, so {a} × {b} = {tens * b} + {ones * b} = {product}.");
        }

        static Question Division()
        {
            int b = Random.Range(3, 13), quotient = Random.Range(3, 13), a = b * quotient;
            return Make($"What is {a} ÷ {b}?", quotient, new[] { quotient + 1, quotient - 1, quotient + 2, b + quotient },
                $"Which number times {b} makes {a}?",
                $"{b} × {quotient} = {a}, so {a} ÷ {b} = {quotient}.");
        }

        static Question Percent()
        {
            int[] percents = { 10, 20, 25, 50, 75 };
            int p = percents[Random.Range(0, percents.Length)];
            int n = Random.Range(2, 21) * 20;   // multiples of 20 keep every answer whole
            int answer = n * p / 100;
            string hint = p switch
            {
                10 => "Divide by 10.",
                20 => "Find 10%, then double it.",
                25 => "Divide by 4.",
                50 => "Halve it.",
                _ => "Find 25%, then times it by 3.",
            };
            return Make($"What is {p}% of {n}?", answer, new[] { answer + 5, answer - 5, n - answer, answer * 2 },
                hint, $"{p}% of {n} = {n} × {p} ÷ 100 = {answer}.");
        }

        static Question Equation()
        {
            int x = Random.Range(2, 13), a = Random.Range(2, 10), b = Random.Range(1, 21), c = a * x + b;
            return Make($"Solve for x: {a}x + {b} = {c}", x, new[] { x + 1, x - 1, c - b, x + 2 },
                $"Take {b} away from both sides first.",
                $"{a}x = {c} - {b} = {c - b}, so x = {c - b} ÷ {a} = {x}.");
        }

        static Question OrderOfOperations()
        {
            int a = Random.Range(2, 21), b = Random.Range(2, 10), c = Random.Range(2, 10), answer = a + b * c;
            return Make($"What is {a} + {b} × {c}?", answer, new[] { (a + b) * c, a + b + c, a * b + c, answer + 1 },
                "Multiplication comes before addition.",
                $"Multiply first: {b} × {c} = {b * c}. Then {a} + {b * c} = {answer}.");
        }

        static Question Square()
        {
            int n = Random.Range(11, 20), square = n * n;
            return Make($"What is {n}²?", square, new[] { n * 2, square + n, square - n, (n + 1) * (n + 1) },
                $"{n}² means {n} × {n}.",
                $"{n}² = {n} × {n} = {square}.");
        }

        /// <summary>Builds the question with the answer first and three different, positive wrong choices.</summary>
        static Question Make(string text, int answer, int[] candidates, string hint, string explanation)
        {
            var choices = new List<string> { answer.ToString() };
            foreach (int wrong in candidates)
                if (wrong > 0 && choices.Count < 4 && !choices.Contains(wrong.ToString())) choices.Add(wrong.ToString());
            for (int extra = 2; choices.Count < 4; extra++)
                if (!choices.Contains((answer + extra).ToString())) choices.Add((answer + extra).ToString());

            return new Question
            {
                id = Id,
                question = text,
                choices = choices.ToArray(),
                answer = 0,
                hint = hint,
                explanation = explanation,
                subject = "math",
            };
        }
    }
}

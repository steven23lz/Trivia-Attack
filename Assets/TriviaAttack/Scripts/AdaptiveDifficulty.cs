using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Picks each question's difficulty from how the player is doing, within the difficulties the battle allows:
    /// it starts at the easiest, moves up a level after two or three correct answers, and back down after a miss.
    /// </summary>
    public class AdaptiveDifficulty
    {
        static readonly string[] Order = { "easy", "medium", "hard" };
        const float StepUp = 0.35f, StepDown = 0.5f;

        int lowest, highest;
        float level;

        /// <param name="allowed">The difficulties the battle may ask; empty allows all three.</param>
        public AdaptiveDifficulty(ICollection<string> allowed)
        {
            SetAllowed(allowed);
            level = lowest;
        }

        /// <summary>The difficulty the next question should have.</summary>
        public string Current => Order[Mathf.Clamp(Mathf.RoundToInt(level), lowest, highest)];

        public void Record(bool correct) => level = Mathf.Clamp(level + (correct ? StepUp : -StepDown), lowest, highest);

        /// <summary>Changes the allowed difficulties mid-battle (Survival's waves), moving the level into them.</summary>
        public void SetAllowed(ICollection<string> allowed)
        {
            var indices = Enumerable.Range(0, Order.Length)
                .Where(i => allowed.Count == 0 || allowed.Contains(Order[i])).ToList();
            lowest = indices.Count > 0 ? indices.Min() : 0;
            highest = indices.Count > 0 ? indices.Max() : Order.Length - 1;
            level = Mathf.Clamp(level, lowest, highest);
        }
    }
}

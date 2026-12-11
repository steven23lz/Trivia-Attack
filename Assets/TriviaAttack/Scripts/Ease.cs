using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Easing curves for the feedback layer (BattleFeel, HealthBar, ComboMeter, ResultPanel). Each takes progress
    /// from 0 to 1 and returns the eased value, so a bar or a pop-up moves fast at first and settles gently.
    /// </summary>
    public static class Ease
    {
        /// <summary>Fast start, slow stop: 0 to 1.</summary>
        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>0 to 1, overshooting to about 1.1 on the way: a panel that pops in.</summary>
        public static float OutBack(float t)
        {
            const float overshoot = 1.70158f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        /// <summary>0 up to 1 and back to 0: add it to a scale for a quick pop.</summary>
        public static float Pop(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
    }
}

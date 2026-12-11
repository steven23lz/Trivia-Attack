using UnityEngine;

namespace TriviaAttack
{
    public enum GameMode { Adventure, Practice, TimeAttack, Survival, BossRush }

    /// <summary>What the Battle scene plays. The main menu or world map sets it before loading Battle.</summary>
    public static class BattleSetup
    {
        public static GameMode Mode = GameMode.Adventure;
        /// <summary>Adventure: the stage to play. Null plays the first uncleared stage.</summary>
        public static StageData Stage;
        /// <summary>Practice and Time Attack: the subject files to draw from; empty uses all of them.</summary>
        public static string[] Subjects = { };
        /// <summary>Practice: the difficulties to ask; empty asks all of them.</summary>
        public static string[] Difficulties = { };

        /// <summary>
        /// The save file's key for a mode's high score: one per subject in Time Attack ("timeattack:math",
        /// "timeattack:mixed"), one for Survival.
        /// </summary>
        public static string ScoreKey(GameMode mode, string[] subjects) => mode == GameMode.TimeAttack
            ? "timeattack:" + (subjects.Length == 1 ? subjects[0] : "mixed")
            : mode.ToString().ToLowerInvariant();

        /// <summary>
        /// Back to the defaults: Adventure's first uncleared stage. On every Play (domain reload is disabled, so opening
        /// Battle directly then plays Adventure) and after Reset Progress.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Mode = GameMode.Adventure;
            Stage = null;
            Subjects = new string[0];
            Difficulties = new string[0];
        }
    }
}

namespace TriviaAttack
{
    /// <summary>
    /// The game's fixed rules and shared units, in one place so the menus, the battle, the shop and the save always
    /// agree (the main menu used to repeat Time Attack's "60 seconds" as text, and the slot count was written in four
    /// files). Tunable feel values stay as fields on the components that use them.
    /// </summary>
    public static class GameRules
    {
        /// <summary>Pixels per world unit, for all the art (ArtImportPostprocessor imports at this, the camera renders at it).</summary>
        public const float PixelsPerUnit = 64f;

        /// <summary>Power-up slots, in battle and in the save (the shop fills the same three).</summary>
        public const int PowerUpSlots = 3;

        /// <summary>Stars per stage: one for clearing, one for accuracy, one for keeping half the HP.</summary>
        public const int StarsPerStage = 3;

        /// <summary>The accuracy, in percent, that earns a stage's accuracy star.</summary>
        public const int AccuracyStarPercent = 80;

        /// <summary>Survival: enemies per wave; each new wave levels the enemies up.</summary>
        public const int EnemiesPerWave = 5;

        /// <summary>Time Attack: seconds on the clock, which only runs while a question waits.</summary>
        public const float TimeAttackSeconds = 60f;

        /// <summary>Time Attack: seconds a wrong answer takes off the clock.</summary>
        public const float WrongAnswerPenalty = 3f;

        /// <summary>Every subject, as its question file is named (StreamingAssets/Questions/&lt;subject&gt;.json).</summary>
        public static readonly string[] Subjects = { "math", "science", "english", "history", "geography", "arts" };

        /// <summary>
        /// Whether a stage's answers earn the accuracy star. Compared exactly, not on the rounded percentage the
        /// result panel shows, so 79.5% (35 of 44) doesn't count as 80%.
        /// </summary>
        public static bool EarnsAccuracyStar(int correct, int answered) =>
            answered > 0 && correct * 100 >= AccuracyStarPercent * answered;

        /// <summary>A subject or level id for display: "math" → "Math".</summary>
        public static string Title(string id) => string.IsNullOrEmpty(id) ? id : char.ToUpper(id[0]) + id.Substring(1);

        /// <summary>Seconds as m:ss (Boss Rush times).</summary>
        public static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}

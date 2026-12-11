using System;
using System.Linq;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// One world of the Adventure: its name on the world map, its stages (the last being the boss), and the
    /// graduation that follows the boss, one school level per world (Philippine K-12, then college in later worlds).
    /// </summary>
    [Serializable]
    public class WorldData
    {
        public string displayName = "World 1 · Meadow School";
        public StageData[] stages;
        [Tooltip("The ceremony after this world's boss, like \"Elementary Graduation\".")]
        public string graduationTitle = "Graduation";
        [Tooltip("What Quill receives at it, shown with the world's stats.")]
        public string award = "Diploma";
        [Tooltip("Quill's clip at it: his victory pose in this level's toga (Docs/make_graduate_quill.py).")]
        public string graduateClip = "graduate";
    }

    /// <summary>Honours for a world's graduation, from its stars (like DepEd's With Honors levels).</summary>
    public enum Honours { None, WithHonors, WithHighHonors, WithHighestHonors }

    /// <summary>The Adventure: its worlds and their stages in order, every power-up, and how a new game starts.</summary>
    [CreateAssetMenu(menuName = "TriviaAttack/Campaign Data", fileName = "Campaign")]
    public class CampaignData : ScriptableObject
    {
        [Tooltip("Worlds in play order. Each stage unlocks when the one before it (in the previous world, for a " +
                 "world's first stage) has stars; the last stage of the last world ends the game.")]
        public WorldData[] worlds;
        [Tooltip("Every power-up: the shop's stock, and how saved slots are found by asset name.")]
        public PowerUpData[] powerUps;
        public int startingCoins = 20;
        public PowerUpData[] startingPowerUps;

        /// <summary>Every stage of every world, in play order.</summary>
        public StageData[] Stages => worlds.SelectMany(w => w.stages).ToArray();

        public SaveData NewSave() => new SaveData
        {
            coins = startingCoins,
            powerUps = startingPowerUps.Select(p => p.name).ToList(),
        };

        public PowerUpData FindPowerUp(string assetName) => Array.Find(powerUps, p => p.name == assetName);

        /// <summary>The index of the world the stage belongs to, or -1.</summary>
        public int WorldIndexOf(StageData stage) => Array.FindIndex(worlds, w => Array.IndexOf(w.stages, stage) >= 0);

        public StageData NextStage(StageData stage)
        {
            var stages = Stages;
            int i = Array.IndexOf(stages, stage);
            return i >= 0 && i + 1 < stages.Length ? stages[i + 1] : null;
        }

        public bool IsFinal(StageData stage)
        {
            var stages = Stages;
            return stages.Length > 0 && stages[stages.Length - 1] == stage;
        }

        /// <summary>True for a world's last stage (its boss), which leads to that world's graduation.</summary>
        public bool IsLastOfWorld(StageData stage) => worlds.Any(w => w.stages.Length > 0 && w.stages[w.stages.Length - 1] == stage);

        /// <summary>True once the world's last stage (its boss) has stars.</summary>
        public bool IsWorldCleared(int world, SaveData save) =>
            world >= 0 && world < worlds.Length && save.StarsFor(worlds[world].stages.Last().name) > 0;

        /// <summary>Stars earned in a world and the most it has (3 per stage).</summary>
        public (int earned, int max) WorldStars(int world, SaveData save) =>
            (worlds[world].stages.Sum(s => save.StarsFor(s.name)), worlds[world].stages.Length * 3);

        /// <summary>A world's honours: every star for Highest, 85% for High, 70% for With Honors.</summary>
        public Honours WorldHonours(int world, SaveData save)
        {
            var (earned, max) = WorldStars(world, save);
            return earned >= max ? Honours.WithHighestHonors
                : earned * 100 >= max * 85 ? Honours.WithHighHonors
                : earned * 100 >= max * 70 ? Honours.WithHonors
                : Honours.None;
        }

        public static string HonoursName(Honours honours) => honours switch
        {
            Honours.WithHighestHonors => "With Highest Honors",
            Honours.WithHighHonors => "With High Honors",
            Honours.WithHonors => "With Honors",
            _ => "",
        };

        /// <summary>True once the last world's last stage has stars: the campaign is finished (Graduation, Boss Rush).</summary>
        public bool IsGraduated(SaveData save) => save.StarsFor(Stages.Last().name) > 0;

        /// <summary>The first stage is always open; each later one opens once the stage before it has stars.</summary>
        public bool IsUnlocked(StageData stage, SaveData save)
        {
            var stages = Stages;
            int i = Array.IndexOf(stages, stage);
            return i <= 0 || save.StarsFor(stages[i - 1].name) > 0;
        }

        /// <summary>The first stage without stars, or the last stage once all are cleared.</summary>
        public StageData FirstUnclearedStage(SaveData save)
        {
            var stages = Stages;
            var uncleared = stages.FirstOrDefault(s => save.StarsFor(s.name) == 0);
            return uncleared ? uncleared : stages[stages.Length - 1];   // Unity's null check, not ??
        }
    }
}

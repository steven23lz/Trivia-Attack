using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>Everything the game remembers between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public int coins;
        public List<StageRecord> stages = new List<StageRecord>();
        /// <summary>Asset names of the PowerUpData in the three slots.</summary>
        public List<string> powerUps = new List<string>();
        /// <summary>Question ids already asked, least recently asked first.</summary>
        public List<string> seenQuestions = new List<string>();
        /// <summary>True once the final stage has been cleared.</summary>
        public bool graduated;
        /// <summary>High scores by BattleSetup.ScoreKey (Time Attack per subject, Survival, Boss Rush's time in seconds).</summary>
        public List<ScoreRecord> bestScores = new List<ScoreRecord>();
        /// <summary>What counts toward the Honours.</summary>
        public PlayerStats stats = new PlayerStats();
        /// <summary>Ids of the Honours badges earned (Badges.cs), in the order earned.</summary>
        public List<string> badges = new List<string>();
        /// <summary>Ids of the badges worn, the first being Quill's title.</summary>
        public List<string> equippedBadges = new List<string>();
        /// <summary>True once How to Play (Tutorial) has been finished or skipped, so the first stage stops teaching.</summary>
        public bool tutorialDone;

        public int StarsFor(string stage) => stages.Find(r => r.stage == stage)?.stars ?? 0;

        public int BestScore(string key) => bestScores.Find(r => r.key == key)?.score ?? 0;

        /// <summary>
        /// Keeps the better score: the higher one, or with lowerIsBetter (times) the lower one, where 0 means none
        /// yet. Returns true when this one beats the old best.
        /// </summary>
        public bool RecordScore(string key, int score, bool lowerIsBetter = false)
        {
            var record = bestScores.Find(r => r.key == key);
            if (record == null) bestScores.Add(record = new ScoreRecord { key = key });
            bool better = lowerIsBetter ? record.score == 0 || score < record.score : score > record.score;
            if (!better) return false;
            record.score = score;
            return true;
        }

        /// <summary>Keeps the best star count for the stage.</summary>
        public void RecordStars(string stage, int stars)
        {
            var record = stages.Find(r => r.stage == stage);
            if (record == null) stages.Add(new StageRecord { stage = stage, stars = stars });
            else record.stars = Mathf.Max(record.stars, stars);
        }
    }

    [Serializable]
    public class StageRecord
    {
        public string stage;
        public int stars;
    }

    [Serializable]
    public class ScoreRecord
    {
        public string key;
        public int score;
    }

    /// <summary>Loads and saves SaveData as JSON in Application.persistentDataPath.</summary>
    public static class SaveSystem
    {
        static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        /// <summary>The save, read from disk on first use; a new game starts from the campaign's defaults.</summary>
        public static SaveData Get(CampaignData campaign)
        {
            if (data != null) return data;
            if (File.Exists(FilePath))
            {
                try
                {
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                }
                catch (ArgumentException e)
                {
                    Debug.LogWarning($"SaveSystem: {FilePath} is unreadable ({e.Message}); starting a new game.");
                }
            }
            data ??= campaign.NewSave();
            // Worked out again on every load: a flag saved before a world was added would otherwise stay set (a save
            // from the two-world version showed "Graduated!" with World 3 unfinished).
            data.graduated = campaign.IsGraduated(data);
            FillStats(data, campaign);
            return data;
        }

        /// <summary>
        /// Makes sure the Honours fields exist, counts today as a day played, and fills in what an older save already
        /// shows: bosses of cleared boss stages, the Survival record as a wave, and at least the coins it holds.
        /// </summary>
        static void FillStats(SaveData save, CampaignData campaign)
        {
            save.stats ??= new PlayerStats();
            save.badges ??= new List<string>();
            save.equippedBadges ??= new List<string>();
            save.stats.RecordToday();
            foreach (var world in campaign.worlds)
            {
                var bossStage = world.stages[world.stages.Length - 1];
                if (save.StarsFor(bossStage.name) == 0) continue;
                foreach (var enemy in bossStage.wave)
                    if (enemy.isBoss) save.stats.RecordBoss(enemy.name);
            }
            int survivalDefeated = save.BestScore(BattleSetup.ScoreKey(GameMode.Survival, new string[0]));
            if (survivalDefeated > 0)
                save.stats.bestSurvivalWave = Mathf.Max(save.stats.bestSurvivalWave, 1 + survivalDefeated / BattleManager.EnemiesPerWave);
            save.stats.coinsEarned = Mathf.Max(save.stats.coinsEarned, save.coins);
        }

        public static void Save()
        {
            if (data != null) File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            SyncBrowserStorage();
        }

        public static void Delete()
        {
            data = null;
            if (File.Exists(FilePath)) File.Delete(FilePath);
            SyncBrowserStorage();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TriviaAttack_SyncFiles();   // Plugins/WebGL/BrowserStorage.jslib
#endif

        /// <summary>Web builds: copies the file system to the browser's IndexedDB, so the save outlives the tab.</summary>
        static void SyncBrowserStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            TriviaAttack_SyncFiles();
#endif
        }

        // Domain reload is disabled, so drop the cached save and read the file again on every Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;
    }
}

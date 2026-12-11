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

        /// <summary>Raised when the save couldn't be written; BadgeToast tells the player.</summary>
        public static event Action SaveFailed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        /// <summary>The save before the last one, kept in case save.json is ever damaged.</summary>
        static string BackupPath => FilePath + ".bak";
        static string TempPath => FilePath + ".tmp";

        /// <summary>
        /// The save, read from disk on first use. If save.json is damaged (say the game was closed mid-write) the
        /// backup is used; a new game starts from the campaign's defaults only when neither can be read.
        /// </summary>
        public static SaveData Get(CampaignData campaign)
        {
            if (data != null) return data;
            data = ReadWithBackup(FilePath, BackupPath);
            if (data == null)
            {
                KeepDamagedSave(FilePath);
                data = campaign.NewSave();
            }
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
                save.stats.bestSurvivalWave = Mathf.Max(save.stats.bestSurvivalWave, 1 + survivalDefeated / GameRules.EnemiesPerWave);
            save.stats.coinsEarned = Mathf.Max(save.stats.coinsEarned, save.coins);
        }

        /// <summary>
        /// The save at path, or, when that is missing or unreadable, the one at backupPath; null when neither can be
        /// read. Takes the paths so the tests can run it on files of their own.
        /// </summary>
        public static SaveData ReadWithBackup(string path, string backupPath)
        {
            var save = TryRead(path);
            if (save != null) return save;
            save = TryRead(backupPath);
            if (save != null) Debug.LogWarning($"SaveSystem: {Path.GetFileName(path)} was unreadable; restored {backupPath}.");
            return save;
        }

        /// <summary>The save at path, or null if it is missing or unreadable.</summary>
        static SaveData TryRead(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"SaveSystem: {path} is unreadable ({e.Message}).");
                return null;
            }
        }

        /// <summary>
        /// Writes the save (see WriteSafely) and, on the web, copies it to the browser's storage. Never throws: a save
        /// that can't be written is logged and announced (SaveFailed), and the game goes on with what is in memory.
        /// </summary>
        public static void Save()
        {
            if (data == null) return;
            if (!WriteSafely(FilePath, JsonUtility.ToJson(data, true)))
            {
                SaveFailed?.Invoke();
                return;
            }
            SyncBrowserStorage();
        }

        /// <summary>
        /// Writes json to path + ".tmp" first, then swaps it in, keeping the old file as path + ".bak". A crash or
        /// power cut mid-write can then never leave the save half written. Returns false, without throwing, when
        /// even the direct write fails (a full disk, a file locked by another program).
        /// </summary>
        public static bool WriteSafely(string path, string json)
        {
            string temp = path + ".tmp", backup = path + ".bak";
            try
            {
                File.WriteAllText(temp, json);
                if (File.Exists(path)) File.Replace(temp, path, backup);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (IsFileError(e))
            {
                // File.Replace isn't supported everywhere (some web and mobile file systems): copy the old save to
                // the backup and overwrite instead.
                Debug.LogWarning($"SaveSystem: safe save failed ({e.Message}); writing directly.");
            }
            try
            {
                if (File.Exists(path)) File.Copy(path, backup, true);
                File.WriteAllText(path, json);
                if (File.Exists(temp)) File.Delete(temp);
                return true;
            }
            catch (Exception e) when (IsFileError(e))
            {
                Debug.LogError($"SaveSystem: couldn't write {path} ({e.Message}).");
                return false;
            }
        }

        static bool IsFileError(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException;

        /// <summary>
        /// A save that exists but can't be read (and no backup could stand in) is about to be replaced by a new game:
        /// keep a copy as save.json.damaged, so the next saves can't rotate the only trace of it away.
        /// </summary>
        static void KeepDamagedSave(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                File.Copy(path, path + ".damaged", true);
                Debug.LogWarning($"SaveSystem: {path} and its backup were unreadable; a new game starts, and the old " +
                                 "file is kept as save.json.damaged.");
            }
            catch (Exception e) when (IsFileError(e))
            {
                Debug.LogWarning($"SaveSystem: couldn't keep a copy of the unreadable save ({e.Message}).");
            }
        }

        public static void Delete()
        {
            data = null;
            foreach (string path in new[] { FilePath, BackupPath, TempPath })
                if (File.Exists(path)) File.Delete(path);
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
        static void ResetStatics()
        {
            data = null;
            SaveFailed = null;
        }
    }
}

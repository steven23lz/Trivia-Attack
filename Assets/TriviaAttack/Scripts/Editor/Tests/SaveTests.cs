using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TriviaAttack.Tests
{
    /// <summary>Best stars and scores, and the save file's backup. Uses its own temp folder, never the real save.</summary>
    public class SaveTests
    {
        string folder, path;

        [SetUp]
        public void MakeFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "TriviaAttackTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "save.json");
        }

        [TearDown]
        public void RemoveFolder() => Directory.Delete(folder, true);

        [Test]
        public void RecordStars_KeepsTheBest()
        {
            var save = new SaveData();
            save.RecordStars("W1-1", 2);
            save.RecordStars("W1-1", 1);
            Assert.AreEqual(2, save.StarsFor("W1-1"));
            save.RecordStars("W1-1", 3);
            Assert.AreEqual(3, save.StarsFor("W1-1"));
            Assert.AreEqual(0, save.StarsFor("W1-2"));
        }

        [Test]
        public void RecordScore_HigherIsBetter()
        {
            var save = new SaveData();
            Assert.IsTrue(save.RecordScore("survival", 10));
            Assert.IsFalse(save.RecordScore("survival", 5));
            Assert.AreEqual(10, save.BestScore("survival"));
            Assert.IsTrue(save.RecordScore("survival", 12));
        }

        [Test]
        public void RecordScore_LowerIsBetterForTimes()
        {
            var save = new SaveData();
            Assert.IsTrue(save.RecordScore("bossrush", 300, lowerIsBetter: true));   // first time: any time is a record
            Assert.IsFalse(save.RecordScore("bossrush", 320, lowerIsBetter: true));
            Assert.IsTrue(save.RecordScore("bossrush", 280, lowerIsBetter: true));
            Assert.AreEqual(280, save.BestScore("bossrush"));
        }

        [Test]
        public void WriteSafely_KeepsThePreviousSaveAsTheBackup()
        {
            SaveSystem.WriteSafely(path, Json(coins: 10));
            SaveSystem.WriteSafely(path, Json(coins: 20));
            Assert.AreEqual(20, JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).coins);
            Assert.AreEqual(10, JsonUtility.FromJson<SaveData>(File.ReadAllText(path + ".bak")).coins);
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void WriteSafely_ReportsAFailedWriteInsteadOfThrowing()
        {
            // A folder that doesn't exist stands in for a full disk or a locked file: both writes fail.
            string nowhere = Path.Combine(folder, "missing", "save.json");
            LogAssert.Expect(LogType.Error, new Regex("couldn't write"));
            Assert.IsFalse(SaveSystem.WriteSafely(nowhere, Json(coins: 1)));
        }

        [TestCase("{ \"coins\": 4")]   // cut off mid-write
        [TestCase("not json at all")]
        public void ReadWithBackup_RestoresTheBackupWhenTheSaveIsDamaged(string damaged)
        {
            File.WriteAllText(path + ".bak", Json(coins: 77));
            File.WriteAllText(path, damaged);
            var save = SaveSystem.ReadWithBackup(path, path + ".bak");
            Assert.IsNotNull(save);
            Assert.AreEqual(77, save.coins);
        }

        [Test]
        public void ReadWithBackup_PrefersTheSaveWhenItIsFine()
        {
            File.WriteAllText(path, Json(coins: 5));
            File.WriteAllText(path + ".bak", Json(coins: 77));
            Assert.AreEqual(5, SaveSystem.ReadWithBackup(path, path + ".bak").coins);
        }

        [Test]
        public void ReadWithBackup_IsNullWithNoFiles() =>
            Assert.IsNull(SaveSystem.ReadWithBackup(path, path + ".bak"));

        static string Json(int coins) => JsonUtility.ToJson(new SaveData { coins = coins });
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>What the game counts toward the Honours, kept in the save.</summary>
    [Serializable]
    public class PlayerStats
    {
        public int answered, correct;
        public int bestStreak;
        public int coinsEarned;
        public int bestSurvivalWave;
        public bool foundLegendary;
        public List<SubjectCount> correctBySubject = new List<SubjectCount>();
        [Tooltip("EnemyData asset names of the bosses defeated.")]
        public List<string> bossesDefeated = new List<string>();
        [Tooltip("Days the game was played on, as yyyy-MM-dd.")]
        public List<string> daysPlayed = new List<string>();

        public int CorrectIn(string subject) => correctBySubject.Find(c => c.subject == subject)?.count ?? 0;
        public float Accuracy => answered > 0 ? (float)correct / answered : 0f;

        public void RecordAnswer(string subject, bool right)
        {
            answered++;
            if (!right || string.IsNullOrEmpty(subject)) return;
            correct++;
            var entry = correctBySubject.Find(c => c.subject == subject);
            if (entry == null) correctBySubject.Add(entry = new SubjectCount { subject = subject });
            entry.count++;
        }

        public void RecordBoss(string enemyName)
        {
            if (!bossesDefeated.Contains(enemyName)) bossesDefeated.Add(enemyName);
        }

        public void RecordToday()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (!daysPlayed.Contains(today)) daysPlayed.Add(today);
        }
    }

    [Serializable]
    public class SubjectCount
    {
        public string subject;
        public int count;
    }

    /// <summary>What the equipped badges give, added together. Off in Time Attack, so its scores stay fair.</summary>
    public class Perks
    {
        public float damage, bossDamage, coinBonus, dropChance, shopDiscount;
        public float timerSeconds;
        public float comboRate = 1f;          // Streak Master: the combo counts 1.5 answers for each
        public float topSpeedBonus = 1.5f;    // Quiz Bee Champion: the first third of the timer gives ×1.6
        public int maxHealth, stageCoins, extraSlots;
        public bool startShield;
        public readonly Dictionary<string, float> subjectDamage = new Dictionary<string, float>();

        /// <summary>The damage multiplier for a question of this subject, against a boss or not.</summary>
        public float DamageFor(string subject, bool boss) =>
            1f + damage + (subject != null && subjectDamage.TryGetValue(subject, out var extra) ? extra : 0f) + (boss ? bossDamage : 0f);
    }

    /// <summary>One Honours badge: its requirement (with progress towards it) and the perk it gives while equipped.</summary>
    public class Badge
    {
        public string id, name, requirement, perk;
        /// <summary>Progress for the bar, as (have, need).</summary>
        public Func<SaveData, CampaignData, (int have, int need)> progress;
        /// <summary>Extra conditions beyond the progress bar (graduating, accuracy), or null.</summary>
        public Func<SaveData, CampaignData, bool> alsoNeeds;
        public Action<Perks> apply;

        public bool IsMet(SaveData save, CampaignData campaign)
        {
            var (have, need) = progress(save, campaign);
            return have >= need && (alsoNeeds == null || alsoNeeds(save, campaign));
        }
    }

    /// <summary>
    /// The Honours: real-life school awards (the user's idea) earned by meeting a requirement and kept for good.
    /// Equip up to Slots of them (Summa Cum Laude adds a slot while equipped) for their perks in Adventure, Survival
    /// and Boss Rush. Badge art is Art/UI/Badges/badge_&lt;id&gt;.png (Docs/make_badge_art.py), found through the
    /// BadgeCatalog in Resources.
    /// </summary>
    public static class Badges
    {
        public const int BaseSlots = 2;
        const int SubjectGoal = 150;
        const int AccuracyAnswers = 100;   // accuracy only counts once there are this many answers

        /// <summary>Raised for each badge earned (BadgeToast shows it).</summary>
        public static event Action<Badge> BadgeEarned;

        // Domain reload is off: drop the last Play's listeners (they belong to destroyed objects).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => BadgeEarned = null;

        public static readonly Badge[] All = BuildAll();

        static Badge[] BuildAll()
        {
            var list = new List<Badge>();
            void Subject(string id, string name, string subject, string title)
            {
                list.Add(new Badge
                {
                    id = id, name = name,
                    requirement = $"Answer {SubjectGoal} {title} questions right.",
                    perk = $"+25% damage on {title} questions.",
                    progress = (s, c) => (s.stats.CorrectIn(subject), SubjectGoal),
                    apply = p => p.subjectDamage[subject] = (p.subjectDamage.TryGetValue(subject, out var d) ? d : 0f) + 0.25f,
                });
            }
            Subject("math_genius", "Math Genius", "math", "Math");
            Subject("science_specialist", "Science Specialist", "science", "Science");
            Subject("english_wordsmith", "English Wordsmith", "english", "English");
            Subject("history_buff", "History Buff", "history", "History");
            Subject("geography_explorer", "Geography Explorer", "geography", "Geography");
            Subject("arts_virtuoso", "Arts Virtuoso", "arts", "Arts");

            void Graduate(string id, string name, int world, string level, string perk, Action<Perks> apply)
            {
                list.Add(new Badge
                {
                    id = id, name = name, requirement = $"Finish World {world + 1} ({level}).", perk = perk,
                    progress = (s, c) => (c.IsWorldCleared(world, s) ? 1 : 0, 1),
                    apply = apply,
                });
            }
            Graduate("elementary_graduate", "Elementary Graduate", 0, "Elementary", "+10 max HP.", p => p.maxHealth += 10);
            Graduate("junior_high_completer", "Junior High Completer", 1, "Junior High", "+2 s on every question.", p => p.timerSeconds += 2f);
            Graduate("senior_high_graduate", "Senior High Graduate", 2, "Senior High", "+10% coins.", p => p.coinBonus += 0.1f);
            Graduate("college_graduate", "College Graduate", 3, "College", "+15 max HP.", p => p.maxHealth += 15);
            Graduate("doctorate", "Doctor of Philosophy", 4, "Doctorate", "+10% damage and +10% coins.",
                p => { p.damage += 0.1f; p.coinBonus += 0.1f; });

            list.Add(new Badge
            {
                id = "cum_laude", name = "Cum Laude",
                requirement = "Graduate with 70% of all stars.", perk = "+10% damage.",
                progress = (s, c) => Stars(s, c, 70), alsoNeeds = (s, c) => c.IsGraduated(s),
                apply = p => p.damage += 0.1f,
            });
            list.Add(new Badge
            {
                id = "magna_cum_laude", name = "Magna Cum Laude",
                requirement = $"Graduate with 85% of all stars and 80% accuracy ({AccuracyAnswers}+ answers).",
                perk = "+15% damage and +10 max HP.",
                progress = (s, c) => Stars(s, c, 85), alsoNeeds = (s, c) => c.IsGraduated(s) && Accurate(s, 0.8f),
                apply = p => { p.damage += 0.15f; p.maxHealth += 10; },
            });
            list.Add(new Badge
            {
                id = "summa_cum_laude", name = "Summa Cum Laude",
                requirement = $"Earn every star, with 90% accuracy ({AccuracyAnswers}+ answers).",
                perk = "+20% damage, +3 s on every question, and a 3rd badge slot.",
                progress = (s, c) => Stars(s, c, 100), alsoNeeds = (s, c) => Accurate(s, 0.9f),
                apply = p => { p.damage += 0.2f; p.timerSeconds += 3f; p.extraSlots += 1; },
            });

            list.Add(new Badge
            {
                id = "perfect_attendance", name = "Perfect Attendance",
                requirement = "Play on 7 different days.", perk = "+15 coins for every stage cleared.",
                progress = (s, c) => (s.stats.daysPlayed.Count, 7), apply = p => p.stageCoins += 15,
            });
            list.Add(new Badge
            {
                id = "scholarship_grant", name = "Scholarship Grant",
                requirement = "Earn 1,000 coins in total.", perk = "Shop prices 20% off.",
                progress = (s, c) => (s.stats.coinsEarned, 1000), apply = p => p.shopDiscount += 0.2f,
            });
            list.Add(new Badge
            {
                id = "quiz_bee_champion", name = "Quiz Bee Champion",
                requirement = "Score 400 or more in Time Attack.", perk = "Fast answers hit harder: speed bonus ×1.6.",
                progress = (s, c) => (s.bestScores.Where(r => r.key.StartsWith("timeattack:")).Select(r => r.score).DefaultIfEmpty(0).Max(), 400),
                apply = p => p.topSpeedBonus = Mathf.Max(p.topSpeedBonus, 1.6f),
            });
            list.Add(new Badge
            {
                id = "streak_master", name = "Streak Master",
                requirement = "Answer 20 questions right in a row.", perk = "Your combo grows 50% faster.",
                progress = (s, c) => (s.stats.bestStreak, 20), apply = p => p.comboRate = Mathf.Max(p.comboRate, 1.5f),
            });
            list.Add(new Badge
            {
                id = "iron_scholar", name = "Iron Scholar",
                requirement = "Reach wave 5 in Survival.", perk = "+20 max HP.",
                progress = (s, c) => (s.stats.bestSurvivalWave, 5), apply = p => p.maxHealth += 20,
            });
            list.Add(new Badge
            {
                id = "thesis_defender", name = "Thesis Defender",
                requirement = "Defeat 4 different bosses.", perk = "+25% damage against bosses.",
                progress = (s, c) => (s.stats.bossesDefeated.Count, 4), apply = p => p.bossDamage += 0.25f,
            });
            list.Add(new Badge
            {
                id = "lucky_student", name = "Lucky Student",
                requirement = "Find a Legendary or rarer power-up.", perk = "+10% chance of power-up drops.",
                progress = (s, c) => (s.stats.foundLegendary ? 1 : 0, 1), apply = p => p.dropChance += 0.1f,
            });
            list.Add(new Badge
            {
                id = "class_valedictorian", name = "Class Valedictorian",
                requirement = "Earn every star in one world.", perk = "Start every battle with a Shield.",
                progress = (s, c) => Enumerable.Range(0, c.worlds.Length).Select(w => c.WorldStars(w, s))
                    .OrderByDescending(x => x.earned * 1000 / Mathf.Max(1, x.max)).FirstOrDefault(),
                apply = p => p.startShield = true,
            });
            return list.ToArray();
        }

        /// <summary>All stars earned against the given percentage of the stars there are.</summary>
        static (int, int) Stars(SaveData save, CampaignData campaign, int percent)
        {
            int earned = campaign.Stages.Sum(s => save.StarsFor(s.name));
            int max = campaign.Stages.Length * 3;
            return (earned, Mathf.CeilToInt(max * percent / 100f));
        }

        static bool Accurate(SaveData save, float accuracy) =>
            save.stats.answered >= AccuracyAnswers && save.stats.Accuracy >= accuracy;

        public static Badge Find(string id) => Array.Find(All, b => b.id == id);

        public static bool IsEarned(SaveData save, Badge badge) => save.badges.Contains(badge.id);
        public static bool IsEquipped(SaveData save, Badge badge) => save.equippedBadges.Contains(badge.id);

        /// <summary>Badge slots: two, and a third while Summa Cum Laude is equipped.</summary>
        public static int Slots(SaveData save) => BaseSlots + Equipped(save).Sum(b => { var p = new Perks(); b.apply(p); return p.extraSlots; });

        public static IEnumerable<Badge> Equipped(SaveData save) =>
            save.equippedBadges.Select(Find).Where(b => b != null && IsEarned(save, b));

        /// <summary>The equipped badges' perks, added together.</summary>
        public static Perks EquippedPerks(SaveData save)
        {
            var perks = new Perks();
            foreach (var badge in Equipped(save)) badge.apply(perks);
            return perks;
        }

        /// <summary>Equips an earned badge if a slot is free. Returns false when it can't.</summary>
        public static bool Equip(SaveData save, Badge badge)
        {
            if (!IsEarned(save, badge) || IsEquipped(save, badge)) return false;
            bool addsSlot = badge.id == "summa_cum_laude";
            if (save.equippedBadges.Count >= Slots(save) + (addsSlot ? 1 : 0)) return false;
            save.equippedBadges.Add(badge.id);
            return true;
        }

        /// <summary>Unequips a badge; taking off Summa Cum Laude also frees its extra slot's badge.</summary>
        public static void Unequip(SaveData save, Badge badge)
        {
            save.equippedBadges.Remove(badge.id);
            while (save.equippedBadges.Count > Slots(save)) save.equippedBadges.RemoveAt(save.equippedBadges.Count - 1);
        }

        /// <summary>Awards every badge whose requirement is now met; returns the new ones (the caller saves).</summary>
        public static List<Badge> CheckNew(SaveData save, CampaignData campaign)
        {
            var earned = new List<Badge>();
            foreach (var badge in All)
            {
                if (IsEarned(save, badge) || !badge.IsMet(save, campaign)) continue;
                save.badges.Add(badge.id);
                earned.Add(badge);
            }
            foreach (var badge in earned) BadgeEarned?.Invoke(badge);
            return earned;
        }
    }
}

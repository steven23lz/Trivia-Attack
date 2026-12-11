using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TriviaAttack
{
    /// <summary>
    /// Creates the game's data assets when they are missing: power-ups, enemies, World 1's stages and the
    /// Campaign under Assets/TriviaAttack/Data, and the display font and logo material. Existing assets are never overwritten,
    /// so tuned values survive; only enemy clips are refreshed from their animation JSON.
    /// </summary>
    public static class GameDataBuilder
    {
        const string DataFolder = "Assets/TriviaAttack/Data";
        const string ArtFolder = "Assets/TriviaAttack/Art/";

        public static CampaignData LoadOrCreateCampaign()
        {
            // Tiers set drop odds and shop prices (PowerUpTiers). The eight after Mega Pencil came with tiers; their
            // icons are from the asset generator (Docs/make_world3_art.py).
            var powerUps = new[]
            {
                PowerUp("HealPotion", "Heal Potion", "powerup_heal_potion", PowerUpEffect.Heal, PowerUpTier.Common, 30,
                    "Heals 30 HP."),
                PowerUp("HintBulb", "Hint Bulb", "powerup_hint_bulb", PowerUpEffect.Hint, PowerUpTier.Common, 0,
                    "Shows a hint for the question."),
                PowerUp("ExtraTime", "Extra Time", "powerup_extra_time", PowerUpEffect.ExtraTime, PowerUpTier.Common, 10,
                    "Adds 10 seconds to the timer."),
                PowerUp("Skip", "Skip", "powerup_skip_question", PowerUpEffect.Skip, PowerUpTier.Uncommon, 0,
                    "Swaps the question for a new one."),
                PowerUp("TimeFreeze", "Time Freeze", "powerup_time_freeze", PowerUpEffect.TimeFreeze, PowerUpTier.Uncommon, 0,
                    "Stops the timer for this question."),
                PowerUp("Shield", "Shield", "powerup_shield", PowerUpEffect.Shield, PowerUpTier.Uncommon, 0,
                    "Blocks the next enemy hit."),
                PowerUp("ComboCharm", "Combo Charm", "powerup_combo_charm", PowerUpEffect.ComboCharm, PowerUpTier.Uncommon, 0,
                    "Your next miss doesn't break your combo."),
                PowerUp("FiftyFifty", "50/50", "powerup_fifty_fifty", PowerUpEffect.FiftyFifty, PowerUpTier.Rare, 0,
                    "Removes two wrong answers."),
                PowerUp("DoubleDamage", "Double Damage", "powerup_double_damage", PowerUpEffect.DoubleDamage, PowerUpTier.Rare, 2,
                    "Your next correct answer deals double damage."),
                PowerUp("LuckyClover", "Lucky Clover", "powerup_lucky_clover", PowerUpEffect.LuckyClover, PowerUpTier.Rare, 0,
                    "Every enemy in this battle drops a power-up, often a rare one."),
                PowerUp("MegaPotion", "Mega Potion", "powerup_mega_potion", PowerUpEffect.Heal, PowerUpTier.VeryRare, 100,
                    "Heals you completely."),
                PowerUp("CounterMirror", "Counter Mirror", "powerup_counter_mirror", PowerUpEffect.CounterMirror, PowerUpTier.VeryRare, 0,
                    "Turns the next enemy hit back on the enemy."),
                PowerUp("ExtraLife", "Extra Life", "powerup_extra_life", PowerUpEffect.ExtraLife, PowerUpTier.Epic, 50,
                    "When you fall, you get back up with 50 HP."),
                PowerUp("AnswerKey", "Answer Key", "powerup_answer_key", PowerUpEffect.AnswerKey, PowerUpTier.Epic, 0,
                    "Removes every wrong answer."),
                PowerUp("MegaPencil", "Mega Pencil", "powerup_mega_pencil", PowerUpEffect.MegaPencil, PowerUpTier.Legendary, 0,
                    "Your next correct answer defeats a normal enemy in one hit (bosses take triple damage)."),
                PowerUp("ChronoCrystal", "Chrono Crystal", "powerup_chrono_crystal", PowerUpEffect.ChronoCrystal, PowerUpTier.Legendary, 0,
                    "Freezes the timer until this enemy is defeated, so every answer gets the full speed bonus."),
                PowerUp("PhoenixFeather", "Phoenix Feather", "powerup_phoenix_feather", PowerUpEffect.Phoenix, PowerUpTier.Mythical, 100,
                    "When you fall, you rise again with full HP."),
                PowerUp("Starfall", "Starfall", "powerup_starfall", PowerUpEffect.Starfall, PowerUpTier.Astral, 0,
                    "Stars rain down: a normal enemy is defeated, a boss loses half its HP, and you are fully healed."),
            };

            var slime = Enemy("TypoSlime", "Enemies/TypoSlime/enemy_typo_slime", powerUps, e =>
            {
                e.displayName = "Typo Slime";
                e.maxHealth = 40;
                e.attackDamage = 8;
                e.restHeight = -2;
                e.coins = 5;
            });
            var ghost = Enemy("PopQuizGhost", "Enemies/PopQuizGhost/enemy_popquiz_ghost", powerUps, e =>
            {
                e.displayName = "Pop-Quiz Ghost";
                e.maxHealth = 50;
                e.attackDamage = 10;
                e.restHeight = 4;
                e.coins = 8;
            });
            var bat = Enemy("GrimoireBat", "Enemies/GrimoireBat/enemy_grimoire_bat", powerUps, e =>
            {
                e.displayName = "Grimoire Bat";
                e.maxHealth = 60;
                e.attackDamage = 12;
                e.restHeight = 0;
                e.coins = 10;
            });
            var redSlime = Enemy("RedSlime", "Enemies/RedSlime/enemy_red_slime", powerUps, e =>
            {
                e.displayName = "Red Slime";
                e.maxHealth = 55;
                e.attackDamage = 10;
                e.restHeight = -2;
                e.coins = 7;
            });
            var bigSlime = Enemy("BigSlime", "Enemies/TypoSlime/enemy_typo_slime", powerUps, e =>
            {
                e.displayName = "Big Slime";
                e.maxHealth = 150;
                e.attackDamage = 18;
                e.restHeight = -4;          // the slime's 2 px foot gap, doubled
                e.scale = 2f;
                e.bulk = 0.4f;
                e.strikeDistance = 0.95f;
                e.isBoss = true;
                e.coins = 30;
                e.dropChance = 1f;
            });
            // World 2's art comes from the asset generator via Docs/make_world2_art.py.
            var mite = Enemy("MoleculeMite", "Enemies/MoleculeMite/enemy_molecule_mite", powerUps, e =>
            {
                e.displayName = "Molecule Mite";
                e.maxHealth = 50;
                e.attackDamage = 10;
                e.restHeight = 4;           // floats; its lowest atom is 5 px above the frame's bottom
                e.coins = 8;
            });
            var erlenmayhem = Enemy("Erlenmayhem", "Bosses/Erlenmayhem/boss_erlenmayhem", powerUps, e =>
            {
                e.displayName = "Erlenmayhem";
                e.maxHealth = 200;
                e.attackDamage = 18;
                e.strikeDistance = 0.75f;  // his swing reaches ~39 px in front of him
                e.bulk = 0.2f;
                e.isBoss = true;
                e.coins = 40;
                e.dropChance = 1f;
                e.castChance = 0.4f;       // some attacks throw a potion from where he stands
                e.castProjectile = LoadSprite("VFX/vfx_potion.png");
                e.castOrigin = new Vector2(-20f, 48f);   // the potion in his last cast frame (make_world2_art.py prints it)
            });
            // World 3's boss, art from the asset generator via Docs/make_world3_art.py (96 px frames: his sword
            // thrust reaches far forward).
            var knightmare = Enemy("Knightmare", "Bosses/Knightmare/boss_knightmare", powerUps, e =>
            {
                e.displayName = "Knightmare";
                e.maxHealth = 210;
                e.attackDamage = 18;
                e.strikeDistance = 0.8f;   // his sword tip reaches ~41 px in front of him
                e.bulk = 0.1f;
                e.isBoss = true;
                e.coins = 45;
                e.dropChance = 1f;
                e.castChance = 0.4f;       // some attacks throw his bronze shield like a disc
                e.castProjectile = LoadSprite("VFX/vfx_bronze_shield.png");
                e.castOrigin = new Vector2(16f, 48f);   // the raised shield in his last cast frame (make_world3_art.py prints it)
            });
            // World 5's boss and the game's last (the strongest). Battle-size art (80 px frames) from Docs/make_battle_blot.py.
            var blot = Enemy("ProfessorBlot", "Bosses/ProfessorBlot/battle/boss_professor_blot_battle", powerUps, e =>
            {
                e.displayName = "Professor Blot";
                e.maxHealth = BlotHealth;
                e.attackDamage = 18;
                e.strikeDistance = 0.8f;   // his pencil reaches ~24 px in front of him
                e.bulk = 0.15f;
                e.isBoss = true;
                e.coins = 50;
                e.dropChance = 1f;
                e.castChance = 0.5f;       // half his attacks throw an F-grade orb from where he stands
                e.castProjectile = LoadSprite("VFX/vfx_f_grade_orb.png");
                e.castOrigin = new Vector2(-23f, 31f);   // the orb's centre in his last cast frame
            });
            // He had 220 when Boss Rush was his only home; as World 5's boss he stays above Globulous.
            if (blot.maxHealth == 220)
            {
                blot.maxHealth = BlotHealth;
                EditorUtility.SetDirty(blot);
            }

            // World 4, Globe Garden. Brushling and Globulous from the asset generator via Docs/make_world4_art.py; the
            // rest are tinted variants of the pack's enemies, a little tougher.
            var brushling = Enemy("Brushling", "Enemies/Brushling/enemy_brushling", powerUps, e =>
            {
                e.displayName = "Brushling";
                e.maxHealth = 55;
                e.attackDamage = 11;
                e.restHeight = 0;
                e.coins = 9;
            });
            var petalGhost = Enemy("PetalGhost", "Enemies/PopQuizGhost/enemy_popquiz_ghost", powerUps, e =>
            {
                e.displayName = "Petal Ghost";
                e.maxHealth = 60;
                e.attackDamage = 11;
                e.restHeight = 4;
                e.tint = new Color(1f, 0.72f, 0.86f);
                e.coins = 9;
            });
            // A moth whose wings are old world maps, from the asset generator (56 px frames). It took the place of the
            // Atlas Grimoire, a tinted Grimoire Bat (its asset is deleted here, so the endless modes drop it too).
            var mapmoth = Enemy("Mapmoth", "Enemies/Mapmoth/enemy_mapmoth", powerUps, e =>
            {
                e.displayName = "Mapmoth";
                e.maxHealth = 65;
                e.attackDamage = 12;
                e.restHeight = 0;          // flies: its lowest wingtip is 6 px above the frame's bottom
                e.coins = 11;
            });
            AssetDatabase.DeleteAsset($"{DataFolder}/Enemies/AtlasGrimoire.asset");
            var globulous = Enemy("Globulous", "Bosses/Globulous/boss_globulous", powerUps, e =>
            {
                e.displayName = "Globulous";
                e.maxHealth = 230;
                e.attackDamage = 19;
                e.strikeDistance = 0.75f;  // his vine swing reaches ~40 px in front of the globe
                e.bulk = 0.2f;
                e.isBoss = true;
                e.coins = 48;
                e.dropChance = 1f;
                e.castChance = 0.45f;      // some attacks throw a ball of rainbow paint from where he stands
                e.castProjectile = LoadSprite("VFX/vfx_paint_ball.png");
                e.castOrigin = new Vector2(-28f, 34f);   // the ball in his last cast frame (make_world4_art.py prints it)
            });
            // World 5, Inkwell Library: elite, ink-dark variants.
            var inkSlime = Enemy("InkSlime", "Enemies/TypoSlime/enemy_typo_slime", powerUps, e =>
            {
                e.displayName = "Ink Slime";
                e.maxHealth = 70;
                e.attackDamage = 13;
                e.restHeight = -2;
                e.tint = new Color(0.45f, 0.5f, 0.85f);
                e.coins = 11;
            });
            var shadowGrimoire = Enemy("ShadowGrimoire", "Enemies/GrimoireBat/enemy_grimoire_bat", powerUps, e =>
            {
                e.displayName = "Shadow Grimoire";
                e.maxHealth = 80;
                e.attackDamage = 14;
                e.restHeight = 0;
                e.tint = new Color(0.58f, 0.48f, 0.78f);
                e.coins = 12;
            });
            // A living ink blot with a pen-nib horn, from the asset generator via Docs/make_world5_art.py (56 px frames).
            var inkling = Enemy("Inkling", "Enemies/Inkling/enemy_inkling", powerUps, e =>
            {
                e.displayName = "Inkling";
                e.maxHealth = 70;
                e.attackDamage = 13;
                e.restHeight = 0;          // floats: its drips are 4 px above the frame's bottom
                e.coins = 11;
            });
            var phantom = Enemy("FinalExamPhantom", "Enemies/PopQuizGhost/enemy_popquiz_ghost", powerUps, e =>
            {
                e.displayName = "Final Exam Phantom";
                e.maxHealth = 75;
                e.attackDamage = 14;
                e.restHeight = 4;
                e.tint = new Color(0.68f, 0.62f, 1f);
                e.coins = 12;
            });
            // Boss Rush's secret last boss (no stage): a hooded reaper with a red-pen scythe, from the asset generator via
            // Docs/make_grade_reaper.py (96 px frames). The toughest boss, so Boss Rush (weakest first) ends with him.
            var reaper = Enemy("GradeReaper", "Bosses/GradeReaper/boss_grade_reaper", powerUps, e =>
            {
                e.displayName = "Grade Reaper";
                e.maxHealth = 280;
                e.attackDamage = 20;
                e.strikeDistance = 0.9f;   // his scythe reaches ~46 px in front of him
                e.bulk = 0.1f;
                e.restHeight = 0;          // hovers: his robe ends just above the frame's bottom; any higher meets the panel
                e.isBoss = true;
                e.coins = 60;
                e.dropChance = 1f;
                e.castChance = 0.45f;      // some swings send a crescent of red ink from where he stands
                e.castProjectile = LoadSprite("VFX/vfx_red_crescent.png");
                e.castOrigin = new Vector2(-20f, 34f);   // the crescent in his last cast frame (make_grade_reaper.py prints it)
            });
            // His own arena, a haunted exam hall (added after he was made, so set it on the existing asset too).
            if (reaper.arena == null)
            {
                reaper.arena = LoadSprite("Backgrounds/reaper_lair/reaper_lair_sky.png");
                EditorUtility.SetDirty(reaper);
            }

            // World 1, Meadow School: Math and English basics. One drawn backdrop (Docs/make_meadow_school.py), so no
            // far or ground layer; it replaced the pack's plain three-layer meadow.
            var meadow = new Backdrop("stage1_school/stage1_school_sky.png", null, null);
            string[] mathEnglish = { "math", "english" };
            // Stages made before the new backdrop still show the pack's meadow: swap it in once.
            var oldMeadowSky = LoadSprite("Backgrounds/stage1_meadow/stage1_meadow_sky.png");
            StageData MeadowStage(string assetName, string displayName, string[] difficulties, params EnemyData[] wave)
            {
                var stage = Stage(assetName, displayName, meadow, mathEnglish, difficulties, wave);
                if (stage.sky == oldMeadowSky || stage.sky == null)
                {
                    stage.sky = LoadSprite("Backgrounds/" + meadow.sky);
                    stage.far = null;
                    stage.ground = null;
                    EditorUtility.SetDirty(stage);
                }
                return stage;
            }
            var world1 = new WorldData
            {
                displayName = "World 1 · Meadow School",
                graduationTitle = "Elementary Graduation",
                award = "Elementary Diploma",
                graduateClip = "graduate_elementary",
                stages = new[]
                {
                    MeadowStage("W1-1", "1-1", new[] { "easy" }, slime, slime, slime),
                    MeadowStage("W1-2", "1-2", new[] { "easy", "medium" }, slime, slime, slime),
                    MeadowStage("W1-3", "1-3", new[] { "easy", "medium" }, slime, slime, redSlime),
                    MeadowStage("W1-4", "1-4", new[] { "medium" }, slime, redSlime, redSlime, slime),
                    MeadowStage("W1-5", "1-5", new[] { "medium", "hard" }, redSlime, slime, redSlime, slime, redSlime),
                    MeadowStage("W1-Boss", "1-Boss", new[] { "medium", "hard" }, slime, redSlime, bigSlime),
                },
            };
            // World 2, Science Lab: Science. One generated backdrop with its own floor, so no far or ground layer.
            var lab = new Backdrop("stage2_lab/stage2_lab_sky.png", null, null);
            string[] science = { "science" };
            var world2 = new WorldData
            {
                displayName = "World 2 · Science Lab",
                graduationTitle = "Junior High Moving-Up",
                award = "Junior High Certificate",
                graduateClip = "graduate_juniorhigh",
                stages = new[]
                {
                    Stage("W2-1", "2-1", lab, science, new[] { "easy" }, mite, slime, mite),
                    Stage("W2-2", "2-2", lab, science, new[] { "easy", "medium" }, ghost, mite, ghost),
                    Stage("W2-3", "2-3", lab, science, new[] { "easy", "medium" }, mite, redSlime, ghost, mite),
                    Stage("W2-4", "2-4", lab, science, new[] { "medium" }, ghost, mite, mite, ghost),
                    Stage("W2-5", "2-5", lab, science, new[] { "medium", "hard" }, mite, ghost, redSlime, mite, ghost),
                    Stage("W2-Boss", "2-Boss", lab, science, new[] { "medium", "hard" }, mite, ghost, erlenmayhem),
                },
            };
            // World 3, History Halls: History, mostly Philippine. The design plan's Ghost and Grimoire Bat, and
            // Knightmare, a haunted suit of museum armour.
            var museum = new Backdrop("stage3_museum/stage3_museum_sky.png", null, null);
            string[] history = { "history" };
            var world3 = new WorldData
            {
                displayName = "World 3 · History Halls",
                graduationTitle = "Senior High Graduation",
                award = "Senior High Diploma",
                graduateClip = "graduate",
                stages = new[]
                {
                    Stage("W3-1", "3-1", museum, history, new[] { "easy" }, ghost, bat, ghost),
                    Stage("W3-2", "3-2", museum, history, new[] { "easy", "medium" }, bat, ghost, bat),
                    Stage("W3-3", "3-3", museum, history, new[] { "easy", "medium" }, ghost, redSlime, bat, ghost),
                    Stage("W3-4", "3-4", museum, history, new[] { "medium" }, bat, ghost, bat, ghost),
                    Stage("W3-5", "3-5", museum, history, new[] { "medium", "hard" }, ghost, bat, redSlime, bat, ghost),
                    Stage("W3-Boss", "3-Boss", museum, history, new[] { "medium", "hard" }, bat, ghost, knightmare),
                },
            };
            // World 4, Globe Garden: Geography and Arts. One generated backdrop, so no far or ground layer.
            var garden = new Backdrop("stage4_garden/stage4_garden_sky.png", null, null);
            string[] geographyArts = { "geography", "arts" };
            // The stages were first made with the Atlas Grimoire; stages without the Mapmoth get the waves below.
            StageData GardenStage(string assetName, string displayName, string[] difficulties, params EnemyData[] wave)
            {
                var stage = Stage(assetName, displayName, garden, geographyArts, difficulties, wave);
                if (wave.Contains(mapmoth) && !stage.wave.Contains(mapmoth))
                {
                    stage.wave = wave;
                    EditorUtility.SetDirty(stage);
                }
                return stage;
            }
            var world4 = new WorldData
            {
                displayName = "World 4 · Globe Garden",
                graduationTitle = "College Graduation",
                award = "Bachelor's Degree",
                graduateClip = "graduate_college",
                stages = new[]
                {
                    GardenStage("W4-1", "4-1", new[] { "easy", "medium" }, brushling, redSlime, brushling),
                    GardenStage("W4-2", "4-2", new[] { "medium" }, petalGhost, brushling, petalGhost),
                    GardenStage("W4-3", "4-3", new[] { "medium" }, mapmoth, brushling, petalGhost, brushling),
                    GardenStage("W4-4", "4-4", new[] { "medium", "hard" }, brushling, mapmoth, petalGhost, mapmoth),
                    GardenStage("W4-5", "4-5", new[] { "medium", "hard" }, petalGhost, brushling, mapmoth, brushling, petalGhost),
                    GardenStage("W4-Boss", "4-Boss", new[] { "medium", "hard" }, brushling, mapmoth, globulous),
                },
            };
            // World 5, Inkwell Library: every subject, the hardest questions, and Professor Blot. The pack's library.
            var library = new Backdrop("stage_boss_library/stage_boss_library_sky.png",
                "stage_boss_library/stage_boss_library_far.png", "stage_boss_library/stage_boss_library_ground.png");
            string[] everySubject = { "math", "science", "english", "history", "geography", "arts" };
            // The stages were first made with the tinted Ink Slime standing in for World 5's own enemy; the generated
            // Inkling took its place the same day, so stages still without it get the waves below.
            StageData LibraryStage(string assetName, string displayName, string[] difficulties, params EnemyData[] wave)
            {
                var stage = Stage(assetName, displayName, library, everySubject, difficulties, wave);
                if (!stage.wave.Contains(inkling))
                {
                    stage.wave = wave;
                    EditorUtility.SetDirty(stage);
                }
                return stage;
            }
            var world5 = new WorldData
            {
                displayName = "World 5 · Inkwell Library",
                graduationTitle = "Doctorate Graduation",
                award = "Doctorate (PhD)",
                graduateClip = "graduate_doctorate",
                stages = new[]
                {
                    LibraryStage("W5-1", "5-1", new[] { "medium" }, inkling, phantom, inkling),
                    LibraryStage("W5-2", "5-2", new[] { "medium" }, shadowGrimoire, inkling, phantom),
                    LibraryStage("W5-3", "5-3", new[] { "medium", "hard" }, phantom, shadowGrimoire, inkling, shadowGrimoire),
                    LibraryStage("W5-4", "5-4", new[] { "medium", "hard" }, shadowGrimoire, phantom, inkSlime, inkling),
                    LibraryStage("W5-5", "5-5", new[] { "hard" }, inkling, shadowGrimoire, phantom, shadowGrimoire, phantom),
                    LibraryStage("W5-Boss", "5-Boss", new[] { "medium", "hard" }, phantom, inkling, blot),
                },
            };
            var worlds = new[] { world1, world2, world3, world4, world5 };

            var campaign = LoadOrCreate<CampaignData>($"{DataFolder}/Campaign.asset", c =>
            {
                c.worlds = worlds;
                c.powerUps = powerUps;
                c.startingCoins = 20;
                c.startingPowerUps = new[] { powerUps.First(p => p.effect == PowerUpEffect.Heal) };
            });
            // Worlds added since the campaign was made (it had one flat stage list before worlds existed) are appended,
            // and so are power-ups added since (the shop's stock and saved slots are found through this list).
            var existing = campaign.worlds ?? new WorldData[0];
            var missing = worlds.Where(w => existing.All(e => e.displayName != w.displayName)).ToArray();
            var newPowerUps = powerUps.Where(p => campaign.powerUps == null || !campaign.powerUps.Contains(p)).ToArray();
            if (missing.Length > 0 || newPowerUps.Length > 0)
            {
                campaign.worlds = existing.Concat(missing).ToArray();
                campaign.powerUps = (campaign.powerUps ?? new PowerUpData[0]).Concat(newPowerUps).ToArray();
                EditorUtility.SetDirty(campaign);
            }
            // Each world's graduation (added after the worlds) is kept in step with the definitions above.
            foreach (var defined in worlds)
            {
                var world = campaign.worlds.FirstOrDefault(w => w.displayName == defined.displayName);
                if (world == null || (world.graduationTitle == defined.graduationTitle && world.award == defined.award &&
                                      world.graduateClip == defined.graduateClip))
                    continue;
                world.graduationTitle = defined.graduationTitle;
                world.award = defined.award;
                world.graduateClip = defined.graduateClip;
                EditorUtility.SetDirty(campaign);
            }
            AssetDatabase.SaveAssets();
            return campaign;
        }

        /// <summary>
        /// Resources/BadgeCatalog.asset: every Honours badge's icon by id (Art/UI/Badges, Docs/make_badge_art.py), and
        /// the display font and panel for the badge pop-up. Rewritten on every call, so it follows Badges.All.
        /// </summary>
        public static BadgeCatalog LoadOrCreateBadgeCatalog()
        {
            const string path = "Assets/TriviaAttack/Resources/BadgeCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<BadgeCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BadgeCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }
            catalog.ids = Badges.All.Select(b => b.id).ToArray();
            catalog.icons = Badges.All.Select(b => LoadSprite($"UI/Badges/badge_{b.id}.png")).ToArray();
            catalog.displayFont = LoadOrCreateDisplayFont();
            catalog.panel = LoadSprite("UI/Panels/panel_dark.png");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        const int BlotHealth = 250;

        /// <summary>A stage's background layers, as paths under Art/Backgrounds; null leaves a layer empty.</summary>
        readonly struct Backdrop
        {
            public readonly string sky, far, ground;
            public Backdrop(string sky, string far, string ground) => (this.sky, this.far, this.ground) = (sky, far, ground);
        }

        const string FontFolder = "Assets/TriviaAttack/Art/Fonts";

        /// <summary>
        /// The TextMesh Pro font for the logo, titles, buttons and HUD labels: Lilita One (bold and readable) as a
        /// signed-distance-field font, so it stays sharp at any size and screen scale. Glyphs it lacks fall back to
        /// the default TMP font. Long text (questions, explanations) stays in the default font.
        /// </summary>
        public static TMP_FontAsset LoadOrCreateDisplayFont()
        {
            string path = $"{FontFolder}/LilitaOne SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/LilitaOne-Regular.ttf");
            var font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            font.name = "LilitaOne SDF";
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            AssetDatabase.CreateAsset(font, path);
            font.atlasTexture.name = "LilitaOne SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = "LilitaOne SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            font.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz×·");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>The display font with a dark outline and a drop shadow, for logos and big titles.</summary>
        public static Material LoadOrCreateLogoMaterial(TMP_FontAsset font, Color outline)
        {
            string path = $"{FontFolder}/LilitaOne SDF Logo.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var material = new Material(font.material) { name = "LilitaOne SDF Logo" };
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.45f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// A power-up asset. Tier and description are design data kept here, so they are written to existing
        /// assets too (tiers came after the first power-ups); the other fields are only set on creation.
        /// </summary>
        static PowerUpData PowerUp(string assetName, string displayName, string icon, PowerUpEffect effect,
            PowerUpTier tier, float value, string description)
        {
            var powerUp = LoadOrCreate<PowerUpData>($"{DataFolder}/PowerUps/{assetName}.asset", p =>
            {
                p.displayName = displayName;
                p.icon = LoadSprite($"PowerUps/{icon}.png");
                p.effect = effect;
                p.value = value;
            });
            if (powerUp.tier != tier || powerUp.description != description)
            {
                powerUp.tier = tier;
                powerUp.description = description;
                EditorUtility.SetDirty(powerUp);
            }
            return powerUp;
        }

        /// <summary>
        /// Each normal enemy's trick (EnemyGimmick), by asset name; the tinted variants share their base enemy's. Bosses
        /// and the rest have none.
        /// </summary>
        static readonly Dictionary<string, EnemyGimmick> Gimmicks = new Dictionary<string, EnemyGimmick>
        {
            ["PopQuizGhost"] = EnemyGimmick.VanishingChoice,
            ["PetalGhost"] = EnemyGimmick.VanishingChoice,
            ["FinalExamPhantom"] = EnemyGimmick.VanishingChoice,
            ["GrimoireBat"] = EnemyGimmick.SpeedRead,
            ["ShadowGrimoire"] = EnemyGimmick.SpeedRead,
            ["RedSlime"] = EnemyGimmick.Regenerate,
            ["Inkling"] = EnemyGimmick.InkSplat,
            ["InkSlime"] = EnemyGimmick.InkSplat,
        };

        /// <summary>
        /// An enemy asset. Existing ones are brought up to date: they drop every power-up (new ones are added), the
        /// old 35% drop chance of normal enemies becomes 50%, and bosses drop Rare or better.
        /// </summary>
        /// <param name="character">Path under Art/Characters to the character's files, without "_animations.json".</param>
        static EnemyData Enemy(string assetName, string character, PowerUpData[] drops, Action<EnemyData> initialize)
        {
            var enemy = LoadOrCreate<EnemyData>($"{DataFolder}/Enemies/{assetName}.asset", e =>
            {
                initialize(e);
                e.animationsJson = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ArtFolder}Characters/{character}_animations.json");
            });
            var missing = drops.Where(d => enemy.drops == null || !enemy.drops.Contains(d)).ToArray();
            if (missing.Length > 0)
            {
                enemy.drops = (enemy.drops ?? new PowerUpData[0]).Concat(missing).ToArray();
                EditorUtility.SetDirty(enemy);
            }
            if (Mathf.Approximately(enemy.dropChance, 0.35f))
            {
                enemy.dropChance = 0.5f;
                EditorUtility.SetDirty(enemy);
            }
            if (enemy.isBoss && enemy.minDropTier < PowerUpTier.Rare)
            {
                enemy.minDropTier = PowerUpTier.Rare;
                EditorUtility.SetDirty(enemy);
            }
            // The gimmicks came after the enemies, so they are set on the existing assets too.
            if (Gimmicks.TryGetValue(assetName, out var gimmick) && enemy.gimmick != gimmick)
            {
                enemy.gimmick = gimmick;
                EditorUtility.SetDirty(enemy);
            }
            SpriteAnimatorClipBuilder.Build(enemy);
            return enemy;
        }

        static StageData Stage(string assetName, string displayName, Backdrop backdrop, string[] subjects,
            string[] difficulties, params EnemyData[] wave) =>
            LoadOrCreate<StageData>($"{DataFolder}/Stages/{assetName}.asset", s =>
            {
                s.displayName = displayName;
                s.sky = backdrop.sky != null ? LoadSprite("Backgrounds/" + backdrop.sky) : null;
                s.far = backdrop.far != null ? LoadSprite("Backgrounds/" + backdrop.far) : null;
                s.ground = backdrop.ground != null ? LoadSprite("Backgrounds/" + backdrop.ground) : null;
                s.subjects = subjects;
                s.difficulties = difficulties;
                s.wave = wave;
            });

        static T LoadOrCreate<T>(string path, Action<T> initialize) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            initialize(asset);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static Sprite LoadSprite(string artPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + artPath);
            if (sprite == null) Debug.LogError($"GameDataBuilder: no sprite at {ArtFolder + artPath}");
            return sprite;
        }

        /// <summary>Creates the folder and any missing parents, e.g. "Assets/TriviaAttack/Data/Enemies".</summary>
        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}

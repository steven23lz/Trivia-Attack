using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// A normal enemy's trick, so each kind fights differently. Stored as a number in the assets: only add new ones
    /// at the end.
    /// </summary>
    public enum EnemyGimmick
    {
        None,
        /// <summary>Pop-Quiz Ghosts: one answer hides under a ghostly fog until half the question time has passed.</summary>
        VanishingChoice,
        /// <summary>Grimoire Bats: they flip pages fast, so questions against them have a shorter timer.</summary>
        SpeedRead,
        /// <summary>Red Slime: a wrong answer or a timeout lets it regrow some HP.</summary>
        Regenerate,
        /// <summary>Inklings: an ink blot splats over part of each question for the first seconds.</summary>
        InkSplat,
    }

    /// <summary>The numbers and wording of the enemy gimmicks (BattleManager applies them, GimmickEffects shows them).</summary>
    public static class GimmickRules
    {
        /// <summary>SpeedRead: seconds per question (badges' extra seconds still add).</summary>
        public const float SpeedReadSeconds = 10f;
        /// <summary>Regenerate: HP the enemy regrows on each miss, before Survival's levels.</summary>
        public const int RegenerateHealth = 10;
        /// <summary>InkSplat: seconds the blot covers the question.</summary>
        public const float InkSeconds = 3f;
        /// <summary>VanishingChoice: the hidden answer comes back after this share of the question time.</summary>
        public const float RevealShare = 0.5f;
        /// <summary>VanishingChoice without a question timer (Practice, Time Attack): seconds until it comes back.</summary>
        public const float UntimedRevealSeconds = 5f;

        /// <summary>What the enemy's intro line adds, so players learn the trick when it appears.</summary>
        public static string Warning(EnemyGimmick gimmick, bool timed) => gimmick switch
        {
            EnemyGimmick.VanishingChoice => " It hides an answer!",
            EnemyGimmick.SpeedRead when timed => $" It flips pages fast: {SpeedReadSeconds:0} s per question!",
            EnemyGimmick.Regenerate => $" It regrows {RegenerateHealth} HP when you miss!",
            EnemyGimmick.InkSplat => " It splats ink on the questions!",
            _ => "",
        };
    }

    /// <summary>One kind of enemy: stats and animation clips. The battle's enemy fighter is set up from it.</summary>
    [CreateAssetMenu(menuName = "TriviaAttack/Enemy Data", fileName = "EnemyData")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "Typo Slime";
        public int maxHealth = 40;
        [Tooltip("Damage per hit before the enemy's combo multiplier (Slime 8, Ghost 10, Grimoire 12, Boss 18).")]
        public int attackDamage = 8;
        [Tooltip("Distance in units from the player where the attack is made.")]
        public float strikeDistance = 0.6f;
        [Tooltip("Pixels from the ground line to the bottom of the sprite frame. Negative when the feet sit above " +
                 "the frame's bottom edge (Slime -2); positive lifts flyers higher.")]
        public int restHeight;
        [Tooltip("Sprite tint, for palette-swapped variants.")]
        public Color tint = Color.white;
        [Tooltip("Sprite scale; the Big Slime is a Typo Slime at 2.")]
        public float scale = 1f;
        [Tooltip("Extra distance in units that attackers keep from this enemy, for big ones.")]
        public float bulk;
        [Tooltip("Bosses take ×3 from the Mega Pencil instead of being knocked out.")]
        public bool isBoss;
        [Tooltip("Boss Rush: a backdrop of its own (one whole 320x180 image) for a boss no stage uses; else it fights " +
                 "on its home stage's backdrop.")]
        public Sprite arena;
        [Tooltip("Coins dropped when defeated.")]
        public int coins = 5;
        [Tooltip("Its trick in battle (GimmickRules). Bosses have none.")]
        public EnemyGimmick gimmick;

        [Header("Ranged attack")]
        [Tooltip("Chance that an attack is the \"cast\" clip from where the enemy stands, throwing castProjectile, " +
                 "instead of dashing in. Needs a cast clip and castProjectile.")]
        [Range(0f, 1f)] public float castChance;
        public Sprite castProjectile;
        [Tooltip("Pixels from the enemy's feet where the projectile leaves, as the art faces (left).")]
        public Vector2 castOrigin;

        [Header("Drops")]
        [Range(0f, 1f)] public float dropChance = 0.5f;
        [Tooltip("Power-ups this enemy can drop: a tier is rolled by PowerUpTiers.DropWeight, then one of its power-ups.")]
        public PowerUpData[] drops = new PowerUpData[0];
        [Tooltip("The lowest tier it drops (bosses: Rare).")]
        public PowerUpTier minDropTier;

        [Header("Animation")]
        [Tooltip("The character's <name>_animations.json. After changing it, right-click this asset's " +
                 "header > Build Clips From Animation JSON.")]
        public TextAsset animationsJson;
        public string startClip = "idle";
        public List<SpriteAnimator.Clip> clips = new List<SpriteAnimator.Clip>();

        /// <summary>restHeight in world units.</summary>
        public float RestOffset => restHeight / GameRules.PixelsPerUnit;

        /// <summary>
        /// Rolls for a drop: null, or a power-up whose tier was picked by PowerUpTiers.DropWeight (from minDropTier
        /// up), then one of that tier at random. Luck (Lucky Clover: 1) makes the drop certain and doubles each
        /// tier's weight per step above Common, so rare tiers come up far more often.
        /// </summary>
        /// <param name="extraChance">Added to dropChance (the Lucky Student badge).</param>
        public PowerUpData RollDrop(float luck = 0f, float extraChance = 0f)
        {
            if (luck <= 0f && Random.value >= dropChance + extraChance) return null;
            var tiers = drops.Where(d => d.tier >= minDropTier).Select(d => d.tier).Distinct().ToList();
            if (tiers.Count == 0) return null;

            float Weight(PowerUpTier t) => PowerUpTiers.DropWeight(t) * Mathf.Pow(2f, luck * (int)t);
            float pick = Random.value * tiers.Sum(Weight);
            var tier = tiers[tiers.Count - 1];
            foreach (var t in tiers)
            {
                pick -= Weight(t);
                if (pick < 0f)
                {
                    tier = t;
                    break;
                }
            }
            var ofTier = drops.Where(d => d.tier == tier).ToArray();
            return ofTier[Random.Range(0, ofTier.Length)];
        }
    }
}

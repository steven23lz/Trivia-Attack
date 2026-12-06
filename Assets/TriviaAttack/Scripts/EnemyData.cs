using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TriviaAttack
{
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

        const float PixelsPerUnit = 64f;

        /// <summary>restHeight in world units.</summary>
        public float RestOffset => restHeight / PixelsPerUnit;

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

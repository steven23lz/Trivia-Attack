using UnityEngine;

namespace TriviaAttack
{
    // Stored as numbers in the assets: only ever add new effects at the end.
    public enum PowerUpEffect
    {
        Heal, Shield, DoubleDamage, TimeFreeze, Hint, FiftyFifty, Skip, ExtraTime, ExtraLife, MegaPencil,
        LuckyClover, CounterMirror, ComboCharm, AnswerKey, ChronoCrystal, Phoenix, Starfall,
    }

    /// <summary>How rare a power-up is: its drop odds, shop price, sell value and colour. Higher is rarer.</summary>
    public enum PowerUpTier { Common, Uncommon, Rare, VeryRare, Epic, Legendary, Mythical, Astral }

    /// <summary>The numbers and colours behind each PowerUpTier.</summary>
    public static class PowerUpTiers
    {
        public static string Name(PowerUpTier tier) => tier == PowerUpTier.VeryRare ? "Very Rare" : tier.ToString();

        /// <summary>Bright colours for dark backgrounds (battle slots, the status line).</summary>
        public static Color Colour(PowerUpTier tier) => tier switch
        {
            PowerUpTier.Common => new Color32(214, 214, 224, 255),
            PowerUpTier.Uncommon => new Color32(110, 214, 100, 255),
            PowerUpTier.Rare => new Color32(92, 160, 255, 255),
            PowerUpTier.VeryRare => new Color32(70, 222, 230, 255),
            PowerUpTier.Epic => new Color32(186, 110, 255, 255),
            PowerUpTier.Legendary => new Color32(255, 176, 46, 255),
            PowerUpTier.Mythical => new Color32(255, 84, 120, 255),
            _ => new Color32(255, 236, 140, 255),   // Astral: starlight
        };

        /// <summary>Darker colours for light backgrounds (the shop's cream panel).</summary>
        public static Color DarkColour(PowerUpTier tier) => Color.Lerp(Colour(tier), Color.black, 0.35f);

        public static string Hex(PowerUpTier tier) => ColorUtility.ToHtmlStringRGB(Colour(tier));

        /// <summary>Relative odds of a dropped power-up being of this tier (they add up to 100).</summary>
        public static float DropWeight(PowerUpTier tier) => tier switch
        {
            PowerUpTier.Common => 40f,
            PowerUpTier.Uncommon => 25f,
            PowerUpTier.Rare => 15f,
            PowerUpTier.VeryRare => 9f,
            PowerUpTier.Epic => 6f,
            PowerUpTier.Legendary => 3f,
            PowerUpTier.Mythical => 1.5f,
            _ => 0.5f,
        };

        /// <summary>Shop price in coins; 0 for tiers that can only be found in battle (Legendary and up).</summary>
        public static int Price(PowerUpTier tier) => tier switch
        {
            PowerUpTier.Common => 15,
            PowerUpTier.Uncommon => 25,
            PowerUpTier.Rare => 40,
            PowerUpTier.VeryRare => 60,
            PowerUpTier.Epic => 90,
            _ => 0,
        };

        /// <summary>Coins for a dropped power-up when all three slots are full.</summary>
        public static int SellValue(PowerUpTier tier) => tier switch
        {
            PowerUpTier.Common => 5,
            PowerUpTier.Uncommon => 8,
            PowerUpTier.Rare => 12,
            PowerUpTier.VeryRare => 18,
            PowerUpTier.Epic => 25,
            PowerUpTier.Legendary => 40,
            PowerUpTier.Mythical => 60,
            _ => 100,
        };
    }

    /// <summary>One power-up: what it does, its icon and its tier (which sets its drop odds and price).</summary>
    [CreateAssetMenu(menuName = "TriviaAttack/Power-Up Data", fileName = "PowerUpData")]
    public class PowerUpData : ScriptableObject
    {
        public string displayName = "Heal Potion";
        public Sprite icon;
        public PowerUpEffect effect;
        public PowerUpTier tier;
        [Tooltip("Heal: HP restored (FullHeal or more: all of it). Double Damage: damage multiplier. Extra Time: " +
                 "seconds added. Extra Life: HP after reviving. Unused by the others (the Phoenix always revives in full).")]
        public float value;
        [Tooltip("One short sentence for the shop and the pickup message.")]
        public string description;

        /// <summary>
        /// A Heal of this value or more (the Mega Potion's 100) restores all of max HP, which the Honours badges can
        /// raise above 100.
        /// </summary>
        public const float FullHeal = 100f;

        /// <summary>Shop price in coins; 0 when it can only be found in battle.</summary>
        public int Price => PowerUpTiers.Price(tier);
        public bool InShop => Price > 0;
        /// <summary>The name in its tier colour, as TextMeshPro rich text.</summary>
        public string ColouredName => $"<color=#{PowerUpTiers.Hex(tier)}>{displayName}</color>";
    }
}

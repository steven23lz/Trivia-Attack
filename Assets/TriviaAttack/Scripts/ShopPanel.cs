using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The shop: buy power-ups with coins, into the three slots kept in the save file. It stocks Common to Epic
    /// power-ups (Legendary and rarer are only found in battle). The first tap on an item says what it does; a
    /// second tap buys it. The Scholarship Grant badge, when equipped, takes 20% off every price.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        const int SlotCount = GameRules.PowerUpSlots;
        const string Welcome = "Tap an item to see what it does, and again to buy it. Legendary, Mythical and " +
                               "Astral power-ups can only be found in battle.";

        public CampaignData campaign;
        [Tooltip("The power-ups for sale, one per Buy button, in the same order.")]
        public PowerUpData[] stock;
        public Button[] buyButtons;
        public Image[] slotIcons = new Image[SlotCount];
        public TMP_Text coinsText;
        public TMP_Text message;

        /// <summary>Fired after a purchase, so the map can update its coin count.</summary>
        public event Action Changed;

        SaveData save;
        int selected = -1;

        void Awake()
        {
            for (int i = 0; i < buyButtons.Length; i++)
            {
                int index = i;
                buyButtons[i].onClick.AddListener(() => Tap(index));
            }
        }

        public void Open()
        {
            save = SaveSystem.Get(campaign);
            selected = -1;
            message.text = Welcome;
            Refresh();
            gameObject.SetActive(true);
        }

        /// <summary>Hooked to the Close button.</summary>
        public void Close() => gameObject.SetActive(false);

        void Tap(int index)
        {
            if (index >= stock.Length || stock[index] == null) return;   // a Buy button with nothing for sale
            var powerUp = stock[index];
            if (selected != index)
            {
                selected = index;
                string tier = $"<color=#{ColorUtility.ToHtmlStringRGB(PowerUpTiers.DarkColour(powerUp.tier))}>" +
                              $"{PowerUpTiers.Name(powerUp.tier)}</color>";
                message.text = $"<b>{powerUp.displayName}</b> ({tier}): {powerUp.description} " +
                               $"Tap again to buy for {PriceOf(powerUp)} coins.";
                return;
            }
            selected = -1;
            if (save.powerUps.Count >= SlotCount)
            {
                AudioManager.Play(Sfx.Wrong, 1.3f, 0.5f);
                message.text = $"Your {SlotCount} slots are full. Use a power-up in battle first.";
                return;
            }
            if (save.coins < PriceOf(powerUp))
            {
                AudioManager.Play(Sfx.Wrong, 1.3f, 0.5f);
                message.text = $"{powerUp.displayName} costs {PriceOf(powerUp)} coins. You have {save.coins}.";
                return;
            }
            save.coins -= PriceOf(powerUp);
            save.powerUps.Add(powerUp.name);
            SaveSystem.Save();
            AudioManager.Play(Sfx.Coin);
            message.text = $"Bought {powerUp.displayName}!";
            Refresh();
            Changed?.Invoke();
        }

        /// <summary>The price after the equipped badges' discount.</summary>
        int PriceOf(PowerUpData powerUp) =>
            Mathf.RoundToInt(powerUp.Price * (1f - Mathf.Clamp01(Badges.EquippedPerks(save).shopDiscount)));

        void Refresh()
        {
            coinsText.text = save.coins.ToString();
            for (int i = 0; i < buyButtons.Length && i < stock.Length; i++)
                buyButtons[i].GetComponentInChildren<TMP_Text>().text = $"Buy {PriceOf(stock[i])}";
            for (int i = 0; i < slotIcons.Length; i++)
            {
                var held = i < save.powerUps.Count ? campaign.FindPowerUp(save.powerUps[i]) : null;
                slotIcons[i].enabled = held != null;
                slotIcons[i].sprite = held != null ? held.icon : null;
            }
        }
    }
}

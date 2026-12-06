using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The Honours Hall (the main menu's progress card): every badge in a grid, greyed until earned, the badges worn
    /// in their slots (tap one to take it off), and the selected badge's requirement with progress, its perk, and
    /// Equip / Unequip. The first badge worn is Quill's title on the menu.
    /// </summary>
    public class HonoursHall : MonoBehaviour
    {
        public CampaignData campaign;
        [Tooltip("One per Badges.All, in the same order.")]
        public Button[] cells;
        public Image[] cellIcons;
        public Image[] cellLocks;
        public Image[] cellWornMarks;
        public Sprite cellNormal, cellSelected;
        [Tooltip("Up to three: the third shows only while Summa Cum Laude is worn.")]
        public Button[] slots;
        public Image[] slotIcons;
        public TMP_Text countText;
        public TMP_Text badgeName;
        public TMP_Text requirement;
        public TMP_Text perk;
        public Image progressFill;
        public TMP_Text progressText;
        public Button equipButton;
        public TMP_Text equipLabel;
        public TMP_Text hint;

        static readonly Color LockedTint = new Color(0.35f, 0.35f, 0.42f, 1f);
        const string DefaultHint = "Perks work in Adventure, Survival and Boss Rush. Tap a worn badge to take it off.";

        /// <summary>Fired when the hall closes, so the menu can update Quill's title.</summary>
        public event Action Changed;

        SaveData save;
        int selected;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                cells[i].onClick.AddListener(() => Select(index));
            }
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                slots[i].onClick.AddListener(() => TakeOff(index));
            }
            equipButton.onClick.AddListener(ToggleEquip);
        }

        /// <summary>Hooked to the progress card.</summary>
        public void Open()
        {
            save = SaveSystem.Get(campaign);
            gameObject.SetActive(true);
            int firstEarned = Array.FindIndex(Badges.All, b => Badges.IsEarned(save, b));
            Select(Mathf.Max(0, firstEarned));
        }

        /// <summary>Hooked to the Close button; Esc also closes it (MainMenu).</summary>
        public void Close()
        {
            SaveSystem.Save();
            gameObject.SetActive(false);
            Changed?.Invoke();
        }

        void Select(int index)
        {
            selected = index;
            hint.text = DefaultHint;
            Refresh();
        }

        void ToggleEquip()
        {
            var badge = Badges.All[selected];
            if (Badges.IsEquipped(save, badge)) Badges.Unequip(save, badge);
            else if (!Badges.Equip(save, badge)) hint.text = "Your badge slots are full. Tap a worn badge to take it off first.";
            Refresh();
        }

        void TakeOff(int slot)
        {
            var worn = Badges.Equipped(save).ToList();
            if (slot >= worn.Count) return;
            Badges.Unequip(save, worn[slot]);
            Refresh();
        }

        void Refresh()
        {
            int earned = Badges.All.Count(b => Badges.IsEarned(save, b));
            countText.text = $"{earned}/{Badges.All.Length} earned";
            var catalog = BadgeCatalog.Instance;
            for (int i = 0; i < cells.Length && i < Badges.All.Length; i++)
            {
                var badge = Badges.All[i];
                bool has = Badges.IsEarned(save, badge);
                cellIcons[i].sprite = catalog ? catalog.Icon(badge.id) : null;
                cellIcons[i].color = has ? Color.white : LockedTint;
                cellLocks[i].enabled = !has;
                cellWornMarks[i].enabled = Badges.IsEquipped(save, badge);
                ((Image)cells[i].targetGraphic).sprite = i == selected ? cellSelected : cellNormal;
            }

            var worn = Badges.Equipped(save).ToList();
            int slotCount = Badges.Slots(save);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.SetActive(i < slotCount);
                slotIcons[i].enabled = i < worn.Count;
                if (i < worn.Count) slotIcons[i].sprite = catalog ? catalog.Icon(worn[i].id) : null;
            }

            var chosen = Badges.All[selected];
            bool chosenEarned = Badges.IsEarned(save, chosen);
            var (have, need) = chosen.progress(save, campaign);
            badgeName.text = chosenEarned ? chosen.name : $"{chosen.name}  <size=70%><color=#8a86a0>(locked)</color></size>";
            requirement.text = chosen.requirement;
            perk.text = $"Perk: {chosen.perk}";
            progressFill.fillAmount = chosenEarned ? 1f : need > 0 ? Mathf.Clamp01((float)have / need) : 0f;
            progressText.text = chosenEarned ? "Earned!" : $"{Mathf.Min(have, need)}/{need}";

            equipButton.interactable = chosenEarned;
            equipLabel.text = !chosenEarned ? "Locked" : Badges.IsEquipped(save, chosen) ? "Take off" : "Wear";
        }
    }
}

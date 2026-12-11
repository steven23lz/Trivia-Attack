using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The 3 power-up slots: what the player holds, the slot buttons, a status line, and the pickup animations
    /// (a dropped power-up flying into its slot, coins rising from a defeated enemy). BattleManager decides what
    /// using a power-up does.
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public Button[] slotButtons = new Button[GameRules.PowerUpSlots];
        public Image[] slotIcons = new Image[GameRules.PowerUpSlots];
        public TMP_Text[] slotLabels = new TMP_Text[GameRules.PowerUpSlots];
        [Tooltip("Shows the armed power-ups (Shield, Double Damage, Mega Pencil) and short messages.")]
        public TMP_Text status;
        [Tooltip("Dark strip behind the status line, shown only while it has text (tier colours need a dark backing).")]
        public Graphic statusBacking;
        [Tooltip("The 16:9 Screen rect. It is centred on the camera, so a world position × 64 is its local position.")]
        public RectTransform screen;
        public float flySeconds = 0.6f;
        [Tooltip("Shown with the amount when an enemy drops coins.")]
        public Sprite coinIcon;

        /// <summary>Fired with the slot index when a filled slot is clicked.</summary>
        public event Action<int> SlotClicked;
        /// <summary>Fired with the coins a drop was sold for because every slot was full.</summary>
        public event Action<int> DropSold;

        const float PixelsPerUnit = GameRules.PixelsPerUnit;
        static readonly Color CoinText = new Color32(40, 36, 60, 255);   // ink: the amount rises over the backdrop
        readonly PowerUpData[] slots = new PowerUpData[GameRules.PowerUpSlots];
        string armedText = "";
        Coroutine flash;

        void Awake()
        {
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                slotButtons[i].onClick.AddListener(() =>
                {
                    if (slots[index] != null) SlotClicked?.Invoke(index);
                });
            }
            SetInteractable(false);
            SetStatus(status.text);
            Refresh();
        }

        public PowerUpData Get(int slot) => slots[slot];

        /// <summary>Asset names of the held power-ups, for the save file.</summary>
        public List<string> SlotNames() => slots.Where(p => p != null).Select(p => p.name).ToList();

        public bool TryAdd(PowerUpData powerUp)
        {
            int slot = Array.IndexOf(slots, null);
            if (slot < 0) return false;
            slots[slot] = powerUp;
            Refresh();
            return true;
        }

        public void RemoveAt(int slot)
        {
            slots[slot] = null;
            Refresh();
        }

        /// <summary>Removes and returns the first held power-up with this effect, or null if there is none.</summary>
        public PowerUpData Take(PowerUpEffect effect)
        {
            int slot = Array.FindIndex(slots, p => p != null && p.effect == effect);
            if (slot < 0) return null;
            var powerUp = slots[slot];
            RemoveAt(slot);
            return powerUp;
        }

        /// <summary>Slots can only be used while a question is waiting for an answer.</summary>
        public void SetInteractable(bool interactable)
        {
            foreach (var button in slotButtons) button.interactable = interactable;
        }

        /// <summary>Sets the lasting status line, e.g. "Ready: Shield, Mega Pencil".</summary>
        public void SetArmed(string text)
        {
            armedText = text;
            if (flash == null) SetStatus(text);
        }

        /// <summary>Shows a message on the status line for a few seconds.</summary>
        public void Flash(string message, float seconds = 2f)
        {
            if (flash != null) StopCoroutine(flash);
            flash = StartCoroutine(FlashRoutine(message, seconds));
        }

        IEnumerator FlashRoutine(string message, float seconds)
        {
            SetStatus(message);
            yield return new WaitForSeconds(seconds);
            flash = null;
            SetStatus(armedText);
        }

        void SetStatus(string text)
        {
            status.text = text;
            if (statusBacking) statusBacking.enabled = !string.IsNullOrEmpty(text);
        }

        /// <summary>
        /// Pops a dropped power-up out of `worldFrom` and flies it into a free slot, or, if all are full, sells it
        /// for coins by its tier (DropSold) and fades it.
        /// </summary>
        public IEnumerator CollectDrop(PowerUpData drop, Vector3 worldFrom)
        {
            var icon = new GameObject(drop.displayName, typeof(RectTransform)).AddComponent<Image>();
            icon.sprite = drop.icon;
            icon.raycastTarget = false;
            var rect = icon.rectTransform;
            rect.SetParent(screen, false);
            rect.sizeDelta = new Vector2(32f, 32f);

            Vector2 start = (Vector2)worldFrom * PixelsPerUnit;
            Vector2 peak = start + new Vector2(0f, 24f);
            yield return Move(rect, start, peak, 0.25f);

            int slot = Array.IndexOf(slots, null);
            if (slot < 0)
            {
                int coins = PowerUpTiers.SellValue(drop.tier);
                DropSold?.Invoke(coins);
                AudioManager.Play(Sfx.Coin);
                Flash($"Slots full: {drop.ColouredName} sold for {coins} coins.");
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
                {
                    icon.color = new Color(1f, 1f, 1f, 1f - t);
                    yield return null;
                }
            }
            else
            {
                slots[slot] = drop;   // reserve it now so a second drop picks another slot
                Vector2 target = screen.InverseTransformPoint(slotIcons[slot].rectTransform.position);
                yield return Move(rect, peak, target, flySeconds);
                Refresh();
                AudioManager.Play(Sfx.PowerUpGet);
                Flash($"{PowerUpTiers.Name(drop.tier)}! {drop.ColouredName}: {drop.description}", 4f);
            }
            Destroy(icon.gameObject);
        }

        /// <summary>A coin and "+amount" rise out of `worldFrom` and fade away.</summary>
        public IEnumerator ShowCoins(int amount, Vector3 worldFrom)
        {
            AudioManager.Play(Sfx.Coin);
            var root = new GameObject("Coins", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(screen, false);
            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            icon.sprite = coinIcon;
            icon.raycastTarget = false;
            icon.rectTransform.SetParent(root, false);
            icon.rectTransform.sizeDelta = new Vector2(16f, 16f);
            icon.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            var label = new GameObject("Amount", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(root, false);
            label.rectTransform.sizeDelta = new Vector2(24f, 12f);
            label.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            label.fontSize = 8f;
            label.alignment = TextAlignmentOptions.Left;
            label.color = CoinText;
            label.raycastTarget = false;
            label.text = $"+{amount}";

            Vector2 start = (Vector2)worldFrom * PixelsPerUnit;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                root.anchoredPosition = start + new Vector2(0f, 20f * t);
                float alpha = t < 0.5f ? 1f : 2f * (1f - t);
                icon.color = new Color(1f, 1f, 1f, alpha);
                label.alpha = alpha;
                yield return null;
            }
            Destroy(root.gameObject);
        }

        /// <summary>Starfall: copies of the icon streak down from the upper right onto `worldTarget`, one after another.</summary>
        public IEnumerator RainDown(Sprite sprite, Vector3 worldTarget, int count = 6, float fallSeconds = 0.35f)
        {
            Vector2 target = (Vector2)worldTarget * PixelsPerUnit;
            for (int i = 0; i < count; i++)
            {
                var star = new GameObject("Star", typeof(RectTransform)).AddComponent<Image>();
                star.sprite = sprite;
                star.raycastTarget = false;
                star.rectTransform.SetParent(screen, false);
                star.rectTransform.sizeDelta = new Vector2(24f, 24f);
                Vector2 end = target + new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-8f, 10f));
                StartCoroutine(FallAndVanish(star.rectTransform, end + new Vector2(70f, 130f), end, fallSeconds));
                yield return new WaitForSeconds(0.08f);
            }
            yield return new WaitForSeconds(fallSeconds);
        }

        IEnumerator FallAndVanish(RectTransform star, Vector2 from, Vector2 to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                star.anchoredPosition = Vector2.Lerp(from, to, t * t);   // speeding up as it falls
                yield return null;
            }
            Destroy(star.gameObject);
        }

        static IEnumerator Move(RectTransform rect, Vector2 from, Vector2 to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                rect.anchoredPosition = Vector2.Lerp(from, to, 1f - (1f - t) * (1f - t));   // ease out
                yield return null;
            }
            rect.anchoredPosition = to;
        }

        /// <summary>Icons and names; each filled slot's frame and name take its power-up's tier colour.</summary>
        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var held = slots[i];
                slotIcons[i].enabled = held != null;
                slotIcons[i].sprite = held != null ? held.icon : null;
                slotLabels[i].text = held != null ? held.displayName : "";
                var tint = held != null ? PowerUpTiers.Colour(held.tier) : Color.white;
                slotLabels[i].color = tint;
                ((Image)slotButtons[i].targetGraphic).color = held != null ? Color.Lerp(Color.white, tint, 0.7f) : Color.white;
            }
        }
    }
}

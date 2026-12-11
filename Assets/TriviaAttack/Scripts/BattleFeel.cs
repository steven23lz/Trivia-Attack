using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The battle's feedback layer: what the player sees the instant a hit lands. It listens to both fighters'
    /// Struck events and answers each hit with a hit burst, a floating damage number and a short shake of the
    /// fighter that was hit; a heavy or finishing hit also freezes the game for a split second (hit-stop).
    /// Celebrate adds a flash and confetti to a win. Nothing here changes the battle's rules: BattleManager and
    /// Combatant decide what happens, this only shows it.
    /// The fighter shakes, not the camera: the backdrops are exactly one screen wide, so a camera shake would
    /// show black lines at the screen's edges.
    /// </summary>
    public class BattleFeel : MonoBehaviour
    {
        public Combatant player;
        public Combatant enemy;
        [Tooltip("A rect filling the 16:9 Screen. It is centred on the camera, so a world position × 64 is a local position in it.")]
        public RectTransform layer;
        [Tooltip("An inactive display-font label (outline and shadow) that each damage number is copied from.")]
        public TMP_Text numberTemplate;
        [Tooltip("The white hit-burst frames (Art/VFX/vfx_hit_burst.png), tinted per hit.")]
        public Sprite[] burstFrames;

        [Header("Damage numbers")]
        [Tooltip("Reference pixels a number rises.")]
        public float numberRise = 18f;
        public float numberSeconds = 0.7f;

        [Header("Hits")]
        public float burstFps = 16f;
        [Tooltip("Pixels the struck fighter shakes sideways.")]
        public float shakePixels = 2f;
        public float shakeSeconds = 0.18f;
        [Tooltip("Damage from which a hit counts as heavy: a bigger burst and number, and hit-stop.")]
        public int heavyDamage = 25;
        [Tooltip("Real seconds the game nearly stops on a heavy or finishing hit.")]
        public float hitStopSeconds = 0.06f;

        [Header("Stage clear")]
        public int confettiCount = 40;
        public float confettiSeconds = 2.2f;

        const float PixelsPerUnit = GameRules.PixelsPerUnit;
        const float HitStopScale = 0.05f;
        const float ShakeStepSeconds = 0.03f;
        // Heights of a fighter's chest above its feet, in world units at scale 1.
        const float HeroChest = 0.42f, EnemyChest = 0.3f;
        const int BurstSortingOrder = 13;   // over the fighters (10), the Mega Pencil (11) and projectiles (12)

        // From the game's own palette: the bar fills and SceneBuilderKit.Gold.
        static readonly Color Gold = new Color32(255, 206, 58, 255);
        static readonly Color PaleGold = new Color32(255, 235, 150, 255);
        static readonly Color HurtRed = new Color32(255, 150, 150, 255);
        static readonly Color ShieldBlue = new Color32(170, 220, 255, 255);
        static readonly Color HealGreen = new Color32(140, 240, 140, 255);
        static readonly Color[] ConfettiColours =
        {
            Gold, new Color32(230, 70, 80, 255), new Color32(80, 170, 250, 255), new Color32(80, 210, 110, 255),
        };

        /// <summary>A fighter being shaken, and where it stood when the shake began.</summary>
        class Shake
        {
            public Transform target;
            public Vector3 home, applied;
            public float left, pixels;
        }

        class ConfettiPiece
        {
            public RectTransform rect;
            public Image image;
            public Vector2 start;
            public float fall, sway, phase;
        }

        readonly Shake[] shakes = { new Shake(), new Shake() };
        readonly List<TMP_Text> freeNumbers = new List<TMP_Text>();
        readonly List<ConfettiPiece> confetti = new List<ConfettiPiece>();
        readonly SpriteRenderer[] bursts = new SpriteRenderer[2];
        readonly Coroutine[] burstRoutines = new Coroutine[2];
        int nextBurst;
        Image flash;
        bool emphasised, hitStopped;

        void Awake()
        {
            for (int i = 0; i < bursts.Length; i++)
            {
                // In the world, not under this object: this sits on the canvas, whose scale would stretch a sprite.
                bursts[i] = new GameObject("Hit Burst").AddComponent<SpriteRenderer>();
                bursts[i].sortingOrder = BurstSortingOrder;
                bursts[i].gameObject.SetActive(false);
            }

            if (!layer) return;
            flash = new GameObject("Flash", typeof(RectTransform)).AddComponent<Image>();
            flash.rectTransform.SetParent(layer, false);
            flash.rectTransform.anchorMin = Vector2.zero;
            flash.rectTransform.anchorMax = Vector2.one;
            flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
            flash.raycastTarget = false;
            flash.color = Color.clear;
        }

        void OnEnable()
        {
            if (player) player.Struck += OnStruck;
            if (enemy) enemy.Struck += OnStruck;
        }

        void OnDisable()
        {
            if (player) player.Struck -= OnStruck;
            if (enemy) enemy.Struck -= OnStruck;
            EndHitStop();   // never leave the game slowed when the scene changes
        }

        /// <summary>
        /// Called before Quill's attack when it deserves a bigger, gold number: a fast answer (the top speed bonus)
        /// or the Mega Pencil. It applies to the next hit on the enemy only.
        /// </summary>
        public void EmphasiseNextHit(bool emphasise) => emphasised = emphasise;

        /// <summary>A green "+N" over a fighter that got health back (the Red Slime regrowing).</summary>
        public void ShowHeal(Combatant target, int amount)
        {
            if (amount <= 0 || !target) return;
            float chestHeight = (target == player ? HeroChest : EnemyChest) * target.transform.localScale.y;
            Vector3 above = target.transform.position + Vector3.up * (chestHeight + 10f / PixelsPerUnit);
            ShowNumber($"+{amount}", above, HealGreen, 1f);
        }

        void OnStruck(Combatant target, int damage, bool blocked)
        {
            bool hero = target == player;
            bool fast = !hero && emphasised;
            if (!hero) emphasised = false;
            bool heavy = !blocked && damage > 0 && (damage >= heavyDamage || target.IsDead);

            float chestHeight = (hero ? HeroChest : EnemyChest) * target.transform.localScale.y;
            Vector3 chest = target.transform.position + Vector3.up * chestHeight;
            Color tint = blocked ? ShieldBlue : hero ? HurtRed : PaleGold;
            PlayBurst(chest, tint, heavy ? 2f : 1f);

            // Quill's number starts above his cap; an enemy's just over its body.
            Vector3 above = chest + Vector3.up * ((hero ? 24f : 10f) / PixelsPerUnit);
            if (blocked)
                ShowNumber("Blocked!", above, ShieldBlue, 1f);
            else if (damage > 0)   // Practice and Time Attack hits on Quill deal 0: the burst alone
                ShowNumber(hero ? $"-{damage}" : fast || heavy ? $"{damage}!" : damage.ToString(), above,
                    hero ? HurtRed : fast || heavy ? Gold : Color.white, heavy ? 1.4f : fast ? 1.2f : 1f);

            if (blocked || damage <= 0) return;
            StartShake(target.transform, heavy ? shakePixels * 1.5f : shakePixels);
            if (heavy && isActiveAndEnabled) StartCoroutine(HitStop());
        }

        // --- Hit burst ---

        void PlayBurst(Vector3 position, Color tint, float scale)
        {
            if (burstFrames == null || burstFrames.Length == 0 || !isActiveAndEnabled) return;
            int index = nextBurst;
            nextBurst = (nextBurst + 1) % bursts.Length;
            if (burstRoutines[index] != null) StopCoroutine(burstRoutines[index]);
            burstRoutines[index] = StartCoroutine(BurstRoutine(index, position, tint, scale));
        }

        IEnumerator BurstRoutine(int index, Vector3 position, Color tint, float scale)
        {
            var burst = bursts[index];
            burst.transform.position = position;
            burst.transform.localScale = Vector3.one * scale;
            burst.color = tint;
            burst.gameObject.SetActive(true);
            foreach (var frame in burstFrames)
            {
                burst.sprite = frame;
                yield return new WaitForSeconds(1f / Mathf.Max(1f, burstFps));
            }
            burst.gameObject.SetActive(false);
            burstRoutines[index] = null;
        }

        // --- Damage numbers ---

        void ShowNumber(string text, Vector3 world, Color colour, float size)
        {
            if (!numberTemplate || !layer || !isActiveAndEnabled) return;
            TMP_Text number;
            if (freeNumbers.Count > 0)
            {
                number = freeNumbers[freeNumbers.Count - 1];
                freeNumbers.RemoveAt(freeNumbers.Count - 1);
            }
            else
                number = Instantiate(numberTemplate, layer);
            StartCoroutine(NumberRoutine(number, text, (Vector2)world * PixelsPerUnit, colour, size));
        }

        /// <summary>Pops in, rises and fades, then goes back to the pool.</summary>
        IEnumerator NumberRoutine(TMP_Text number, string text, Vector2 start, Color colour, float size)
        {
            number.text = text;
            number.color = colour;
            number.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / numberSeconds)
            {
                number.rectTransform.anchoredPosition = start + Vector2.up * (numberRise * Ease.OutCubic(t));
                number.rectTransform.localScale = Vector3.one * (size * (1f + 0.3f * Ease.Pop(t / 0.25f)));
                number.alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                yield return null;
            }
            number.gameObject.SetActive(false);
            freeNumbers.Add(number);
        }

        // --- Shake ---

        void StartShake(Transform target, float pixels)
        {
            var shake = shakes[0].target == target || shakes[0].target == null ? shakes[0] : shakes[1];
            bool running = shake.target == target && shake.left > 0f && target.position == shake.applied;
            if (!running) shake.home = shake.applied = target.position;   // else keep the first hit's home
            shake.target = target;
            shake.pixels = pixels;
            shake.left = shakeSeconds;
        }

        void LateUpdate()
        {
            foreach (var shake in shakes)
            {
                if (shake.left <= 0f || !shake.target) continue;
                // Something else moved the fighter (a dash, the next enemy walking in): leave it be.
                if (shake.target.position != shake.applied)
                {
                    shake.left = 0f;
                    continue;
                }
                shake.left -= Time.deltaTime;
                if (shake.left <= 0f)
                {
                    shake.target.position = shake.home;
                    continue;
                }
                // Whole pixels, side to side, dying away.
                int step = Mathf.FloorToInt((shakeSeconds - shake.left) / ShakeStepSeconds);
                float offset = Mathf.Max(1f, Mathf.Round(shake.pixels * shake.left / shakeSeconds)) * (step % 2 == 0 ? 1f : -1f);
                shake.applied = shake.home + Vector3.right * (offset / PixelsPerUnit);
                shake.target.position = shake.applied;
            }
        }

        // --- Hit-stop ---

        /// <summary>
        /// Nearly stops time for a few hundredths of a second. It only starts at normal speed and only undoes its own
        /// slow-down, so it can never unfreeze the pause menu or a tutorial lesson (both set the time scale to 0).
        /// </summary>
        IEnumerator HitStop()
        {
            if (hitStopped || Time.timeScale != 1f) yield break;
            hitStopped = true;
            Time.timeScale = HitStopScale;
            yield return new WaitForSecondsRealtime(hitStopSeconds);
            EndHitStop();
        }

        void EndHitStop()
        {
            if (!hitStopped) return;
            hitStopped = false;
            if (Mathf.Approximately(Time.timeScale, HitStopScale)) Time.timeScale = 1f;
        }

        // --- Stage clear ---

        /// <summary>A win as a moment: a gold flash and confetti falling across the screen.</summary>
        public void Celebrate()
        {
            if (!layer || !isActiveAndEnabled) return;
            StartCoroutine(FlashRoutine(Gold, 0.5f, 0.15f));
            StartCoroutine(ConfettiRoutine());
        }

        IEnumerator FlashRoutine(Color colour, float alpha, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                flash.color = new Color(colour.r, colour.g, colour.b, alpha * (1f - Ease.OutCubic(t)));
                yield return null;
            }
            flash.color = Color.clear;
        }

        IEnumerator ConfettiRoutine()
        {
            while (confetti.Count < confettiCount)
            {
                var image = new GameObject("Confetti", typeof(RectTransform)).AddComponent<Image>();
                image.rectTransform.SetParent(layer, false);
                image.raycastTarget = false;
                confetti.Add(new ConfettiPiece { rect = image.rectTransform, image = image });
            }

            float halfWidth = layer.rect.width / 2f, top = layer.rect.height / 2f;
            for (int i = 0; i < confetti.Count; i++)
            {
                var piece = confetti[i];
                piece.start = new Vector2(Random.Range(-halfWidth, halfWidth), top + Random.Range(4f, 60f));
                piece.fall = Random.Range(90f, 150f);
                piece.sway = Random.Range(3f, 10f);
                piece.phase = Random.Range(0f, 2f * Mathf.PI);
                float size = Random.Range(2, 4);
                piece.rect.sizeDelta = new Vector2(size, size);
                piece.image.color = ConfettiColours[i % ConfettiColours.Length];
                piece.rect.gameObject.SetActive(true);
            }

            // Unscaled, like the rest of the win: it keeps falling whatever the time scale is.
            for (float time = 0f; time < confettiSeconds; time += Time.unscaledDeltaTime)
            {
                float alpha = Mathf.Clamp01((confettiSeconds - time) / 0.4f);
                foreach (var piece in confetti)
                {
                    piece.rect.anchoredPosition = piece.start +
                        new Vector2(piece.sway * Mathf.Sin(piece.phase + time * 4f), -piece.fall * time);
                    var colour = piece.image.color;
                    piece.image.color = new Color(colour.r, colour.g, colour.b, alpha);
                }
                yield return null;
            }
            foreach (var piece in confetti) piece.rect.gameObject.SetActive(false);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// A world's graduation, after its boss (and again from the world map's Graduation button). Each world is a school
    /// level (WorldData.graduationTitle: Elementary, Junior High, Senior High, and college in later worlds), so each
    /// ceremony has its own title, award, Quill's toga for that level (graduateClip), and honours from the world's
    /// stars. It plays like a short outro: the banner drops in, a diploma flies into Quill's hand, he celebrates under
    /// confetti, the stats slide in and the honours medal pops; the final world's adds a cap toss. Then On to the next
    /// world, Map, or after the final one Roll Credits.
    /// </summary>
    public class GraduationScreen : MonoBehaviour
    {
        /// <summary>The world whose graduation to show (set by the battle and the world map; -1 = the last cleared).</summary>
        public static int World = -1;

        public CampaignData campaign;
        [Tooltip("Sky, far and ground layers, set from the world's first stage.")]
        public SpriteRenderer[] backgroundLayers = new SpriteRenderer[3];
        public SpriteAnimator quill;
        [Tooltip("Where the diploma lands: Quill's hand, in reference pixels from the Screen's centre.")]
        public Vector2 handPosition = new Vector2(-50f, -4f);

        [Header("Banner")]
        public RectTransform banner;
        public TMP_Text title;
        public TMP_Text worldName;

        [Header("Stats and honours")]
        public RectTransform statsPanel;
        public TMP_Text stats;
        public Image honoursMedal;
        public TMP_Text honoursText;
        public Sprite medalGold, medalSilver, medalBronze;

        [Header("Props")]
        public Image diploma;
        public Sprite capSprite;
        [Tooltip("Parent for the confetti and caps, stretched over the 16:9 Screen; pieces are placed around its centre.")]
        public RectTransform confettiArea;
        public int confettiCount = 70;
        public Color[] confettiColors =
        {
            new Color32(255, 206, 58, 255), new Color32(246, 132, 160, 255), new Color32(120, 230, 255, 255),
            new Color32(120, 214, 90, 255), new Color32(255, 255, 255, 255),
        };

        [Header("Buttons")]
        public CanvasGroup buttons;
        public GameObject nextWorldButton;
        public TMP_Text nextWorldLabel;
        public GameObject creditsButton;

        struct Piece
        {
            public RectTransform rect;
            public float fallSpeed, swayPhase;
        }

        // Half the Screen rect, which is always 320x180 reference pixels (read here rather than from the rect,
        // which may not be laid out yet in Start).
        static readonly Vector2 half = new Vector2(160f, 90f);
        readonly List<Piece> pieces = new List<Piece>();
        int world;
        bool final;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => World = -1;

        IEnumerator Start()
        {
            var save = SaveSystem.Get(campaign);
            world = World >= 0 && World < campaign.worlds.Length ? World
                : Mathf.Max(0, Enumerable.Range(0, campaign.worlds.Length).LastOrDefault(i => campaign.IsWorldCleared(i, save)));
            final = world == campaign.worlds.Length - 1;
            var data = campaign.worlds[world];
            ShowBackground(data.stages[0]);
            title.text = data.graduationTitle;
            worldName.text = data.displayName;
            FillStats(data, save);

            // Everything starts hidden; Quill waits in his toga on the first frame of his pose.
            quill.Play(quill.HasClip(data.graduateClip) ? data.graduateClip : "graduate", restart: true);
            quill.Paused = true;
            buttons.alpha = 0f;
            buttons.interactable = buttons.blocksRaycasts = false;
            nextWorldButton.SetActive(!final);
            creditsButton.SetActive(final);
            if (!final) nextWorldLabel.text = $"On to World {world + 2}";
            diploma.gameObject.SetActive(false);
            honoursMedal.transform.localScale = Vector3.zero;
            honoursText.transform.localScale = Vector3.zero;
            Vector2 bannerHome = banner.anchoredPosition, panelHome = statsPanel.anchoredPosition;
            banner.anchoredPosition = bannerHome + new Vector2(0f, 60f);
            statsPanel.anchoredPosition = panelHome + new Vector2(180f, 0f);

            yield return new WaitForSeconds(0.3f);
            yield return Slide(banner, bannerHome, 0.5f);
            yield return new WaitForSeconds(0.3f);

            yield return FlyDiploma();
            AudioManager.Play(Sfx.PowerUpGet);
            quill.Paused = false;   // arms up: the celebration
            StartConfetti();
            if (final) StartCoroutine(TossCaps());
            yield return new WaitForSeconds(0.6f);

            yield return Slide(statsPanel, panelHome, 0.4f);
            if (honoursText.text.Length > 0)
            {
                AudioManager.Play(Sfx.Heal);
                StartCoroutine(Pop(honoursMedal.transform));
                yield return Pop(honoursText.transform);
            }
            yield return new WaitForSeconds(0.4f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                buttons.alpha = t;
                yield return null;
            }
            buttons.alpha = 1f;
            buttons.interactable = buttons.blocksRaycasts = true;
        }

        void ShowBackground(StageData stage)
        {
            backgroundLayers[0].sprite = stage.sky;
            backgroundLayers[1].sprite = stage.far;
            backgroundLayers[2].sprite = stage.ground;
        }

        void FillStats(WorldData data, SaveData save)
        {
            var (earned, max) = campaign.WorldStars(world, save);
            int cleared = data.stages.Count(s => save.StarsFor(s.name) > 0);
            var boss = data.stages.Last().wave.LastOrDefault(e => e.isBoss);
            var lines = new List<string>
            {
                $"<b>{data.award}</b>",
                "",
                $"Stars  {earned}/{max}",
                $"Stages cleared  {cleared}/{data.stages.Length}",
            };
            if (boss != null) lines.Add($"Boss defeated  {boss.displayName}");
            if (final && campaign.IsGraduated(save))
            {
                lines.Add("");
                lines.Add($"All {campaign.worlds.Length} worlds complete!");
                lines.Add($"Questions learned  {save.seenQuestions.Count}");
            }
            stats.text = string.Join("\n", lines);

            var honours = campaign.WorldHonours(world, save);
            honoursText.text = CampaignData.HonoursName(honours);
            honoursMedal.enabled = honours != Honours.None;
            honoursMedal.sprite = honours switch
            {
                Honours.WithHighestHonors => medalGold,
                Honours.WithHighHonors => medalSilver,
                _ => medalBronze,
            };
        }

        /// <summary>The diploma sails in from the top right in a spinning arc and lands in Quill's hand, then vanishes.</summary>
        IEnumerator FlyDiploma()
        {
            var rect = diploma.rectTransform;
            diploma.gameObject.SetActive(true);
            Vector2 from = new Vector2(half.x + 20f, half.y + 10f);
            AudioManager.Play(Sfx.Whoosh);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                float eased = 1f - (1f - t) * (1f - t);
                rect.anchoredPosition = Vector2.Lerp(from, handPosition, eased) + Vector2.up * (30f * Mathf.Sin(t * Mathf.PI));
                rect.localEulerAngles = new Vector3(0f, 0f, 720f * (1f - eased));
                yield return null;
            }
            rect.anchoredPosition = handPosition;
            rect.localEulerAngles = Vector3.zero;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
            {
                rect.localScale = Vector3.one * (1f + t);
                diploma.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }
            diploma.gameObject.SetActive(false);
        }

        static IEnumerator Slide(RectTransform rect, Vector2 to, float seconds)
        {
            Vector2 from = rect.anchoredPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                rect.anchoredPosition = Vector2.Lerp(from, to, 1f - (1f - t) * (1f - t));   // ease out
                yield return null;
            }
            rect.anchoredPosition = to;
        }

        /// <summary>Grows from nothing past full size and settles, like a stamp.</summary>
        static IEnumerator Pop(Transform target)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                target.localScale = Vector3.one * (t < 0.7f ? Mathf.Lerp(0f, 1.25f, t / 0.7f) : Mathf.Lerp(1.25f, 1f, (t - 0.7f) / 0.3f));
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        void StartConfetti()
        {
            for (int i = 0; i < confettiCount; i++)
            {
                var image = new GameObject("Confetti", typeof(RectTransform)).AddComponent<Image>();
                image.raycastTarget = false;
                image.color = confettiColors[Random.Range(0, confettiColors.Length)];
                var rect = image.rectTransform;
                rect.SetParent(confettiArea, false);
                rect.sizeDelta = Random.value < 0.5f ? new Vector2(2f, 3f) : new Vector2(3f, 2f);
                rect.anchoredPosition = new Vector2(Random.Range(-half.x, half.x), Random.Range(half.y, half.y * 3f));   // rains in
                pieces.Add(new Piece { rect = rect, fallSpeed = Random.Range(18f, 40f), swayPhase = Random.value * 6.28f });
            }
        }

        /// <summary>The final graduation: two volleys of mortarboards thrown up from below the screen.</summary>
        IEnumerator TossCaps()
        {
            for (int volley = 0; volley < 2; volley++)
            {
                AudioManager.Play(Sfx.Whoosh);
                for (int i = 0; i < 8; i++) StartCoroutine(Cap());
                yield return new WaitForSeconds(1.2f);
            }
        }

        IEnumerator Cap()
        {
            var image = new GameObject("Cap", typeof(RectTransform)).AddComponent<Image>();
            image.sprite = capSprite;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.SetParent(confettiArea, false);
            rect.sizeDelta = new Vector2(20f, 20f);
            Vector2 position = new Vector2(Random.Range(-half.x + 20f, half.x - 20f), -half.y - 12f);
            Vector2 velocity = new Vector2(Random.Range(-30f, 30f), Random.Range(150f, 210f));
            float spin = Random.Range(-360f, 360f);
            while (position.y > -half.y - 20f || velocity.y > 0f)
            {
                velocity.y -= 170f * Time.deltaTime;   // gravity
                position += velocity * Time.deltaTime;
                rect.anchoredPosition = position;
                rect.localEulerAngles += new Vector3(0f, 0f, spin * Time.deltaTime);
                yield return null;
            }
            Destroy(image.gameObject);
        }

        void Update()
        {
            // Esc, and Android's back button: back to the map.
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                BackToMap();
                return;
            }
            foreach (var piece in pieces)
            {
                var position = piece.rect.anchoredPosition;
                position.y -= piece.fallSpeed * Time.deltaTime;
                position.x += Mathf.Sin(Time.time * 3f + piece.swayPhase) * 12f * Time.deltaTime;
                if (position.y < -half.y - 4f) position = new Vector2(Random.Range(-half.x, half.x), half.y + 4f);
                piece.rect.anchoredPosition = position;
            }
        }

        /// <summary>Hooked to the On to World N button: the world map, on the next world.</summary>
        public void NextWorld()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            BattleSetup.Mode = GameMode.Adventure;
            BattleSetup.Stage = campaign.worlds[world + 1].stages[0];
            SceneFader.Load(SceneNames.WorldMap);
        }

        /// <summary>Hooked to the Map button: the world map, on this world.</summary>
        public void BackToMap()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            BattleSetup.Mode = GameMode.Adventure;
            BattleSetup.Stage = campaign.worlds[world].stages.Last();
            SceneFader.Load(SceneNames.WorldMap);
        }

        /// <summary>Hooked to Roll Credits (the final graduation): the main menu's credits with the theme song.</summary>
        public void RollCredits()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            MainMenu.RollCreditsOnStart = true;
            SceneFader.Load(SceneNames.MainMenu);
        }
    }
}

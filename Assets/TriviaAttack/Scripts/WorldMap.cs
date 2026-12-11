using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>
    /// The world map: one world at a time (its backdrop, name and stages; the arrows switch worlds once the next
    /// one is reached), one button per stage (locked, open or cleared), Quill walking to the selected stage, its
    /// details (best stars, enemies, questions) with a Play button, the coin count, the shop, and, once the shown
    /// world's boss is beaten, a way back to that world's graduation.
    /// </summary>
    public class WorldMap : MonoBehaviour
    {
        public CampaignData campaign;
        [Tooltip("Sky, far and ground layers, set from the shown world's first stage.")]
        public SpriteRenderer[] backgroundLayers = new SpriteRenderer[3];
        public TMP_Text worldTitle;
        public Button previousWorldButton;
        public Button nextWorldButton;
        [Tooltip("As many as the biggest world has stages; the shown world's stages use them in order.")]
        public Button[] stageButtons;
        public TMP_Text[] stageLabels;
        public Image[] stageLocks;
        [Tooltip("World positions where Quill stands on each stage button.")]
        public Vector3[] quillSpots;
        public Sprite openSprite;
        public Sprite clearedSprite;
        public SpriteAnimator quill;
        public float walkSpeed = 2.5f;

        public TMP_Text coinsText;
        public TMP_Text stageTitle;
        public TMP_Text stageDetails;
        public Image[] stars = new Image[3];
        public Sprite starFull;
        public Sprite starEmpty;
        public ShopPanel shop;
        [Tooltip("Shown once the shown world's boss has been beaten; replays its graduation.")]
        public GameObject graduationButton;

        SaveData save;
        int world;      // index into campaign.worlds
        int selected;   // index into that world's stages
        Coroutine walk;

        StageData[] WorldStages => campaign.worlds[world].stages;

        void Start()
        {
            save = SaveSystem.Get(campaign);
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int index = i;
                stageButtons[i].onClick.AddListener(() => Select(index, walkThere: true));
            }
            previousWorldButton.onClick.AddListener(() => ShowWorld(world - 1, null));
            nextWorldButton.onClick.AddListener(() => ShowWorld(world + 1, null));
            shop.Changed += Refresh;

            // The last stage played, unless it is locked (BattleSetup can outlive Reset Progress or a damaged save):
            // the map would open on a world of padlocks.
            var start = BattleSetup.Stage != null && campaign.IsUnlocked(BattleSetup.Stage, save)
                ? BattleSetup.Stage
                : campaign.FirstUnclearedStage(save);
            ShowWorld(Mathf.Max(0, campaign.WorldIndexOf(start)), start);
        }

        void OnDestroy()
        {
            if (shop) shop.Changed -= Refresh;
        }

        // Esc, and Android's back button: closes the shop, or goes back to the main menu.
        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (shop.gameObject.activeSelf) shop.Close();
            else OpenMenu();
        }

        /// <summary>Shows a world and selects the given stage, or its first stage without stars.</summary>
        void ShowWorld(int index, StageData stage)
        {
            if (index < 0 || index >= campaign.worlds.Length) return;
            world = index;
            var shown = campaign.worlds[world];
            worldTitle.text = shown.displayName;
            backgroundLayers[0].sprite = shown.stages[0].sky;
            backgroundLayers[1].sprite = shown.stages[0].far;
            backgroundLayers[2].sprite = shown.stages[0].ground;
            for (int i = 0; i < stageButtons.Length; i++)
            {
                bool used = i < shown.stages.Length;
                stageButtons[i].gameObject.SetActive(used);
                if (used) stageLabels[i].text = ShortName(shown.stages[i]);
            }
            Refresh();

            // The asked-for stage only if it is in this world and open (BattleSetup can still name a stage played
            // before Reset Progress, which is locked again).
            if (stage == null || System.Array.IndexOf(shown.stages, stage) < 0 || !campaign.IsUnlocked(stage, save))
            {
                stage = shown.stages.FirstOrDefault(s => save.StarsFor(s.name) == 0 && campaign.IsUnlocked(s, save));
                if (!stage) stage = shown.stages[0];   // Unity's null check, not ??
            }
            Select(System.Array.IndexOf(shown.stages, stage), walkThere: false);
        }

        /// <summary>"1-3" → "3", "1-Boss" → "Boss".</summary>
        static string ShortName(StageData stage) => stage.displayName.Substring(stage.displayName.IndexOf('-') + 1);

        void Refresh()
        {
            coinsText.text = save.coins.ToString();
            graduationButton.SetActive(campaign.IsWorldCleared(world, save));
            var stages = WorldStages;
            for (int i = 0; i < stages.Length && i < stageButtons.Length; i++)
            {
                bool unlocked = campaign.IsUnlocked(stages[i], save);
                stageButtons[i].interactable = unlocked;
                ((Image)stageButtons[i].targetGraphic).sprite = save.StarsFor(stages[i].name) > 0 ? clearedSprite : openSprite;
                stageLabels[i].enabled = unlocked;
                stageLocks[i].enabled = !unlocked;
            }
            previousWorldButton.interactable = world > 0;
            // The next world opens once its first stage does (this world's boss has stars).
            nextWorldButton.interactable = world + 1 < campaign.worlds.Length &&
                                           campaign.IsUnlocked(campaign.worlds[world + 1].stages[0], save);
        }

        void Select(int index, bool walkThere)
        {
            selected = index;
            var stage = WorldStages[index];
            stageTitle.text = $"Stage {stage.displayName}";
            int best = save.StarsFor(stage.name);
            for (int i = 0; i < stars.Length; i++) stars[i].sprite = i < best ? starFull : starEmpty;

            var enemies = stage.wave.GroupBy(e => e.displayName)
                .Select(g => g.Count() > 1 ? $"{g.Key} ×{g.Count()}" : g.Key);
            string subjects = string.Join(", ", stage.subjects.Select(GameRules.Title));
            string difficulties = string.Join(", ", stage.difficulties);
            stageDetails.text = $"{string.Join(", ", enemies)}\n{subjects} · {difficulties}";

            if (walk != null) StopCoroutine(walk);
            if (walkThere) walk = StartCoroutine(WalkTo(quillSpots[index]));
            else
            {
                walk = null;
                quill.transform.position = quillSpots[index];
                quill.Face(true);
                quill.Play(quill.startClip);
            }
        }

        IEnumerator WalkTo(Vector3 destination)
        {
            Vector3 start = quill.transform.position;
            float seconds = Vector3.Distance(start, destination) / walkSpeed;
            if (seconds > 0f)
            {
                quill.Face(destination.x >= start.x);
                quill.Play("run");
                for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
                {
                    quill.transform.position = Vector3.Lerp(start, destination, t);
                    yield return null;
                }
            }
            quill.transform.position = destination;
            quill.Face(true);
            quill.Play(quill.startClip);
            walk = null;
        }

        /// <summary>Hooked to the Play button.</summary>
        public void PlaySelected()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            var stage = WorldStages[selected];
            if (!campaign.IsUnlocked(stage, save)) return;   // only reachable through a stale selection; locked stays locked
            BattleSetup.Mode = GameMode.Adventure;
            BattleSetup.Stage = stage;
            SceneFader.Load(SceneNames.Battle);
        }

        /// <summary>Hooked to the Menu button.</summary>
        public void OpenMenu() => SceneFader.Load(SceneNames.MainMenu);

        /// <summary>Hooked to the Shop button.</summary>
        public void OpenShop() => shop.Open();

        /// <summary>Hooked to the Graduation button: the shown world's ceremony again.</summary>
        public void OpenGraduation()
        {
            if (SceneFader.Busy) return;   // a fade already set up the next scene
            GraduationScreen.World = world;
            SceneFader.Load(SceneNames.Graduation);
        }
    }
}

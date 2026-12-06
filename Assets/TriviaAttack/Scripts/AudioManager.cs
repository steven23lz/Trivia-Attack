using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TriviaAttack
{
    /// <summary>The sound effects; each plays Resources/Audio/SFX/sfx_&lt;name in lower case&gt;.</summary>
    public enum Sfx
    {
        Click, Correct, Wrong, Hit, Hurt, Block, Coin, PowerUpGet, PowerUpUse, Heal, Victory, Defeat, Tick,
        Starfall, Whoosh, BossAppear, Throw, EnemyDefeat,
    }

    /// <summary>The music loops; each plays Resources/Audio/Music/music_&lt;name in lower case&gt;.</summary>
    public enum Music { None, Menu, Map, Battle, Boss, Graduation, Theme }

    /// <summary>
    /// Plays the music and the sound effects. It is made before the first scene loads and lives across scenes. The
    /// clips (made by Docs/make_audio.py; swap any for a file of the same name) load from Resources/Audio. Each scene
    /// starts its own music when it loads, except Battle, where BattleManager picks the battle or boss theme. Every
    /// button clicks, except the answer and power-up buttons, which have their own sounds. The volumes belong to the
    /// device (PlayerPrefs), not the save file, so resetting progress keeps them.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string MusicKey = "musicVolume", SfxKey = "sfxVolume";
        const float DefaultMusic = 0.7f, DefaultSfx = 0.8f;
        const float MusicLevel = 0.5f;      // the loops sit under the effects
        const float FadeSeconds = 0.6f;
        const float DuckedLevel = 0.35f;    // music level while paused
        const int Voices = 8;               // effects that can sound at once

        /// <summary>
        /// The Unggois Corporation theme song (Resources/Audio/Music/music_theme, any audio format, supplied by the
        /// team: "Alabang" by RAPROJECT SIX) plays under the studio intro and the credits, from ThemeStart for
        /// ThemeSeconds (0 = to its end); the team picked 0:00 to 1:35. The intro and the credits roll last exactly
        /// that long. Without the file the intro is silent and short.
        /// </summary>
        public const float ThemeStart = 0f, ThemeSeconds = 95f;

        // How loud each effect is next to the others (the files are all normalised to the same peak).
        static readonly Dictionary<Sfx, float> Levels = new()
        {
            { Sfx.Click, 0.35f }, { Sfx.Correct, 0.6f }, { Sfx.Wrong, 0.55f }, { Sfx.Hit, 0.8f }, { Sfx.Hurt, 0.7f },
            { Sfx.Block, 0.6f }, { Sfx.Coin, 0.45f }, { Sfx.PowerUpGet, 0.55f }, { Sfx.PowerUpUse, 0.5f },
            { Sfx.Heal, 0.5f }, { Sfx.Victory, 0.7f }, { Sfx.Defeat, 0.7f }, { Sfx.Tick, 0.3f }, { Sfx.Starfall, 0.7f },
            { Sfx.Whoosh, 0.6f }, { Sfx.BossAppear, 0.8f }, { Sfx.Throw, 0.5f }, { Sfx.EnemyDefeat, 0.6f },
        };

        static AudioManager instance;
        static float musicVolume = -1f, sfxVolume = -1f;   // slider values 0..1, read from PlayerPrefs once

        readonly Dictionary<Sfx, AudioClip> effects = new();
        readonly Dictionary<Music, AudioClip> loops = new();
        AudioSource[] voices;
        int nextVoice;
        AudioSource[] musicSources;   // two, to crossfade
        int activeMusic;
        Music current;
        float duck = 1f;
        readonly Coroutine[] fades = new Coroutine[2];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            musicVolume = sfxVolume = -1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Audio Manager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
        }

        /// <summary>The music slider, 0 to 1 (saved on this device).</summary>
        public static float MusicVolume
        {
            get
            {
                if (musicVolume < 0f) musicVolume = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
                return musicVolume;
            }
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, musicVolume);
                if (instance) instance.ApplyMusicVolume();
            }
        }

        /// <summary>The sound effects slider, 0 to 1 (saved on this device).</summary>
        public static float SfxVolume
        {
            get
            {
                if (sfxVolume < 0f) sfxVolume = PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
                return sfxVolume;
            }
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, sfxVolume);
            }
        }

        /// <summary>The music playing now (None between tracks).</summary>
        public static Music Current => instance ? instance.current : Music.None;

        /// <summary>Seconds of the theme song that play (ThemeStart to ThemeSeconds or its end), or 0 without one.</summary>
        public static float ThemeLength
        {
            get
            {
                var clip = instance ? instance.Loop(Music.Theme, warn: false) : null;
                if (clip == null) return 0f;
                float rest = Mathf.Max(0f, clip.length - ThemeStart);
                return ThemeSeconds > 0f ? Mathf.Min(ThemeSeconds, rest) : rest;
            }
        }

        /// <summary>
        /// Loads the theme song's audio (it loads in the background; a browser decodes it after the first click), so the
        /// intro's timing starts with it and its length is known. Gives up after `timeout` seconds.
        /// </summary>
        public static IEnumerator LoadTheme(float timeout = 15f)
        {
            var clip = instance ? instance.Loop(Music.Theme, warn: false) : null;
            if (clip == null) yield break;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            for (float t = 0f; t < timeout && clip.loadState != AudioDataLoadState.Loaded &&
                               clip.loadState != AudioDataLoadState.Failed; t += Time.unscaledDeltaTime)
                yield return null;
        }

        /// <summary>Plays an effect. pitch above 1 is higher (the correct-answer chime rises with the combo).</summary>
        public static void Play(Sfx sound, float pitch = 1f, float volume = 1f)
        {
            if (instance) instance.PlayEffect(sound, pitch, volume);
        }

        /// <summary>Crossfades to a music loop; the one already playing carries on.</summary>
        public static void PlayMusic(Music music)
        {
            if (instance) instance.SwitchMusic(music, FadeSeconds);
        }

        /// <summary>Fades the music out (a stage's end, before the victory or defeat jingle; the theme's last moments).</summary>
        public static void StopMusic(float seconds = 0.3f)
        {
            if (instance) instance.SwitchMusic(Music.None, seconds);
        }

        /// <summary>Lowers the music while the game is paused.</summary>
        public static void Duck(bool ducked)
        {
            if (!instance) return;
            instance.duck = ducked ? DuckedLevel : 1f;
            instance.ApplyMusicVolume();
        }

        // A slider's loudness feels even when the amplitude follows its square.
        static float Loudness(float slider) => slider * slider;

        void Awake()
        {
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = NewSource(loop: false);
            musicSources = new[] { NewSource(loop: true), NewSource(loop: true) };
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            switch (scene.name)
            {
                case SceneNames.MainMenu: SwitchMusic(Music.Menu, FadeSeconds); break;
                case SceneNames.WorldMap: SwitchMusic(Music.Map, FadeSeconds); break;
                case SceneNames.Graduation: SwitchMusic(Music.Graduation, FadeSeconds); break;
                // Battle: BattleManager.Start picks the battle or boss theme.
            }

            foreach (var root in scene.GetRootGameObjects())
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    if (!button.GetComponentInParent<QuestionUI>(true) && !button.GetComponentInParent<PowerUpManager>(true))
                        button.onClick.AddListener(() => PlayEffect(Sfx.Click, 1f, 1f));
        }

        void PlayEffect(Sfx sound, float pitch, float volume)
        {
            var clip = Effect(sound);
            if (clip == null || SfxVolume <= 0f) return;
            // A free voice, or else the one that started longest ago.
            AudioSource voice = null;
            for (int i = 0; i < Voices && voice == null; i++)
                if (!voices[(nextVoice + i) % Voices].isPlaying) voice = voices[(nextVoice + i) % Voices];
            if (voice == null) voice = voices[nextVoice];
            nextVoice = (System.Array.IndexOf(voices, voice) + 1) % Voices;

            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = Levels[sound] * volume * Loudness(SfxVolume);
            voice.Play();
        }

        AudioClip Effect(Sfx sound)
        {
            if (!effects.TryGetValue(sound, out var clip))
            {
                clip = Resources.Load<AudioClip>($"Audio/SFX/sfx_{sound.ToString().ToLowerInvariant()}");
                if (clip == null) Debug.LogWarning($"AudioManager: no clip for {sound}");
                effects[sound] = clip;
            }
            return clip;
        }

        AudioClip Loop(Music music, bool warn = true)
        {
            if (!loops.TryGetValue(music, out var clip))
            {
                clip = Resources.Load<AudioClip>($"Audio/Music/music_{music.ToString().ToLowerInvariant()}");
                if (clip == null && warn) Debug.LogWarning($"AudioManager: no clip for {music}");
                loops[music] = clip;
            }
            return clip;
        }

        void SwitchMusic(Music music, float seconds)
        {
            if (music == current) return;
            current = music;
            var old = musicSources[activeMusic];
            Fade(activeMusic, old.volume, 0f, seconds, stopAtEnd: true);

            if (music == Music.None) return;
            var clip = Loop(music);
            if (clip == null) return;
            activeMusic = 1 - activeMusic;
            var source = musicSources[activeMusic];
            source.clip = clip;
            source.volume = 0f;
            source.Play();
            if (music == Music.Theme) source.time = Mathf.Min(ThemeStart, clip.length - 0.1f);   // the chosen part
            Fade(activeMusic, 0f, TargetMusicVolume, seconds, stopAtEnd: false);
        }

        float TargetMusicVolume => MusicLevel * duck * Loudness(MusicVolume);

        void ApplyMusicVolume()
        {
            if (current == Music.None) return;
            if (fades[activeMusic] != null) StopCoroutine(fades[activeMusic]);
            fades[activeMusic] = null;
            musicSources[activeMusic].volume = TargetMusicVolume;
        }

        void Fade(int index, float from, float to, float seconds, bool stopAtEnd)
        {
            if (fades[index] != null) StopCoroutine(fades[index]);
            fades[index] = StartCoroutine(FadeRoutine(index, from, to, seconds, stopAtEnd));
        }

        // Unscaled time, so fades finish while the game is paused (timeScale 0).
        IEnumerator FadeRoutine(int index, float from, float to, float seconds, bool stopAtEnd)
        {
            var source = musicSources[index];
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                source.volume = Mathf.Lerp(from, to, t);
                yield return null;
            }
            source.volume = to;
            if (stopAtEnd) source.Stop();
            fades[index] = null;
        }
    }
}

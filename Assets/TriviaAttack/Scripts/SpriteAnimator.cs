using System;
using System.Collections.Generic;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Code-driven sprite animator for TriviaAttack (no Animator Controller needed).
    /// 1) Slice each strip PNG (Sprite Mode: Multiple, Grid By Cell Size).
    /// 2) Add a clip per animation and drag its sliced sprites into "frames" in order,
    ///    or right-click the component > Build Clips From Animation JSON.
    /// 3) From your own scripts: animator.Play("attack", onComplete: () => animator.Play("idle"));
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimator : MonoBehaviour
    {
        [Serializable]
        public class Clip
        {
            public string name = "idle";
            public Sprite[] frames;
            public float fps = 10f;
            public bool loop = true;
            [Tooltip("Frame index that fires OnEventFrame (e.g. the slash frame of 'attack'). -1 = none.")]
            public int eventFrame = -1;
        }

        public List<Clip> clips = new List<Clip>();
        public string startClip = "idle";
        public bool useUnscaledTime = false;

        /// <summary>Fires on a clip's eventFrame — use it to apply damage exactly when the pencil hits.</summary>
        public event Action<string> OnEventFrame;

        SpriteRenderer sr;
        Clip current;
        int frame;
        float timer;
        Action onComplete;
        readonly Dictionary<string, Clip> lookup = new Dictionary<string, Clip>();

        /// <summary>Holds the current frame while true, e.g. Quill's slash pose while the Mega Pencil is out.</summary>
        public bool Paused { get; set; }

        public bool HasClip(string clipName) => lookup.ContainsKey(clipName);

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            foreach (var c in clips) lookup[c.name] = c;
        }

        /// <summary>
        /// Plays startClip only if nothing has played yet. Start order between objects isn't fixed, and another
        /// script's Start may already have chosen a clip: the graduation screen picks each world's toga, and this used
        /// to replace it with the default "graduate" (World 3's) whenever Quill's Start ran second.
        /// </summary>
        void Start()
        {
            if (current == null && !string.IsNullOrEmpty(startClip)) Play(startClip);
        }

        /// <summary>Replaces all clips (e.g. with the next enemy's) and plays the new startClip.</summary>
        public void SetClips(IEnumerable<Clip> newClips, string newStartClip)
        {
            clips = new List<Clip>(newClips);
            lookup.Clear();
            foreach (var c in clips) lookup[c.name] = c;
            startClip = newStartClip;
            current = null;
            Play(startClip);
        }

        public void Play(string clipName, bool restart = false, Action onComplete = null)
        {
            if (!lookup.TryGetValue(clipName, out var clip) || clip.frames == null || clip.frames.Length == 0)
            {
                Debug.LogWarning($"SpriteAnimator: no clip '{clipName}' on {name}");
                return;
            }
            if (current == clip && !restart) return;
            current = clip;
            frame = 0;
            timer = 0f;
            this.onComplete = onComplete;
            ShowFrame();
        }

        void Update()
        {
            if (current == null || Paused) return;
            timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float frameTime = 1f / Mathf.Max(1f, current.fps);
            while (timer >= frameTime)
            {
                timer -= frameTime;
                if (frame + 1 < current.frames.Length)
                {
                    frame++;
                    ShowFrame();
                }
                else if (current.loop)
                {
                    frame = 0;
                    ShowFrame();
                }
                else
                {
                    var cb = onComplete;
                    onComplete = null;
                    cb?.Invoke();   // e.g. return to idle after attack/hurt
                    return;
                }
            }
        }

        void ShowFrame()
        {
            sr.sprite = current.frames[frame];
            if (frame == current.eventFrame) OnEventFrame?.Invoke(current.name);
        }

        [Tooltip("Player art faces right; enemy and boss art faces left.")]
        public bool artFacesRight = true;

        /// <summary>Turn the sprite to face right (true) or left (false), whichever way the art was drawn.</summary>
        public void Face(bool right) => sr.flipX = right != artFacesRight;
    }
}

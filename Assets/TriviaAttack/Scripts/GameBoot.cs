using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Settings applied once at launch: 60 fps (phones default to 30; the web keeps the browser's own frame pacing,
    /// which is smoother) and no screen dimming mid-question.
    /// </summary>
    static class GameBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}

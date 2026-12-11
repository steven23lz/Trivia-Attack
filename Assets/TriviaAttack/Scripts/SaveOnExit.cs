using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Saves when the game goes to the background or closes. Android can end a backgrounded app without warning, and
    /// desktop players can close the window: without this, the answers since the last save (stats, asked questions,
    /// today's attendance) were lost. Battles still save their result at the end; a battle left half-way keeps the
    /// power-ups it started with, as before.
    /// </summary>
    public class SaveOnExit : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("Save On Exit");
            DontDestroyOnLoad(go);
            go.AddComponent<SaveOnExit>();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveSystem.Save();
        }

        void OnApplicationQuit() => SaveSystem.Save();
    }
}
